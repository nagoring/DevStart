# DevStart 開発者向けルール

初心者が安全に開発を始めるためのランチャー。高機能化よりも、分かりやすさ・軽量性・誤操作の防止を優先する。

## コマンド

- ビルド：`dotnet build src/DevStart -c Release`
- テスト：`dotnet test tests/DevStart.Tests -c Release`
- 配布物の更新：ビルドしたexeを `dist/DevStart.exe` にコピーする
- リリース：csprojの `<Version>` を上げてコミットし、同じ番号のタグ（例：`v0.2.0`）をpushする。GitHub Actionsが公開する

## 構成

- `src/DevStart/Core`：画面に依存しない処理。変更したらテストも追加する
- `src/DevStart/UI`：WinFormsの画面。デザイナーは使わずコードで組み立てる。寸法は `Ui.Px()` を通す
- C# / .NET Framework 4.8。実行時の外部ライブラリは追加しない（exe 1個で配布するため）

## 守ること

- **レジストリに書き込まない。** `Microsoft.Win32.Registry` のほか、`OpenFileDialog`・`SaveFileDialog`・`FolderBrowserDialog` も使わない（Windowsが選択履歴をレジストリに残すため）。代わりに `PathPickerForm` を使う
- 既存のプロジェクトを変更・削除・移動しない。フォルダ作成は `NativeFolder.CreateNew`、ファイル作成は `FileMode.CreateNew` を使い、上書きを不可能にする
- 作成先は必ず `ProjectCreator.GetTargetPath` を通し、開発フォルダの直下に限る
- 外部プロセスはシェルを通さず、引数は `Launcher.QuoteArgument` で渡す
- VSCodeのワークスペーストラストやClaude Codeの権限設定を変更しない
- 外部通信、常駐、管理者権限の要求をしない
- 秘密情報を設定に保存しない
- 利用者に見せる文章は、専門用語を避けた日本語にする。エラーは `UserException` で説明する

## 確認

- 画面の動作確認では `DEVSTART_CONFIG_DIR` に一時フォルダを指定し、実際の設定を汚さない
- 結果は `docs/test-results.md` に記録する。試していないことを確認済みと書かない

## 対象外（プロトタイプ）

削除・移動、Git/GitHub、SSH、デプロイ、Plesk、秘密情報の管理、Claude Codeの自動実行、自動更新、クラウド同期、アカウント、Docker/WSL
