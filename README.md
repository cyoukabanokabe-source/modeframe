# ChatGPT・Codex色分け（Windows版） 0.9.0　公開候補版・操作説明と機能仕様

Windows 版 ChatGPT のタイトルバー上部が、モードを切り替えると自動で色づきます。初期設定は **Codex が緑**、**ChatGPT がオレンジ**です。画像をクリックすると全画面の例を拡大できます。

| Codex（緑） | ChatGPT（オレンジ） |
| :---: | :---: |
| [![Codex モードでタイトルバー上部が緑になった画面](modeframe-codex.png)](modeframe-codex.png) | [![ChatGPT モードでタイトルバー上部がオレンジになった画面](modeframe-chatgpt.png)](modeframe-chatgpt.png) |

使い方は普段のAIにも質問できます。展開先フォルダー直下の README.md（このファイル）を添付して「色が変わらないときは？」などと質問してください。添付制限はサービスにより異なります。画面画像を追加する場合は個人情報や鍵を隠してください。AIの回答には誤りがあり得ます。AIは版を照合し、資料にない動作は推測で断定せず、必要な追加情報を求めてください。

![フォルダー直下の説明書と起動ファイル](guide.png)

## 初めに

旧名は「アプリ色変え」です。実行ファイル名は ModeFrame.exe のままで、保存済みの設定は引き継がれます。

本アプリは個人開発の非公式ツールです。OpenAI および Anthropic による提供・承認は受けていません。対象アプリは別途必要です。

この候補版は未署名です。実行前に PowerShell で Get-FileHash -Algorithm SHA256 .\ModeFrame-0.9.0-windows.zip を実行し、信頼できる別経路で入手した SHA256SUMS.txt の同名行と比較してください。出所を確認できない場合や不一致の場合は実行せず、Windows の保護機能を無効にしないでください。

## 起動と操作

Windows 11 x64 と .NET Framework 4.8 以上を使います。実行版ZIPを自分だけが書き込めるローカルフォルダーにすべて展開し、ModeFrame.exe を通常権限で開いてください。ソース版には別途ビルド手順を同梱しています。起動中にもう一度開くと同じ設定画面が表示されます。

![設定画面](settings.png)

- Codex・ChatGPT・Claude Code・Claude（チャット）の各行で、左のチェックで着色のオン・オフ、色ボタンで色、表示方式で Windows 標準か重ね合わせの位置を選びます。初期状態は全行オン、Windows 標準、コードは緑 #00AE73、チャットはオレンジ #F27A16 です。チェックを外しても設定は残ります。
- 「上部」「外枠」「左側」「下部」「右側」「上部＋左側」は、対象ウィンドウに色帯を重ねます。幅は1～160（100%表示時のピクセル数、初期12）、透明度は0～95%（初期20%、0で不透明）です。数値を入力したら Tab で確定します。画面の拡大率と窓のサイズに合わせて幅を調整します。移動中は帯の位置が一時的に遅れる場合があります。
- 「表示を初期化」は4行の表示設定を戻し、起動設定を保持します。「一時停止」はすべての着色を止め、次回起動時は解除されます。
- 「Windowsへのサインイン時に自動起動する」は初期オフです。オンにすると現在のWindowsユーザーだけに起動先を登録します。解除するときやアプリを移動・削除する前はオフにしてください。
- 「起動時に設定画面を開かず通知領域に格納する」も初期オフです。手動起動・自動起動の両方に適用します。両項目をオンにすると、Windowsへのサインイン後に設定画面を開かず常駐します。
- 最小化、×、「通知領域に格納」で設定画面を隠して常駐します。右下の通知領域（隠れていれば ∧）の青と緑のアイコンを左クリックして復帰、右クリックでメニューが開きます。「終了」で着色を戻し常駐を終了します。

表示設定は即時反映、起動設定は次回から適用します。自動起動はWindowsのユーザー別Runに登録し、その他の設定は操作から約0.4秒後に %LOCALAPPDATA%\ModeFrame\caption.txt に保存します。旧版の colors.txt は変更しません。旧初期色は新初期設定に切り替え、他の選択色は引き継ぎます。

## 更新設定

v0.8.0 以前からは初回のみ手動で移行します。設定画面の「更新設定」で方式を選びます。「今すぐ確認」と直近20件の更新履歴もここにあります。

