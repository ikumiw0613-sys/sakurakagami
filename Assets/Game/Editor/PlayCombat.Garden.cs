// 水庭「忘れられた参道」のテスト。-garden 判定と抜け道、-gardenwalk 入口から一周(ワープなし)、-gardenlook 決めた場所の絵
using System.Collections.Generic; using UnityEngine;
public static partial class PlayCombat
{
    static readonly (string n, Vector3 at, float yaw, float pitch)[] Views = {
        ("start", new Vector3(-4.3f, .1f, -3.2f), 12, 9), ("start_w", new Vector3(-4.3f, .1f, -3.2f), -50, 9), ("branch", new Vector3(-7.4f, .1f, 0), -80, 9), ("view", new Vector3(-17.55f, .1f, 1.7f), -3, 9), ("viewL", new Vector3(-18.4f, .1f, 1.9f), 8, 14), ("mid", new Vector3(-18, .12f, 8), -4, 12),
        ("side", new Vector3(-24, .1f, 7), 80, 10), ("far", new Vector3(-18.4f, .12f, 14.8f), 0, 9), ("farback", new Vector3(-18.4f, .12f, 15.4f), 184, 9), ("gates", new Vector3(-20.5f, .1f, 16.5f), -8, 11), ("gateW", new Vector3(-23.6f, .1f, 19.5f), 0, 9), ("steps", new Vector3(-22.4f, .1f, 25.8f), -88, 7),
        ("shrine", new Vector3(-27.4f, 1, 26.1f), -90, 9), ("door", new Vector3(-30.0f, 1, 23.8f), 185, 7), ("path", new Vector3(-31, 1.45f, 14), 180, 10), ("over", new Vector3(-30.2f, 1.45f, 5.4f), 98, 10), ("ramp", new Vector3(-28.2f, 1.3f, 3.3f), 118, 9), ("exit", new Vector3(-23, .1f, 0), 88, 9) };

    static Garden garden;
    static void Enter() { Find(); garden = Object.FindFirstObjectByType<Garden>(); if (!p.Session.Playing) p.Session.Begin(); }

    static IEnumerator<int> Look()
    {
        yield return 60; Enter(); yield return 150;
        if (Has("-low")) Object.FindFirstObjectByType<Quality>().SetLevel(0);
        foreach (var (n, at, yaw, pitch) in Views)
        { p.Motor.Warp(at); p.transform.rotation = Quaternion.Euler(0, yaw, 0); p.View.yaw = yaw; p.View.pitch = pitch; yield return 45; Shot((Has("-low") ? "l_" : "g_") + n); }
    }

    // 目的地へ向けて、つぐみを自分の足で歩かせる。カメラもゆっくり同じ方を向く
    static IEnumerable<int> Go(float x, float z, bool dash = false, int most = 900, float near = .3f, bool turn = true)
    {
        for (int i = 0; i < most; i++)
        {
            var d = new Vector3(x - P.x, 0, z - P.z);
            if (d.magnitude < near) break;
            float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            if (turn) p.View.yaw = Mathf.LerpAngle(p.View.yaw, want, .06f);
            var v = Quaternion.Euler(0, -p.View.Heading, 0) * d.normalized;
            p.Controls.script.move = new Vector2(v.x, v.z); p.Controls.script.dash = dash;
            yield return 1;
        }
        p.Controls.script.move = Vector2.zero; p.Controls.script.dash = false;
    }
    static bool At(float x, float z, float r = .8f) => new Vector2(P.x - x, P.z - z).magnitude < r;
    static Vector3 On(float s, float x = 0) { var a = garden.bridgeA; var q = Quaternion.LookRotation(new Vector3(garden.bridgeB.x - a.x, 0, garden.bridgeB.z - a.z)); return a + q * new Vector3(x, .02f, s); }
    static float Along => Vector3.Dot(P - garden.bridgeA, (garden.bridgeB - garden.bridgeA).normalized);
    static float Len => (garden.bridgeB - garden.bridgeA).magnitude;

