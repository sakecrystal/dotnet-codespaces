const vscode = require('vscode');

function loadRules() {
  const rules = vscode.workspace.getConfiguration('explorerNameColors').get('rules') || [];
  return rules
    .filter(r => r && r.suffix && r.color)
    .map(r => ({ suffix: r.suffix.toLowerCase(), color: r.color, badge: r.badge }))
    .sort((a, b) => b.suffix.length - a.suffix.length); // 長い末尾 (.cshtml.cs) を優先
}

function activate(context) {
  let rules = loadRules();
  const emitter = new vscode.EventEmitter();

  const provider = {
    onDidChangeFileDecorations: emitter.event,
    provideFileDecoration(uri) {
      if (uri.scheme !== 'file') return undefined;
      const name = uri.path.substring(uri.path.lastIndexOf('/') + 1).toLowerCase();
      const rule = rules.find(r => name.endsWith(r.suffix) && name.length > r.suffix.length);
      if (!rule) return undefined;
      const deco = new vscode.FileDecoration(rule.badge || undefined, undefined, new vscode.ThemeColor(rule.color));
      deco.propagate = false;
      return deco;
    }
  };

  context.subscriptions.push(
    // エクスプローラーのタイトルに出す保存ボタン (VS Code 標準の保存コマンドを呼びます)
    vscode.commands.registerCommand('explorerNameColors.save', () =>
      vscode.commands.executeCommand('workbench.action.files.save')),
    vscode.commands.registerCommand('explorerNameColors.saveAll', () =>
      vscode.commands.executeCommand('workbench.action.files.saveAll')),
    emitter,
    vscode.window.registerFileDecorationProvider(provider),
    vscode.workspace.onDidChangeConfiguration(e => {
      if (e.affectsConfiguration('explorerNameColors')) {
        rules = loadRules();
        emitter.fire(undefined);
      }
    })
  );
}

function deactivate() {}
module.exports = { activate, deactivate };
