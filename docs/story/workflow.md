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
| 第二章のマップ、水位、仕掛け（制作中） | 寸法は [suikyo_plan.py](../../Tools/blender/suikyo_plan.py)、進行は [Suikyo.cs](../../Assets/Game/Scripts/Chapter2/Suikyo.cs)、水位は [SuikyoWater.cs](../../Assets/Game/Scripts/Chapter2/SuikyoWater.cs)、目的と手がかりは [Guide.cs](../../Assets/Game/Scripts/Chapter2/Guide.cs)（文は [make_words.py](../../Tools/make_words.py)） |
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
```

## 目視するところ

- 序章で先に社へ行っても妹との場面が抜けない。夕方・夜に寄り道しても、会話が繰り返されない。鳥居での手振りと、社の鏡からの遷移を確認する。
- 第一章から始めた場合もアトリとつぐみのやり取りが成立する。再戦で本編の出来事を重複させない。
- 低画質でも水面の手掛かりを読める。重要な情報は色だけに頼らない。
- 設定が変わったら該当する章と人物の記述を一緒に更新する。新しい案には「候補」と付ける。プレイヤー向けREADMEには後の真相を書かない。
