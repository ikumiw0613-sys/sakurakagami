# 台本と演出の更新手順

[物語資料へ戻る](README.md)

## 変更前に読む場所

| 変えるもの | 編集・確認先 |
| --- | --- |
| 台詞、表情、カメラの指定 | [story.txt](../../Assets/Game/Story/story.txt) と [Story.cs](../../Assets/Game/Scripts/Story.cs) |
| 序章の順路、イベントと別れの構図 | [Prologue.cs](../../Assets/Game/Scripts/Prologue/Prologue.cs) と [Farewell.cs](../../Assets/Game/Scripts/Prologue/Farewell.cs) |
| 里の時刻(朝・夕・夜)と家の中 | [Village.cs](../../Assets/Game/Scripts/Prologue/Village.cs) と [SceneBuilder.Village.cs](../../Assets/Game/Editor/SceneBuilder.Village.cs) |
| ひわ・母の動きと、アトリの動き | [Sister.cs](../../Assets/Game/Scripts/Prologue/Sister.cs) と [Atori.cs](../../Assets/Game/Scripts/Prologue/Atori.cs) |
| 第一章の順路、お願い、父の刀、鏡鎮めと、使える技の解放 | [Chapter.cs](../../Assets/Game/Scripts/Chapter1/Chapter.cs)、構図は [Chapter.Film.cs](../../Assets/Game/Scripts/Chapter1/Chapter.Film.cs)、置き場所は [SceneBuilder.Chapter.cs](../../Assets/Game/Editor/SceneBuilder.Chapter.cs) |
| 第一章の交戦、勝敗、再戦 | [Duel.cs](../../Assets/Game/Scripts/Combat/Duel.cs) |
| 第二章の台詞、表情、カメラの指定 | [story2.txt](../../Assets/Game/Story/story2.txt)。決まった場所のカメラ(`@名`)は [SuikyoStory.Stage.cs](../../Assets/Game/Scripts/Suigo/SuikyoStory.Stage.cs) |
| 第二章の進行と演出 | [SuikyoStory.cs](../../Assets/Game/Scripts/Suigo/SuikyoStory.cs)（幕の順番とやり直し）、`SuikyoStory.Opening.cs`（一〜六幕）、`.Lessons.cs`（七幕）、`.Maze.cs`（八幕）、`.Finale.cs`（九〜十二幕）。人物と小物の置き場所は [SceneBuilder.Suigo.cs](../../Assets/Game/Editor/SceneBuilder.Suigo.cs) |
| 大蛇の戦い方、白蛇と龍の動き | 戦いは [Orochi.cs](../../Assets/Game/Scripts/Suigo/Orochi.cs)、骨の動かし方は [SerpentRig.cs](../../Assets/Game/Scripts/Suigo/SerpentRig.cs) と [DragonRig.cs](../../Assets/Game/Scripts/Suigo/DragonRig.cs)、変換は [longs.py](../../Tools/blender/longs.py) |
| 第二章のマップ、水位、仕掛け | 寸法は [suikyo_plan.py](../../Tools/blender/suikyo_plan.py)、進行は [Suikyo.cs](../../Assets/Game/Scripts/Chapter2/Suikyo.cs)、水位は [SuikyoWater.cs](../../Assets/Game/Scripts/Chapter2/SuikyoWater.cs)、目的と手がかりは [Guide.cs](../../Assets/Game/Scripts/Chapter2/Guide.cs)（文は [make_words.py](../../Tools/make_words.py)） |
| 第三章の台詞、表情、カメラの指定 | [story3.txt](../../Assets/Game/Story/story3.txt)（第一・二幕）、[story3b.txt](../../Assets/Game/Story/story3b.txt)（第三〜八幕）、[story3c.txt](../../Assets/Game/Story/story3c.txt)（第九〜十一幕）、[story3d.txt](../../Assets/Game/Story/story3d.txt)（第十二・十三幕）。場面IDは四つの台本を通して重ねない。決まった場所のカメラは [HyakkiStory.Stage.cs](../../Assets/Game/Scripts/Chapter3/HyakkiStory.Stage.cs)、[.Shots.cs](../../Assets/Game/Scripts/Chapter3/HyakkiStory.Shots.cs)、[.Shots9.cs](../../Assets/Game/Scripts/Chapter3/HyakkiStory.Shots9.cs)、[.Shots12.cs](../../Assets/Game/Scripts/Chapter3/HyakkiStory.Shots12.cs) |
| 第三章の第十二・十三幕の進行 | `HyakkiStory.Fest.cs`（始まりの姿、持ち物、着替え、もらった物）、`.Festival.cs`（台所と朝）、`.Street.cs`（祭りの夜）、`.Parting.cs`（別れ）、`.Upper.cs`（上の宮、百段、章の終わり）。人・屋台・石段・鏡は `SceneBuilder.HyakkiFest.cs` |
| 第三章の第九〜十一幕の進行 | `HyakkiStory.Return.cs`（第九幕）、`.Assault.cs`（総攻撃）、`.Keep.cs`（天守を上る）、`.King.cs`（一騎打ち）、`.Siege.cs`（始まりの姿）。羅刹の三つの形は [RasetsuBoss.cs](../../Assets/Game/Scripts/Chapter3/RasetsuBoss.cs)、城下の物は `SceneBuilder.HyakkiSiege.cs`、天守は `.HyakkiKeep.cs` |
| 第三章の第三〜八幕の進行 | `HyakkiStory.Raid.cs` `.Market.cs` `.Plain.cs` `.Bamboo.cs` `.Mine.cs` `.Gorge.cs`（幕ごと）、`.Later.cs`（始まりの姿）、`.War.cs`（群れ・四天王・拠点・討伐の記録）。四天王は `SnakeBoss` `SpiderBoss` `OxBoss` `CrowBoss`、置き場所は `SceneBuilder.HyakkiWar.cs` `.HyakkiRooms.cs` `.HyakkiProps.cs` |
| 第三章の進行と演出 | [HyakkiStory.cs](../../Assets/Game/Scripts/Chapter3/HyakkiStory.cs)（幕の順番、保存、やり直し）、`.Pass.cs` `.White.cs`（第一幕）、`.Letters.cs` `.Village.cs`（第二幕）。立ち合いは [Executioner.cs](../../Assets/Game/Scripts/Chapter3/Executioner.cs)、橇は [SledRun.cs](../../Assets/Game/Scripts/Chapter3/SledRun.cs)、太鼓は [DrumBeat.cs](../../Assets/Game/Scripts/Chapter3/DrumBeat.cs) |
| 第三章のマップ | 要の場所は [HyakkiMap.cs](../../Assets/Game/Scripts/Chapter3/HyakkiMap.cs)、道と草木は [SceneBuilder.HyakkiLand.cs](../../Assets/Game/Editor/SceneBuilder.HyakkiLand.cs)、峠(入口〜石段〜茶屋)だけの地面・草木・近景は `.HyakkiPass.cs`、建物と橋は `.HyakkiTown.cs`、人と小物は `.HyakkiCast.cs`、空と地域の空気は `.Hyakki.cs` |
| 会話素材の生成 | [make_story.py](../../Tools/make_story.py) |