- 終了時に自動更新（初期設定）では起動時にGitHub Releasesを確認し、裏で取得・検証します。「終了」で適用し、次の起動から新版になります。×や最小化は通知領域への格納です。
- 完全自動更新では、検証後に設定画面を格納し、保存や一時停止が終わると本ツールだけが終了・更新・再起動します。対象アプリを閉じる必要はありません。
- 確認してから更新では起動時に確認し、承諾後にダウンロードして終了時に適用します。
- 手動更新では自動確認・取得・適用を行いません。「今すぐ確認」で確認して承諾した更新は終了時に適用します。方式を変更すると、未適用の予約は解除されます。

更新確認ではGitHubにIPアドレス等の通常の接続情報が伝わります。開発者へログや設定内容は送りません。更新方式と履歴は %LOCALAPPDATA%\ModeFrame の update-mode.txt と update-history.txt に保存します。ベータ版の更新元は https://github.com/cyoukabanokabe-source/modeframe/releases です。更新情報の専用署名とZIP・EXEのSHA-256、製品と版を確認し、検証できない場合は適用しません。Windowsの発行元署名とは別です。

ローカル固定ドライブの自分専用の書き込み可能な場所で、ファイル名 ModeFrame.exe のまま使ってください。自動更新の対象は本体のみで、同梱の説明書・画像は展開した版のままです。最新の説明書はGitHubで確認してください。作業フォルダー .ModeFrame-update 内に前の実行ファイルを保管します。適用直後の起動検査に失敗した場合は旧版への復旧を試みます。失敗時は更新履歴と保存先の空き容量・権限を確認し、必要なら手動で新版を別の場所に展開してください。ユーザー設定は更新時に変更しません。

## Claude デスクトップ版との併用

両アプリは別々にモードを判定します。旧版の共有色とオン・オフを対応する各行へ引き継ぎ、以降は個別に保存します。新版で保存した設定は旧版では読めません。

Claude の「Windows 標準」では外枠とタイトルバーの色を指定します。検証した環境ではタイトルバー内部は白いままで外枠の約2ピクセルに色が付きました。最大化やテーマによって枠が見えない場合は「上部」や「外枠」に切り替え、設定画面右上で判定結果も確認してください。Claude のモード欄が取得できない場合は既定色に戻します。ターミナル版 Claude Code やブラウザ、IDE は対象外です。

## 色が変わらないとき

Windows 11、.NET Framework 4.8向け。ChatGPTの「Windows 標準」ではタイトルバーの上部だけを着色します。アプリやOSの描画により見本との色差があります。重ね合わせは別の小さなウィンドウで色帯を描画します。対象アプリ本体は変更しません。

ChatGPTでサイドバーを開き、モード名が表示されているか、設定画面のチェックと一時停止状態を確認してください。Windows 標準で着色中は約1秒ごとに再指定します。複数窓ではアプリごとに手前の1枚のみが対象です。最小化、サイドバー非表示などで判定できない間は着色を解除します。更新や表示言語でモード名が変わると判別できない場合があります。解除時はWindowsの既定色に戻ります。他ツールによる色は復元できません。強制終了等で色が残る場合は対象ウィンドウを開き直してください。

ChatGPTやClaudeの設定やファイルは変更しません。画面撮影・会話やログの送信・有料APIの利用はありません。更新確認時はGitHubへ通信します。問い合わせや応援のボタンを押すと既定ブラウザーで外部サイトを開きます。

## お問い合わせ・診断ログ

![診断ログの表示例](help.png)

設定画面または通知領域の右クリックメニューから開きます。

- 非公開で相談するには「BOOTHに問い合わせ」を押し、商品ページの「ショップへのお問い合わせ」を選びます。ログは不要でも相談できます。
- ログを添える場合は内容を確認して「ログをコピーしてBOOTHを開く」を押し、上記のメッセージ欄に貼り付けて確認後に送信します。コピーだけでは送信されません。クリップボードの履歴・同期設定にご注意ください。
- 「不具合報告（公開）」はGitHubを開きます。ログや個人情報は貼らないでください。「開発応援 100円」はBOOTHで任意の応援版を選ぶためのリンクです。無料版と機能は同じです。
- エラー時に %LOCALAPPDATA%\ModeFrame\diagnostics.log に日時（UTC、分単位）、版、種類だけを最新20件まで保存します。同じ種類は起動中5分間抑制します。先頭行は現在の版と時刻基準、件数です。会話・氏名・パス・例外本文は記録しません。形式異常時はコピーを停止します。消去するにはアプリを終了し、このログだけを削除します。
- ReadSettings / BackupUsed / SaveSettings は設定の読込・予備からの復元・保存、ReadStartup / ChangeStartup は自動起動の取得・変更、DetectMode はモード検出、Paint / Restore は着色・解除、Browser / Clipboard はブラウザー起動・コピーに関する記録です。


