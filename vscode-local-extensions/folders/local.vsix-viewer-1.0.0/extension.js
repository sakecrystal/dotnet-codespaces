// VSIX Viewer
//   .vsix を開くと、拡張機能の情報 (package.json) と中のファイル一覧を表示する。
//   一覧のファイルは、読み取り専用の文書として開ける。16 進数表示 (Hex Editor) にも切り替えられる。
//   .vsix の中身は信用できない入力として扱い、画面に出す文字はすべてエスケープする。
'use strict';

const vscode = require('vscode');
const crypto = require('crypto');
const path = require('path');
const zip = require('./zip');

const VIEW_TYPE = 'vsixViewer.preview';
const SCHEME = 'vsix-entry';
const HEX_EDITOR = 'hexEditor.hexedit';

function escapeHtml(value) {
    return String(value).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);
}

function formatSize(bytes) {
    if (bytes < 1024) {
        return `${bytes} B`;
    }
    return bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}

async function readVsix(uri) {
    const buffer = Buffer.from(await vscode.workspace.fs.readFile(uri));
    return { buffer, entries: zip.listEntries(buffer) };
}

/** 中のファイルを表す URI。query に .vsix の URI、path に中のファイル名を入れる。 */
function entryUri(vsixUri, name) {
    return vscode.Uri.from({ scheme: SCHEME, path: '/' + name, query: vsixUri.toString() });
}

/** package.json から、表示する情報を取り出す。読めなければ null。 */
function readManifest(buffer, entries) {
    const entry = entries.find(e => e.name === 'extension/package.json');
    if (!entry) {
        return null;
    }
    try {
        return JSON.parse(zip.readEntry(buffer, entry).toString('utf8'));
    } catch {
        return null;
    }
}

function renderHtml(webview, fileName, manifest, entries, error) {
    const nonce = crypto.randomBytes(16).toString('base64');
    const csp = `default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-${nonce}';`;
    const info = manifest ? [
        ['名前', `${manifest.displayName || manifest.name || ''}`],
        ['ID', `${manifest.publisher || '?'}.${manifest.name || '?'}`],
        ['版', manifest.version],
        ['説明', manifest.description],
        ['対応する VS Code', manifest.engines && manifest.engines.vscode],
        ['入口のファイル', manifest.main || manifest.browser],
        ['追加する機能', manifest.contributes && Object.keys(manifest.contributes).join('、')],
    ].filter(([, v]) => v) : [];
    const files = entries.filter(e => !e.isDirectory);
    const total = files.reduce((sum, e) => sum + e.size, 0);
    const rows = files.map(e => `
        <tr>
          <td><button class="link" data-name="${escapeHtml(e.name)}" title="読み取り専用で開く">${escapeHtml(e.name)}</button></td>
          <td class="num">${escapeHtml(formatSize(e.size))}</td>
          <td class="num">${escapeHtml(formatSize(e.compressedSize))}</td>
        </tr>`).join('');

    return `<!DOCTYPE html>
<html lang="ja">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy" content="${csp}">
<style>
  body { font-family: var(--vscode-font-family); color: var(--vscode-foreground); padding: 0 1.5rem 2rem; line-height: 1.6; }
  h1 { font-size: 1.4rem; margin: 1.2rem 0 0.2rem; }
  .sub { color: var(--vscode-descriptionForeground); margin: 0 0 1rem; word-break: break-all; }
  .toolbar { display: flex; gap: 0.5rem; margin: 0 0 1.2rem; }
  button.action { background: var(--vscode-button-background); color: var(--vscode-button-foreground); border: 0; padding: 0.35rem 0.9rem; border-radius: 3px; cursor: pointer; }
  button.action:hover { background: var(--vscode-button-hoverBackground); }
  button.secondary { background: var(--vscode-button-secondaryBackground); color: var(--vscode-button-secondaryForeground); }
  section { border: 1px solid var(--vscode-panel-border); border-radius: 6px; margin-bottom: 1.2rem; overflow: hidden; }
  section > h2 { font-size: 0.95rem; margin: 0; padding: 0.5rem 0.8rem; background: var(--vscode-sideBarSectionHeader-background); }
  table { width: 100%; border-collapse: collapse; }
  th, td { text-align: left; padding: 0.35rem 0.8rem; border-top: 1px solid var(--vscode-panel-border); vertical-align: top; }
  th { width: 11rem; color: var(--vscode-descriptionForeground); font-weight: normal; }
  thead th { width: auto; }
  td.num, th.num { text-align: right; white-space: nowrap; width: 7rem; }
  tr:hover td { background: var(--vscode-list-hoverBackground); }
  button.link { background: none; border: 0; padding: 0; color: var(--vscode-textLink-foreground); cursor: pointer; font-family: var(--vscode-editor-font-family); font-size: inherit; text-align: left; word-break: break-all; }
  button.link:hover { text-decoration: underline; }
  .error { color: var(--vscode-errorForeground); }
</style>
</head>
<body>
  <h1>${escapeHtml(info.length ? info[0][1] : fileName)}</h1>
  <p class="sub">${escapeHtml(fileName)}</p>
  <div class="toolbar">
    <button class="action" id="hex">16 進数で開く</button>
    <button class="action secondary" id="reload">読み込み直す</button>
  </div>
  ${error ? `<p class="error">${escapeHtml(error)}</p>` : ''}
  ${info.length ? `<section><h2>拡張機能の情報</h2><table>${info.map(([k, v]) => `<tr><th>${escapeHtml(k)}</th><td>${escapeHtml(v)}</td></tr>`).join('')}</table></section>` : ''}
  ${error ? '' : `<section>
    <h2>中のファイル (${files.length} 件、展開後 ${escapeHtml(formatSize(total))})</h2>
    <table>
      <thead><tr><th>ファイル (クリックで開く)</th><th class="num">サイズ</th><th class="num">圧縮後</th></tr></thead>
      <tbody>${rows}</tbody>
    </table>
  </section>`}
  <script nonce="${nonce}">
    const vscode = acquireVsCodeApi();
    document.getElementById('hex').addEventListener('click', () => vscode.postMessage({ type: 'hex' }));
    document.getElementById('reload').addEventListener('click', () => vscode.postMessage({ type: 'reload' }));
    for (const b of document.querySelectorAll('button.link')) {
      b.addEventListener('click', () => vscode.postMessage({ type: 'open', name: b.dataset.name }));
    }
  </script>
</body>
</html>`;
}

