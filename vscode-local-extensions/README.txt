VS Code ローカル拡張機能(3 つ)
================================

  - Debug Console Summary (local)  2.0.5
      デバッグ終了時に、デバッグ コンソールの内容を分類したまとめを出力する
  - Explorer Name Colors (local)   1.1.0
      エクスプローラーのファイル名を末尾(.cshtml.cs など)で色分けする。保存ボタンを追加
  - VSIX Viewer (local)            1.0.0
      .vsix ファイルを開くと、拡張機能の情報と中のファイル一覧を表示する。
      「16 進数で開く」ボタンを使うには、Microsoft の Hex Editor (ms-vscode.hexeditor) も入れる

インストール方法(どれか 1 つ)
------------------------------
方法 1: install.cmd をダブルクリック
    vsix フォルダーの 3 つをまとめてインストールします(code コマンドが必要)。

方法 2: VS Code の画面から
    拡張機能ビュー(Ctrl+Shift+X) → 右上の「…」→「VSIX からのインストール...」
    → vsix フォルダーの .vsix を 1 つずつ選ぶ

方法 3: フォルダーをコピー
    folders フォルダーの中の 3 つのフォルダーを
    %USERPROFILE%\.vscode\extensions にコピーして、VS Code を再起動する

方法 4: Codespaces / Dev Container / Linux / macOS
    このリポジトリの Codespace では、VS Code の接続時に
    install.sh が自動で実行されます(.devcontainer/devcontainer.json の postAttachCommand)。
    手動で入れるときは、ターミナルで次を実行します:
        bash vscode-local-extensions/install.sh

インストール後は VS Code を再起動(またはコマンド パレットで「Developer: Reload Window」)してください。
一度インストールすれば、そのPCのすべてのプロジェクトで有効になります。
設定はどちらも既定のままで使えます(詳しくは各フォルダーの README.md)。

アンインストール
----------------
拡張機能ビューで拡張機能を選び「アンインストール」。
または: code --uninstall-extension local.debug-console-summary
        code --uninstall-extension local.explorer-name-colors
        code --uninstall-extension local.vsix-viewer