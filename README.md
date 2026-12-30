# 桜鏡 ― SAKURAKAGAMI ―

> 「桜が散るまでには帰ってくるから」

1855年、春。灯野つぐみは妹のひわと、橋の向こうの一本桜へ向かう。やがて鏡の向こうで目を覚ましたつぐみを、名前も知らない小鳥が呼び起こす。

**桜鏡**は、水面の映り込みを読み、刀で攻撃を弾き、鏡に残った自分と入れ替わって戦う和風3DアクションRPGです。Unity 6（URP）で制作し、WebGLで動作します。

[ブラウザで遊ぶ](https://sakurakagami-web.ikumi-w0613.workers.dev/) · [操作一覧](#操作) · [ローカルで動かす](#動かす)

## このブランチで遊べる章

| 章 | 舞台と遊び方 |
| --- | --- |
| 序章「桜の下の約束」 | 灯野の里をひわと歩く、戦闘のない章。花見から帰った夜、鈴の音をたよりに社へ向かいます。旅立ちの朝、鳥居では R で手を振れます。 |
| 第一章「桜の社」 | 鏡の世界で目を覚ますと、桜は封じられ、小さな妖怪たちが眠ったまま起きません。はじめは刀を持っていません。アトリと境内を見て回り、妖怪たちの頼みを聞き、父の刀を手に、狐火をたどって白面の妖狐に会いに行きます。敵が水に沈んだら、水面を見てください。 |
| 第二章「水鏡の迷宮」 | 水が涸れた河童の里で、薙刀使いの澪に出会います。木刀で六つの稽古を受け、水面にだけ映る社と地下水路を抜けて、水をせき止める大蛇のもとへ向かいます。鏡影を残す場所と、戻る頃合いが鍵です。 |

初めて遊ぶときは、起動画面の「始める章」で序章を選んでください。序章を終えると次回は第一章が選ばれます。第二章は幕の初めから再開でき、ほかの章の途中は保存されません。西の水庭の進み具合と、妖狐に勝った回数・最短時間・最少被弾は、ブラウザに残ります。会話はクリックで次の行へ、Enter で場面ごとにスキップできます。公開版の収録内容はデプロイ時点によって異なります。

**技が使えるようになる順**　刀は父の刀を見つけたとき、見切りの鏡影と鏡転(F)は妖狐との戦いの途中、鏡影を好きな場所に置く G は大鏡を鎮めたあとです。

**鏡転のコツ**　攻撃が当たる直前に Shift でかわすと、鏡影が残ります。F で入れ替われるので、敵を引きつけてから背後を狙えます。

## 操作

| 入力 | 動き |
| --- | --- |
| W A S D | 移動 |
| 左クリック(J) | 斬る(5段)。長押しで居合の溜め、離して斬る |
| 右クリック(K) | 防御。当たる直前(0.2秒以内)に押すと弾き、0.08秒以内なら完全弾き |
| G | 鏡影を足元に残す(第一章で大鏡を鎮めたあと)。もう一度押すと置き直す（パッドは十字キー上、入れ替えは東ボタン） |
| F | 鏡転。鏡影と自分の場所を入れ替える(空中や、斬っている途中でも) |
| E(左クリックでも) | 序章では、鈴を見上げる、社の鏡に触れる、手を振る(R の代わり) |
| E | 第一章で、薬草を摘む、灯籠に火を灯す、拾う、渡す、話す。長押しで鏡を鎮める |
| E | 断妖。霊障が崩れた敵の近くで、とどめの大技を決める |
| Q | 奥義「千本夜桜」。桜の紋が5枚たまると出せる |
| Shift / C | 瞬歩、押し続けるとダッシュ / ゆっくり歩く |
| ホイールを押す(Tab) | ロックオン。相手が複数なら、押すたびに次へ移り、ひと回りで外れる |
| X | 抜刀・納刀(戦いのあとは自動で納めます) |
| Space | ジャンプ |
| マウス / ホイール | 視点 / カメラの距離 |
| R | 手を振る |
| 1〜5 / 0 | 表情 / 表情を戻す |
| Esc | 設定(画質、マウスの固定、視点の速さ) |
| クリック / Enter | 倒れたあとのやり直し / 勝ったあとの再戦 |
| 会話中のクリック(Space、J) / Enter | 次の行へ / 場面ごと飛ばす |

マウスを固定できない環境でも、マウスを動かせば見回せます。リモートデスクトップで視点が勝手に回るときは、起動画面の「マウスの固定」を「しない」にしてください(回り続ける動きを見つけると、自動でも切り替わります)。固定しないあいだは、画面の端にマウスを寄せると視点が回り続けます。

つぐみの服は「桜の和装」と「旅の服」の2着です。起動画面の「衣装」か、遊んでいる途中の T キーで着替えます。和装の背中の桜の紋は、技の力がたまるたびに花びらが1枚ずつ灯ります。服を増やすときは、骨組みの寸法が同じ VRM を `Assets/Tsugumi/` に置き、`SceneBuilder.Clothes.cs` の `Outfits` に足して、シーンを組み立て直します。

画質は、内蔵グラフィックのパソコンでは「軽い」から始まり、遊んでいる途中で遅くなると自動で下がります(`Quality.cs`)。120Hz 以上の画面では、発熱を抑えるため 60〜83fps で描きます(`index.html`)。

## 小妖の技

| 技 | しのぎ方 |
| --- | --- |
| 斬り込み(1〜2回) | 光った直後に弾く。完全弾きなら1回で崩れる |
| 狐火(1つ) | 斬るか弾くと跳ね返り、大きく効く。溜めている間に斬ると消える |

同時に攻めてくるのは1体だけです。崩れた小妖に断妖(E)を決めると、1回で倒せます。小妖をすべて倒すと体力が全快し、妖狐との戦いになります。妖狐に負けたときは、妖狐からやり直せます。

## 妖狐の技

| 技 | しのぎ方 |
| --- | --- |
| 前足の薙ぎ払い(1〜3回) | 光った直後に弾く |
| 突進(赤い「危」) | 防げない。引きつけて瞬歩でかわすと「見切り」で周りが遅くなる |
| 狐火(5つ) | 斬るか弾くと跳ね返る |

体力が半分になると面が割れ、第二形態「白面解放」に変わります。妖狐は速くなり、ときどき水に沈みます。**沈んでいる間は、水面の映り込みにだけ姿が見えます。** 波紋と映り込みで居場所を読み、そちらを向いて、飛び出してくるところを弾くか見切ってください(背を向けていると防げません)。

## 水鏡の技

| 技 | 出し方と効き目 |
| --- | --- |
| 鏡影(見切り) | 当たる直前の瞬歩でかわすと残り、直前の斬撃をなぞってから消える |
| 鏡影(G) | 探索中も戦闘中も1体をその場に残す。時間では消えず、自動攻撃もしない。倒れたときや場面のリセットで解除 |
| 鏡転(F) | 残した鏡影と入れ替わる。直後の少しの間は攻撃を受けない。続けて出すには0.8秒おく |
| 断妖(E) | 霊障を崩したとき、1回だけ。前足を駆け上がって面を斬る |
| 千本夜桜(Q) | 斬る・弾く・見切るとたまる桜の紋が5枚で出せる。周りの時間が止まり、納刀と同時に効く |

斬る・弾くと、体力の下の霊障(青い線)が削れます。尽きるとしばらく崩れて、攻撃が大きく効きます。完全弾きと見切りの直後に攻撃すると、溜めずに最大の居合が出ます。

## 動かす

- **Unity で**: 6000.3.31f1 で開き、`Assets/Game/Scenes/Sakura.unity` を再生し、Game 画面をクリックすると始まります(Esc で止まります)。
- **ブラウザで**: `bash Tools/unity.sh WebBuild.Run -buildTarget WebGL` で `Builds/web` に書き出し、`python Tools/serve.py` のあと http://localhost:8123 を開きます。Unity の Web Build Support が必要です。

### 第二章を直接始める

第二章「水鏡の迷宮」は、本編とは別のシーンです。第一章を終えると続けて始まり、起動画面の「始める章」からも選べます。章の途中は、幕ごとに保存されます。

- **Unity で**: `Assets/Game/Scenes/Suikyo.unity` を開いて再生します。
- **ブラウザで**: 住所の末尾に `?ch=2` を付けて開きます。確認用のキーも使うときは `?ch=2&dev=1` です。

| 確認用のキー | はたらき |
| --- | --- |
| [ と ] | 前・次の場所へ移る(全14か所) |
| O | 渇水と通水後を切り替える |

このキーは、Unity の中では最初から使えます。物語の途中で使うと、場面と水位が食い違うことがあります。

左上に、いまの目的が出ます。しばらく先へ進めずにいると、桜色の灯りが行き先のほうへ流れます。

`Tools/unity.sh` を使うときは、このプロジェクトを開いている Unity を先に閉じてください。

## 物語を制作する

[物語設定と章ごとの演出メモ](docs/story/README.md) は開発者向けです。**先の展開に触れます。** 台詞やイベントを変える前に、該当する章で誰が何を知っているかを確認してください。

台詞の編集元は [story.txt](Assets/Game/Story/story.txt)、第二章は [story2.txt](Assets/Game/Story/story2.txt) です。進行条件やカメラも変える場合は、[制作手順](docs/story/workflow.md) を参照してください。

## 作り直す

シーン、材質、モデルはすべてスクリプトから作っています。**シーンを Unity 上で手で直しても、`SceneBuilder` を実行すると上書きされます。**

| 直したいもの | 場所 | 反映 |
| --- | --- | --- |
| 建物、木、地形、妖狐と小妖の形 | `Tools/blender/*.py` | `bash Tools/models.sh fox:fox koyo:koyo`(引数なしで全部) |
| 序章の里の地形・道・川・配置 | 寸法は `Tools/blender/village_plan.py`(道・川・石段・歩ける範囲の定義)、形は `village.py`、光と材質は `SceneBuilder.Village.cs`、模様は `Tools/make_village_textures.py` | `bash Tools/models.sh village:ground village:layout` など(関数名を指定)のあと `SceneBuilder`。石段の寸法は `SceneBuilder.Village.cs` の `Flight` も直す |
| 序章の進行、ひわ、アトリ | 進行は `Assets/Game/Scripts/Prologue/`(別れの構図は `Farewell.cs`)、置き場所は `SceneBuilder.Prologue.cs`、アトリの形は `Tools/blender/atori.py` | `bash Tools/models.sh atori:bird` のあと `SceneBuilder` |
| ひわのモデル | 形は別に作った `inaho.blend`(この中にはない)。`Tools/blender/hiwa.py` が骨・表情・色をまとめて `Assets/Hiwa/hiwa.vrm` にする(VRM 1.0 の人型なら差し替えられる) | `hiwa.py` → `SceneBuilder` |
| 母のモデル | 元の姿の GLB(この中にはない)。`Tools/blender/haha.py` が骨・まばたき・口・揺れものを足して `Assets/Haha/haha.vrm` にする。つぐみの変換と共通の道具は `mesh_tools.py` | `blender -b --python-exit-code 1 -P Tools/blender/haha.py -- 元の姿.glb Assets/Haha/haha.vrm` のあと `SceneBuilder.Build` |
| つぐみの着物(序章) | `Assets/Tsugumi/tsugumi_kimono.vrm` を置く(骨組みはつぐみ本体と同じ)。ないあいだは、藍に染めた和装が代役 | `SceneBuilder` |
| 西の水庭「忘れられた参道」 | 寸法は `Tools/blender/garden_plan.py`(橋・鳥居・祠・石道の唯一の定義)、形は `garden.py`、進行は `Assets/Game/Scripts/Garden/` | `bash Tools/models.sh garden:bridge garden:gate garden:stone garden:holy garden:door garden:hit garden:plan` のあと `SceneBuilder.Build`(橋の位置を変えたら `world:terrain world:paving` も) |
| 第二章のマップ | 寸法は `Tools/blender/suikyo_plan.py`(道・水辺・足場・歩ける範囲の唯一の定義)、形と配置は `suikyo.py`、光と材質と仕掛けの置き場所は `SceneBuilder.Suikyo.cs`、進行は `Assets/Game/Scripts/Chapter2/` | `bash Tools/models.sh suikyo:ground suikyo:bounds suikyo:layout` など(関数名を指定)のあと `SceneBuilder.BuildSuikyo` |
| 第二章の物語、大蛇、龍、澪 | 進行と戦いは `Assets/Game/Scripts/Suigo/`、置き場所は `SceneBuilder.Suigo.cs`、白蛇と龍は `Tools/blender/longs.py`(元の GLB はこのリポジトリに入れていません)、小物は `suigo.py` | [モデルを入れ替える手順](docs/story/workflow.md#第二章のモデルを入れ替える)、台本は `python Tools/make_story.py` のあと `SceneBuilder.BuildSuikyo` |
| つぐみの剣戟の動き | 通常攻撃の5段は `Assets/Game/Editor/MotionForge.Slash.cs`、ほかは `MotionForge.Keys.cs`、組み立ては `MotionForge.cs` | `bash Tools/unity.sh MotionForge.Build`。姿勢は `MotionSheet.Run`、本編での見え方は `PlayCombat.Run -shots -film back,side,backhit,sidehit -out 名前` で `Shots/` に出ます。2回の撮影は `Tools/blender/film.py` で左右に並べた動画にできます |
| つぐみの体と和装 | 体の寸法は `Tools/blender/tsugumi_body.py`、和装は元の姿の GLB から `tsugumi_model.py` と `tsugumi_parts.py`(元の GLB はこのリポジトリに入れていません) | `blender -b --python-exit-code 1 -P Tools/blender/tsugumi_model.py -- 元の姿.glb Assets/Tsugumi/tsugumi.vrm Assets/Tsugumi/tsugumi_sakura.vrm` のあと `MotionForge.Build`、`SceneBuilder.Build` |
| 効果音 / 画面の文字 | `Tools/make_sounds.py` / `Tools/make_words.py` | `python` で実行してから `SceneBuilder` |
| 第一章の桜の封、桜に住む妖怪たち、花がひらく場面 | 進行と演出は `Assets/Game/Scripts/Chapter1/`、置き場所は `SceneBuilder.Folk.cs` と `SceneBuilder.Chapter.cs`、形は `Tools/blender/kodama.py` と `yashiro.py`(薬草・玩具・石段・大鏡)、花の開き閉じは `SakuraFoliage.shader` の `Open` | `bash Tools/models.sh kodama:mino kodama:uro kodama:mame kodama:rope` のあと `SceneBuilder` |
| 物語の台本、表情、構図 | `Assets/Game/Story/story.txt` | `python Tools/make_story.py` のあと `SceneBuilder` |
| 戦いの強さ、技 | `Assets/Game/Scripts/Combat/`(妖狐は `FoxBoss.cs`、小妖は `Koyo.cs` と `KoyoPack.cs`、段ごとの威力は `SlashAction.cs`) | そのまま |
| 模様の画像 | `Tools/make_textures.py` | `python Tools/make_textures.py` |
| 配置、光、材質 | `Assets/Game/Editor/SceneBuilder.cs` | Unity のメニュー「桜鏡」 |
| 動きとカメラ | `Assets/Game/Scripts/Player/` | そのまま |
| 起動画面 | `Assets/WebGLTemplates/Sakura/index.html` | 書き出し直す |

確認用: `bash Tools/unity.sh PlayTest.Run`(操作の自動テスト)、`PlayCombat.Run`(剣戟の自動テスト。`-prologue` で序章を通しで歩く(`-direct` なら、川に落ちる・先に社へ行く・引き返す・会話を飛ばすなどの寄り道)、`-shots` で撮影、`-arts` で水鏡の技と第二形態、`-edge` で技どうしの組み合わせ、`-bot` で腕前別の模擬戦闘、`-koyo` で小妖の群れ、`-retry` でやり直しの猶予と設定画面、`-story` で第一章の会話の通し(前半。`-late` なら妖狐から旅立ちまで、`-skip` なら、すべて飛ばし、途中で負け、もう一戦まで)、`-garden` で西の水庭の判定と抜け道、`-gardenwalk` で水庭の一周、`-gardenhint` で案内、`-gardenlook -shots` で決めた場所の撮影)、`PlayFuzz.Run -seed 1`(でたらめな操作)、`bash Tools/unity.sh Shots.BuildAndRun -shots title,fox`(`Shots/` に撮影)。

第二章は `SuikyoTest.Run -parts door,west,battle,marsh,hall,under,side,flood` で、道をたどって所要時間を測り、進めなくならないかを確かめます(ほかに `whole` はワープを使わない通しプレイ、`order` は進行の順番、`guide` は目的と灯りの案内、`hallretry` と `halljump` は回廊のやり直しと抜け道の確認、`cliff` は崖を登れないか、`fuzz` はでたらめな歩き、`tale` は物語の通し、`tale_Heart` のように幕を選ぶ形、`long` は大蛇と龍の見た目と判定のずれ)。部分ごとにシーンを読み直すので、単独でも、まとめても同じ結果になります。撮影は `SuikyoShots.Run` です。

操作感を変えずに直したいときは、直す前と後で `bash Tools/unity.sh PlayTrace.Run -trace 名前` を実行し、`python Tools/trace_diff.py Logs/trace_前.csv Logs/trace_後.csv` で比べます。どのスクリプトも、失敗すると終了コード 1 を返します。

## 主人公のしくみ

`PlayerController` は1フレームの順番だけを決め、中身は `Assets/Game/Scripts/Player/` の部品が受け持ちます。

| 部品 | 受け持ち |
| --- | --- |
| `GameSession` | 開始、ポーズ、再開、マウスの固定 |
| `Wardrobe` | 着せ替え。本体の姿勢を服のモデルへ写す |
| `PlayerControls` | キー、マウス、パッドの入力 |
| `PlayerMotor` | 移動、ジャンプ、落下 |
| `PlayerAnimation` | アニメの切り替え |
| `PlayerCamera` | 三人称カメラ |
| `PlayerFace` / `PlayerVisuals` / `PlayerEffects` | 表情 / 髪の風と輪郭線 / 水しぶきと灯り |
| `PlayerAction` | 行動1つ分の土台。手を振るのは `WaveAction` |

## 剣戟のしくみ

| 部品(`Assets/Game/Scripts/Combat/`) | 受け持ち |
| --- | --- |
| `PlayerCombat` | 抜刀しているか、ロックオン、攻撃を受けたときの判定(弾き・見切り) |
| `SlashAction` `IaiAction` `DodgeAction` `GuardAction` `HurtAction` `DownAction` `SheatheAction` | 行動1つずつ |
| `MirrorSelf` / `MirrorImage` | 直前の攻撃の記憶と鏡影の出し入れ / 鏡影1体 |
| `FlipAction` `ExecuteAction` `RendAction` `OugiAction` | 鏡転、妖狐への断妖、小妖への断妖、奥義 |
| `Foe` | 敵の共通の土台。継承すると、ロックオン・鏡影・奥義・狐火の相手になる |
| `Cut` / `Trails` | ひと振りの決まりごとと当たり判定 / 剣閃 |
| `Sword` / `CombatFx` / `CombatSound` / `CombatHud` | 刀 / 粒と光 / 音 / 画面表示 |
| `CombatTime` | ヒットストップと、見切りの遅い時間。敵や弾は `Time.deltaTime * CombatTime.World` で動かす |
| `FoxBoss`(第二形態は `FoxBoss.Second.cs`) / `FoxRig` / `FoxFire` | 妖狐の技と体力 / 四つ足の動き / 狐火 |
| `Koyo` / `KoyoPack` / `KoyoRig` | 小妖1体 / 攻める順番 / 体の動き |
| `Duel` | 始まり、勝ち負け、やり直し、物語の場面を出す時 |
| `Story` | 会話の進行、字幕、構図 |
| `Folk` / `Kodama` | 桜に住む妖怪たちとの出会いと立ち話 / 1体の動き |
| `Seal` / `FullBloom` | 桜の封(花の開き閉じと縄) / 討伐のあと、花がひらく見せ場 |
| `Chapter` | 第一章の進行: お願い、逃走、父の刀の手ほどき、鏡影の目覚め、鏡鎮め、旅立ち |
| `Prologue` / `Farewell` | 序章の進行と、第一章への移り変わり / 別れの構図の定数 |
| `Village` / `Sister` / `Atori` | 里の出し入れと光(地形と、時代で変わる建物・草木は別) / ひわの付き添い / アトリの飛び方と仕草 |

行動は `PlayerAction` を継承した部品をつぐみに付けて足します。見本は `Combat/SampleAttack.cs` です(テスト専用で、ゲームには入りません)。攻撃を受ける側は `IDamageable` を持ちます(簡単な的なら `Combat/Health.cs` を付けるだけ)。ポーズ中は `Time.timeScale` が 0 になるので、敵も `Time.deltaTime` で動かせば一緒に止まります。

## 公開する前に

つぐみとひわのモデル(VRM)は、作者名と利用条件が仮の設定のままです。公開する前に決めてください。