async function openAsHex(uri) {
    if (!vscode.extensions.getExtension('ms-vscode.hexeditor')) {
        vscode.window.showWarningMessage('16 進数で開くには、拡張機能「Hex Editor」(ms-vscode.hexeditor) が必要です。');
        return;
    }
    await vscode.commands.executeCommand('vscode.openWith', uri, HEX_EDITOR);
}

class VsixEditorProvider {
    openCustomDocument(uri) {
        return { uri, dispose() { } };
    }

    async resolveCustomEditor(document, panel) {
        const uri = document.uri;
        const fileName = path.basename(uri.path);
        panel.webview.options = { enableScripts: true, enableCommandUris: false };
        let entries = [];

        const render = async () => {
            try {
                const { buffer, entries: list } = await readVsix(uri);
                entries = list;
                panel.webview.html = renderHtml(panel.webview, fileName, readManifest(buffer, list), list, null);
            } catch (e) {
                entries = [];
                panel.webview.html = renderHtml(panel.webview, fileName, null, [], `開けませんでした: ${e.message}`);
            }
        };

        panel.webview.onDidReceiveMessage(async message => {
            if (!message || typeof message.type !== 'string') {
                return;
            }
            if (message.type === 'hex') {
                await openAsHex(uri);
            } else if (message.type === 'reload') {
                await render();
            } else if (message.type === 'open') {
                // 画面から届いた名前は、一覧にあるファイルだけを受け付ける
                const entry = entries.find(e => e.name === message.name && !e.isDirectory);
                if (entry) {
                    const doc = await vscode.workspace.openTextDocument(entryUri(uri, entry.name));
                    await vscode.window.showTextDocument(doc, { preview: true, viewColumn: vscode.ViewColumn.Beside });
                }
            }
        });

        await render();
    }
}

/** vsix-entry: の URI から、中のファイルの内容を返す (読み取り専用の文書になる)。 */
class EntryContentProvider {
    async provideTextDocumentContent(uri) {
        const vsixUri = vscode.Uri.parse(uri.query);
        const name = uri.path.replace(/^\//, '');
        const { buffer, entries } = await readVsix(vsixUri);
        const entry = entries.find(e => e.name === name && !e.isDirectory);
        if (!entry) {
            return `「${name}」は見つかりませんでした。`;
        }
        const data = zip.readEntry(buffer, entry);
        return zip.isText(data)
            ? data.toString('utf8')
            : `「${name}」はバイナリのファイル (${formatSize(data.length)}) のため、文字として表示できません。\n.vsix 全体を 16 進数で見るには、画面上部の「16 進数で開く」を使ってください。`;
    }
}

function activate(context) {
    context.subscriptions.push(
        vscode.window.registerCustomEditorProvider(VIEW_TYPE, new VsixEditorProvider(), {
            supportsMultipleEditorsPerDocument: true,
        }),
        vscode.workspace.registerTextDocumentContentProvider(SCHEME, new EntryContentProvider()),
        vscode.commands.registerCommand('vsixViewer.openAsHex', async uri => {
            const target = uri instanceof vscode.Uri ? uri : vscode.window.activeTextEditor && vscode.window.activeTextEditor.document.uri;
            if (target) {
                await openAsHex(target);
            }
        })
    );
}

function deactivate() { }

module.exports = { activate, deactivate };
