// Debug Console Summary
//   デバッグ中にデバッグ コンソールへ出た内容 (デバッガーとアプリの出力) をすべて記録し、
//   デバッグ終了時 (■ 停止ボタン・Shift+F5・再起動・アプリ自身の終了のいずれでも) に、
//   「重要度 → 種類」と「モジュール・シンボルの状態」で分類したまとめを出力します。
//
//   ■ 停止ボタンはデバッグ対象を強制終了するため、アプリ側では終了時の処理を実行できません。
//   そのため VS Code 側でデバッガーとのやり取りを監視し、停止する直前 (onWillStopSession) にまとめを出力します。
//
//   出力先: デバッグ コンソールの最後 / 出力パネル「デバッグ出力のまとめ」/ (設定で有効にすると) ファイル
'use strict';

const vscode = require('vscode');
const fs = require('fs');
const path = require('path');
const { Collector } = require('./summary');

const SECTION = 'debugConsoleSummary';

/** 設定を読み込みます (ワークスペースの .vscode/settings.json でプロジェクトごとに変えられます)。 */
function readOptions(folder) {
    const c = vscode.workspace.getConfiguration(SECTION, folder ? folder.uri : undefined);
    return {
        enabled: c.get('enabled', true),
        debugTypes: c.get('debugTypes', ['*']),
        writeToDebugConsole: c.get('writeToDebugConsole', true),
        maxMessageLength: c.get('maxMessageLength', 200),
        maxLinesPerGroup: c.get('maxLinesPerGroup', 30),
        maxModuleNames: c.get('maxModuleNames', 40),
        suppressModuleNotices: c.get('suppressModuleNotices', true),
        customKinds: c.get('customKinds', []),
        stripPatterns: c.get('stripPatterns', []),
        useDefaultKinds: c.get('useDefaultKinds', true),
        saveToFile: c.get('saveToFile', false),
        saveFolder: c.get('saveFolder', '${workspaceFolder}/.vscode/debug-logs'),
        keepFiles: c.get('keepFiles', 20),
    };
}

function isTarget(session, opts) {
    const types = Array.isArray(opts.debugTypes) ? opts.debugTypes : ['*'];
    return types.includes('*') || types.includes(session.type);
}

function stampOf(d) {
    const p = (n) => String(n).padStart(2, '0');
    return `${d.getFullYear()}${p(d.getMonth() + 1)}${p(d.getDate())}_${p(d.getHours())}${p(d.getMinutes())}${p(d.getSeconds())}`;
}

/** まとめと全出力をファイルに保存し、古いものを消します (新しいもの keepFiles 回分を残す)。 */
function saveToFile(collector, summary, opts, folder, channel) {
    if (!opts.saveToFile) return;
    try {
        const base = folder ? folder.uri.fsPath : undefined;
        let dir = String(opts.saveFolder || '');
        if (dir.includes('${workspaceFolder}')) {
            if (!base) return;
            dir = dir.replace(/\$\{workspaceFolder\}/g, base);
        } else if (!path.isAbsolute(dir)) {
            if (!base) return;
            dir = path.join(base, dir);
        }
        fs.mkdirSync(dir, { recursive: true });
        const stamp = stampOf(collector.startedAt);
        const bom = '﻿';
        fs.writeFileSync(path.join(dir, `debug_${stamp}_まとめ.txt`), bom + summary.replace(/\n/g, '\r\n'), 'utf8');
        fs.writeFileSync(path.join(dir, `debug_${stamp}_全出力.txt`), bom + collector.rawLines.join('\r\n'), 'utf8');

        const stamps = [...new Set(fs.readdirSync(dir).map((f) => (/^debug_(\d{8}_\d{6})_/.exec(f) || [])[1]).filter(Boolean))].sort();
        for (const s of stamps.slice(0, Math.max(0, stamps.length - Math.max(1, opts.keepFiles)))) {
            for (const f of fs.readdirSync(dir).filter((x) => x.startsWith(`debug_${s}_`))) {
                try { fs.unlinkSync(path.join(dir, f)); } catch (e) { /* 消せないものは残す */ }
            }
        }
        channel.appendLine(`保存しました: ${path.join(dir, `debug_${stamp}_まとめ.txt`)}`);
    } catch (e) {
        channel.appendLine(`まとめのファイル保存に失敗しました: ${e.message}`);
    }
}