    static IEnumerator<int> Stroll()
    {
        // ---- 橋の判定だけを、位置の並びで確かめる
        Crossing.Event Run(Crossing c, float a, float b, float step) { var e = Crossing.Event.None; for (float s = a; a < b ? s <= b : s >= b; s += a < b ? step : -step) { var r = c.Step(s, true, true); if (r != Crossing.Event.None) e = r; } return e; }
        const float L = 11.6f; var c0 = new Crossing(L); Run(c0, 0, L, .06f); Check("判定: 歩いて渡る", c0.Done, $"{c0.Reached}");
        c0 = new Crossing(L); Run(c0, 0, L, 2.1f); c0.Step(L, true, true); Check("判定: 1歩2.1mの低FPSでも渡れる", c0.Done, $"{c0.Reached}");
        c0 = new Crossing(L); Run(c0, 5, L, .1f); Check("判定: 途中から乗って出口へ", !c0.Done && c0.Reached == 0, $"{c0.Reached}");
        c0 = new Crossing(L); Run(c0, L, 0, .1f); Check("判定: 出口から入口へ逆に渡っても点かない", !c0.Done && c0.Reached == 1, $"{c0.Reached}");
        c0 = new Crossing(L); Run(c0, 0, 2, .1f); c0.Step(2, false, false); var ev = c0.Step(L - .2f, true, true); Check("判定: 空中だけで渡り切れない", !c0.Done && ev == Crossing.Event.Fell, $"{ev}");
        c0 = new Crossing(L); Run(c0, 0, 3, .1f); c0.Step(4, false, false); c0.Step(5, true, true); Check("判定: 短い跳躍は続く", c0.Valid && c0.Reached == 2, $"{c0.Reached}");
        c0 = new Crossing(L); Run(c0, 0, 5, .1f); ev = c0.Step(5, false, true); bool fell = ev == Crossing.Event.Fell; Run(c0, 9, L, .1f); bool skip = !c0.Done && c0.Reached == 2; ev = c0.Step(5, true, true); Run(c0, 5, L, .1f); Check("判定: 落ちた先へ直接乗っても埋まらず、戻れば続けられる", fell && skip && ev == Crossing.Event.Resume && c0.Done, $"{fell} {skip} {ev}");
        c0 = new Crossing(L); Run(c0, 0, 9, .1f); c0.Drop(); Run(c0, L, L, .1f); bool jumped = c0.Done; Check("判定: 位置が飛んだら、つなげない", c0.Valid || !jumped, $"{jumped}");
        c0 = new Crossing(L); Run(c0, 0, 6, .1f); Run(c0, 6, 3, .1f); Run(c0, 3, L, .1f); Check("判定: 引き返しても続けられる", c0.Done, $"{c0.Reached}");

        yield return 60; Enter(); yield return 60; var cam = p.View.cam;
        Check("水庭は1つ、橋も1つ", Object.FindObjectsByType<Garden>(FindObjectsSortMode.None).Length == 1 && Named("garden_bridge") == 1 && Named("garden_gate") == 3 && Named("hokora") == 6,   // 1つは序章の里の社
             $"橋 {Named("garden_bridge")} 鳥居 {Named("garden_gate")} 祠 {Named("hokora")}");
        int leak = 0; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name == "garden_bridge" || r.name.StartsWith("水に映る紋")) { if (r.gameObject.layer != Layers.MirrorOnly || r.GetComponent<Collider>() || r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) leak++; }
        var refl = Object.FindFirstObjectByType<PlanarReflection>(); Check("橋と紋は映り込みだけ", leak == 0 && (cam.cullingMask & 1 << Layers.MirrorOnly) == 0 && (refl.mirror.cullingMask & 1 << Layers.MirrorOnly) != 0, $"{leak}");

