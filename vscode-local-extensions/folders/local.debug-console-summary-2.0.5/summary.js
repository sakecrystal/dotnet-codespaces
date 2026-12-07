// デバッグ コンソールの出力を分類・集計します (vscode に依存しない部分。node だけでテストできます)。
//
//   重要度 : エラー / 警告 / 例外 / 情報
//   種類   : 既定のルール (起動・停止 / ログイン・認証 / SQL・データベース / AI / 外部通信 / 画面・API)
//            ＋ プロジェクトごとに設定で追加したルール (既定より先に判定)
//   デバッガー: DLL などのモジュール読み込みと、シンボルの状態 (読み込めた・スキップ・シンボルなし・見つからない など)
//
// 対応している出力形式:
//   - .NET (vsdbg) のデバッガー メッセージ (日本語・英語)
//   - Microsoft.Extensions.Logging の Console ロガー (info: Category[0] + 次の行) と Debug ロガー (Category: Information: 本文)
//     ※ 同じログが両方の形式で出るため、Debug 形式が出ているときは Console 形式を数えません (二重計上の防止)
//   - Serilog の既定形式 ([12:34:56 INF] 本文)
//   - 一般的な「ERROR: / [WARN] / level=error」などの形式 (Python・Node.js など)
'use strict';

/** 重要度の表示順と表示名です。 */
const LEVELS = [
    { id: 'error', label: 'エラー' },
    { id: 'warning', label: '警告' },
    { id: 'exception', label: '例外（デバッガーが検出した「例外がスローされました」）' },
    { id: 'info', label: '情報' },
];

/**
 * 既定の種類の判定ルールです (上から順に判定し、最初に一致したものを使います)。
 * まずログの出力元 (カテゴリ・例外の型や DLL) で判定し、決まらなければ本文で判定します。
 */
const DEFAULT_KINDS = [
    {
        label: '起動・停止',
        source: /Hosting\.Lifetime|Microsoft\.Extensions\.Hosting|HostedService|BackgroundService/i,
        text: /Now listening on|Application started|Application is shutting down|Hosting environment|Content root path|has exited with code|はコード .* で終了しました|Successfully registered URL|Starting IIS|IIS Express/i,
    },
    {
        label: 'ログイン・認証',
        source: /Authentication|Authorization|Identity|Login|Logon|SignIn|OpenIdConnect|JwtBearer|Negotiate/i,
        text: /ログイン|ログアウト|ログオフ|認証|認可|\bsign[- ]?in\b|\blog ?in\b|\blog ?out\b|unauthori[sz]ed|forbidden|access denied/i,
    },
    {
        label: 'SQL・データベース',
        source: /EntityFrameworkCore|SqlClient|SqlServer|Sqlite|Npgsql|MySql|Oracle|OleDb|Odbc|System\.Data|Dapper|DbConnection|DbCommand|DbContext|Database/i,
        text: /SqlException|DbUpdateException|Failed executing DbCommand|\bSQL\b|データベース|\bdatabase\b|\bSELECT\b.+\bFROM\b|\bINSERT INTO\b|\bUPDATE\b.+\bSET\b|\bDELETE FROM\b/i,
    },
    {
        label: 'AI',
        source: /OpenAI|Azure\.AI|SemanticKernel|Anthropic|Ollama|LangChain/i,
        text: /api\.openai\.com|openai|ChatCompletion|chat\/completions|\bgpt-[\w.-]+|\bclaude-[\w.-]+/i,
    },
    {
        label: '外部通信',
        source: /System\.Net\.Http|HttpClientFactory|Polly|Grpc\.Net\.Client/i,
        text: /HttpRequestException|Sending HTTP request|Received HTTP response/i,
    },
    {
        label: '画面・API',
        source: /Microsoft\.AspNetCore|Controller|ViewComponent|RazorPages?|Endpoint|Middleware|Kestrel|System\.Web|System\.Text\.Json|System\.Net\.Sockets/i,
        text: /Request starting|Request finished|Executing endpoint|Executed endpoint|\bHTTP\/\d|\.aspx|\/api\//i,
    },
];
const OTHER_KIND = 'その他';
const APP_OUTPUT_KIND = 'アプリの出力（ログ形式でないもの）';

