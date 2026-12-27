# 桜鏡のWeb版を配布する

Web版の配布対象は Builds/web のゲーム本体です。GitHub Actions の自動ビルドと Cloudflare への自動送信は初期状態では無効です。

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
3. Actions → Sakura Web → Run workflow で main を選択し、公開チェック欄はオフのまま実行します。WebBuild.Run で再ビルドし、起動テストに合格したZIPを7日間保存します。ダウンロードした成果物の中の sakurakagami-web.zip を使います。
4. 成功したらリポジトリ変数 WEB_BUILD を true にすると main 更新時に自動ビルドします。PRや作業ブランチでは実行しません。

## Cloudflare Workers の初回設定

1. Cloudflare の Workers Free で workers.dev のサブドメインを準備します。Workers Static Assets を使うため R2 の契約やバケットは不要です。Tools/cloudflare/wrangler.json の name が更新対象です。
2. [公式手順](https://developers.cloudflare.com/workers/ci-cd/external-cicd/github-actions/)に従い、対象アカウントに限定した Worker デプロイ用 API トークンを作成します。
3. GitHub の Settings → Environments に cloudflare を作り、Environment secret に CLOUDFLARE_API_TOKEN、Environment variable に CLOUDFLARE_ACCOUNT_ID を保存します。トークンはチャットやログに貼らないでください。
4. まず公開チェック欄をオフにして手動実行します。ZIP の操作テストに加え、ローカル Worker 経由で全ゲームファイルの展開後の内容、MIME 型、起動と操作、Wrangler の dry-run を検証します。ここまでは Cloudflare の認証不要です。
5. 公開する時だけ main で公開チェック欄をオンにします。成功すると workers.dev のURLで誰でも遊べます。URLは Actions ログで確認できます。
6. main 更新時の自動公開にはリポジトリ変数 WEB_BUILD と CLOUDFLARE_AUTO_DEPLOY の両方を true にします。後者を false に戻すと自動公開だけ停止します。公開済みのページは残ります。

## 配信方式と復旧

- Tools/cloudflare/upload.mjs で Unity の圧縮データを最大16MiBずつ分割し、Builds/static-game に保存します。Worker が順番にストリームで結合します。画質やゲームの中身は変わりません。
- Worker と分割ファイルは一緒に公開します。トップページはキャッシュせず、データは版ごとのURLを使います。切り替え中に古いURLで読み込みに失敗した場合はリロードしてください。
- 公開版を戻すには、自動公開をオフにし、Cloudflare の対象 Worker の Deployments から正常なバージョンへロールバックします。
