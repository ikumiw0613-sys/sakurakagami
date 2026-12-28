// 小妖の群れの自動テスト (PlayCombat.Run -koyo)。-shots で撮影、-koyo -bot で腕前別の模擬戦闘
using System.Collections.Generic; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static KoyoPack Herd => duel.pack;

    // 小妖 n 体と向かい合う。残りは隠す
    static IEnumerable<int> Meet(int n, float gap)
    {
        p.CancelAction();
        p.Combat.Revive();
        Herd.Settle();
        Herd.Passive = true;
        p.Motor.Warp(new Vector3(0, .05f, -4));
        p.transform.rotation = Quaternion.identity;
        p.View.yaw = 0;
        for (int i = 0; i < n; i++) Herd.members[i].Appear(new Vector3((i - (n - 1) / 2f) * 2.4f, 0, -4 + gap), 0);
        yield return 60;
        p.Combat.LockOn();
        yield return 10;
    }

    static IEnumerator<int> Pack()
    {
        yield return 60;
        Find();
        yield return 20;
        if (Has("-bot")) { foreach (var w in PackBot()) yield return w; yield break; }
        var K = Herd.members;
        Check("小妖を倒すまで、妖狐はいない", fox.Hidden && fox.bodies.All(b => !b.activeSelf), $"{fox.Hidden}");
        Check("はじめは隠れている", duel.Now == Duel.Phase.Quiet && Herd.Left == 0 && K.All(k => !k.skin.enabled && !k.body.enabled), $"{duel.Now} {Herd.Left}体");
        Shot("koyo_quiet");
        p.Motor.Warp(new Vector3(-1, .1f, -2));
        p.transform.rotation = Quaternion.Euler(0, 35, 0);
        p.View.yaw = 35;
        for (int i = 0; i < 100; i++) { if (i % 14 == 6) Shot($"koyo_appear{i:000}"); yield return 1; }
        Check("近づくと3体が現れる", duel.Now == Duel.Phase.Skirmish && Herd.Left == 3 && K.All(k => k.Lockable) && fox.Now == FoxBoss.Act.Rest && p.Combat.Locked, $"{duel.Now} {Herd.Left}体 妖狐 {fox.Now} ロック {p.Combat.Locked}");
        yield return 60;
        Shot("koyo_stand");

        // ロックオンの切り替え
        var met = new HashSet<Foe>();
        for (int i = 0; i < 3; i++) { met.Add(p.Combat.Foe); p.Controls.script.lockOn = true; yield return 3; }
        Check("ロックオンが3体を回って外れる", met.Count == 3 && !p.Combat.Locked, $"{met.Count}体 {p.Combat.Locked}");

        // 寄りの絵
        foreach (var w in Meet(1, 2.2f)) yield return w;
        var far = p.View.distance;
        p.View.distance = 1.4f;
        yield return 60;
        Shot("koyo_close");
        if (rt)
        {
            var cam = p.View.cam.transform;
            foreach (var (n, off) in new[] { ("front", new Vector3(.5f, 1.25f, 1.7f)), ("side", new Vector3(1.8f, 1.2f, .5f)), ("back", new Vector3(-.8f, 1.4f, -1.7f)) })
            {
                for (int i = 0; i < 30; i++) { p.View.Stage(K[0].transform.TransformPoint(off), K[0].transform.position + Vector3.up * .85f, 42); yield return 1; }
                Shot("koyo_look_" + n);
            }
        }
        p.View.distance = far;

        // 斬る: ひるむ、倒れる
        foreach (var w in Meet(1, 1.4f)) yield return w;
        float h = K[0].Health;
        p.Controls.script.attack = true;
        yield return 16;
        Check("斬るとひるむ", K[0].Health < h && K[0].Now == Koyo.Act.Flinch, $"{h - K[0].Health:F0} {K[0].Now}");
        Shot("koyo_flinch");
        yield return 40;

        // 斬り込み: 受けない、防ぐ、弾く、完全弾き、見切る
        p.Combat.Mirror.ReplayUnlocked = false;   // 鏡影が目覚める前の状態
        foreach (var (name, at, want, loss) in new[] { ("受けない", 9f, "Hit", 9f), ("防ぐ", 0f, "Guard", 1.8f), ("弾く", .53f, "Parry", 0f), ("完全弾き", .58f, "Perfect", 0f), ("見切る", .60f, "Evade", 0f) })
        {
            foreach (var w in Meet(1, 3)) yield return w;
            K[0].Attack(false);
            bool pressed = false;
            string got = "";
            for (int i = 0; i < 80 && got == ""; i++)
            {
                if (!pressed && K[0].ActTime >= at) { pressed = true; if (want == "Evade") { p.Controls.script.move = Vector2.right; p.Controls.script.step = true; } else p.Controls.script.guard = p.Controls.script.guardHeld = true; }
                else if (at > .1f) p.Controls.script.guardHeld = false;
                if (want == "Hit" && i % 6 == 3) Shot($"koyo_slash{i:00}");
                yield return 1;
                if (Now == "HurtAction") got = "Hit";
                else if (p.State == "GuardHit") got = "Guard";
                else if (p.State.StartsWith("Parry")) got = K[0].Broken ? "Perfect" : "Parry";
                else if (CombatTime.Slowed && Now == "DodgeAction") got = "Evade";
            }
            p.Controls.script.guardHeld = false;
            p.Controls.script.move = Vector2.zero;
            yield return 6;
            Shot("koyo_" + got);
            Check("斬り込みを" + name, got == want && Mathf.Abs(100 - Hp - loss) < .1f, $"{got} 体力 {Hp:F1} {K[0].Now} 霊障 {K[0].Posture:F0}");
            if (want == "Evade") Check("初期状態の見切りで鏡影を自動生成しない", p.Combat.Mirror.Count == 0, $"{p.Combat.Mirror.Count}体");
            yield return 40;
        }

        // 狐火: 斬り返す / 溜めを崩すと消える
        foreach (var w in Meet(1, 7)) yield return w;
        p.Combat.Draw(false);
        h = K[0].Health;
        K[0].Attack(true);
        for (int i = 0; i < 200 && FoxFire.Count == 0; i++) yield return 1;
        yield return 25;
        Shot("koyo_fire");
        for (int i = 0; i < 240 && FoxFire.Count > 0; i++) { if (i % 5 == 0 && Object.FindObjectsByType<FoxFire>(FindObjectsSortMode.None).Any(f => (f.transform.position - P).magnitude < 3)) p.Controls.script.attack = true; yield return 1; }
        Check("狐火を斬り返すと大きく効く", h - K[0].Health >= 60 && Hp == 100, $"{h - K[0].Health:F0} 体力 {Hp}");
        foreach (var w in Meet(1, 7)) yield return w;
        K[0].Attack(true);
        yield return 30;
        int lit = FoxFire.Count;
        K[0].TakeDamage(new Damage { amount = 5, direction = Vector3.forward, source = p.gameObject });
        yield return 5;
        Check("溜めを崩すと狐火が消える", lit == 1 && FoxFire.Count == 0, $"{lit}→{FoxFire.Count}");

        // 断妖
        foreach (var w in Meet(2, 2.6f)) yield return w;
        var a = (Koyo)p.Combat.Foe;
        p.Controls.script.finish = true;
        yield return 24;
        Check("崩れていなければ断妖は出ない", Now == "-" && !Guide("断妖の案内").enabled, Now);
        a.Deflected(true, P);
        yield return 30;
        Shot("koyo_broken");
        Check("完全弾き1回で崩れ、案内が出る", a.Broken && Guide("断妖の案内").enabled, $"{a.Now}");
        p.Controls.script.finish = true;
        for (int i = 0; i < 80; i++) { if (i % 5 == 2) Shot($"rend{i:00}"); yield return 1; }
        Check("断妖で倒し、次の相手へ移る", !a.Fighting && Herd.Left == 1 && Now == "-" && p.Combat.Locked && p.Combat.Foe != a && p.Combat.Foe.Lockable && CombatTime.World == 1 && P.y < .3f, $"{a.Now} 残り {Herd.Left} {Now} ロック {p.Combat.Locked} 時間 {CombatTime.World}");
        Check("断妖のあと体がまっすぐ", Vector3.Angle(p.transform.up, Vector3.up) < .1f && p.GetComponent<CharacterController>().enabled, "");

        // 奥義は全員に効く
        foreach (var w in Meet(3, 4)) yield return w;
        p.Combat.Gain(5);
        p.Controls.script.ultimate = true;
        for (int i = 0; i < 260; i++) { if (i == 70 || i == 105) Shot($"koyo_ougi{i}"); if (i == 161) Shot("koyo_ougi_end"); yield return 1; }
        Check("奥義は3体すべてに効く", Herd.Left == 0 && CombatTime.World == 1, $"残り {Herd.Left}");

        // 攻めるのは同時に1体まで。全員が動き、つぐみや仲間と重ならない
        foreach (var w in Meet(3, 4)) yield return w;
        Herd.Passive = false;
        int most = 0, attacks = 0; bool was = false; float near = 9, apart = 9;
        for (int i = 0; i < 900; i++)
        {
            p.Combat.Protect(.2f);
            yield return 1;
            int n = K.Count(k => k.Attacking);
            most = Mathf.Max(most, n);
            if (n > 0 && !was) attacks++;
            was = n > 0;
            foreach (var k in K) { near = Mathf.Min(near, Flat(k.transform.position - P).magnitude); foreach (var o in K) if (o != k) apart = Mathf.Min(apart, Flat(k.transform.position - o.transform.position).magnitude); }
            if (i == 300) Shot("koyo_three");
        }
        Check("攻めるのは同時に1体まで", most == 1 && attacks >= 5, $"最大 {most}体 {attacks}回");
        Check("重ならない", near > .5f && apart > .6f, $"つぐみと {near:F2}m 仲間と {apart:F2}m");
        Herd.Passive = true;

        // 倒れると小妖戦からやり直す
        p.Combat.Revive();
        yield return 70;
        p.Combat.Receive(new Damage { amount = 999, unblockable = true, point = P, direction = Vector3.back, source = K[0].gameObject });
        yield return 5;
        Check("負けると敗北になる", duel.Now == Duel.Phase.Lost, $"{duel.Now}");
        yield return 120;
        duel.Again();
        yield return 150;
        Check("小妖戦からやり直せる", duel.Now == Duel.Phase.Skirmish && Herd.Left == 3 && Hp == 100 && fox.Now == FoxBoss.Act.Rest && K.All(k => k.Health == k.maxHealth), $"{duel.Now} {Herd.Left}体 {Hp}");
        Shot("koyo_again");
        // 離れると静まり、近づくとまた現れる
        p.Motor.Warp(new Vector3(-4, 20, 72));
        yield return 330;
        Check("離れると静まる", duel.Now == Duel.Phase.Quiet && Herd.Left == 0 && !Herd.Done, $"{duel.Now} {Herd.Left}");
        p.Motor.Warp(new Vector3(9, .1f, 9));
        yield return 120;
        Check("妖狐へ直行しても、先に小妖が出る", duel.Now == Duel.Phase.Skirmish && Herd.Left == 3 && fox.Now == FoxBoss.Act.Rest, $"{duel.Now} {Herd.Left} {fox.Now}");

        // すべて倒すと妖狐が目を覚ます
        p.Combat.Receive(new Damage { amount = 30, unblockable = true, point = P, direction = Vector3.back, source = K[0].gameObject });
        fox.Passive = true;
        foreach (var k in K) { k.TakeDamage(new Damage { amount = 999, direction = Vector3.forward, source = p.gameObject }); yield return 12; if (k == K[2]) Shot("koyo_gone"); }
        yield return 60;
        bool calm = duel.Now == Duel.Phase.Quiet && fox.Hidden;
        for (int i = 0; i < 200 && !fox.Emerging; i++) yield return 1;
        yield return 110;
        Check("まず水の映り込みにだけ現れる", fox.Reflected && !fox.Hidden && fox.skin.gameObject.layer == FoxBoss.MirrorLayer && !fox.Fighting, $"{fox.Now} {fox.ActTime:F1}");
        Shot("fox_mirror");
        foreach (var (n, t) in new[] { (45, "rise1"), (20, "rise2"), (50, "rise3") }) { yield return n; Shot("fox_" + t); }
        Check("水から出てくる", fox.Emerging && !fox.Reflected && fox.skin.gameObject.layer == 0 && Mathf.Abs(fox.transform.position.y) < .2f, $"{fox.Now} y {fox.transform.position.y:F2}");
        for (int i = 0; i < 120 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        Check("すべて倒すと、間をおいて妖狐が目を覚ます", calm && duel.Now == Duel.Phase.Fight && fox.Fighting && Hp == 100, $"{calm} {duel.Now} {fox.Now} 体力 {Hp}");
        yield return 100;
        Check("妖狐をロックオンする", p.Combat.Locked && p.Combat.Foe == fox, $"{p.Combat.Foe}");
        Shot("koyo_to_fox");
        // 妖狐に負けたら、妖狐からやり直す
        p.Combat.Revive();
        yield return 70;
        p.Combat.Receive(Blow(999));
        yield return 125;
        duel.Again();
        yield return 120;
        Check("妖狐に負けたら、妖狐からやり直す", duel.Now == Duel.Phase.Fight && fox.Fighting && Herd.Left == 0, $"{duel.Now} {fox.Now} {Herd.Left}");
        int nan = p.GetComponentsInChildren<Transform>().Concat(K.SelectMany(k => k.GetComponentsInChildren<Transform>())).Count(t => float.IsNaN(t.position.x) || float.IsNaN(t.rotation.x));
        Check("骨の破綻なし", nan == 0, $"{nan}");
    }

    static IEnumerable<int> PackBot()
    {
        foreach (var (name, jitter, miss, greed) in new[] { ("初めて", .13f, .45f, .55f), ("慣れた", .07f, .15f, .75f), ("上手", .035f, .04f, .9f) })
        {
            int wins = 0, rends = 0, hurt = 0, parries = 0;
            float total = 0, life = 0;
            const int Rounds = 4;
            for (int round = 0; round < Rounds; round++)
            {
                Random.InitState(round * 31 + 5);
                foreach (var w in Meet(3, 5)) yield return w;
                Herd.Passive = false;
                float t = 0, plan = 9;
                Koyo busy = null;
                bool did = false;
                string state = "";
                while (Herd.Left > 0 && !p.Combat.Health.Dead && t < 120)
                {
                    t += 1 / 60f;
                    var c = p.Controls.script;
                    c.guardHeld = false;
                    c.move = Vector2.zero;
                    var now = Herd.members.FirstOrDefault(k => k.Now == Koyo.Act.Slash);
                    if (now != busy || now && now.ActTime < .13f) { busy = now; did = false; plan = Random.value < miss ? 99 : .57f + Random.Range(-jitter, jitter); }
                    var foe = p.Combat.Foe;
                    bool fire = FoxFire.Count > 0 && Object.FindObjectsByType<FoxFire>(FindObjectsSortMode.None).Any(f => (f.transform.position - P).magnitude < 3);
                    if (busy && !did && busy.ActTime >= plan) { did = true; c.guard = true; }
                    else if (busy && plan < 50 && busy.ActTime > .3f && !did) { }
                    else if (foe is Koyo k && k.CanExecute && k.ActTime > .4f && Random.value < greed * .1f) c.finish = true;
                    else if (foe && foe.Distance(P) > 1.7f && !fire) c.move = Vector2.up;
                    else if (Random.value < greed * .16f) c.attack = true;
                    p.Controls.script = c;
                    if (p.State != state) { state = p.State; if (state == "Hurt") hurt++; if (state.StartsWith("Parry")) parries++; if (Now == "RendAction" && state == "IaiStance") rends++; }
                    yield return 1;
                }
                if (Herd.Left == 0) { wins++; life += Hp; }
                total += t;
                p.Controls.script = new PlayerCommands { face = -1 };
                duel.enabled = false;
                yield return 30;
            }
            Debug.Log($"SAKURA BOT 小妖3体 {name}: 勝ち {wins}/{Rounds} 平均 {total / Rounds:F0}秒 残り体力 {(wins > 0 ? life / wins : 0):F0} 被弾 {hurt} 弾き {parries} 断妖 {rends}");
        }
    }
}
