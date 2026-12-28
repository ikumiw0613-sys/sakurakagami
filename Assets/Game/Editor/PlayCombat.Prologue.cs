// 序章の自動テスト (PlayCombat.Run -prologue)。上の広場から水へ沈むまで、歩いて通す。-direct なら羽根を拾わずに進む。-shots で撮影
using System.Collections.Generic; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static Prologue Pro => duel.prologue;

    // その場所へ歩く。着かなければ limit フレームで諦める
    static IEnumerable<int> Go(Vector3 to, float near, int limit = 1500)
    {
        for (int i = 0; i < limit; i++)
        {
            var d = to - P;
            d.y = 0;
            if (d.magnitude < near || Book.Talking) break;
            p.View.yaw = Quaternion.LookRotation(d).eulerAngles.y;
            p.Controls.script.move = Vector2.up;
            yield return 1;
        }
        p.Controls.script.move = Vector2.zero;
        yield return 10;
    }

    static IEnumerable<int> Touch(string scene)
    {
        yield return 2;
        Check(scene + " の前で、案内が出る", duel.hud.PromptAt.HasValue, $"{P}");
        Shot("pro_prompt_" + scene);
        p.Controls.script.finish = true;
        yield return 3;
        foreach (var w in Read(scene)) yield return w;
    }

    static IEnumerator<int> Opening()
    {
        bool direct = Has("-direct");
        yield return 10;
        var world = Object.FindFirstObjectByType<SakuraWorld>();
        var garden = Object.FindFirstObjectByType<Garden>();
        Vector3 home = Object.FindFirstObjectByType<PlayerController>().transform.position;
        var sky = RenderSettings.skybox;
        var moon = world.moon.transform.rotation;
        float glow = world.moon.intensity;
        Find();
        mirrorMask = Book.water.mask;
        yield return 5;
        Check("序章から始まる", Pro.Running && world.Evening && fox.Hidden && !garden.enabled && P.y > 16, $"{Pro.Now} {P}");
        foreach (var w in Read("pro_open")) yield return w;
        yield return 90;
        Shot("pro_title");
        yield return 150;
        Shot("pro_top");
        // 刀も瞬歩も出ない
        p.Controls.script.attack = p.Controls.script.step = p.Controls.script.flip = true;
        yield return 30;
        Check("序章では刀を抜かない", !p.Combat.Armed && !p.Action, Now);

        // 見えない壁: 石段のほかからは降りられない
        p.Motor.Warp(new Vector3(8, 16.7f, 66));
        foreach (var w in Go(new Vector3(8, 0, 55), .5f, 240)) yield return w;
        Check("上の広場から、石段のほかへ降りられない", P.z > 63.5f && P.y > 15, $"{P}");
        p.Motor.Warp(Pro.begin);
        yield return 10;
        if (!direct)
            foreach (var f in Pro.feathers)
            {
                foreach (var w in Go(f.at.position, 1.2f)) yield return w;
                foreach (var w in Touch(f.scene)) yield return w;
                Check(f.scene + " の羽根は消える", f.found && !f.at.gameObject.activeSelf, "");
            }
        foreach (var w in Go(Pro.stone.position + new Vector3(-.8f, 0, 1.2f), .5f, 2400)) yield return w;
        Shot("pro_stone");
        foreach (var w in Touch("pro_atori")) yield return w;
        Check("アトリが放たれる", Pro.Now == Prologue.Step.Lead && !Pro.atori.Tangled && Pro.feathers.All(f => !f.at.gameObject.activeSelf), $"{Pro.Now}");
        yield return 25;
        Shot("pro_fly");
        for (int i = 0; i < 600 && !Pro.atori.Arrived; i++) yield return 1;
        Check("アトリが水辺に着く", Pro.atori.Arrived && (Pro.atori.transform.position - Pro.lookFrom).magnitude < .1f, $"{Pro.atori.transform.position}");
        foreach (var w in Go(new Vector3(-4, 0, 34), .6f)) yield return w;
        Shot("pro_down");
        foreach (var w in Go(new Vector3(-6.5f, 0, 27), .6f)) yield return w;
        foreach (var w in Go(new Vector3(-16, 0, 27), .6f, 150)) yield return w;
        Check("水辺の外へは出られない", P.x > -8.4f, $"{P}");
        p.View.yaw = 170;
        yield return 40;
        Shot("pro_shore");
        Check("青い火は、水の中にだけある", Pro.fires.All(f => f.enabled && f.gameObject.layer == Layers.MirrorOnly), "");
        foreach (var w in Go(direct ? new Vector3(-7.7f, 0, 22) : Pro.brink, .3f, 400)) yield return w;   // -direct では端を歩く
        foreach (var w in Read("pro_water")) yield return w;
        yield return 45;
        Shot("pro_sink");
        Check("水に沈んでいく", Pro.Now == Prologue.Step.Sink && P.y < -.1f, $"{Pro.Now} {P}");
        for (int i = 0; i < 300 && !Book.Talking; i++) yield return 1;
        Check("第一章の出発点に立つ", Pro.Finished && !Pro.Running && (P - home).magnitude < .4f, $"{P}");
        Check("夜の光へ戻る", !world.Evening && RenderSettings.skybox == sky && world.moon.transform.rotation == moon && world.moon.intensity == glow && garden.enabled && Pro.fires.All(f => f.enabled && f.gameObject.layer != Layers.MirrorOnly) && !Pro.walls.activeSelf, $"{RenderSettings.skybox}");
        foreach (var w in Read("wake")) yield return w;
        yield return 100;
        Shot("pro_ch1");
        Check("戦いの操作が戻る", !p.Controls.Peaceful && Pro.atori.Now == Atori.Mode.Follow && duel.hud.Fade == 0, "");
        p.Controls.script.attack = true;
        yield return 30;
        Check("第一章では刀を抜ける", p.Combat.Armed, Now);
        Herd.Settle();
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        for (int i = 0; i < 300 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("koyo")) yield return w;
        Check("そのまま小妖戦へ進む", duel.Now == Duel.Phase.Skirmish, $"{duel.Now}");
        yield return 60;
        Shot("pro_fight");
    }
}
