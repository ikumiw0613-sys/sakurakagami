// 第一章の自動テスト。(PlayCombat.Run -story) 目覚めから結びまで、すべての会話を1行ずつ読んで通す。-shots で全行を撮影
// (PlayCombat.Run -story -skip) 会話も見せ場もすべて飛ばし、途中で負け、もう一戦までして、進めなくならないことを見る
using System.Collections.Generic; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static Story Book => duel.story;

    // 場面を最後まで送る。送るたびに、体力が減らず、敵が動かず、視点が画面の外を向かないことを見る
    static IEnumerable<int> Read(string scene)
    {
        var lines = Book.script.lines.Where(l => l.scene == scene).ToArray();
        Check(scene + " が始まる", Book.Talking && Book.Scene == scene && Book.Index == 0, $"{Book.Talking} {Book.Scene}");
        Check(scene + " では刀を納めている", !p.Combat.Armed && !p.Combat.Sword.InHand, $"{p.Combat.Armed}");
        float hp = Hp;
        var at = p.transform.position;
        bool ok = true;
        for (int i = 0; i < lines.Length; i++)
        {
            ok &= Book.Index == i;
            p.Controls.script.move = Vector2.up;   // 会話中の操作は効かない
            p.Controls.script.attack = true;
            int n = scene == "wake" && i == 0 ? 200 : Mathf.Max(Has("-shots") ? 90 : 40, lines[i].letters * 60 / 24 + 16);
            yield return n / 2;
            Shot($"story_{scene}{i}a");
            yield return n / 2;
            Shot($"story_{scene}{i}b");
            ok &= !p.Action && Book.Talking;
            Book.Press = true;
            yield return 3;
        }
        p.Controls.script.move = Vector2.zero;
        var off = p.transform.position - at;
        off.y = 0;
        Check(scene + " を最後まで送れる", ok && !Book.Talking && Book.water.mask == mirrorMask && !Book.twin.gameObject.activeSelf, $"{ok} 会話中 {Book.Talking}");
        Check(scene + " のあいだ動かず、傷つかない", (off.magnitude < .3f || scene == "fall" || scene == "thanks" && Away(P, People.shore) < .3f) && Hp >= hp, $"{off.magnitude:F2}m 体力 {hp}→{Hp}");
    }
    static int mirrorMask;

    static Seal Rope => duel.seal;
    static Folk People => duel.folk;
    static bool Asleep => !People.mame.EyesOpen && People.others.All(k => !k.EyesOpen);

    // 会話を、読まずに飛ばす
    static IEnumerable<int> Pass(string scene, int wait = 700)
    {
        for (int i = 0; i < wait && !Book.Talking; i++) yield return 1;
        Check(scene + " が始まる", Book.Talking && Book.Scene == scene, $"{Book.Talking} {Book.Scene} {duel.Now}");
        yield return 5;
        Book.PressSkip = true;
        yield return 3;
        Check(scene + " を飛ばせる", !Book.Talking || Book.Scene != scene, "");
    }

    // E を押して、そばの者と話す
    static IEnumerable<int> Ask(string scene, Vector3 at)
    {
        p.Motor.Warp(at + Vector3.up * .05f);
        yield return 12;
        Check(scene + " の案内が出る", duel.hud.PromptAt.HasValue, $"{P}");
        p.Controls.script.finish = true;
        yield return 3;
        foreach (var w in Read(scene)) yield return w;
    }
    static Vector3 Before(Kodama k, float far = 1.4f) { var d = People.stand - k.transform.position; d.y = 0; return k.transform.position + d.normalized * far; }

    static IEnumerable<int> Meeting()
    {
        // 先に見張りのそばへ行っても、戦いは始まらない
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        yield return 120;
        Check("出会う前は、見張りも妖狐も現れない", duel.Now == Duel.Phase.Quiet && !Herd.Fighting && fox.Hidden && !Book.Talking, $"{duel.Now}");
        Check("桜は閉じ、仲間は眠っている", Rope.Closed && Asleep, $"{Rope.Closed} {Asleep}");
        foreach (var w in Go(People.mino.transform.position, .5f, 900)) yield return w;
    }

    static IEnumerator<int> Tale()
    {
        yield return 10;
        Find();
        mirrorMask = Book.water.mask;
        yield return 5;
        foreach (var w in Read("wake")) yield return w;
        yield return 80;
        Shot("story_chapter");
        yield return 60;
        Shot("story_voice");
        foreach (var w in Meeting()) yield return w;
        foreach (var w in Read("meet")) yield return w;
        yield return 60;
        Shot("story_met");
        foreach (var w in Ask("see_mame", Before(People.mame, 1.2f))) yield return w;
        foreach (var w in Ask("talk_mino", Before(People.mino))) yield return w;
        foreach (var w in Ask("talk_uro", Before(People.uro))) yield return w;
        foreach (var w in Ask("see_rope", People.tree + new Vector3(.4f, 0, 2.4f))) yield return w;
        Check("同じ話は、2度出ない", !duel.hud.PromptAt.HasValue, "");

        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        for (int i = 0; i < 200 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("koyo")) yield return w;
        Check("話のあと、小妖戦になる", duel.Now == Duel.Phase.Skirmish && Herd.Left == 3 && p.Combat.Locked, $"{duel.Now} {Herd.Left}");
        yield return 40;
        Shot("story_tip0");
        Check("狙いの切り替えの案内が出る", !Book.Talking && !Book.Pending("tip_lock"), "");
        yield return 320;   // 案内は1つずつ
        p.Combat.Mirror.Leave(p.transform.position, p.transform.rotation);
        yield return 40;
        Shot("story_tip1");
        Check("鏡影の案内は、動きを止めない", !Book.Talking && !Book.Pending("tip_mirror"), $"{Book.Talking}");
        yield return 320;
        p.Combat.Gain(5);
        yield return 40;
        Shot("story_tip2");
        Check("奥義の案内が出る", !Book.Pending("tip_ougi"), "");
        foreach (var k in Herd.members) k.TakeDamage(new Damage { amount = 999, source = p.gameObject });
        for (int i = 0; i < 700 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("fox")) yield return w;
        for (int i = 0; i < 30 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        Check("話のあと、妖狐戦になる", duel.Now == Duel.Phase.Fight && fox.Fighting && Hp == 100, $"{duel.Now} {fox.Now}");
        for (int i = 0; i < 400 && !fox.Lockable; i++) yield return 1;
        yield return 60;
        p.Combat.Protect(30);
        p.Combat.Draw();
        fox.TakeDamage(new Damage { amount = fox.maxHealth * .6f, source = p.gameObject });
        for (int i = 0; i < 500 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("unmask")) yield return w;
        yield return 60;
        Check("話のあと、第二形態が動き出す", fox.Second && fox.Now != FoxBoss.Act.Unmask && fox.Fighting, $"{fox.Now}");

        // 負けてやり直しても、同じ話は繰り返さない
        for (int i = 0; i < 900 && !fox.Lockable; i++) yield return 1;
        p.Combat.Revive();
        for (int i = 0; i < 2000 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 0) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = fox.gameObject }); yield return 1; }
        yield return 110;
        duel.Again();
        for (int i = 0; i < 200 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        Check("やり直しでは話を繰り返さない", duel.Now == Duel.Phase.Fight && !Book.Talking && !Book.Pending("fox"), $"{duel.Now}");
        for (int i = 0; i < 400 && !fox.Lockable; i++) yield return 1;
        p.Combat.Protect(60);
        fox.TakeDamage(new Damage { amount = fox.maxHealth * .6f, source = p.gameObject });
        for (int i = 0; i < 900 && !(fox.Second && fox.Lockable); i++) yield return 1;
        Check("2度目は止まらずに第二形態へ進む", fox.Second && !Book.Talking, $"{fox.Now}");
        p.Combat.Draw();
        yield return 2;
        fox.TakeDamage(new Damage { amount = 9999, source = p.gameObject });
        for (int i = 0; i < 600 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("fall")) yield return w;
        yield return 5;
        Check("妖狐が消えはじめ、見せ場になる", duel.bloom.Running && Rope.Closed && !Rope.Opening, $"{duel.bloom.Running}");
        float hp = Hp;
        for (int i = 0; i < 1500 && duel.bloom.Running; i++)
        {
            p.Controls.script.move = Vector2.up;
            p.Controls.script.attack = true;
            if (i % 45 == 20) Shot($"story_bloom{i / 45:00}");
            yield return 1;
        }
        p.Controls.script.move = Vector2.zero;
        Check("封が解け、花がひらき、みんなが起きる", fox.Hidden && (Rope.Opening || !Rope.Closed) && People.mame.EyesOpen && People.others.All(k => k.EyesOpen), $"{fox.Hidden} {Rope.Closed} {People.mame.EyesOpen}");
        Check("見せ場のあいだ操作は効かず、傷つかない", !p.Combat.Armed && Hp >= hp && Away(P, People.stand) < .5f, $"{P}");
        for (int i = 0; i < 60 && !Book.Talking; i++) yield return 1;
        foreach (var w in Read("thanks")) yield return w;
        yield return 80;
        Shot("story_fin");
        Check("結びのあとも、勝った場面のまま", duel.Now == Duel.Phase.Won && !Rope.Closed, $"{duel.Now}");
        foreach (var w in Ask("after_mame", Before(People.mame, 1.2f))) yield return w;
        foreach (var w in Ask("after_mino", Before(People.mino))) yield return w;
        foreach (var w in Ask("after_uro", Before(People.uro))) yield return w;
        p.Motor.Warp(new Vector3(-2, .05f, -7));
        p.View.yaw = 10;
        yield return 90;
        Shot("story_after");
    }

    static IEnumerator<int> Hurry()
    {
        yield return 10;
        Find();
        mirrorMask = Book.water.mask;
        foreach (var w in Pass("wake")) yield return w;
        foreach (var w in Meeting()) yield return w;
        foreach (var w in Pass("meet")) yield return w;
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        foreach (var w in Pass("koyo")) yield return w;
        // 見張りに負けて、やり直す
        for (int i = 0; i < 900 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 30) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = Herd.gameObject }); yield return 1; }
        yield return 110;
        duel.Again();
        for (int i = 0; i < 200 && duel.Now != Duel.Phase.Skirmish; i++) yield return 1;
        Check("見張りに負けても、出会いからにはならない", duel.Now == Duel.Phase.Skirmish && !Book.Pending("meet") && Rope.Closed, $"{duel.Now}");
        yield return 120;
        p.Combat.Protect(30);
        foreach (var k in Herd.members) k.TakeDamage(new Damage { amount = 999, source = p.gameObject });
        foreach (var w in Pass("fox")) yield return w;
        for (int round = 0; round < 2; round++)
        {
            string at = round == 0 ? "" : "もう一戦: ";
            for (int i = 0; i < 900 && !(duel.Now == Duel.Phase.Fight && fox.Lockable); i++) yield return 1;
            Check(at + "桜は閉じている", duel.Now == Duel.Phase.Fight && Rope.Closed && !Rope.Opening && Asleep && !fox.Hidden && fox.skin.sharedMaterials.All(m => !m.name.StartsWith("spirit")) && fox.GetComponents<Collider>().All(c => c.enabled), $"{duel.Now} {Rope.Closed} {Asleep}");
            if (round == 1)
            {
                // もう一戦で負けても、やり直せる
                p.Combat.Revive();
                for (int i = 0; i < 1200 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 30) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = fox.gameObject }); yield return 1; }
                yield return 110;
                duel.Again();
                for (int i = 0; i < 600 && !(duel.Now == Duel.Phase.Fight && fox.Lockable); i++) yield return 1;
                Check(at + "負けてもやり直せる", duel.Now == Duel.Phase.Fight && Rope.Closed, $"{duel.Now}");
            }
            p.Combat.Protect(60);
            fox.TakeDamage(new Damage { amount = fox.maxHealth * .6f, source = p.gameObject });
            if (round == 0) foreach (var w in Pass("unmask")) yield return w;
            for (int i = 0; i < 900 && !(fox.Second && fox.Lockable); i++) yield return 1;
            fox.TakeDamage(new Damage { amount = 9999, source = p.gameObject });
            if (round == 0)
            {
                foreach (var w in Pass("fall")) yield return w;
                yield return 30;
                Check("見せ場が始まる", duel.bloom.Running, "");
                duel.bloom.Skip();
                foreach (var w in Pass("thanks", 60)) yield return w;
                Check("飛ばしても、花がひらき、みんなが起きている", !Rope.Closed && fox.Hidden && Away(P, People.stand) < .5f && !duel.bloom.Running, $"{Rope.Closed} {fox.Hidden} {P}");
                yield return 40;
                Check("飛ばしたあと、仲間は目を開けている", !Asleep && People.mame.EyesOpen, "");
                p.Controls.script.move = Vector2.up;
                var was = P;
                yield return 40;
                p.Controls.script.move = Vector2.zero;
                Check("操作が戻る", Away(was, P) > .3f && !duel.hud.Hidden, $"{Away(was, P):F2}m");
                duel.Rematch();
                yield return 60;
            }
            else
            {
                for (int i = 0; i < 1500 && !duel.bloom.Finished; i++) { Check(at + "カメラを取らない", !duel.bloom.Running && !Book.Talking, ""); yield return 30; }
                Check(at + "勝つと、また花がひらく", fox.Hidden && People.mame.EyesOpen && duel.Now == Duel.Phase.Won, $"{fox.Hidden}");
            }
        }
    }
}
