# Debug Console Summary (local)

デバッグ コンソールに出力された内容をすべて記録し、**デバッグ終了時にデバッグ コンソールの最後へ、分類したまとめを出力** する VS Code 拡張機能です。
どのプロジェクト・言語でも使えます。プロジェクト固有の分類は、各プロジェクトの `.vscode/settings.json` で追加します。

- **■ 停止ボタン・Shift+F5・再起動・アプリ自身の終了** のいずれでも出力されます
  （■ はデバッグ対象を強制終了するためアプリ側では何もできませんが、VS Code 側で停止の直前に出力します）
- 同じ内容は出力パネル「デバッグ出力のまとめ」にも残ります。設定でファイルにも保存できます

## 分類のしかた

1. **重要度**: エラー / 警告 / 例外 / 情報
   - .NET (Microsoft.Extensions.Logging) の Console 形式 (`fail:` `warn:` `info:` …) と Debug 形式 (`Category: Warning: …`)
     ※ 同じログが両方の形式で出るため、二重に数えません
   - Serilog (`[12:34:56 INF] …`)、一般的な `ERROR:` `[WARN]` `level=error` 形式 (Python・Node.js など)
   - デバッガーの「例外がスローされました」は **例外**、標準エラー出力 (ログ形式でないもの) は **警告**
2. **種類**: 起動・停止 / ログイン・認証 / SQL・データベース / AI / 外部通信 / 画面・API / その他 / アプリの出力
   - ログの **出力元 (カテゴリ名・例外の型や DLL)** で判定し、決まらなければ本文で判定します
   - 停止を始めた後に出た例外 (接続の中断など) は「起動・停止」に分類します
   - **プロジェクトごとに種類を追加できます** (下記 `customKinds`)
3. 同じ内容は **×件数** でまとめます (処理時間・GUID・日時・`0x…` は毎回変わるため、ならしてからまとめます)

4. **デバッガー: モジュールとシンボル** — DLL ごとにシンボルの状態で分け、モジュール名を並べます
   - シンボルを読み込めませんでした（PDB ファイルを開けないか、ファイルが見つかりません）
   - シンボルを読み込めませんでした（その他の理由。Windows PDB など）
   - モジュールがシンボルなしでビルドされました
   - シンボルの読み込みをスキップしました（モジュールは最適化されていて、[マイ コードのみ] 設定が有効）
   - シンボルが読み込まれました
   - モジュールを読み込みました（シンボルの表示なし。動的モジュールなど）

## 出力例

```
========================================================================
 デバッグ出力のまとめ: ProvityAIDashboard (web)
 開始 10:45:42 ～ 終了 10:52:10（00:06:28） / 全 412 行
 エラー 1 件 / 警告 0 件 / 例外 3 件 / 情報 7 件 / モジュール 158 個
========================================================================

■ エラー（1 件）
  [ログイン・認証]（1 件）
    10:47:01  ProvityLoginMiddleware: ログイン検証中に DB またはセッション処理に失敗しました
■ 警告（0 件）
    なし
■ 例外（デバッガーが検出した「例外がスローされました」）（3 件）
  [SQL・データベース]（2 件）
    10:47:01 ×2  例外がスローされました: 'Microsoft.Data.SqlClient.SqlException' (Microsoft.Data.SqlClient.dll の中)
  [起動・停止]（1 件）
    10:52:10  例外がスローされました: 'System.Net.Sockets.SocketException' (System.Net.Sockets.dll の中)
■ 情報（7 件）
  [起動・停止]（5 件）
    10:45:44  Lifetime: Now listening on: https://localhost:53463
    …
■ デバッガー: モジュールとシンボル（158 個）
  [モジュールがシンボルなしでビルドされました]（1 個）
    ja\Microsoft.Data.SqlClient.resources.dll
  [シンボルが読み込まれました]（156 個）
    Microsoft.AspNetCore.dll, Microsoft.AspNetCore.Mvc.Core.dll, …
========================================================================
```

## 使い方

- デバッグを終了すると自動で出力されます。
- デバッグ中に途中経過を見るには、デバッグ コンソールのタイトルにあるボタン、
  またはコマンド パレットの「Debug Console Summary: ここまでのデバッグ出力のまとめを表示」を使います。
- 直前のまとめは「Debug Console Summary: 直前のデバッグのまとめを表示」で出力パネルに表示できます。

## 設定 (ユーザー設定、またはプロジェクトの `.vscode/settings.json`)

| 設定 | 既定値 | 内容 |
|---|---|---|
| `debugConsoleSummary.enabled` | `true` | デバッグ終了時にまとめを出力する |
| `debugConsoleSummary.debugTypes` | `["*"]` | 対象のデバッグの種類 (launch.json の `type`。例: `["coreclr"]`) |
| `debugConsoleSummary.writeToDebugConsole` | `true` | デバッグ コンソールにも出力する (`false` なら出力パネルのみ) |
| `debugConsoleSummary.customKinds` | `[]` | プロジェクト固有の種類 (既定のルールより先に判定) |
| `debugConsoleSummary.stripPatterns` | `[]` | 判定の前に取り除く正規表現 (アプリ名に含まれる単語での誤判定を防ぐ) |
| `debugConsoleSummary.useDefaultKinds` | `true` | 既定の種類のルールを使う |
| `debugConsoleSummary.maxMessageLength` | `200` | 1 件のメッセージの最大表示文字数 |
| `debugConsoleSummary.maxLinesPerGroup` | `30` | 1 つの種類あたりの最大表示行数 |
| `debugConsoleSummary.maxModuleNames` | `40` | シンボルの状態ごとに表示するモジュール名の最大数 (0 ですべて) |
| `debugConsoleSummary.saveToFile` | `false` | まとめと全出力をファイルにも保存する |
| `debugConsoleSummary.saveFolder` | `${workspaceFolder}/.vscode/debug-logs` | 保存先 |
| `debugConsoleSummary.keepFiles` | `20` | 保存するデバッグの回数 (古いものから削除) |

### プロジェクト固有の種類の例 (`.vscode/settings.json`)

```jsonc
{
  // アプリ名 "ProvityAIDashboard" の "Dashboard" で誤判定しないよう、名前空間を取り除いてから判定
  "debugConsoleSummary.stripPatterns": ["ProvityAIDashboard\\."],
  "debugConsoleSummary.customKinds": [
    // source = ログのカテゴリ名・例外の型、text = 本文 (どちらも正規表現。大文字小文字は区別しない)
    { "label": "ダッシュボード・アラート", "source": "DashboardService|AlertSettings|TantoAlert", "text": "アラート" },
    { "label": "AI", "source": "Nl2Sql|ChatService" }   // 既定の種類と同じ名前なら、そこにまとめられます
  ]
}
```

## 改修・再作成

`src\summary.js`（分類ルール。VS Code に依存しない）/ `src\extension.js` を編集し、`src\package.json` の `version` を上げてから:

```powershell
node --test test      # 分類のテスト
.\build.ps1 -Install  # VSIX を作成して VS Code にインストール (インストール後にウィンドウの再読み込み)
```