        // ---- 先回り: 鳥居と祠は、まだ反応しない。ただし花びらが入口を教える
        foreach (var x in Pass(0, 1)) yield return x; Check("橋の前に鳥居を抜けても進まない", garden.Now == Garden.Stage.Unmet && garden.Hints > 0, $"{garden.Now} 案内 {garden.Hints}");
        int h = garden.Hints; yield return 320; p.Motor.Warp(garden.shrineFront + Vector3.up * .05f); yield return 40; Check("祠へ先回りしても灯らない", garden.Now == Garden.Stage.Unmet && garden.DoorOpen == 0 && garden.Hints > h, $"{garden.Now} 案内 {garden.Hints}");
        foreach (var x in Go(-30.2f, 20, false, 200)) yield return x; Check("石戸は閉まっている", P.z > 22.2f, $"z {P.z:F2}");
        p.Motor.Warp(new Vector3(-30.8f, 1.45f, 19.5f)); yield return 10; foreach (var x in Go(-30.2f, 24, true, 160)) yield return x; Check("裏からも開かない", P.z < 21.8f, $"z {P.z:F2}");

        // ---- 橋: 浅瀬から途中参加、横から落ちる、戻る、跳ぶ
        p.Motor.Warp(new Vector3(-22, .1f, 9)); yield return 20; Check("橋の外は浅瀬", P.y < 0, $"y {P.y:F2}"); foreach (var x in Go(On(9.5f, 2.6f).x, On(9.5f, 2.6f).z)) yield return x;
        p.Motor.Warp(On(9f, 2.4f) - Vector3.up * .2f); yield return 20; float wet = P.y; foreach (var x in Go(On(9f).x, On(9f).z)) yield return x; Check("浅瀬から橋へ上がれる", wet < -.05f && P.y > .04f, $"y {wet:F2} → {P.y:F2}"); foreach (var x in Go(On(Len + .6f).x, On(Len + .6f).z)) yield return x; Check("途中から乗って出口を踏んでも点かない", garden.Now == Garden.Stage.Unmet, $"{garden.Now} 区間 {garden.Bridge.Reached}");
        p.Motor.Warp(On(-1.2f)); yield return 20; int steps = garden.Steps; float low = 9; foreach (var x in Go(On(5.4f).x, On(5.4f).z)) { low = Mathf.Min(low, P.y); yield return x; } Check("透明な床を歩ける", low > .03f && garden.Steps > steps + 3 && garden.Bridge.Reached == 2, $"最低 y {low:F3} 足音 {garden.Steps - steps} 区間 {garden.Bridge.Reached}"); Shot("s_walk");
        yield return 30; steps = garden.Steps; yield return 60; Check("止まっている間は鳴らない", garden.Steps == steps, $"{garden.Steps - steps}");
        foreach (var x in Go(On(5.6f, 2.4f).x, On(5.6f, 2.4f).z, false, 300)) yield return x; yield return 50; Shot("s_fell"); Check("横へ落ちると数えるのを止める", P.y < 0 && !garden.Bridge.Valid && garden.Bridge.Reached == 2, $"y {P.y:F2} {garden.Bridge.Reached}");
        foreach (var x in Go(On(10.2f, 2.4f).x, On(10.2f, 2.4f).z)) yield return x; foreach (var x in Go(On(10.2f).x, On(10.2f).z)) yield return x; foreach (var x in Go(On(Len + .4f).x, On(Len + .4f).z)) yield return x; Check("落ちた所より先から乗っても点かない", garden.Now == Garden.Stage.Unmet, $"{garden.Now}");
        foreach (var x in Go(On(4.6f).x, On(4.6f).z)) yield return x; Check("戻ると続けられる", garden.Bridge.Valid && garden.Bridge.Reached == 2, $"{garden.Bridge.Reached}");
        // 途中で話が挟まる: いったん切れて、同じ所から続く
        duel.story.Off = false; duel.story.Tell("wake"); yield return 30; bool cut = !garden.Bridge.Valid; for (int i = 0; i < 1200 && duel.story.Talking; i++) { duel.story.Press = i % 12 == 0; yield return 1; } duel.story.Off = true; yield return 60; Check("会話の間は止まり、終わると続く", cut && !duel.story.Talking && garden.Bridge.Reached >= 1, $"{cut} {duel.story.Talking} {garden.Bridge.Valid} {garden.Bridge.Reached}");
        foreach (var x in Go(On(6.5f).x, On(6.5f).z)) yield return x; p.Controls.script.jump = true; yield return 1; p.Controls.script.jump = false; foreach (var x in Go(On(Len - 1.6f).x, On(Len - 1.6f).z)) yield return x; Check("まだ点かない", garden.Now == Garden.Stage.Unmet, $"{garden.Now}"); foreach (var x in Go(On(Len + .5f).x, On(Len + .5f).z)) yield return x; Check("渡り切ると進む", garden.Now == Garden.Stage.Crossed && garden.Finishes == 1, $"{garden.Now} {garden.Finishes}");
        yield return 240; Check("灯籠が灯る", System.Array.TrueForAll(garden.far, l => l.lit == 1) && !garden.BranchLit, $"{garden.far[0].lit}"); Shot("s_lit");
        // 渡り直しても二度は起きない。走っても同じ
        foreach (var x in Go(On(-.6f).x, On(-.6f).z, true)) yield return x; foreach (var x in Go(On(Len + .5f).x, On(Len + .5f).z, true)) yield return x; Check("二度は起きない", garden.Finishes == 1 && garden.Now == Garden.Stage.Crossed, $"{garden.Finishes}");