/** シンボルの状態の表示順と表示名です。 */
const SYMBOL_STATUSES = [
    { id: 'notFound', label: 'シンボルを読み込めませんでした（PDB ファイルを開けないか、ファイルが見つかりません）' },
    { id: 'failed', label: 'シンボルを読み込めませんでした（その他の理由。Windows PDB など）' },
    { id: 'noSymbols', label: 'モジュールがシンボルなしでビルドされました（正常な状態: 作成元が PDB を提供していない。翻訳専用の *.resources.dll など。修正不要）' },
    { id: 'skipped', label: 'シンボルの読み込みをスキップしました（モジュールは最適化されていて、デバッグ オプションの [マイ コードのみ] 設定が有効になっています）' },
    { id: 'loaded', label: 'シンボルが読み込まれました' },
    { id: 'noInfo', label: 'モジュールを読み込みました（シンボルの表示なし。動的モジュールなど）' },
];

// ---- 行の形式 ----------------------------------------------------------------------------------------

/** モジュール読み込み: 「app.dll (1234): 'C:\...\x.dll' が読み込まれました。…」/「Loaded 'C:\...\x.dll'. …」 */
const MODULE_LOADED = [/'([^']+)' が読み込まれました。?\s*(.*)$/, /'([^']+)' を読み込みました。?\s*(.*)$/, /\bLoaded '([^']+)'\.?\s*(.*)$/];
/** シンボルを読み込めなかった単独の行: 「'x.dll' のシンボルを読み込めませんでした。…」 */
const SYMBOL_FAILED_LINE = [/'([^']+)' のシンボルを読み込めませんでした/, /Could not load symbols for '([^']+)'/i];
/** デバッガーの初回例外: 「例外がスローされました: 'System.X' (x.dll の中)」/「Exception thrown: 'System.X' in x.dll」 */
const DEBUGGER_EXCEPTION = [/例外がスローされました\s*[:：]\s*'([^']+)'/, /Exception thrown\s*:\s*'([^']+)'/i, /例外が発生しました\s*[:：]\s*CLR\/(\S+)/];
/** スレッド・プログラムの終了 */
const THREAD_EXITED = /^(The thread .* has exited with code|スレッド .* [はが]コード .* で終了しました)/;
const PROGRAM_EXITED = /^(The program '.*' has exited with code|プログラム '.*' [はが]コード .* で終了しました)/;
/** vsdbg の起動時の使用条件の案内 (前後の「-----」の区切り線を含む)。まとめて 1 件にします。 */
const DEBUGGER_BANNER_RULE = /^-{20,}$/;
const DEBUGGER_BANNER_TEXT = /デバッガー \(vsdbg\)|Debugger \(vsdbg\)|^は、アプリケーションの開発とテストに役立つ Visual Studio$|^Code、Visual Studio、または Visual Studio for Mac$|^ソフトウェアでのみ使用できます。$|^Visual Studio Code, Visual Studio or Visual Studio for Mac software|^develop and test your applications\.$/;
const DEBUGGER_BANNER_SUMMARY = 'vsdbg の使用条件の案内（Visual Studio / VS Code 系のソフトでのみ使用できる、という起動時の定型文。対応不要）';

/** Microsoft.Extensions.Logging Console ロガー: 「info: Category[0]」の次の行 (字下げ) が本文 */
const CONSOLE_LOGGER_HEADER = /^(trce|dbug|info|warn|fail|crit): ([^\s\[]+)(?:\[(\d+)\])?\s*$/;
/** Microsoft.Extensions.Logging Debug ロガー: 「Category: Information: 本文」 */
const DEBUG_LOGGER_LINE = /^([\w.`+<>-]+(?:\[\d+\])?): (Trace|Debug|Information|Warning|Error|Critical): (.*)$/;
/** Serilog 既定形式: 「[12:34:56 INF] 本文」 */
const SERILOG_LINE = /^\[(?:[\d:\-./ T+]+ )?(VRB|DBG|INF|WRN|ERR|FTL)\] (.*)$/;
/** 一般的な形式: 「ERROR: 本文」「[WARN] 本文」「2024-01-01 12:00:00 ERROR 本文」 */
const GENERIC_LEVEL = /^(?:[\d\-/:.T ,+Z]+\s+)?\[?(CRITICAL|FATAL|ERROR|WARNING|WARN|INFO|DEBUG|TRACE)\]?(?:\s*[:\]|-]\s*|\s+)(.*)$/;
/** logfmt 形式: 「level=error msg=…」 */
const LOGFMT_LEVEL = /\blevel=(fatal|error|warn(?:ing)?|info|debug|trace)\b/i;
/** ログ形式でない行の重要度を、本文の単語から判定します。 */
const PLAIN_ERROR_WORDS = /\b(error|fatal|failed|failure)\b|エラー|失敗しました/i;
const PLAIN_WARNING_WORDS = /\b(warning|warn)\b|警告/i;

const LEVEL_MAP = {
    trce: 'info', dbug: 'info', info: 'info', warn: 'warning', fail: 'error', crit: 'error',
    trace: 'info', debug: 'info', information: 'info', warning: 'warning', error: 'error', critical: 'error',
    vrb: 'info', dbg: 'info', inf: 'info', wrn: 'warning', err: 'error', ftl: 'error', fatal: 'error',
};
const levelOf = (s) => LEVEL_MAP[String(s).toLowerCase()] || 'info';

// ---- ユーティリティ ----------------------------------------------------------------------------------

/** 毎回変わる値 (GUID・処理時間・日時・アドレス) を置き換え、同じ内容をまとめられるようにします。 */
function normalize(text) {
    return String(text)
        .replace(/\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b/gi, '{GUID}')
        .replace(/\b[0-9a-f]{32}\b/gi, '{ID}')
        .replace(/\b\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}(\.\d+)?(Z|\s?[+-]\d{2}:?\d{2})?/g, '{日時}')
        // DateTimeOffset.ToString() などの「11/20/2026 14:16:07 +09:00」「2026/11/20 14:16:07」形式
        .replace(/\b\d{1,2}\/\d{1,2}\/\d{4} \d{1,2}:\d{2}:\d{2}(\.\d+)?(\s?[AP]M)?(\s?[+-]\d{2}:?\d{2})?/gi, '{日時}')
        .replace(/\b\d{4}\/\d{1,2}\/\d{1,2} \d{1,2}:\d{2}:\d{2}(\.\d+)?(\s?[+-]\d{2}:?\d{2})?/g, '{日時}')
        .replace(/\b\d+(\.\d+)?\s?ms\b/g, '{n}ms')
        .replace(/\b0x[0-9a-f]+\b/gi, '0x…')
        .replace(/\s+/g, ' ')
        .trim();
}

/** パスからモジュール名を取り出します (言語リソース DLL は「ja\x.resources.dll」のようにフォルダー名付き)。 */
function moduleNameOf(p) {
    const parts = String(p).split(/[\\/]/);
    const file = parts[parts.length - 1];
    if (parts.length >= 2 && /\.resources\.dll$/i.test(file)) return `${parts[parts.length - 2]}\\${file}`;
    return file;
}

function pad2(n) { return String(n).padStart(2, '0'); }
function timeText(d) { return `${pad2(d.getHours())}:${pad2(d.getMinutes())}:${pad2(d.getSeconds())}`; }
function durationText(ms) {
    const s = Math.max(0, Math.floor(ms / 1000));
    return `${pad2(Math.floor(s / 3600))}:${pad2(Math.floor(s / 60) % 60)}:${pad2(s % 60)}`;
}

/** 文字列の正規表現をコンパイルします (不正なものは無視)。 */
function toRegex(pattern, flags) {
    if (!pattern) return null;
    if (pattern instanceof RegExp) return pattern;
    try { return new RegExp(pattern, flags === undefined ? 'i' : flags); } catch (e) { return null; }
}

/**
 * 種類の判定器を作ります。
 * @param {object} options
 *   customKinds     : [{ label, source?, text?, pattern?, flags? }] … プロジェクト固有のルール (既定より先に判定)。
 *                     source = 出力元 (ログのカテゴリ・例外の型) に、text = 本文に当てる正規表現。pattern は両方に使う簡易指定。
 *   stripPatterns   : [string] … 判定の前に取り除く正規表現 (例: アプリの名前空間 "MyApp\\."。名前に含まれる単語での誤判定を防ぐ)
 *   useDefaultKinds : boolean  … 既定のルールを使うか (既定 true)
 */
function createClassifier(options) {
    const opts = options || {};
    const custom = (opts.customKinds || [])
        .filter((k) => k && k.label)
        .map((k) => ({
            label: String(k.label),
            source: toRegex(k.source || k.pattern, k.flags),
            text: toRegex(k.text || k.pattern, k.flags),
        }));
    const kinds = [...custom, ...(opts.useDefaultKinds === false ? [] : DEFAULT_KINDS)];
    const strips = (opts.stripPatterns || []).map((p) => toRegex(p, 'g')).filter(Boolean);
    const strip = (s) => strips.reduce((acc, re) => acc.replace(re, ''), String(s || ''));

    // 表示順: 既定のルールの順 → 設定で追加したルール → その他
    const order = [];
    for (const k of [...(opts.useDefaultKinds === false ? [] : DEFAULT_KINDS), ...custom]) if (!order.includes(k.label)) order.push(k.label);
    order.push(OTHER_KIND, APP_OUTPUT_KIND);

    return {
        order,
        /** 出力元 (ログのカテゴリ・例外の型や DLL) を優先し、決まらなければ本文で判定します。 */
        classify(source, text) {
            const src = strip(source);
            const body = strip(text);
            if (src) {
                for (const k of kinds) if (k.source && k.source.test(src)) return k.label;
            }
            for (const k of kinds) if (k.text && k.text.test(body)) return k.label;
            return OTHER_KIND;
        },
    };
}

// ---- 記録 ----------------------------------------------------------------------------------------------

class Collector {
    /**
     * @param {string} name  セッション名
     * @param {object} options  createClassifier のオプション ＋ maxEntries
     */
    constructor(name, options) {
        this.name = name || 'デバッグ';
        this.startedAt = new Date();
        this.classifier = createClassifier(options);
        this.maxEntries = (options && options.maxEntries) || 50000;
        this.buffers = new Map();        // 出力カテゴリ -> 改行が来ていない途中の文字列
        this.pending = null;             // Console ロガーの見出し (本文の行を待っている)
        this.inBlock = false;            // 直前がログ・例外 (続く字下げ行・スタックトレースはその一部)
        this.entries = [];               // { time, level, kind, text, format }
        this.modules = new Map();        // モジュール名 -> { status, count }
        this.symbolFailures = new Map(); // モジュール名 -> 理由 (単独の「シンボルを読み込めませんでした」行)
        this.threadExits = 0;
        this.rawLines = [];              // デバッグ コンソールに出た内容そのもの (ファイル保存用)
        this.lineCount = 0;
        this.dropped = 0;
        this.bannerSeen = false;         // vsdbg の起動時の案内を記録した
        this.stopping = false;           // 停止が始まった (以降の例外は「起動・停止」に分類)
    }

    /** デバッグ アダプターの output イベントを受け取ります。 */
    addOutput(category, output) {
        if (!output || category === 'telemetry') return;
        const key = category || 'console';
        const text = (this.buffers.get(key) || '') + String(output).replace(/\r\n?/g, '\n');
        const lines = text.split('\n');
        this.buffers.set(key, lines.pop());
        for (const line of lines) this.processLine(key, line);
    }

    /** 改行が来ていない途中の行と、本文待ちの見出しを確定します。 */
    flush() {
        for (const [category, rest] of this.buffers) {
            if (rest) this.processLine(category, rest);
        }
        this.buffers.clear();
        this.finishPending();
    }

    /** 停止が始まったことを記録します (以降に出る接続の中断などの例外を「起動・停止」に分類するため)。 */
    markStopping() { this.stopping = true; }

    get total() { return this.lineCount; }

    processLine(category, rawLine) {
        const line = rawLine.replace(/\s+$/, '');
        if (line.trim() === '') return;
        this.lineCount++;
        if (this.rawLines.length < this.maxEntries) this.rawLines.push(`${timeText(new Date())} [${category}] ${line}`);

        // Console ロガーの本文 (字下げ) は直前の見出しに付けます (2 行目以降は本文の続き・スタックトレース)。
        if (this.pending && /^\s{2,}\S/.test(line)) {
            if (!this.pending.text) this.pending.text = line.trim();
            return;
        }
        this.finishPending();

        // ログ・例外の続き (字下げ行・スタックトレース) は、その一部として数えません。
        if (this.inBlock && (/^\s+\S/.test(rawLine) || /^---/.test(line))) return;
        this.inBlock = false;

        const t = line.trim();
        let m;

        // 1) モジュール読み込み (シンボルの状態)
        for (const re of MODULE_LOADED) {
            if ((m = re.exec(t))) {
                this.addModule(moduleNameOf(m[1]), symbolStatusOf(m[2] || ''));
                return;
            }
        }

        // 2) 単独の「シンボルを読み込めませんでした」
        for (const re of SYMBOL_FAILED_LINE) {
            if ((m = re.exec(t))) {
                const name = moduleNameOf(m[1]);
                const status = /PDB ファイルを開けない|Cannot find or open the PDB/i.test(t) ? 'notFound' : 'failed';
                this.symbolFailures.set(name, t);
                const mod = this.modules.get(name);
                if (!mod) this.modules.set(name, { status, count: 1 });
                else if (mod.status === 'noInfo' || mod.status === 'loaded') mod.status = status;
                return;
            }
        }

        // 3) デバッガーの初回例外 (例外の型と発生 DLL で種類を判定。停止が始まった後のものは「起動・停止」)
        for (const re of DEBUGGER_EXCEPTION) {
            if ((m = re.exec(t))) {
                const dll = (/([\w.-]+\.(?:dll|exe))/i.exec(t.slice(m.index + m[0].length)) || [])[1] || '';
                const kind = this.stopping ? '起動・停止' : this.classifier.classify(`${m[1]} ${dll}`, t);
                this.addEntry('exception', kind, '', t, 'exception');
                this.inBlock = true;
                return;
            }
        }

        // 4) vsdbg の起動時の案内 (区切り線は数えず、本文は 1 回だけ 1 件にまとめる)
        if (DEBUGGER_BANNER_RULE.test(t)) return;
        if (DEBUGGER_BANNER_TEXT.test(t)) {
            if (!this.bannerSeen) { this.bannerSeen = true; this.addEntry('info', '起動・停止', '', DEBUGGER_BANNER_SUMMARY, 'debugger'); }
            return;
        }

        // 5) スレッド・プログラムの終了
        if (THREAD_EXITED.test(t)) { this.threadExits++; return; }
        if (PROGRAM_EXITED.test(t)) { this.addEntry('info', '起動・停止', '', t, 'debugger'); return; }

        // 6) ログ形式
        if ((m = CONSOLE_LOGGER_HEADER.exec(t))) {
            this.pending = { level: levelOf(m[1]), source: m[2], text: '', time: new Date() };
            return;
        }
        if ((m = DEBUG_LOGGER_LINE.exec(t))) {
            this.addEntry(levelOf(m[2]), null, m[1].replace(/\[\d+\]$/, ''), m[3], 'debugLogger');
            this.inBlock = true;
            return;
        }
        if ((m = SERILOG_LINE.exec(t))) {
            this.addEntry(levelOf(m[1]), null, '', m[2], 'serilog');
            this.inBlock = true;
            return;
        }
        if ((m = GENERIC_LEVEL.exec(t))) {
            this.addEntry(levelOf(m[1]), null, '', m[2] || t, 'generic');
            this.inBlock = true;
            return;
        }
        if ((m = LOGFMT_LEVEL.exec(t))) {
            this.addEntry(levelOf(m[1]), null, '', t, 'generic');
            return;
        }

        // 7) それ以外のアプリの出力 (標準エラー出力は警告扱い)
        //    ログ形式でなくても、本文に「Error / Warning / エラー / 警告」などがあれば重要度を上げます。
        if (category === 'stderr') this.addEntry('warning', null, '', t, 'plain');
        else this.addEntry(PLAIN_ERROR_WORDS.test(t) ? 'error' : PLAIN_WARNING_WORDS.test(t) ? 'warning' : 'info', APP_OUTPUT_KIND, '', t, 'plain');
    }

    finishPending() {
        if (!this.pending) return;
        const p = this.pending;
        this.pending = null;
        this.addEntry(p.level, null, p.source, p.text, 'consoleLogger', p.time);
        this.inBlock = true;
    }

    addEntry(level, kind, source, text, format, time) {
        if (!text && !source) return;
        const shortSource = source ? source.slice(source.lastIndexOf('.') + 1) : '';
        this.entries.push({
            time: time || new Date(),
            level,
            kind: kind || this.classifier.classify(source, text),
            text: shortSource ? `${shortSource}: ${text}` : text,
            format,
        });
        if (this.entries.length > this.maxEntries) {
            this.entries.shift();
            this.dropped++;
        }
    }

    addModule(name, status) {
        const mod = this.modules.get(name);
        if (mod) {
            mod.count++;
            if (mod.status === 'noInfo') mod.status = status;
        } else {
            this.modules.set(name, { status, count: 1 });
        }
    }

    /** 集計に使うログ (.NET の Console 形式と Debug 形式が両方あるときは Debug 形式だけ) */
    effectiveEntries() {
        const hasDebugFormat = this.entries.some((e) => e.format === 'debugLogger');
        return hasDebugFormat ? this.entries.filter((e) => e.format !== 'consoleLogger') : this.entries;
    }

    /**
     * 分類した結果を文字列にします。
     * @param {object} options  maxMessageLength / maxLinesPerGroup / maxModuleNames (0 = すべて)
     */
    format(options) {
        const maxLength = (options && options.maxMessageLength) || 200;
        const maxLines = (options && options.maxLinesPerGroup) || 30;
        const maxModules = options && options.maxModuleNames !== undefined ? options.maxModuleNames : 40;
        // 既定では、問題のないモジュール・シンボルの通知 (読み込み済み・スキップ・シンボルなしなど) は表示しない
        const suppressModules = !(options && options.suppressModuleNotices === false);
        const cut = (s) => {
            const one = String(s).replace(/\s+/g, ' ').trim();
            return one.length > maxLength ? one.slice(0, maxLength - 1) + '…' : one;
        };
        const entries = this.effectiveEntries();
        const now = new Date();
        const bar = '='.repeat(72);
        const count = (id) => entries.filter((e) => e.level === id).length;
        const out = [];

        out.push(bar);
        out.push(` デバッグ出力のまとめ: ${this.name}`);
        out.push(` 開始 ${timeText(this.startedAt)} ～ 終了 ${timeText(now)}（${durationText(now - this.startedAt)}） / 全 ${this.lineCount} 行`);
        out.push(` エラー ${count('error')} 件 / 警告 ${count('warning')} 件 / 例外 ${count('exception')} 件 / 情報 ${count('info')} 件 / モジュール ${this.modules.size} 個${suppressModules ? '（一覧は抑制中）' : ''}`);
        if (this.dropped > 0) out.push(` ※ 件数が多いため、古いもの ${this.dropped} 件はまとめに含めていません。`);
        out.push(bar);

        for (const level of LEVELS) {
            const ofLevel = entries.filter((e) => e.level === level.id);
            out.push('');
            out.push(`■ ${level.label}（${ofLevel.length} 件）`);
            if (ofLevel.length === 0) { out.push('    なし'); continue; }

            for (const kind of this.classifier.order) {
                const ofKind = ofLevel.filter((e) => e.kind === kind);
                if (ofKind.length === 0) continue;
                out.push(`  [${kind}]（${ofKind.length} 件）`);

                // 同じ内容 (変わる値をならしたもの) は「×件数」でまとめ、最初に出た時刻順に並べます。
                const groups = new Map();
                for (const e of ofKind) {
                    const key = normalize(e.text);
                    const g = groups.get(key);
                    if (g) g.count++;
                    else groups.set(key, { first: e.time, count: 1, text: e.text });
                }
                const list = [...groups.values()].sort((a, b) => a.first - b.first);
                for (const g of list.slice(0, maxLines)) {
                    out.push(`    ${timeText(g.first)}${g.count > 1 ? ` ×${g.count}` : ''}  ${cut(g.text)}`);
                }
                if (list.length > maxLines) out.push(`    … ほか ${list.length - maxLines} 種類`);
            }
        }

        // シンボルの状態はデバッガーの通知で、アプリのエラー・警告には数えない。
        // 抑制中は、シンボルを読み込めなかったモジュール (PDB が見つからない等) があるときだけ出す
        const shownStatuses = SYMBOL_STATUSES.filter((st) => !suppressModules || st.id === 'notFound' || st.id === 'failed');
        const shownModules = [...this.modules.values()].filter((v) => shownStatuses.some((st) => st.id === v.status)).length;
        if (suppressModules && shownModules === 0) { out.push(bar); return out.join('\n'); }

        out.push('');
        out.push(`■ デバッガーの通知: モジュールとシンボル（${suppressModules ? `${shownModules} 個 / 全 ${this.modules.size} 個中` : `${this.modules.size} 個`}${this.threadExits ? ` / スレッドの終了 ${this.threadExits} 回` : ''}）※ エラー・警告の件数には含めません`);
        if (this.modules.size === 0) out.push('    なし（モジュール読み込みの通知が出ていません）');
        for (const st of shownStatuses) {
            const mods = [...this.modules.entries()].filter(([, v]) => v.status === st.id);
            if (mods.length === 0) continue;
            const names = mods.map(([n, v]) => (v.count > 1 ? `${n} ×${v.count}` : n)).sort((a, b) => a.localeCompare(b));
            out.push(`  [${st.label}]（${names.length} 個）`);
            const shown = maxModules > 0 ? names.slice(0, maxModules) : names;
            let lineText = '    ';
            for (const n of shown) {
                const item = n + ', ';
                if (lineText.length + item.length > 110 && lineText.length > 4) {
                    out.push(lineText.replace(/[, ]+$/, ''));
                    lineText = '    ';
                }
                lineText += item;
            }
            if (lineText.length > 4) out.push(lineText.replace(/[, ]+$/, ''));
            if (names.length > shown.length) out.push(`    … ほか ${names.length - shown.length} 個`);
            if (st.id === 'failed' || st.id === 'notFound') {
                const reason = mods.map(([n]) => this.symbolFailures.get(n)).find(Boolean);
                if (reason) out.push(`    (例) ${cut(reason)}`);
            }
        }
        out.push(bar);
        return out.join('\n');
    }
}

/** モジュール読み込み行の残りの文字列から、シンボルの状態を判定します。 */
function symbolStatusOf(rest) {
    if (/シンボルの読み込みをスキップしました|Skipped loading symbols|最適化されていて.*マイ\s*コードのみ|optimized and the debugger option 'Just My Code'/i.test(rest)) return 'skipped';
    if (/シンボルなしでビルドされました|built without symbols/i.test(rest)) return 'noSymbols';
    if (/PDB ファイルを開けないか|Cannot find or open the PDB/i.test(rest)) return 'notFound';
    if (/シンボルを読み込めませんでした|Could not load symbols|Failed to load symbols|Symbols not loaded/i.test(rest)) return 'failed';
    if (/シンボルが読み込まれました|シンボルを読み込みました|Symbols loaded/i.test(rest)) return 'loaded';
    return 'noInfo';
}

module.exports = { Collector, createClassifier, normalize, symbolStatusOf, DEFAULT_KINDS };
