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

## Cloudflare Workers と R2 の初回設定

1. Cloudflare の対象アカウントで workers.dev のサブドメインを準備し、R2 に非公開バケット sakurakagami-web を作ります。バケットの公開アクセスは不要です。既存の同名 Worker が別用途の場合は、先に Tools/cloudflare/wrangler.json の name を変更してください。バケット名も同ファイルの bucket_name で指定できます。
2. [公式手順](https://developers.cloudflare.com/workers/ci-cd/external-cicd/github-actions/)を参考に、対象アカウント用の Cloudflare API トークンを作ります。Worker のデプロイ権限に加え、Workers R2 Storage の Edit が必要です。R2 の S3 用アクセスキーは使いません。
3. GitHub の Settings → Environments に cloudflare を作り、Environment secret に CLOUDFLARE_API_TOKEN、Environment variable に CLOUDFLARE_ACCOUNT_ID を保存します。トークンはチャットやログに貼らないでください。
4. まず公開チェック欄をオフにして手動実行します。ZIP のテストに加え、ローカル R2 に同じ5ファイルを入れて Worker 経由の起動と操作、Wasm の MIME 型と gzip、未許可のパスとメソッド、Wrangler の dry-run を確認します。ここまでは Cloudflare の認証不要です。
5. 公開する時だけ main で公開チェック欄をオンにして実行します。成功すると https://sakurakagami-web.<サブドメイン>.workers.dev/ で誰でもプレイできます。ゲームを非公開で試す場合はローカルテストに留めてください。実際のURLは Actions ログで確認できます。
6. main 更新ごとに公開する場合はリポジトリ変数 WEB_BUILD と CLOUDFLARE_AUTO_DEPLOY の両方を true にします。後者を false に戻すと自動公開だけ停止します。既存の公開ページはそのまま残ります。

## 更新と復旧

- 配布先は v/<実行ID>-<試行番号>/ です。5ファイルの転送後に Worker の RELEASE を切り替えます。トップページはキャッシュせず、ゲーム本体は版ごとのURLで配ります。
- 公開済みの旧版ファイルはURLを知っていれば取得できます。バケットには配布可能なものだけを置いてください。
- 戻す場合は自動公開をオフにし、Cloudflare の対象 Worker の Deployments から正常なバージョンへロールバックします。対応するR2のデータが必要です。過去版は自動削除しないため、使用量を確認し、現行版と復旧用の版を残して不要な版を整理してください。