## 作業の流れ

1. [章別メモ](chapters.md) と現行台本を比べ、今回変える場面、プレイヤーに伝えること、まだ伏せることを決める。構想をそのまま実装済みの事実として扱わない。
2. 台本では `[場面ID]` の下に `話し手 | 表情 | 構図 | 文` を1行ずつ記載する。文は40字まで。使える値は台本冒頭を参照。IDを変更したら呼び出し元とテストも検索する。
3. リポジトリ直下で `python Tools/make_story.py` を実行し、続けて `SceneBuilder.Build` で再構築する。生成物だけを手で直すと再生成で消える。[環境と再生成手順](../../README.md#作り直す) も参照。
4. Unity を閉じてから必要なテストを実行する。会話を読む場合と飛ばす場合の両方で、報酬や次の進行条件が一度だけ反映されることを確認する。

```bash
bash Tools/unity.sh PlayCombat.Run -prologue
bash Tools/unity.sh PlayCombat.Run -prologue -direct
bash Tools/unity.sh PlayCombat.Run -story
bash Tools/unity.sh PlayCombat.Run -story -late
bash Tools/unity.sh PlayCombat.Run -story -skip
bash Tools/unity.sh PlayCombat.Run -retry
bash Tools/unity.sh SuikyoTest.Run -parts tale                    # 第二章を初めから終わりまで
bash Tools/unity.sh SuikyoTest.Run -parts tale_Weir -through 2 -snap # 幕を選ぶ。-snap で会話と演出を Shots/ に撮る
bash Tools/unity.sh SuikyoTest.Run -parts long,longretry           # 白蛇と龍の見た目と、判定・石・尾のずれ
bash Tools/unity.sh PlayCombat.Run -story -late -onward             # 第一章から第二章の終わりまで続けて
bash Tools/unity.sh HyakkiTest.Run -parts tale -snap                # 第三章の、いまある所を通しで。tale_Cliff のように幕を選べる
bash Tools/unity.sh HyakkiTest.Run -parts walk                      # 第三章のすべての道と橋
bash Tools/unity.sh HyakkiTest.Run -parts fight,miss,retry,stairs,save # 立ち合い、しくじり、やり直し、石段の戻り方、保存
bash Tools/unity.sh HyakkiTest.Run -parts opening,meeting,stairs    # 第三章の序盤だけを短く。日数、初戦後の一拍、情報屋から門までの間、石段の戻り方ごとの台詞
bash Tools/unity.sh HyakkiTest.Run -parts eve                       # 前夜からの再開。第三章の進み具合だけが戻り、ほかの章・贈り物・戦績が残るか。読めない前夜の保存では何も変わらないか。保存先はメモリだけ
node Tools/web_menu_test.cjs                                        # 起動画面の選び方(続きから・初めから・城の前夜から)。模擬の画面で動かすので、実ブラウザでの確認は別に行う
bash Tools/unity.sh HyakkiTest.Run -parts each -from Raid -to Ox -snap # 幕ごとに。詰まっても次の幕へ続ける
bash Tools/unity.sh HyakkiTest.Run -parts ledger,record,camp,crowd,hurry # 討伐の記録、影の成長、拠点、群れの重さ、会話と演出の飛ばし
bash Tools/unity.sh HyakkiTest.Run -parts siege,king                # 再戦と弁当の両方の結果、前夜の保存、一騎打ちのやり直しと一拍
bash Tools/unity.sh HyakkiTest.Run -parts fest                      # 祭りの寄り道、もらった物、池と百段の鏡影、章の終わりの保存
bash Tools/unity.sh HyakkiTest.Run -parts relay                     # 第三章の保存を残して第二章を初めから遊びきり、保存した幕へ移る。-at Gate で幕を選べる
bash Tools/unity.sh HyakkiTest.Run -parts link                      # 第二章の終わりから第三章へ
bash Tools/unity.sh HyakkiTest.Run -parts views -snap               # 各地の眺め
bash Tools/unity.sh HyakkiTest.Run -parts pass -snap                # 峠の入口から茶屋まで、遊ぶときのカメラで9か所
```

### 新しい作業ツリーからの WebGL ビルド

初回の VRM 取り込みに失敗すると、WebGL の BuildReport が Succeeded でもエラー件数が残り、モデルの欠けたビルドができることがある。新規 Library では、Unity の取り込みを済ませた後に別のバッチ起動で以下を実行する。

```bash
bash Tools/unity.sh SceneBuilder.WakeModels -quit
bash Tools/unity.sh WebBuild.Run
```

終了コード 0、BuildReport の errors 0、ブラウザでのキャラクター表示と操作を確認する。失敗したビルドは公開しない。


第三章を好きな幕から遊ぶには、Unity のメニュー「桜鏡 → 第三章から始める」を使う。書き出したものでは、アドレスに `?ch=3&dev=1&act=Gate` をつける。

## 第三章の仮の体を、正式なモデルに替える

シーンの「物語の人と物」にある人物を選び、`PuppetActor` の `formal` に Humanoid のプレハブを入れる。仮の体は消え、同じ動きと立ち位置で差し替わる。シーンを作り直しても残すには、`SceneBuilder.HyakkiCast.cs` の `Puppet` で入れる。

## 第二章のモデルを入れ替える

進行の側は、頭・首・尾の位置だけを使う。モデルの骨の名前や大きさは、部品の側に閉じ込めてある。

**白蛇と、澪の龍の姿**　元の `Shirohebi.glb` と `MioDragon.glb` はこのリポジトリに入っていない。二つを置いたフォルダを渡すと、形・骨・絵・動きを作り直す。続けてシーンを組み直す。

```bash
blender -b --factory-startup --python-exit-code 1 -P Tools/blender/longs.py -- 元の.glbを置いたフォルダ
bash Tools/unity.sh SceneBuilder.BuildSuikyo
```

- 白蛇は `shirohebi`（とぐろ・首・社）と、`hebi_tail`（柱へ巻く胴と、尾の攻撃。頭は無い）に分かれる。下顎と口の内側と牙は `longs.py` が足す。
- 元の動きは、通り道の上に小さな揺れとして重ねる。白蛇は、様子見・待機 = `idle`、構え・尾 = `threat`、噛みつき = `strike`。龍は、止まる = `idle`、進む = `swim`、飛び出しと組みつき = `dash`（一度だけ）。
- `Tools/models.sh` は、この二体に触れない。

**澪の人の姿**　3Dmodel-test の models/mio/Mio-motion.glb を使う。以下で Assets/Game/Resources/Mio にメッシュ、テクスチャ、待機・歩行・走行を生成する。HumanActor が起動時に読み込み、稽古や芝居では非表示の Humanoid から姿勢を写す。

```bash
blender -b --factory-startup --python-exit-code 1 -P Tools/blender/mio_human.py -- /path/to/Mio-motion.glb
```

## 目視するところ

- 序章で先に社へ行っても妹との場面が抜けない。夕方・夜に寄り道しても、会話が繰り返されない。鳥居での手振りと、社の鏡からの遷移を確認する。
- 第一章から始めた場合もアトリとつぐみのやり取りが成立する。再戦で本編の出来事を重複させない。
- 低画質でも水面の手掛かりを読める。重要な情報は色だけに頼らない。
- 設定が変わったら該当する章と人物の記述を一緒に更新する。新しい案には「候補」と付ける。プレイヤー向けREADMEには後の真相を書かない。