        // ---- 鳥居: 裏から、端の外、ワープ、誤り、正しい門
        foreach (var x in Pass(0, -1)) yield return x; Check("裏からは数えない", garden.Now == Garden.Stage.Crossed && garden.Wrongs == 0, $"{garden.Now}"); yield return 20;
        var g = garden.gates[garden.answer]; p.Motor.Warp(g.at + new Vector3(-2.2f, .05f, -2)); yield return 10; foreach (var x in Go(g.at.x - 2.2f, g.at.z + 1.8f, false, 200, .3f)) yield return x; Check("脇を通っても数えない", garden.Now == Garden.Stage.Crossed, $"{garden.Now}");
        p.Motor.Warp(g.at + new Vector3(0, .05f, -1)); yield return 6; p.Motor.Warp(g.at + new Vector3(0, .05f, 1)); yield return 10; Check("飛び越えは数えない", garden.Now == Garden.Stage.Crossed, $"{garden.Now}");
        foreach (var x in Pass(1, 1)) yield return x; Shot("s_wrong"); Check("誤った門", garden.Wrongs == 1 && garden.Now == Garden.Stage.Crossed, $"{garden.Wrongs}"); yield return 30; foreach (var x in Pass(2, 1)) yield return x; Check("続けて別の門", garden.Wrongs == 2, $"{garden.Wrongs}");
        p.Session.Pause(); yield return 10; Check("ポーズ中は進まない", garden.Now == Garden.Stage.Crossed, ""); p.Session.Begin(); yield return 5;
        foreach (var x in Pass(garden.answer, 1)) yield return x; Check("正しい門", garden.Now == Garden.Stage.Solved, $"{garden.Now}"); foreach (var x in Pass(1, 1)) yield return x; foreach (var x in Pass(garden.answer, 1)) yield return x; Check("あとから誤っても取り消さない", garden.Now == Garden.Stage.Solved && garden.Wrongs == 2, $"{garden.Now} {garden.Wrongs}");
        yield return 200; Check("結び紐がほどける", !garden.cord.gameObject.activeSelf, "");

