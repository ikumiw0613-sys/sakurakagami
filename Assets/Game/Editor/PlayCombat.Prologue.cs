// 序章の自動テスト (PlayCombat.Run -prologue)。花見から社の鏡まで歩いて通す。
// -direct なら寄り道の試験: 川へ落ちる、先に社へ行く、夜に寄り道する、会話を飛ばす、手を振らずに進む。-shots で撮影
using System.Collections.Generic; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static Prologue Pro => duel.prologue;
    static Vector3 V(float x, float y, float z) => Pro.village.World(new Vector3(x, y, z));
    static float Away(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static float worst; static int abreast, walked;

    // その場所へ歩く。着かなければ limit フレームで諦める
    static IEnumerable<int> Go(Vector3 to, float near = .7f, int limit = 1500, bool dash = false)
    {
        for (int i = 0; i < limit; i++)
        {
            var d = to - P;
            d.y = 0;
            if (d.magnitude < near || Book.Talking) break;
            p.View.yaw = Mathf.LerpAngle(p.View.yaw, Quaternion.LookRotation(d).eulerAngles.y, .12f);
            p.transform.rotation = Quaternion.LookRotation(d);
            p.Controls.script.move = Quaternion.Euler(0, 0, p.View.yaw - Quaternion.LookRotation(d).eulerAngles.y) * Vector2.up;
            p.Controls.script.dash = dash;
            if (Pro.Running && Pro.sister.Now == Sister.Mode.Follow) { walked++; if (Pro.sister.Abreast) abreast++; worst = Mathf.Max(worst, Away(Pro.sister.transform.position, P)); }
            yield return 1;
        }
        p.Controls.script.move = Vector2.zero;
        p.Controls.script.dash = false;
        yield return 10;
    }
    static IEnumerable<int> Walk(params Vector3[] way) { foreach (var q in way) foreach (var w in Go(q)) yield return w; }

    // 会話を読む。撮るときは、行ごとに1枚
    static IEnumerable<int> Hear(string scene, bool skip = false)
    {
        for (int i = 0; i < 150 && !Book.Talking; i++) yield return 1;   // 暗転をはさむ
        Check(scene + " が始まる", Book.Talking && Book.Scene == scene, $"{Book.Talking} {Book.Scene} {P - Pro.village.transform.position} {Pro.Now}");
        if (skip) { Book.PressSkip = true; yield return 3; Check(scene + " を飛ばせる", !Book.Talking, ""); yield break; }
        for (int guard = 0; Book.Talking && Book.Scene == scene && guard < 30; guard++)
        {
            int at = Book.Index;
            yield return at == 0 ? 150 : 100;
            Shot($"{scene}_{at}");
            for (int k = 0; k < 3 && Book.Talking && Book.Index == at; k++) { Book.Press = true; yield return 3; }
        }
        Check(scene + " を最後まで送れる", !Book.Talking, "");
    }

    static IEnumerator<int> Opening()
    {
        bool direct = Has("-direct");
        worst = abreast = walked = 0;
        yield return 10;
        var world = Object.FindFirstObjectByType<SakuraWorld>();
        var garden = Object.FindFirstObjectByType<Garden>();
        var home = Object.FindFirstObjectByType<PlayerController>().transform.position;
        var sky = RenderSettings.skybox;
        var moon = world.moon.transform.rotation;
        float glow = world.moon.intensity;
        Find();
        mirrorMask = Book.water.mask;
        var wear = p.GetComponent<Wardrobe>();
        int worn = wear.worn;
        yield return 5;
        Check("序章から始まる", Pro.Running && Pro.village.Shown && fox.Hidden && !garden.enabled && P.x > 1400 && world.Place != null, $"{Pro.Now} {P}");
        Check("藍の着物で、刀を差していない", wear.Now.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("kimono"))) && p.Combat.Sword.saya.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), "");
        foreach (var w in Hear("pro_open", direct)) yield return w;
        yield return 100;
        Shot("pro_title");
        p.Controls.script.attack = p.Controls.script.step = p.Controls.script.flip = true;
        yield return 30;
        Check("現世では刀を抜かず、技も出ない", !p.Combat.Armed && !p.Action, Now);
        wear.SetOutfit(0);
        Check("序章のあいだは着替えない", wear.worn == Pro.kimono, "");
        wear.SetOutfit(worn);

        foreach (var w in Walk(V(-3.2f, 0, -21.5f), V(-1.6f, 0, -17.5f))) yield return w;
        Shot("pro_walk");
        foreach (var w in Walk(V(-.4f, 0, -14.5f))) yield return w;
        Check("弁当の包みを提げている", Pro.bento.activeInHierarchy && !Pro.picnic.activeSelf, "");
        p.View.yaw = 2; p.View.pitch = 4;
        yield return 50;
        Shot("pro_view");
        Check("ひわが並んで歩く", Pro.sister.Abreast && Away(Pro.sister.transform.position, P) < 1.6f, $"{Away(Pro.sister.transform.position, P):F2}m");
        if (direct)
        {
            // 岸から川へ落ちる
            p.Motor.Warp(V(3.2f, 1.1f, -7.4f));
            yield return 40;
            var bank = P;
            foreach (var w in Go(V(4.5f, 0, 0), .5f, 300)) { yield return w; if (Pro.Rescues > 0) break; }
            p.Controls.script.move = Vector2.zero;
            yield return 60;
            Check("川に落ちたら、岸へ戻る", Pro.Rescues == 1 && P.y > .4f && Away(P, bank) < 6 && duel.hud.Fade < .1f && Away(Pro.sister.transform.position, P) < 5, $"{Pro.Rescues} {P} 幕 {duel.hud.Fade:F2}");
            p.Motor.Warp(V(0, 1, -9));
            yield return 60;
        }
        foreach (var w in Walk(V(0, 0, -7.5f), V(0, 0, 2))) yield return w;
        Check("橋では、足を止めずにひとこと話す", Pro.SawMark && !Book.Talking, $"{Pro.Now}");
        Shot("pro_bridge");
        foreach (var w in Walk(V(0, 0, 8.4f))) yield return w;
        if (direct)
        {
            foreach (var w in Walk(V(0, 0, 9.4f), V(-4, 0, 13.2f), V(-9, 0, 15.2f))) yield return w;
            foreach (var w in Hear("pro_notyet")) yield return w;
            Check("先に社へ来ても、何も進まない", Pro.Now == Prologue.Step.Cherry && !Pro.Parted && Pro.Charms == 0, $"{Pro.Now}");
            foreach (var w in Walk(V(-11, 0, 16.5f), V(-11, 0, 25.6f), V(-13, 0, 28), V(-17, 0, 36), V(-17.5f, 0, 39.4f))) yield return w;
            p.Controls.script.finish = true;
            yield return 20;
            Check("先に社へ上がっても、鏡には触れられない", Pro.Now == Prologue.Step.Cherry && !duel.hud.PromptAt.HasValue && P.y > 5, $"{Pro.Now} {P}");
            Check("ひわは、はぐれない", Away(Pro.sister.transform.position, P) < 6, $"{Away(Pro.sister.transform.position, P):F1}m 追いつき {Pro.sister.Recovered}");
            // 遠くへ置き去りにしても、見えない所で追いつく
            Pro.sister.Place(V(-14, 2, -26), P);
            Pro.sister.Follow();
            yield return 240;
            Check("置き去りにしても、追いつく", Away(Pro.sister.transform.position, P) < 7, $"{Away(Pro.sister.transform.position, P):F1}m");
            foreach (var w in Walk(V(-17, 0, 36), V(-13, 0, 28), V(-11, 0, 25), V(-11, 0, 16), V(-6.5f, 0, 14.6f), V(0, 0, 10.2f))) yield return w;
        }
        foreach (var w in Walk(V(.6f, 0, 10.4f), V(3.6f, 0, 13.6f), V(10, 0, 15.2f))) yield return w;
        Shot("pro_lead");
        Check("ひわが前を行く", Pro.sister.transform.position.x > P.x + .5f, $"{Pro.sister.transform.position.x - P.x:F1}m 先");
        foreach (var w in Walk(V(14.6f, 0, 16.2f), Pro.village["cherry"])) yield return w;
        foreach (var w in Hear("pro_lunch", direct)) yield return w;
        yield return 90;
        Check("寝転んでいるうちに夕方になる", Pro.Lunched && Pro.Now == Prologue.Step.Return && Pro.village.Time == Village.Hour.Dusk && p.State == PlayerAnimation.Locomotion && !Pro.picnic.activeSelf && !Pro.bento.activeSelf, $"{Pro.Now} {p.State}");
        Shot("pro_dusk");
        if (direct) { foreach (var w in Walk(V(3.6f, 0, 13.6f), V(.4f, 0, 10))) yield return w; Check("夕方に桜へ引き返しても、弁当は繰り返さない", !Book.Talking && Pro.Now == Prologue.Step.Return, $"{Pro.Now}"); }
        foreach (var w in Walk(V(0, 0, 6), V(0, 0, 0))) yield return w;
        Shot("pro_dusk_bridge");
        foreach (var w in Walk(V(0, 0, -7.5f), V(-.3f, 0, -10.6f))) yield return w;
        Shot("pro_dusk_house");
        foreach (var w in Walk(V(-1.2f, 0, -17), V(-2.6f, 0, -20.3f))) yield return w;
        Check("ひわが袖をつかんで歩く", Pro.sister.Close && Away(Pro.sister.transform.position, P) < 1.4f, $"{Away(Pro.sister.transform.position, P):F2}m");
        Shot("pro_sleeve");
        foreach (var w in Walk(V(-3.2f, 0, -21.5f), Pro.village["door"])) { yield return w; if (Pro.Supper) break; }
        foreach (var w in Hear("pro_supper", direct)) yield return w;
        Check("家で、母と三人で夕餉を囲む", Pro.Supper && Pro.mother.isActiveAndEnabled, "");
        foreach (var w in Hear("pro_sleep", direct)) yield return w;
        foreach (var w in Hear("pro_night", direct)) yield return w;
        yield return 40;
        Check("夜の里へ、一人で出る", Pro.Slept && Pro.Now == Prologue.Step.Night && Pro.village.Time == Village.Hour.Night && !Pro.sister.gameObject.activeSelf && !Pro.mother.gameObject.activeSelf && p.State == PlayerAnimation.Locomotion, $"{Pro.Now} {p.State}");
        foreach (var w in Walk(V(-3.2f, 0, -21.5f), V(-1.2f, 0, -16))) yield return w;
        Shot("pro_night_walk");
        foreach (var w in Walk(V(0, 0, -7.5f), V(0, 0, 2))) yield return w;
        foreach (var w in Hear("pro_moon", direct)) yield return w;
        if (direct)
        {
            foreach (var w in Walk(V(0, 0, 9.4f), V(3.6f, 0, 13.6f), V(12, 0, 15.6f), V(17.6f, 0, 17.8f))) yield return w;
            Check("夜の桜へ寄り道しても、何も起こらない", !Book.Talking && Pro.Now == Prologue.Step.Night, $"{Pro.Now}");
            foreach (var w in Walk(V(12, 0, 15.6f), V(3.6f, 0, 13.6f))) yield return w;
        }
        foreach (var w in Walk(V(.2f, 0, 10), V(-2.4f, 0, 12.4f), V(-6.5f, 0, 14.6f), V(-10.4f, 0, 15.6f))) yield return w;
        foreach (var w in Hear("pro_steps", direct)) yield return w;
        foreach (var w in Walk(V(-11, 0, 17), V(-11, 0, 25.6f), V(-13, 0, 28), V(-17, 0, 36))) yield return w;
        Shot("pro_night_shrine");
        foreach (var w in Walk(Pro.village["bell"])) yield return w;
        yield return 20;
        Check("鈴の案内が出る", duel.hud.PromptAt.HasValue && !Pro.Rang, $"{P - Pro.village.transform.position}");
        Shot("pro_night_bell");
        for (int i = 0; i < 6; i++) { p.Controls.script.finish = true; yield return 1; }
        foreach (var w in Hear("pro_bell", direct)) yield return w;
        foreach (var w in Hear("pro_charm", direct)) yield return w;
        Check("朝になり、お守りを1つ受け取り、荷を背負う", Pro.Rang && Pro.village.Time == Village.Hour.Day && Pro.Charms == 1 && Pro.Now == Prologue.Step.Torii && Pro.sister.isActiveAndEnabled && !Pro.mother.gameObject.activeSelf && Pro.load.gameObject.activeSelf && !Pro.pack.gameObject.activeSelf && !Pro.charm.gameObject.activeSelf, $"{Pro.Charms} {Pro.Now}");
        if (direct)
        {
            for (int i = 0; i < 20; i++) { p.Controls.script.finish = p.Controls.script.attack = true; yield return 1; }
            Check("連打しても、お守りは1つ", Pro.Charms == 1 && !Book.Talking, $"{Pro.Charms}");
            foreach (var w in Walk(V(-1, 0, 19.4f), V(5.5f, 0, 24.6f), V(11.6f, 0, 26.4f), V(12.6f, 0, 29.6f), V(13, 0, 33.6f))) yield return w;
            Check("狭い道では、縦に並ぶ", !Pro.sister.Abreast && Away(Pro.sister.transform.position, P) < 2.4f, $"{Away(Pro.sister.transform.position, P):F1}m");
            Shot("pro_narrow");
            foreach (var w in Walk(V(11.6f, 0, 26.4f), V(5.5f, 0, 24.6f), V(-1, 0, 19.4f))) yield return w;
        }
        foreach (var w in Walk(V(-6.5f, 0, 15.6f), V(-10.6f, 0, 15.6f))) yield return w;
        foreach (var w in Hear("pro_gate", direct)) yield return w;
        if (direct) { foreach (var w in Walk(V(-4, 0, 14))) yield return w; yield return 60; Check("別れの前に離れても、ひわは鳥居で待つ", Away(Pro.sister.transform.position, Pro.village.World(Farewell.Sister)) < .8f, ""); }
        foreach (var w in Walk(V(-11, 0, 16.2f), V(-11, 0, 23), V(-11, 0, 25.8f))) yield return w;
        foreach (var w in Hear("pro_part", direct)) yield return w;
        yield return 40;
        Check("手を振る案内が出る", Pro.Now == Prologue.Step.Wave && duel.hud.PromptAt.HasValue, $"{Pro.Now}");
        Shot("pro_farewell");
        if (direct) foreach (var w in Walk(V(-13, 0, 28), V(-14.6f, 0, 31))) yield return w;
        else p.Controls.script.wave = true;
        yield return 70;
        if (!direct) { Shot("pro_wave"); Check("つぐみが手を振ると、ひわも振る", p.State == PlayerAnimation.Wave && Pro.sister.Waving, p.State); }
        for (int i = 0; i < 200 && !Book.Talking; i++) yield return 1;
        foreach (var w in Hear("pro_bye")) yield return w;
        Check("手を振っても振らなくても、先へ進める", Pro.Waved && Pro.Now == Prologue.Step.Mirror, $"{Pro.Now}");
        if (direct) { foreach (var w in Walk(V(-13, 0, 28), V(-11, 0, 25), V(-11, 0, 17.4f))) yield return w; yield return 60; Check("戻っても、ひわはそこにいて、別れは繰り返さない", Pro.sister.isActiveAndEnabled && !Book.Talking && Pro.Now == Prologue.Step.Mirror, $"{Pro.Now}"); foreach (var w in Walk(V(-11, 0, 25.6f))) yield return w; }
        foreach (var w in Walk(V(-13, 0, 28), V(-17, 0, 36))) yield return w;
        Shot("pro_shrine");
        foreach (var w in Walk(Pro.village["mirror"])) yield return w;
        Check("ひわは、石段を上がってこない", Away(Pro.sister.transform.position, Pro.village.World(Farewell.Sister)) < .8f, "");
        yield return 20;
        Check("鏡の案内が出る", duel.hud.PromptAt.HasValue, $"{P - Pro.village.transform.position}");
        Shot("pro_mirror");
        for (int i = 0; i < 6; i++) { p.Controls.script.finish = true; yield return 1; }
        foreach (var w in Hear("pro_mirror", direct)) yield return w;
        yield return 75;
        Check("鏡に触れて、鏡渡りが始まる", Pro.Now == Prologue.Step.Cross && p.State == PlayerAnimation.Reach, $"{Pro.Now} {p.State}");
        Shot("pro_touch");
        yield return 70;
        Shot("pro_ripple");
        yield return 45;
        Shot("pro_ripple2");
        for (int i = 0; i < 300 && !Book.Talking; i++) yield return 1;
        Check("第一章の出発点に立つ", Pro.Finished && !Pro.Running && (P - home).magnitude < .4f, $"{P}");
        Check("夜の光・庭・服・刀が戻る", !Pro.village.Shown && RenderSettings.skybox == sky && world.moon.transform.rotation == moon && world.moon.intensity == glow && world.Place == null && garden.enabled && wear.worn == worn
            && wear.Now.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m && !m.name.StartsWith("kimono"))) && p.Combat.Sword.saya.GetComponentsInChildren<Renderer>(true).All(r => r.enabled), $"{RenderSettings.skybox.name} 服 {wear.worn}");
        foreach (var w in Read("wake")) yield return w;
        yield return 100;
        Shot("pro_ch1");
        Check("戦いの操作が戻る", !p.Controls.Peaceful && Pro.atori.Now == Atori.Mode.Follow && duel.hud.Fade == 0 && !duel.hud.PromptAt.HasValue, "");
        Debug.Log($"SAKURA 並んで歩いた割合 {100f * abreast / Mathf.Max(1, walked):F0}%  離れた最大 {worst:F1}m  追いつかせた回数 {Pro.sister.Recovered}");
        p.Controls.script.attack = true;
        yield return 30;
        Check("第一章では刀を抜ける", p.Combat.Armed, Now);
        foreach (var w in Meeting()) yield return w;
        foreach (var w in Pass("meet")) yield return w;
        Herd.Settle();
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        for (int i = 0; i < 300 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("koyo")) yield return w;
        Check("そのまま小妖戦へ進む", duel.Now == Duel.Phase.Skirmish, $"{duel.Now}");
        yield return 60;
        Shot("pro_fight");
    }
}
