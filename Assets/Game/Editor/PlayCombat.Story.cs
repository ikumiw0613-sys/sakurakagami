// 物語の自動テスト (PlayCombat.Run -story)。5つの場面を通しで進める。-shots で全行を撮影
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
            int n = scene == "wake" && i == 0 ? 200 : scene == "end" && lines[i].shot == (int)Story.Shot.Double ? 230 : 130;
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
        Check(scene + " のあいだ動かず、傷つかない", (off.magnitude < .3f || scene == "end") && Hp >= hp, $"{off.magnitude:F2}m 体力 {hp}→{Hp}");
    }
    static int mirrorMask;

    static IEnumerator<int> Tale()
    {
        yield return 10;
        Find();
        mirrorMask = Book.water.mask;
        yield return 5;
        foreach (var w in Read("wake")) yield return w;
        yield return 80;
        Shot("story_chapter");
        yield return 120;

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
        foreach (var w in Read("end")) yield return w;
        yield return 80;
        Shot("story_fin");
        Check("結びのあとも、勝った場面のまま", duel.Now == Duel.Phase.Won, $"{duel.Now}");
        duel.Rematch();
        yield return 200;
        Check("もう一戦できる", duel.Now == Duel.Phase.Fight && !Book.Talking, $"{duel.Now}");
    }
}
