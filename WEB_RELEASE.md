# 桜鏡のWeb版を配布する

Web版の配布対象は Builds/web のゲーム本体です。GitHub Actions の自動ビルドと itch.io への自動送信は初期状態では無効です。

## 手元で確認する

Windowsではプロジェクトのルートで実行します。Unity 6000.3.31f1 と Web Build Support、Python 3、Node.js 22 以上、Git Bash を使います。

1. Unity の「桜鏡 → Web に書き出す」で最新のゲームをビルドします。エディタを閉じているときは Git Bash でも実行できます。

```bash
bash Tools/unity.sh WebBuild.Run -buildTarget WebGL && python Tools/package_web.py
```

2. 既存の Builds/web を使って検証する場合は PowerShell で以下を実行します。依存関係の導入は初回のみです。

```powershell
npm install --prefix Builds/test --no-save playwright@1.56.1
$env:NODE_PATH = "$PWD/Builds/test/node_modules"
$env:SAKURA_BROWSER = "chrome"
python Tools/package_web.py --smoke
```

3. 成功時に Builds/sakurakagami-web.zip が更新されます。失敗時は前回のZIPが残るので送信しないでください。ZIPだけを作る場合は python Tools/package_web.py を実行します。対象は現行構成の index.html と Build 内の4ファイルです。StreamingAssets や追加ファイルを使い始めたら FILES と検証条件を更新してください。

テストは展開したZIPを一時的にループバックで配信し、Chromeで開始、Wで0.5m以上の移動、Escでの停止、カーソル解放、再開までを検証します。速度や戦闘、描画の正しさは判定しません。

## GitHub Actions の初回設定

1. ゲームとこの変更を main に取り込み、Actions の利用可否と実行枠を確認します。自動実行は初期状態で無効です。
2. [GameCIのライセンス手順](https://game.ci/docs/github/activation/)に従い、Unity Personal 用の UNITY_LICENSE、UNITY_EMAIL、UNITY_PASSWORD を GitHub Actions Secrets に設定します。認証情報はチャットやGitに貼らないでください。
3. Actions → Sakura Web → Run workflow で main を選択し、送信欄はオフのまま実行します。WebBuild.Run で再ビルドし、起動テストに合格したZIPを7日間保存します。ダウンロードした成果物の中の sakurakagami-web.zip を使います。
4. 成功したらリポジトリ変数 WEB_BUILD を true にすると main 更新時に自動ビルドします。PRや作業ブランチでは実行しません。

## itch.io を使う場合だけ

最初は Draft または Restricted のゲームページを用意してください。公開中のページを指定するとその配信内容が更新されます。

- GitHub Environment に itch を作り、Secret の BUTLER_API_KEY と変数 ITCH_TARGET（ユーザー名/ゲームのスラッグ）、BUTLER_SHA256 を登録します。
- BUTLER_SHA256 は[公式のLinux amd64版](https://itch.io/docs/butler/installing.html)の配布ZIPを信頼できる環境で確認したSHA-256値です。最新版が変わると転送を停止します。更新内容を確認してから値を変更してください。
- 手動実行で送信欄をオンにすると、検証に合格したゲームだけを html5 チャンネルへ送ります。初回は[itch.ioの編集画面](https://itch.io/docs/butler/pushing.html)でブラウザで遊べるファイルとして指定します。実際のページでマウス操作、音、Esc、読み込みを確認します。
- main 更新時の送信も希望する場合だけリポジトリ変数 ITCH_AUTO_DEPLOY を true にします。停止するには false に戻します。公開範囲はこの処理では変わりません。問題があれば直前の正常版を再送してください。