## 対象と保存データ

Windows が報告するパッケージ識別名 OpenAI.Codex_2p2nqsd0c76g0 とインストール先内の app\ChatGPT.exe を照合します。Claude は Claude_pzs8sxrjxfjjc と app\claude.exe の組を照合します。別の配布形式や将来の構成変更では動作しない場合があります。Windows のアクセシビリティ機能でモードボタンを探し、Windows のウィンドウ描画機能で着色します。会話の記録や送信は行いません。モード判別を実機確認した対象は日本語表示です。

設定は最大1 KiBで、4モードそれぞれの色・オンとオフ・表示方式・幅・透明度と、起動時に設定画面を隠すかどうかを記録します。保存時に一時ファイルを検査して置換し、前回の正常な設定を caption.txt.bak に残します。破損時はバックアップや初期値を使用します。保存エラー時はフォルダーの空き容量や書き込み権限を確認してください。自動起動には短い固定ドライブ上のパスを選び、% を避けてください。同名の別登録は上書きしません。

手動での更新や削除の際は、自動起動をオフにして「終了」を押します。更新はGitHubのリリースまたはBOOTHから新版の実行版ZIPを取得し、照合後に別フォルダーに展開して ModeFrame.exe を起動します。設定は同じWindowsユーザーで引き継がれます。必要に応じて自動起動を再設定し、ショートカットを新しい起動先に変更してください。削除は展開フォルダーを取り除きます。設定・旧版の設定・バックアップ・中断時の一時ファイルも不要なら %LOCALAPPDATA%\ModeFrame の内容を確認してから削除してください。

## 表示言語と翻訳

Windows の表示言語に応じて日本語・英語・簡体字中国語・繁体字中国語・韓国語を選び、その他は英語を使います。設定画面の翻訳は対象アプリのモード名判別に影響しません。

To translate the UI, copy lang/template.txt to lang/fr-FR.txt for French (France), substituting your Windows UI culture name. Save as UTF-8, up to 16 KiB. Keep all 67 lines in order. Keep exactly one {0} on line 2 and no other braces there. Use short labels (20 characters on line 1, 100 elsewhere at most). Blank lines fall back to built-in text. Exit and reopen ModeFrame to test. Check both the settings window and tray menu.

## English quick start

Unofficial Windows 11 x64 tool. This build is unsigned. Verify the ZIP against an independently trusted SHA-256 digest. Extract the Windows ZIP to a private local folder and run ModeFrame.exe. Open the ChatGPT sidebar. Both tints are on by default (green for Codex and Claude Code, orange for ChatGPT and Claude chat). Claude desktop may show only a thin window border. Saved choices are preserved on update. Mode detection was tested with the Japanese ChatGPT UI. Close hides settings in the tray. Open the EXE again to show settings. Disable login startup and select Exit before moving or removing the folder.

## ライセンスと依存関係

実行版・ソース版は MIT License です。再配布時は同梱の LICENSE の著作権表示と許諾文を保持してください。動作保証はありません。Windows と .NET Framework はOS側のものを利用します。外部ライブラリ、ランタイム、ChatGPT・Claude 本体は同梱しません。各製品には各提供元の利用条件が適用されます。

## Code signing policy

**v0.9.0-beta is unsigned.** ModeFrame is seeking free code signing through SignPath Foundation. Acceptance is pending. The following attribution applies only to future releases explicitly identified as signed after approval.

> Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

現行の v0.9.0 β は未署名です。財団の承認後、署名済みと明示した版に限り、上記の署名提供元の表記が適用されます。

- Author and committer, reviewer, and signing approver: [@cyoukabanokabe-source](https://github.com/cyoukabanokabe-source), the individual maintainer. These roles are held by the same person.
- External changes require maintainer review, including build scripts and workflows. Signing requires MFA on GitHub and SignPath, a verifiable GitHub-hosted build of reviewed source, and manual approval of each request. Only the project's own ModeFrame.exe may be signed.
- **Privacy policy** — ModeFrame runs locally. Update checks access GitHub Releases at startup unless manual mode is selected. No logs, settings, telemetry, screenshots or conversations are sent. Update metadata is signed separately from Windows code signing. It reads the mode selector using Windows UI Automation. Color and startup preferences are stored locally. A local log holds up to 20 errors (UTC minute, version and category). Only user actions open fixed BOOTH or public GitHub pages in the browser. No log is included in a URL. The copy button places the reviewed text on the system clipboard. Users can paste and send it privately on BOOTH. The optional login entry applies only to the current Windows user. The separate ChatGPT and Claude applications are outside the scope of this policy.
