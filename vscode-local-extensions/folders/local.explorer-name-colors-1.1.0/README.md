# Explorer Name Colors (local)

VS Code のエクスプローラーで、ファイル名の文字を **ファイル名の末尾** ごとに色分けする拡張機能です。
`Index.cshtml.cs` のような二重拡張子も区別できます（長い末尾が優先）。

| ファイル | 既定の色 (ダーク / ライト) |
|---|---|
| `.cshtml` | オレンジ `#FFA726` / `#E65100` |
| `.cshtml.cs` | 紫 `#CE93D8` / `#8E24AA` |
| `.cs` | 緑 `#81C784` / `#2E7D32` |

## 保存ボタン

エクスプローラーのタイトル部分（「エクスプローラー」の右側、マウスを乗せると表示）に 2 つのボタンを追加します。

| ボタン | 動作 | ショートカット |
|---|---|---|
| 💾 保存 | 編集しているファイルを保存 | `Ctrl+S` |
| 💾 すべて保存 | 開いているファイルをすべて保存 | `Ctrl+Shift+S` |

`Ctrl+Shift+S` は Visual Studio と同じ「すべて保存」に割り当てています（VS Code 標準の「名前を付けて保存」は [ファイル] メニューから使えます）。

## インストール

一度インストールすれば、そのPCの **すべてのプロジェクト** で有効になります。

- VS Code: 拡張機能ビュー →「…」→「VSIX からのインストール…」→ `dist\explorer-name-colors-<version>.vsix`
- コマンド: `code --install-extension dist\explorer-name-colors-1.0.0.vsix`

## プロジェクトごとの設定

プロジェクトの `.vscode/settings.json` に書くと、そのプロジェクトだけ変更できます
（何も書かなければ上の既定の色になります）。

```jsonc
{
  // 色を変える
  "workbench.colorCustomizations": {
    "explorerNameColors.cshtml": "#FFA726",
    "explorerNameColors.cshtmlCs": "#CE93D8",
    "explorerNameColors.cs": "#81C784"
  },

  // 対象を変える・増やす（色IDは上の3つから選ぶ。badge は右端に出る2文字以内の文字）
  "explorerNameColors.rules": [
    { "suffix": ".cshtml",    "color": "explorerNameColors.cshtml" },
    { "suffix": ".cshtml.cs", "color": "explorerNameColors.cshtmlCs" },
    { "suffix": ".cs",        "color": "explorerNameColors.cs" },
    { "suffix": ".razor",     "color": "explorerNameColors.cshtml", "badge": "R" }
  ]
}
```

## 改修・再作成

1. `src\extension.js` / `src\package.json` を編集する（色IDを増やすときは `package.json` の `contributes.colors` に追加）
2. `src\package.json` の `version` を上げる
3. PowerShell で実行:

```powershell
.\build.ps1            # dist\ に .vsix を作成
.\build.ps1 -Install   # 作成して VS Code にインストール
```

4. VS Code を再読み込み（`Ctrl+Shift+P` →「Developer: Reload Window」）

## 注意

- エラー・警告のあるファイルは、VS Code 標準の赤・黄色が優先されます。
- Marketplace には公開していないため、`.vscode/extensions.json` の推奨拡張機能には指定できません。
  ほかのPCでは `.vsix` を配って入れてください。
