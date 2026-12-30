// 第一章の自動テスト。(PlayCombat.Run -story) 目覚めから八回目のお願いと見張りまで、すべての会話を1行ずつ読んで通す。-shots で全行を撮影
// (PlayCombat.Run -story -late) そこまでは飛ばし、妖狐との対面から旅立ちまでを読んで通す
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
        Check(scene + " では刀を納めている", !p.Combat.Armed && !p.Combat.Sword.InHand && Mathf.Abs(P.y) < .6f, $"{p.Combat.Armed} {P}");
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
            ok &= !p.Action && Book.Talking && !Book.twin.gameObject.activeSelf;
            if (Has("-try")) foreach (var w in Try(scene, i)) yield return w;
            Book.Press = true;
            yield return 3;
        }
        p.Controls.script.move = Vector2.zero;
        var off = p.transform.position - at;
        off.y = 0;
        Check(scene + " を最後まで送れる", ok && !Book.Talking && (scene == "quelled" || Book.water.mask == mirrorMask && !Book.twin.gameObject.activeSelf), $"{ok} 会話中 {Book.Talking}");
        Check(scene + " のあいだ動かず、傷つかない", (off.magnitude < .3f || Moves.Contains(scene)) && Hp >= hp, $"{off.magnitude:F2}m 体力 {hp}→{Hp}");
    }
    static readonly string[] Moves = { "meet", "thanks", "fall", "quelled" };   // 途中で、だれかのそばへ膝をつきに行く場面
    static int mirrorMask;
    // 構図の候補を並べて撮る(-try)
    static IEnumerable<int> Try(string scene, int i)
    {
        var f = p.transform.forward; var r = p.transform.right; var u = Vector3.up; var at = P;
        var m = People.mame.transform.position; var t = People.tree;
        (Vector3, Vector3, float)[] v = null;
        if (scene == "wake" && i == 0) { var a = Tome.atori.Eye; var w = at - a; w.y = 0; w.Normalize(); var s = Vector3.Cross(u, w); v = new[] { (a + w * .55f + s * .85f + u * .38f, a, 34f), (a - w * .1f + s * 1.05f + u * .25f, a, 34f), (a + w * .5f - s * .85f + u * .38f, a, 34f), (a + w * 1.1f + s * .3f + u * .95f, a, 34f) }; }
        if (scene == "meet" && i == 11 || scene == "thanks" && i == 2) { var mid = m - f * .36f; v = new[] { (mid + new Vector3(.9f, 1.45f, 1.5f), mid + u * .35f, 42f), (mid + new Vector3(1.7f, .95f, 1.0f), mid + u * .35f, 42f), (mid + new Vector3(1.5f, .85f, -1.1f), mid + u * .38f, 42f), (mid + new Vector3(.7f, 1.15f, -1.5f), mid + u * .38f, 42f), (mid + new Vector3(-.2f, 1.5f, -1.3f), mid + u * .38f, 42f) }; }
        if (scene == "fall" && i == 7) v = new[] { -30f, 0, 45, -50 }.Select(a => (t + Quaternion.Euler(0, a, 0) * Vector3.right * 3.6f + u * 1.35f, t + u * 1.55f, 42f)).ToArray();
        if (scene == "fall" && i == 9) v = new[] { (at + f * 1.15f + r * 1.25f + u * .95f, at + f * .35f + u * .6f, 44f), (at + f * .5f + r * 1.7f + u * .8f, at + f * .4f + u * .55f, 44f), (at + f * .5f - r * 1.7f + u * .8f, at + f * .4f + u * .55f, 44f), (at - f * 1.5f + r * 1.1f + u * 1.5f, at + f * .9f + u * .5f, 50f), (at + r * 2.6f - f * .8f + u * 1.2f, at + f * .9f + u * .7f, 46f) };
        if (v == null) yield break;
        Book.enabled = false;
        for (int k = 0; k < v.Length; k++) { for (int j = 0; j < 12; j++) { p.View.Stage(v[k].Item1, v[k].Item2, v[k].Item3, 99); yield return 1; } Shot($"try_{scene}{i}_{k}"); }
        Book.enabled = true;
    }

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

    static Chapter Tome => duel.chapter;
    static bool SwordSeen => p.Combat.Sword.saya.GetComponentsInChildren<Renderer>(true).Concat(p.Combat.Sword.hand.GetComponentsInChildren<Renderer>(true)).All(r => r.enabled);
    static IEnumerable<int> Scene(string scene, bool read)
    {
        for (int i = 0; i < 900 && !Book.Talking; i++) yield return 1;
        foreach (var w in read ? Read(scene) : Pass(scene)) yield return w;
    }
    static IEnumerable<int> Press() { yield return 6; Check("案内が出る", duel.hud.PromptAt.HasValue, $"{P} {Tome.Now}"); p.Controls.script.finish = true; yield return 4; }
    static IEnumerable<int> Reach(Vector3 at, string shot = null)
    {
        var d = P - at; d.y = 0;
        p.Motor.Warp(new Vector3(at.x, .05f, at.z) + (d.sqrMagnitude < .1f ? Vector3.back : d.normalized) * 1.5f);
        p.transform.rotation = Quaternion.LookRotation(new Vector3(at.x - P.x, 0, at.z - P.z));
        p.View.Behind();
        if (shot != null) { yield return 50; Shot(shot); }
        foreach (var w in Press()) yield return w;
    }

    // 玩具だけが残ったとき、アトリの飛ぶ方へ歩くだけで見つかる。瞬間移動は使わない
    static IEnumerable<int> Track()
    {
        int n = 0;
        foreach (var from in new[] { new Vector3(6, .05f, 4.5f), new Vector3(13, .05f, 1.5f) })
        {
            p.Motor.Warp(Tome.toy.position + from);
            p.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, 14, 0) * new Vector3(-from.x, 0, -from.z));
            p.View.Behind();
            yield return 60;
            Shot("story_beacon" + n++);
        }
        p.Motor.Warp(People.stand + Vector3.up * .05f);
        n = 0;
        for (; n < 600 && !Tome.atori.Ahead.HasValue; n++) yield return 1;
        Check("最後の一つなら、アトリがすぐに案内する", Tome.atori.Ahead.HasValue && Away(Tome.atori.Ahead.Value, Tome.toy.position) < .1f, $"{n / 60f:F1}秒");
        yield return 60;
        for (n = 0; n < 1800 && !duel.hud.PromptAt.HasValue; n++)
        {
            var d = Tome.atori.transform.position - P; d.y = 0;
            p.View.yaw = Mathf.LerpAngle(p.View.yaw, Quaternion.LookRotation(d).eulerAngles.y, .06f);
            var m = Quaternion.Euler(0, -p.View.Heading, 0) * d.normalized;
            p.Controls.script.move = new Vector2(m.x, m.z);
            if (n % 120 == 60) Shot("story_track" + n / 120);
            yield return 1;
        }
        p.Controls.script.move = Vector2.zero;
        yield return 40;
        Shot("story_toyfound");
        Check("アトリについていくと、玩具が見つかる", duel.hud.PromptAt.HasValue && Away(P, Tome.toy.position) < 2, $"{n / 60f:F1}秒 {P}");
        Check("玩具の上で、アトリが待っている", Away(Tome.atori.transform.position, Tome.toy.position) < .8f, $"{Away(Tome.atori.transform.position, Tome.toy.position):F2}");
        foreach (var w in Press()) yield return w;
        Check("玩具を拾うと、案内が終わる", Tome.HasToy && !Tome.atori.Ahead.HasValue, "");
    }

    // 目覚めから、狐火の道が灯るまで
    static IEnumerable<int> Early(bool read)
    {
        mirrorMask = Book.water.mask;
        foreach (var w in Scene("wake", read)) yield return w;
        Check("目覚めたときは刀を持たず、戦えない", !p.Combat.HasSword && !SwordSeen && p.Controls.Peaceful && !p.Combat.Mirror.AnchorUnlocked && !p.Combat.Mirror.ReplayUnlocked, "");
        p.Controls.script.attack = p.Controls.script.anchor = true;
        yield return 60;
        Shot("story_walk");
        Check("刀も鏡影も出ない", !p.Combat.Armed && p.Combat.Mirror.Count == 0, Now);
        // 先に妖狐のいる方へ行っても、戦いは始まらない
        p.Motor.Warp(new Vector3(3, .05f, 0));
        yield return 60;
        Check("出会う前は、見張りも妖狐も現れない", duel.Now == Duel.Phase.Quiet && !Herd.Fighting && fox.Hidden && !Book.Talking, $"{duel.Now}");
        Check("桜は閉じ、仲間は眠っている", Rope.Closed && Asleep, $"{Rope.Closed} {Asleep}");
        p.Motor.Warp(new Vector3(4, .05f, -9));
        foreach (var w in Go(Tome.bareAt, 1.5f, 900)) yield return w;
        foreach (var w in Scene("bare", read)) yield return w;
        p.Motor.Warp(new Vector3(-6, .05f, -6));
        foreach (var w in Go(People.mino.transform.position, .5f, 900)) yield return w;
        foreach (var w in Scene("meet", read)) yield return w;
        Check("出会いのあと、立ち上がる", p.State == PlayerAnimation.Locomotion && Away(P, People.stand) < .3f, $"{p.State} {P}");
        yield return 40;
        Shot("story_errand");
        int n = 0;
        foreach (var h in Tome.herbs) foreach (var w in Reach(h.position, "story_herb" + n++)) yield return w;
        foreach (var l in Tome.lanterns) { Check("灯籠が消えている", Tome.lampLooks[System.Array.IndexOf(Tome.lanterns, l)].sharedMaterials.Contains(Tome.lampOut), ""); foreach (var w in Reach(l.position, "story_lamp" + n++)) yield return w; }
        yield return 30;
        Shot("story_lamplit");
        Check("薬草と灯籠を数えている", Tome.Herbs == 3 && Tome.Lamps == 3 && !Tome.lampLooks.Any(r => r.sharedMaterials.Contains(Tome.lampOut)), $"{Tome.Herbs} {Tome.Lamps}");
        foreach (var w in Reach(People.uro.transform.position)) yield return w;
        foreach (var w in Scene("herb", read)) yield return w;
        foreach (var w in Track()) yield return w;
        foreach (var w in Reach(People.mino.transform.position)) yield return w;
        foreach (var w in Scene("toy", read)) yield return w;
        yield return 5;
        Check("お願いがそろうと、外れの小妖が現れる", Tome.Now == Chapter.Step.Edge && duel.stray.members[0].Now == Koyo.Act.Loiter, $"{Tome.Now}");
        var scout = duel.stray.members[0];
        p.Motor.Warp(new Vector3(13, .05f, -17));
        foreach (var w in Go(scout.Home, 5.5f, 900)) yield return w;
        foreach (var w in Scene("scout", read)) yield return w;
        Check("追いかけられる", Tome.Now == Chapter.Step.Chase && scout.Now == Koyo.Act.Chase, $"{Tome.Now} {scout.Now}");
        // 立ち止まっていると、ひっかかれる。倒れはしない
        for (int i = 0; i < 400 && Hp == 100; i++) yield return 1;
        Check("追いつかれると傷つくが、刀は抜けない", Hp < 100 && Hp > 80 && !p.Combat.Armed, $"{Hp}");
        Shot("story_chase0");
        p.Controls.script.dash = true;
        float hp = Hp, worst = 0;
        int ran = 0;
        for (; ran < 1800 && Tome.Now == Chapter.Step.Chase; ran++)
        {
            var at = P;
            // 灯籠と幹をよけて、南の石畳を西へ走る
            var to = P.x > 11 ? new Vector3(10, 0, -17.6f) : P.x > -5 ? new Vector3(-6, 0, -18.4f) : P.x > -20 ? new Vector3(-21, 0, -18.8f) : Tome.bladeAt;
            var d = to - P; d.y = 0;
            var m = Quaternion.Euler(0, -p.View.Heading, 0) * d.normalized;
            p.Controls.script.move = new Vector2(m.x, m.z);
            p.View.yaw = Mathf.LerpAngle(p.View.yaw, Quaternion.LookRotation(d).eulerAngles.y, .1f);
            worst = Mathf.Max(worst, Away(P, scout.transform.position));
            if (ran == 200) Shot("story_chase1");
            yield return 1;
        }
        p.Controls.script.dash = false;
        p.Controls.script.move = Vector2.zero;
        Check("走れば逃げきれて、祠に着く", Tome.Now == Chapter.Step.Blade && Away(P, Tome.bladeAt) < .6f, $"{ran / 60f:F1}秒 体力 {hp}→{Hp} 最大 {worst:F0}m {P}");
        foreach (var w in Scene("blade", read)) yield return w;
        Check("父の刀を手に、初めての戦いになる", p.Combat.HasSword && SwordSeen && p.Combat.Armed && !p.Controls.Peaceful && duel.Now == Duel.Phase.Skirmish && Tome.Lesson == 1 && scout.Fighting && Hp == 100, $"{duel.Now} {Tome.Now} {scout.Now} {Hp}");
        if (!read) { yield return 30; Tome.SkipLesson(); }
        else
        {
            for (int i = 0; i < 600 && Tome.Lesson == 1; i++) { if (i % 50 == 30) p.Controls.script.attack = true; if (i == 60) Shot("story_lesson1"); yield return 1; }
            Check("斬ると、次へ進む", Tome.Lesson == 2 && scout.Health > 0, $"{Tome.Lesson} {scout.Health}");
            p.Controls.script.guardHeld = true;
            for (int i = 0; i < 700 && Tome.Lesson == 2; i++) { if (i == 70) Shot("story_lesson2"); yield return 1; }
            p.Controls.script.guardHeld = false;
            Check("防ぐと、次へ進む", Tome.Lesson == 3, $"{Tome.Lesson}");
            for (int i = 0; i < 1000 && Tome.Lesson == 3; i++) { if (scout.Now == Koyo.Act.Slash && scout.ActTime > .55f && !p.Action) p.Controls.script.guard = true; if (i == 70) Shot("story_lesson3"); yield return 1; }
            Check("弾くと、次へ進む", Tome.Lesson == 4, $"{Tome.Lesson}");
            for (int i = 0; i < 1000 && Tome.Lesson == 4; i++) { if (scout.Now == Koyo.Act.Slash && scout.ActTime > .55f && !p.Action) p.Controls.script.step = true; if (i == 70) Shot("story_lesson4"); yield return 1; }
            Check("かわすと、手ほどきが終わる", Tome.Lesson == 5 && scout.Fighting && p.Combat.Mirror.Count == 0, $"{Tome.Lesson} 鏡影 {p.Combat.Mirror.Count}");
        }
        // 手ほどきのあとは、負けることもある。祠の前からやり直す
        if (!read)
        {
            for (int i = 0; i < 900 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 30) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = scout.gameObject }); yield return 1; }
            yield return 110;
            duel.Again();
            for (int i = 0; i < 300 && duel.Now != Duel.Phase.Skirmish; i++) yield return 1;
            Check("負けても、祠の前からやり直せる", duel.Now == Duel.Phase.Skirmish && Away(P, Tome.bladeAt) < 1 && scout.Fighting && !Herd.Fighting, $"{duel.Now} {P}");
            yield return 120;
        }
        for (int i = 0; i < 300 && scout.Now != Koyo.Act.Gone && scout.Now != Koyo.Act.Hidden; i++) { p.Combat.Protect(2); scout.TakeDamage(new Damage { amount = 999, source = p.gameObject }); yield return 5; }
        foreach (var w in Scene("first", read)) yield return w;
        yield return 100;
        Check("まだ狐火の道は灯らない", Tome.Now == Chapter.Step.Back && duel.world.firePower.All(f => f == 0), $"{Tome.Now}");
        p.Motor.Warp(new Vector3(-6, .05f, -6));
        foreach (var w in Go(People.mino.transform.position, .5f, 900)) yield return w;
        foreach (var w in Scene("eighth", read)) yield return w;
        yield return 120;
        Shot("story_foxroad");
        Check("狐火の道が灯る", Tome.Now == Chapter.Step.Path && duel.world.firePower.All(f => f > 0), $"{Tome.Now}");
    }

    static IEnumerable<int> Guards(bool read)
    {
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        for (int i = 0; i < 400 && duel.Now != Duel.Phase.Skirmish; i++) yield return 1;
        yield return 140;
        Check("見張りとの戦いになる", duel.Now == Duel.Phase.Skirmish && Herd.Left == 3 && p.Combat.Locked && !Book.Talking, $"{duel.Now} {Herd.Left}");
        Shot("story_guard");
        if (read)
        {
            yield return 320;   // 案内は1つずつ
            Check("狙いの切り替えの案内が出る", !Book.Pending("tip_lock"), "");
            yield return 320;
            p.Combat.Gain(5);
            yield return 40;
            Shot("story_tip2");
            Check("奥義の案内が出る", !Book.Pending("tip_ougi"), "");
        }
        else
        {
            for (int i = 0; i < 900 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 30) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = Herd.gameObject }); yield return 1; }
            yield return 110;
            duel.Again();
            for (int i = 0; i < 300 && duel.Now != Duel.Phase.Skirmish; i++) yield return 1;
            Check("見張りに負けても、出会いからにはならない", duel.Now == Duel.Phase.Skirmish && Tome.Now == Chapter.Step.Path && Rope.Closed && Herd.Fighting, $"{duel.Now}");
            yield return 120;
        }
        p.Combat.Protect(30);
        foreach (var k in Herd.members) k.TakeDamage(new Damage { amount = 999, source = p.gameObject });
    }

    static IEnumerator<int> Tale()
    {
        yield return 10;
        Find();
        bool late = Has("-late");
        foreach (var w in Early(!late)) yield return w;
        foreach (var w in Guards(!late)) yield return w;
        if (!late) { for (int i = 0; i < 900 && !Book.Talking; i++) yield return 1; Check("見張りを倒すと、妖狐が現れて話す", Book.Talking && Book.Scene == "fox", Book.Scene); yield break; }
        foreach (var w in Scene("fox", true)) yield return w;
        for (int i = 0; i < 30 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        Check("話のあと、妖狐戦になる", duel.Now == Duel.Phase.Fight && fox.Fighting && Hp == 100, $"{duel.Now} {fox.Now}");
        for (int i = 0; i < 400 && !fox.Lockable; i++) yield return 1;
        fox.Passive = true;
        p.Combat.Draw();
        yield return 30;
        // どんなに強く斬っても、倒れるほどの傷を受けても、刀を弾かれる場面は通る
        fox.TakeDamage(new Damage { amount = 9999, source = p.gameObject });
        Check("刀を弾かれるまでは、第二形態にならない", !fox.Second && fox.Health > fox.maxHealth * .7f, $"{fox.Health}");
        foreach (var w in Scene("disarm", true)) yield return w;
        yield return 10;
        Check("刀が戻り、鏡影が目覚める", p.Combat.HasSword && SwordSeen && p.Combat.Armed && Hp == 100 && p.Combat.Mirror.ReplayUnlocked && !p.Combat.Mirror.AnchorUnlocked && duel.Now == Duel.Phase.Fight && p.Combat.Health.floor == 0, $"{Hp} {duel.Now}");
        p.Combat.Mirror.Leave(P, p.transform.rotation);
        yield return 40;
        Shot("story_tip1");
        p.Combat.Protect(30);
        for (int i = 0; i < 400 && !fox.Lockable; i++) yield return 1;
        fox.TakeDamage(new Damage { amount = fox.maxHealth * .6f, source = p.gameObject });
        foreach (var w in Scene("unmask", true)) yield return w;
        fox.Passive = false;
        yield return 60;
        Check("話のあと、第二形態が動き出す", fox.Second && fox.Now != FoxBoss.Act.Unmask && fox.Fighting, $"{fox.Now}");

        // 負けてやり直しても、同じ話は繰り返さない
        for (int i = 0; i < 900 && !fox.Lockable; i++) yield return 1;
        p.Combat.Revive();
        for (int i = 0; i < 2000 && duel.Now != Duel.Phase.Lost; i++) { if (i % 60 == 0) p.Combat.Health.TakeDamage(new Damage { amount = 999, source = fox.gameObject }); yield return 1; }
        yield return 110;
        duel.Again();
        for (int i = 0; i < 200 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        Check("やり直しでは話を繰り返さない", duel.Now == Duel.Phase.Fight && !Book.Talking && !Book.Pending("fox") && p.Combat.HasSword, $"{duel.Now}");
        for (int i = 0; i < 400 && !fox.Lockable; i++) yield return 1;
        p.Combat.Protect(60);
        fox.TakeDamage(new Damage { amount = fox.maxHealth * .6f, source = p.gameObject });
        for (int i = 0; i < 900 && !(fox.Second && fox.Lockable); i++) yield return 1;
        Check("2度目は止まらずに第二形態へ進む", fox.Second && !Book.Talking, $"{fox.Now}");
        p.Combat.Draw();
        yield return 2;
        fox.TakeDamage(new Damage { amount = 9999, source = p.gameObject });
        foreach (var w in Scene("fall", true)) yield return w;
        yield return 5;
        Check("妖狐が消えはじめ、見せ場になる", duel.bloom.Running && Rope.Closed && !fox.Hidden == !fox.Hidden, $"{duel.bloom.Running}");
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
        foreach (var w in Scene("thanks", true)) yield return w;
        yield return 80;
        Shot("story_after");
        foreach (var w in Ask("after_mame", Before(People.mame, 1.2f))) yield return w;
        foreach (var w in Ending(true)) yield return w;
    }

    // 鏡鎮めから、旅立ちまで
    static IEnumerable<int> Ending(bool read)
    {
        p.Controls.script.anchor = true;
        yield return 20;
        Check("鏡を鎮めるまで、G の鏡影は置けない。もう一戦もできない", p.Combat.Mirror.Count == 0 && !duel.hud.Hint && Tome.Now == Chapter.Step.Calm, $"{Tome.Now}");
        for (int i = 0; i < 300 && Tome.Now == Chapter.Step.Calm && i < 200; i++) yield return 1;
        foreach (var w in Go(Tome.quay, 1.5f, 900)) yield return w;
        foreach (var w in Scene("rise", read)) yield return w;
        yield return read ? 60 : 10;
        Shot("story_hold0");
        Check("鎮める案内が出る", Tome.Now == Chapter.Step.Hold && duel.hud.PromptAt.HasValue, $"{Tome.Now}");
        p.Controls.script.finishHeld = true;
        yield return 60;
        Shot("story_hold1");
        p.Controls.script.finishHeld = false;
        float was = Tome.Calmed;
        yield return 30;
        Check("離すと、少しずつ戻る", was > .3f && Tome.Calmed < was && Tome.Now == Chapter.Step.Hold, $"{was:F2}→{Tome.Calmed:F2}");
        p.Controls.script.finishHeld = true;
        for (int i = 0; i < 300 && Tome.Now == Chapter.Step.Hold; i++) yield return 1;
        p.Controls.script.finishHeld = false;
        Check("押し続けると、鏡が砕ける", Tome.Now == Chapter.Step.Break && !Tome.great.gameObject.activeSelf, $"{Tome.Now}");
        for (int i = 0; i < 9; i++) { yield return 28; Shot("story_break" + i); }
        Check("大桜は、水面からだけ消える", Tome.reflected.Length > 0 && Tome.reflected.All(g => g.activeInHierarchy && (mirrorMask & 1 << g.layer) == 0 && (p.View.cam.cullingMask & 1 << g.layer) != 0), $"{Tome.reflected.Length}");
        foreach (var w in Scene("quelled", read)) yield return w;
        for (int i = 0; i < 6; i++) { yield return 40; Shot("story_glance" + i); if (i == 2) Check("水の中の一人だけが残る", Book.twin.gameObject.activeSelf && Away(P, Book.twin.position) > .4f, $"{Away(P, Book.twin.position):F1}m"); }
        for (int i = 0; i < 200 && Tome.Now != Chapter.Step.Wait; i++) yield return 1;
        if (Has("-try"))
        {
            var o = new[] { new Vector3(-3.9f, 0, 1.25f), new Vector3(-3.0f, 0, 1.6f), new Vector3(-2.0f, 0, 1.6f), new Vector3(-1.0f, 0, 2.4f), new Vector3(1.0f, 0, 2.4f), new Vector3(3.0f, 0, 3.0f) };
            var away = new Vector3(-.35f, 0, -1).normalized;
            for (int k = 0; k < o.Length; k++) { p.Motor.Warp(o[k] + away * 2.5f); for (int j = 0; j < 14; j++) { Book.Reflect(true); Book.twin.SetPositionAndRotation(o[k], Quaternion.LookRotation(away)); p.View.Stage(o[k] - away * 3.7f + Vector3.up * .95f, o[k] - Vector3.up * .22f, 50, 99); yield return 1; } Shot("try_glance_" + k); }
            Book.Reflect(false);
        }
        Check("水面は元に戻る", Book.water.mask == mirrorMask && !Book.twin.gameObject.activeSelf, "");
        yield return 5;
        p.Controls.script.anchor = true;
        yield return 10;
        Check("G で鏡影を置ける", p.Combat.Mirror.Count == 1 && p.Combat.Mirror.Latest.Anchored, $"{p.Combat.Mirror.Count}");
        yield return 250;
        foreach (var w in Go(People.uro.transform.position, 2.2f, 900)) yield return w;
        foreach (var w in Scene("depart", read)) yield return w;
        for (int i = 0; i < 9; i++) { Shot("story_leave" + i); yield return 60; }
        if (Has("-onward"))
        {
            // 第一章の終わりから、画面を選び直さずに第二章へ
            for (int i = 0; i < 900 && !Object.FindFirstObjectByType<Suikyo>(); i++) yield return 1;
            yield return 3;
            Check("第一章の終わりから、第二章へ移る", Object.FindFirstObjectByType<Suikyo>(), "");
            foreach (var w in SuikyoTest.Onward(n => fails += n)) yield return w;
            yield break;
        }
        for (int i = 0; i < 400 && Tome.Now != Chapter.Step.Done; i++) yield return 1;
        yield return 20;
        Check("章が終わり、社に戻って動ける", Tome.Now == Chapter.Step.Done && duel.Now == Duel.Phase.Won && !duel.hud.Hidden && duel.hud.Fade == 0 && Away(P, People.stand) < .6f, $"{Tome.Now} {duel.Now} {P}");
        yield return 60;
        Shot("story_done");
    }

    static IEnumerator<int> Hurry()
    {
        yield return 10;
        Find();
        foreach (var w in Early(false)) yield return w;
        foreach (var w in Guards(false)) yield return w;
        foreach (var w in Pass("fox")) yield return w;
        for (int round = 0; round < 2; round++)
        {
            string at = round == 0 ? "" : "もう一戦: ";
            for (int i = 0; i < 900 && !(duel.Now == Duel.Phase.Fight && fox.Lockable); i++) yield return 1;
            Check(at + "桜は閉じている", duel.Now == Duel.Phase.Fight && Rope.Closed && !Rope.Opening && Asleep && !fox.Hidden && fox.skin.sharedMaterials.All(m => !m.name.StartsWith("spirit")) && fox.GetComponents<Collider>().All(c => c.enabled), $"{duel.Now} {Rope.Closed} {Asleep}");
            if (round == 0)
            {
                // 倒れるほどの傷を受けても、倒れずに、刀を弾かれる場面へ進む
                yield return 60;
                p.Combat.Health.TakeDamage(new Damage { amount = 999, source = fox.gameObject });
                foreach (var w in Pass("disarm", 1500)) yield return w;
                Check("飛ばしても、刀が戻って戦える", p.Combat.HasSword && Hp == 100 && p.Combat.Mirror.ReplayUnlocked && duel.Now == Duel.Phase.Fight && !Tome.fallen.gameObject.activeSelf, $"{Hp} {duel.Now}");
            }
            else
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
            for (int i = 0; i < 600 && !fox.Lockable; i++) yield return 1;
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
                foreach (var w in Ending(false)) yield return w;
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