        // ---- 祠と石戸。開いている途中で話が挟まっても、最後は開く
        p.Motor.Warp(garden.shrineFront + new Vector3(2.6f, .05f, 0)); yield return 20; foreach (var x in Go(garden.shrineFront.x, garden.shrineFront.z)) yield return x; Check("祠が灯る", garden.Now == Garden.Stage.Lit, $"{garden.Now}"); yield return 170; Shot("s_door"); duel.story.Off = false; yield return 200; duel.story.Off = true; Check("石戸が開く", garden.DoorOpen == 1, $"{garden.DoorOpen:F2}");
        foreach (var x in Go(-30.1f, 23.4f)) yield return x; foreach (var x in Go(-30.7f, 19.6f)) yield return x; Check("開いた戸を抜ける", P.z < 20 && P.y > 1.1f, $"{P}"); foreach (var x in Go(-30.2f, 23.6f)) yield return x; Check("裏からも戻れる", P.z > 23, $"{P}");
        Check("分かれ道はまだ暗い", !garden.BranchLit, "");
        // 戦いを挟んでも段階は残る
        duel.pack.Dismiss(); p.Motor.Warp(new Vector3(6, .1f, 9)); fox.Passive = true; yield return 90; bool fight = duel.Now == Duel.Phase.Fight; p.Combat.Health.TakeDamage(new Damage { amount = 999 }); yield return 200; duel.Again(); yield return 120; Check("敗北とやり直しのあとも残る", fight && garden.Now == Garden.Stage.Lit && garden.DoorOpen == 1 && garden.far[0].lit == 1, $"{fight} {duel.Now} {garden.Now}");
        int bad = 0; foreach (var r in garden.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (!m || !m.shader || !m.shader.isSupported) bad++; Check("材質がそろっている", bad == 0, $"{bad}");
    }
    static int Named(string n) { int k = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == n) k++; return k; }
    // 門 i を、手前から奥(1)または奥から手前(-1)へ歩いて抜ける
    static IEnumerable<int> Pass(int i, int way)
    {
        var g = garden.gates[i]; var q = Quaternion.Euler(0, g.turn, 0) * Vector3.forward * (1.9f * way);
        p.Motor.Warp(g.at - q + Vector3.up * .05f); yield return 8; foreach (var x in Go(g.at.x + q.x, g.at.z + q.z, false, 260)) yield return x;
    }

    // 出発点から、ワープせず歩いて一周する
    static IEnumerator<int> Round()
    {
        yield return 60; Enter(); yield return 200; int jumps = p.Motor.Jumps; float begin = Time.time; var cam = p.View.cam; float close = 99; string where = ""; int tight = 0, n = 0;
        IEnumerable<int> Leg(string name, params (float x, float z)[] pts) { foreach (var (x, z) in pts) { int i = 0; foreach (var w in Go(x, z)) { float d = (cam.transform.position - P - Vector3.up * 1.2f).magnitude; n++; if (d < 1.6f) tight++; if (d < close) { close = d; where = name; } if (Has("-film") && ++i % 6 == 0) Shot($"f_{film++:0000}"); yield return w; } Check($"{name} ({x},{z})", At(x, z), $"{P} {Time.time - begin:F0}秒"); } Shot("r_" + name); }
        foreach (var w in Leg("岸へ", (-7.6f, 0), (-10, 1.45f), (-13.4f, 1.45f), (-17.6f, 1.8f))) yield return w;
        foreach (var w in Leg("橋", (-17.9f, 8), (-18.4f, 15.2f))) yield return w; Check("橋を渡った", garden.Now == Garden.Stage.Crossed, $"{garden.Now}");
        foreach (var w in Leg("誤った門", (-19.2f, 20), (-19.3f, 23.3f), (-19.4f, 20))) yield return w; Check("誤答", garden.Wrongs == 1, $"{garden.Wrongs}");
        foreach (var w in Leg("正しい門", (-23.2f, 20), (-23.9f, 23.8f))) yield return w; Check("解けた", garden.Now == Garden.Stage.Solved, $"{garden.Now}");
        foreach (var w in Leg("祠", (-23.4f, 25.8f), (-26.6f, 26), (-28.4f, 26.1f))) yield return w; yield return 90; Check("灯った", garden.Now == Garden.Stage.Lit, $"{garden.Now}"); yield return 260; Shot("r_戸");
        foreach (var w in Leg("石道", (-29.9f, 23.6f), (-30.4f, 20.6f), (-31, 14), (-31, 7.6f), (-30.2f, 5.2f))) yield return w;
        foreach (var w in Leg("帰り", (-28.3f, 3.5f), (-24.2f, 1), (-20.6f, -1.6f), (-14.6f, -.9f + 1.6f), (-10.6f, 1.45f))) yield return w; yield return 60; Check("分かれ道の灯籠", garden.BranchLit, ""); Shot("r_灯った分かれ道");
        foreach (var w in Leg("境内", (-7.4f, .2f), (-4.3f, -2.8f))) yield return w;
        Check("ワープなしで一周", p.Motor.Jumps == jumps && garden.Now == Garden.Stage.Lit && garden.Finishes == 1, $"{Time.time - begin:F0}秒"); Check("カメラが詰まり続けない", tight < n * .06f, $"近い {tight}/{n} 最短 {close:F1}m({where})");
    }
    // 迷ったときの案内: 近くで自由に動ける時間だけを数え、水が静まる → 花びらが流れる、の順に出る
    static IEnumerator<int> Hint()
    {
        yield return 60; Enter(); yield return 60; var w = garden.world; float calm = w.calmPower[0].z; int idle(float s) => Mathf.RoundToInt(s * 60 / 4); Time.timeScale = 4;
        yield return idle(80); Check("境内にいる間は数えない", garden.Hints == 0 && w.calmPower[0].z == calm, $"{garden.Hints}");
        p.Motor.Warp(new Vector3(-17.6f, .1f, 1.9f)); yield return idle(30); Check("30秒では出ない", garden.Hints == 0 && w.calmPower[0].z == calm, $"{garden.Hints}");
        p.Session.Pause(); p.Controls.scripted = false; yield return 300; p.Controls.scripted = true; p.Session.Begin(); Time.timeScale = 4; yield return idle(5); Check("ポーズは数えない", garden.Hints == 0 && w.calmPower[0].z == calm, $"{garden.Hints}");
        yield return idle(20); Check("先に水が静まる", garden.Hints == 0 && w.calmPower[0].z > calm, $"{w.calmPower[0].z:F2}"); yield return idle(20); Check("そのあと花びらが誘う", garden.Hints >= 1, $"{garden.Hints}"); Shot("s_hint"); Time.timeScale = 1;
    }
    // 一歩目、縁、落ちた跡、祠を、細かい連続画像で見る
    static IEnumerator<int> Close()
    {
        yield return 60; Enter(); yield return 150; IEnumerable<int> Film(string n, IEnumerable<int> walk, int every, int most) { int i = 0, k = 0; foreach (var w in walk) { if (i++ % every == 0 && k < most) Shot($"k_{n}{k++:00}"); yield return w; } }
        p.Motor.Warp(On(-.5f)); p.transform.rotation = Quaternion.identity; p.View.yaw = -4; p.View.pitch = 16; yield return 60; int before = garden.Steps; foreach (var x in Go(On(2.8f).x, On(2.8f).z)) { if (garden.Steps > before) break; yield return x; } foreach (var x in Film("step", Go(On(6.5f).x, On(6.5f).z), 5, 9)) yield return x;
        foreach (var x in Film("edge", Go(On(9f, 1.35f).x, On(9f, 1.35f).z, false, 900, .3f, false), 9, 6)) yield return x; foreach (var x in Go(On(9f, 2.3f).x, On(9f, 2.3f).z, false, 200, .3f, false)) yield return x; yield return 60; Shot("k_pair");
    }
    static int film;
}
