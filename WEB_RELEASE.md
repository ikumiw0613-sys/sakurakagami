# 桜鏡のWeb版を配布する

Web版の配布対象は Builds/web のゲーム本体です。桜鏡の main 更新時に、設定済みの処理を自動実行します。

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

## 桜鏡専用の自動配信

[リポジトリの Actions Secrets](https://github.com/ikumiw0613-sys/sakurakagami/settings/secrets/actions) で New repository secret を使います。Organization 設定と GitHub CLI の認証は不要です。

- [GameCI の手順](https://game.ci/docs/github/activation/)に沿って Unity Personal の UNITY_LICENSE（.ulf ファイルの内容）、UNITY_EMAIL、UNITY_PASSWORD を登録します。
- [Cloudflare の手順](https://developers.cloudflare.com/workers/ci-cd/external-cicd/github-actions/)に沿って、公開先アカウントに限定した Workers 編集用トークンを CLOUDFLARE_API_TOKEN に登録します。R2 は不要です。アカウント ID は既存の配信先を指定済みです。移行時のみリポジトリ変数 CLOUDFLARE_ACCOUNT_ID で上書きします。
- 秘密の値はチャット、コード、ログに貼らないでください。信頼できる人だけにリポジトリの書き込み権限を付与してください。

## 実行と停止

1. 桜鏡の main への push またはマージで Sakura Web が起動します。設定が足りない場合は実行サマリーに不足項目名を表示します。Unity の3項目がそろうとビルドし、Cloudflare のトークンもある場合に限りテスト成功後に自動公開します。GitHub Actions の実行枠を消費します。
2. Secret の保存だけでは起動しません。初回は [Sakura Web](https://github.com/ikumiw0613-sys/sakurakagami/actions/workflows/sakura-web.yml) → Run workflow → main を選択してください。手動実行の公開チェックは初期状態でオフです。オンにした場合のみ公開版が更新されます。
3. 成功した ZIP は7日間保存します。ZIP と Worker の双方でブラウザテストを行います。公開 URL は https://sakurakagami-web.ikumi-w0613.workers.dev/ です。
4. 自動公開だけ停止するにはリポジトリ変数 CLOUDFLARE_AUTO_DEPLOY を false に、自動ビルドも停止するには WEB_BUILD を false にします。手動実行は引き続き可能です。設定変更で実行中の処理は止まりません。

## 配信方式と復旧

- Tools/cloudflare/upload.mjs で Unity の圧縮データを最大16MiBずつ分割し、Builds/static-game に保存します。Worker が順番にストリームで結合します。画質やゲームの中身は変わりません。
- Worker と分割ファイルは一緒に公開します。トップページはキャッシュせず、データは版ごとのURLを使います。切り替え中に古いURLで読み込みに失敗した場合はリロードしてください。
- 公開版を戻すには、自動公開をオフにし、Cloudflare の対象 Worker の Deployments から正常なバージョンへロールバックします。
