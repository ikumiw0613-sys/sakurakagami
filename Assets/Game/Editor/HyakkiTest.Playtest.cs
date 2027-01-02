using System.Collections.Generic; using System.Linq; using UnityEngine;
using Map = HyakkiMap; using Maku = HyakkiStory.Maku;

// 遊んで見つかった所の短いテスト: bash Tools/unity.sh HyakkiTest.Run -parts playtest -snap
public static partial class HyakkiTest
{
    static Rect Box(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }

    static IEnumerator<int> Playtest()
    {
        pump = true; GameProgress.I.UseMemoryStore();   // ふだんの保存には触れない
        // 初戦: 澪の台詞と、操作のひとことが、どちらも出て重ならない
        o.Jump("Avenue"); yield return 10; yield return Do(Walk(From(Road("並木")), 1.5f, () => o.Beat != "")); yield return Do(Until(() => o.Beat == "立ち合い" && !Busy, 120));
        int both = 0, over = 0; for (int i = 0; i < 200 && o.Beat == "立ち合い"; i++) { p.Controls.script.guardHeld = true; var (a, b) = (o.story.NoteBox, ch.hud.TipBox); if (a && b) { both++; if (Box(a).Overlaps(Box(b))) over++; if (both == 60) Snap("初戦の字幕"); } yield return 1; }
        Release(); Check("初戦の台詞と操作のひとことが、重ならずに両方出る", both > 60 && over == 0, $"{both}フレーム中 重なり {over} 画面 {Screen.width}x{Screen.height}");

        // 伝令: 抱えずに茶屋へ行く → やり直す → 抱える → 抱えたままやり直す → 運びきる
        var beast = o.props.First(x => x.name == "並木の獣").at; o.Jump("Letters"); yield return 30; var lay = beast.position; Check("抱き上げるまでの目的は、伝令のほう", o.Goal == "fallen" && o.Target.HasValue && Off(o.Target.Value) == Off(lay), $"{o.Goal}"); Snap("倒れた伝令");
        ch.Move(Actor.Snap(Map.Tea + new Vector3(-3, 0, 2)), 0); yield return 60; Check("抱えずに茶屋へ来ると、わけを伝える", o.Goal == "fallen" && o.Tip == "fallen" && ch.hud.TipBox && !H("六郎").Ready(), $"{o.Goal} {o.Tip}"); Snap("抱えずに茶屋");
        o.Retry(); yield return 30; Check("やり直しても、抱き上げる所から", o.Now == Maku.Letters && o.Goal == "fallen" && (beast.position - lay).magnitude < .1f);
        yield return Do(Use("獣")); yield return 60; Check("抱き上げると、茶屋へ運ぶ目的に変わる", o.Goal == "beast" && o.Tip == null && !p.Combat.Armed && Off(beast.position) < .5f && beast.position.y - P.y > .6f, $"{o.Goal} {beast.position - P}"); Snap("抱えた伝令", P + p.transform.forward * 2.2f + p.transform.right * .9f + Vector3.up * 1.3f, P + Vector3.up, 40);
        o.Retry(); yield return 30; Check("抱えたままやり直すと、伝令は元の所", o.Goal == "fallen" && (beast.position - lay).magnitude < .1f);
        yield return Do(Letters()); yield return Do(Until(() => o.Now == Maku.Cliff, 60)); Check("茶屋へ運ぶと、次の幕へ", o.Now == Maku.Cliff, $"{o.Now} {o.Goal}");

        // 荷車の後ろ: どこで戸を開けても、カメラと顔のあいだに車が入らない
        o.Jump("Wagon"); yield return 10; yield return Do(Until(() => o.Goal == "pit" && !Busy, 60)); var cart = o.props.First(x => x.name == "荷車").at; var body = new Bounds(new Vector3(0, 1.7f, 0), new Vector3(2.9f, 3.4f, 4)); var mate = o.roles.First(r => r.name == "隊士").who;
        o.Muster(); yield return 30; yield return Do(Until(() => !Busy, 60));   // 窪みのそばの会話を、先に済ませる
        foreach (var from in new[] { new Vector3(0, 0, -3), new Vector3(-2.4f, 0, -2), new Vector3(2.4f, 0, -2), new Vector3(1, 0, -4.4f) })
        {
            ch.Move(Actor.Snap(cart.TransformPoint(from)), 0); yield return 5; o.Muster(); o.story.Forget("c3_rear"); o.story.Tell("c3_rear"); int seen = 0, hid = 0; string bad = ""; bool shot = false; var lines = o.story.script.lines.Where(l => l.scene == "c3_rear").ToArray();
            for (int i = 0; i < 1500 && o.story.Talking; i++)
            {
                var view = lines[o.story.Index].view; if (!shot && view == "紅葉" && o.story.LineTime > .5f) { shot = true; Snap("荷車の紅葉"); }
                if (view[0] != '@' && o.story.LineTime > .1f)
                {
                    var eye = (view.StartsWith("紅葉") ? o.momiji : mate).Eye; Vector3 a = cart.InverseTransformPoint(p.View.cam.transform.position), d = cart.InverseTransformPoint(eye) - a;
                    seen++; if (body.Contains(a) || body.IntersectRay(new Ray(a, d), out float far) && far < d.magnitude) { hid++; bad = view; }
                }
                yield return 1;
            }
            Check($"荷車が顔を隠さない(戸を開けた所 {from})", seen > 60 && hid == 0, $"{seen}フレーム中 {hid} {bad}");
        }
    }
}