function activate(context) {
    const channel = vscode.window.createOutputChannel('デバッグ出力のまとめ');
    const sessions = new Map();   // session.id -> { collector, folder, written }
    let lastSummary = '';

    /** まとめを作って出力します。final = true ならセッションにつき 1 回だけ。 */
    const publish = (session, state, final) => {
        if (final && state.written) return;
        const opts = readOptions(state.folder);
        if (!opts.enabled) return;
        state.collector.flush();
        if (state.collector.total === 0) return;   // 何も出力されなかったセッション (親セッションなど) は出さない
        if (final) state.written = true;

        const summary = state.collector.format(opts);
        lastSummary = summary;

        // デバッグ コンソールの最後 (停止する直前ならまだ書ける)
        if (opts.writeToDebugConsole) {
            try {
                vscode.debug.activeDebugConsole.appendLine('');
                vscode.debug.activeDebugConsole.appendLine(summary);
            } catch (e) { /* 書けないときは出力パネルとファイルだけ */ }
        }

        // 出力パネル (デバッグ コンソールは次のデバッグで消えるため、こちらにも残す)
        channel.appendLine(summary);
        channel.appendLine('');

        if (final) saveToFile(state.collector, summary, opts, state.folder, channel);
    };

    context.subscriptions.push(
        channel,

        vscode.debug.registerDebugAdapterTrackerFactory('*', {
            createDebugAdapterTracker(session) {
                const folder = session.workspaceFolder;
                const opts = readOptions(folder);
                if (!opts.enabled || !isTarget(session, opts)) return undefined;

                const state = {
                    folder,
                    written: false,
                    collector: new Collector(session.name, opts),
                };
                sessions.set(session.id, state);

                return {
                    // デバッガー → VS Code: デバッグ コンソールに出る内容を記録
                    onDidSendMessage(message) {
                        if (!message || message.type !== 'event') return;
                        if (message.event === 'output' && message.body && typeof message.body.output === 'string') {
                            state.collector.addOutput(message.body.category, message.body.output);
                        } else if (message.event === 'exited' || message.event === 'terminated') {
                            state.collector.markStopping();
                        }
                    },
                    // VS Code → デバッガー: 停止・再起動の要求 (この後デバッグ対象は終了する)
                    onWillReceiveMessage(message) {
                        if (message && message.type === 'request' && (message.command === 'disconnect' || message.command === 'terminate')) {
                            state.collector.markStopping();
                        }
                    },
                    // 停止する直前 (■ 停止ボタン・Shift+F5・再起動)
                    onWillStopSession() {
                        state.collector.markStopping();
                        publish(session, state, true);
                    },
                    // デバッグ アダプターが終了した (デバッグ対象が自分で終了した場合など)
                    onExit() {
                        publish(session, state, true);
                    },
                };
            },
        }),

        vscode.debug.onDidTerminateDebugSession((session) => {
            const state = sessions.get(session.id);
            if (state) {
                publish(session, state, true);
                sessions.delete(session.id);
            }
        }),

        // デバッグ中でも、ここまでのまとめを表示できます。
        vscode.commands.registerCommand(`${SECTION}.show`, () => {
            const session = vscode.debug.activeDebugSession;
            const state = session && sessions.get(session.id);
            if (state) {
                publish(session, state, false);
                channel.show(true);
            } else if (lastSummary) {
                channel.show(true);
            } else {
                vscode.window.showInformationMessage('まとめられるデバッグ出力はまだありません。');
            }
        }),

        vscode.commands.registerCommand(`${SECTION}.showLast`, () => {
            if (!lastSummary) {
                vscode.window.showInformationMessage('まだデバッグのまとめはありません。デバッグを終了すると作られます。');
                return;
            }
            channel.show(true);
        }),

        vscode.commands.registerCommand(`${SECTION}.clear`, () => {
            const session = vscode.debug.activeDebugSession;
            const state = session && sessions.get(session.id);
            if (state) state.collector = new Collector(session.name, readOptions(state.folder));
            lastSummary = '';
            channel.clear();
        })
    );
}

function deactivate() { }

module.exports = { activate, deactivate };
