# 桜鏡 ― SAKURAKAGAMI ―

ブラウザで遊べる和風ファンタジー 3D アクション RPG。Unity 6(URP)で作り、WebGL で書き出します。

いま遊べるのは最初の舞台「桜の社」です。主人公のつぐみを動かして、大鳥居、水鏡の境内、石段、本殿の前を自由に歩けます。戦闘はまだありません。

## 操作

| 入力 | 動き |
| --- | --- |
| W A S D | 移動 |
| Shift / C | ダッシュ / ゆっくり歩く |
| Space | ジャンプ |
| マウス / ホイール | 視点 / カメラの距離 |
| R | 手を振る |
| 1〜5 / 0 | 表情 / 表情を戻す |
| Esc | 設定(画質、視点の速さ) |

マウスを固定できない環境では、左ドラッグで視点を動かします。

## 動かす

- **Unity で**: 6000.3.31f1 で開き、`Assets/Game/Scenes/Sakura.unity` を再生し、Game 画面をクリックすると始まります(Esc で止まります)。
- **ブラウザで**: `bash Tools/unity.sh WebBuild.Run -buildTarget WebGL` で `Builds/web` に書き出し、`python Tools/serve.py` のあと http://localhost:8123 を開きます。Unity の Web Build Support が必要です。

`Tools/unity.sh` を使うときは、このプロジェクトを開いている Unity を先に閉じてください。

## 作り直す

シーン、材質、モデルはすべてスクリプトから作っています。**シーンを Unity 上で手で直しても、`SceneBuilder` を実行すると上書きされます。**

| 直したいもの | 場所 | 反映 |
| --- | --- | --- |
| 建物、木、地形、妖狐の形 | `Tools/blender/*.py` | `bash Tools/models.sh fox:fox`(引数なしで全部) |
| 模様の画像 | `Tools/make_textures.py` | `python Tools/make_textures.py` |
| 配置、光、材質 | `Assets/Game/Editor/SceneBuilder.cs` | Unity のメニュー「桜鏡」 |
| 動きとカメラ | `Assets/Game/Scripts/PlayerController.cs` | そのまま |
| 起動画面 | `Assets/WebGLTemplates/Sakura/index.html` | 書き出し直す |

確認用: `bash Tools/unity.sh PlayTest.Run`(操作の自動テスト)、`bash Tools/unity.sh Shots.BuildAndRun -shots title,fox`(`Shots/` に撮影)。

## 公開する前に

つぐみのモデル(VRM)は、作者名と利用条件が仮の設定のままです。公開する前に決めてください。
