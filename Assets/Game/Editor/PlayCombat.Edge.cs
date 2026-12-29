// 技どうしの組み合わせの回帰テスト (PlayCombat.Run -edge)
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.UI;
public static partial class PlayCombat
{
    static RawImage Guide(string n) => UnityEngine.Object.FindFirstObjectByType<CombatHud>().GetComponentsInChildren<RawImage>(true).First(i => i.name == n);
    static void Hurt(float amount) => fox.TakeDamage(new Damage { amount = amount, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject });
    static Damage Blow(float amount) => new Damage { amount = amount, unblockable = true, point = P + Vector3.up, direction = Vector3.back, source = fox.gameObject };

    static IEnumerable<int> Slashes(int n)
    {
        var s = p.GetComponent<SlashAction>();
        for (int i = 0, k = 0; i < 90 && k < n; i++) { if (s.Step == k && i % 4 == 0) p.Controls.script.attack = true; if (s.Step > k) k = s.Step; yield return 1; }
        yield return 12;
    }

    static IEnumerator<int> Edge()
    {
        yield return 60;
        Find();
        duel.wake = 0;
        yield return 20;
        fox.Passive = true;
        var mirror = p.Combat.Mirror;
        mirror.ReplayUnlocked = true;   // 解放後の再現攻撃どうしの組み合わせを検証する

        // 1. 鏡転の連打
        foreach (int count in new[] { 1, 2 })
        {
            Face(2.5f);
            yield return 70;
            for (int i = 0; i < count; i++) mirror.Leave(P + new Vector3(i * 3 - 1.5f, 0, -1.5f), Quaternion.identity);
            bool struck = false;
            int flips = 0;
            for (int i = 0; i < 200; i++)
            {
                var was = P;
                p.Controls.script.flip = true;
                yield return 1;
                if ((P - was).magnitude > 1) flips++;
                if (i > 60 && !struck) struck = p.Combat.Receive(Blow(1)) == HitResult.Hit;
            }
            Check($"鏡転を連打しても無敵が続かない({count}体)", struck && flips > 0, $"当たった {struck} 入れ替わり {flips}回");
        }
        Face(2.5f);
        yield return 70;
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        int alive = 0;
        for (int i = 0; i < 700 && mirror.Count > 0; i++) { p.Controls.script.flip = true; alive++; yield return 1; }
        Check("入れ替わり続けても鏡影の寿命は延びない", alive < 380, $"{alive}フレーム");

        // 5. 続けて見切ったとき
        Face(1);
        p.Combat.Draw(false);
        yield return 65;
        foreach (var w in Slashes(3)) yield return w;
        float h = fox.Health;
        mirror.Leave(P + Vector3.left * 1.5f, p.transform.rotation);
        yield return 6;
        mirror.Leave(P + Vector3.right * 1.5f, p.transform.rotation);
        yield return 200;
        Check("続けて見切っても、2体とも直前の3連撃を再現する", Mathf.Abs(h - fox.Health - 2 * 66 * MirrorImage.Power) < 1, $"{h - fox.Health:F1}");
        h = fox.Health;
        mirror.Leave(P + Vector3.left * 1.5f, p.transform.rotation);
        yield return 120;
        Check("2秒より前の攻撃は再現しない", Mathf.Abs(h - fox.Health - 40 * MirrorImage.Power) < 1, $"{h - fox.Health:F1}");

        // 3. 奥義の最中の鏡影
        Face(2.5f);
        yield return 70;
        Hurt(fox.maxHealth / 2 - 10);
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        p.Combat.Gain(5);
        p.Controls.script.ultimate = true;
        yield return 6;
        bool began = Now == "OugiAction", early = false;
        for (int i = 0; i < 145; i++) { early |= fox.Second; yield return 1; }
        for (int i = 0; i < 60 && !fox.Second; i++) yield return 1;
        Check("奥義の最中に鏡影が面を割らない", began && !early && fox.Second, $"始まった {began} 途中で割れた {early} 最後に割れた {fox.Second}");
        Face(2.5f);
        yield return 70;
        h = fox.Health;
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        p.Combat.Gain(5);
        p.Controls.script.ultimate = true;
        yield return 100;
        bool kept = fox.Health == h && mirror.Count == 1;
        yield return 260;
        Check("鏡影は待っていて、奥義のあとに斬る", kept && Mathf.Abs(h - fox.Health - OugiAction.Amount - 40 * MirrorImage.Power) < 1, $"待った {kept} {h - fox.Health:F1}");
        // 断妖でも同じ
        Face(2);
        yield return 70;
        Hurt(fox.maxHealth / 2 - 10);
        while (!fox.Broken) { fox.Deflected(false, P); yield return 1; }
        yield return 30;
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        p.Controls.script.finish = true;
        yield return 6;
        began = Now == "ExecuteAction";
        early = false;
        for (int i = 0; i < 78; i++) { early |= fox.Second; yield return 1; }
        for (int i = 0; i < 60 && !fox.Second; i++) yield return 1;
        Check("断妖の最中に鏡影が面を割らない", began && !early && fox.Second, $"始まった {began} 途中で割れた {early} 最後に割れた {fox.Second}");

        // 4. 案内と発動条件
        RawImage ougi = Guide("奥義の案内"), finish = Guide("断妖の案内"), flip = Guide("鏡転の案内");
        for (int i = 0; i < 40 && fox.Now != FoxBoss.Act.Unmask; i++) yield return 1;
        p.CancelAction();
        p.Combat.Gain(5);
        yield return 3;
        p.Controls.script.ultimate = true;
        yield return 3;
        Check("面が割れる間は奥義の案内を出さない", !ougi.enabled && Now != "OugiAction" && fox.Now == FoxBoss.Act.Unmask, $"{ougi.enabled} {Now} {fox.Now}");
        Face(2);
        yield return 70;
        while (!fox.Broken) { fox.Deflected(false, P); yield return 1; }
        p.Combat.Gain(5);
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        yield return 4;
        Check("出せるときは3つとも案内が出る", ougi.enabled && finish.enabled && flip.enabled, $"{ougi.enabled} {finish.enabled} {flip.enabled} / 接地 {p.Motor.OnGround} y{P.y:F3} {Now} {fox.Now} 紋 {p.Combat.Crest}");
        p.Controls.script.jump = true;
        yield return 16;
        bool air = !p.Motor.OnGround;
        bool shown = ougi.enabled || finish.enabled, flipUp = flip.enabled;
        p.Controls.script.ultimate = p.Controls.script.finish = true;
        yield return 2;
        Check("跳んでいる間は奥義と断妖の案内を出さない", air && !shown && flipUp && Now == "-", $"空中 {air} 案内 {shown} 鏡転 {flipUp} {Now}");
        yield return 60;
        Face(2);
        yield return 70;
        while (!fox.Broken) { fox.Deflected(false, P); yield return 1; }
        p.Combat.Gain(5);
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        p.Combat.Receive(Blow(5));
        yield return 5;
        shown = ougi.enabled || finish.enabled || flip.enabled;
        Check("のけぞる間はどの案内も出さない", Now == "HurtAction" && !shown, $"{Now} {ougi.enabled} {finish.enabled} {flip.enabled}");
        // 案内と実際が、毎フレーム食い違わないこと(戦いを進めながら)
        yield return 60;
        Face(2.5f);
        yield return 70;
        p.Combat.Gain(5);
        int wrong = 0, seen = 0;
        for (int i = 0; i < 300; i++)
        {
            if (i % 60 == 10) p.Controls.script.jump = true;
            if (i % 60 == 45) p.Controls.script.attack = true;
            yield return 1;
            if (ougi.enabled) seen++;
            if (ougi.enabled && !p.Motor.OnGround) wrong++;
        }
        Check("奥義の案内は空中で一度も出ない", wrong == 0 && seen > 60, $"食い違い {wrong} 表示 {seen}");

        // 2. 倒れたあとの鏡影
        Face(2);
        yield return 70;
        Hurt(9999);
        for (int i = 0; i < 1500 && !(fox.Second && fox.Lockable && fox.Now == FoxBoss.Act.Stalk); i++) { p.Combat.Protect(.2f); yield return 1; }
        duel.wake = 999;
        for (int i = 0; i < 30 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        for (int i = 0; i < 1500 && !(fox.Second && fox.Lockable && fox.Now == FoxBoss.Act.Stalk); i++) { p.Combat.Protect(.2f); if (!fox.Second && fox.Lockable) Hurt(9999); yield return 1; }
        yield return 20;
        Hurt(fox.Health - 5);
        var side = Flat(fox.transform.position - P).normalized;
        mirror.Leave(fox.transform.position - side * 4, Quaternion.LookRotation(side));
        p.Combat.Receive(Blow(9999));
        Check("倒れた", p.Combat.Health.Dead && duel.Now == Duel.Phase.Lost && fox.Health == 5, $"{duel.Now} 妖狐 {fox.Health}");
        yield return 80;
        Check("倒れたあとに鏡影が勝敗を覆さない", duel.Now == Duel.Phase.Lost && fox.Health == 5 && mirror.Count == 0, $"{duel.Now} 妖狐 {fox.Health} 鏡影 {mirror.Count}");
        Hurt(9999);
        yield return 2;
        Check("倒れたあとの攻撃は効かない", duel.Now == Duel.Phase.Lost && fox.Health == 5, $"{duel.Now} 妖狐 {fox.Health}");
        yield return 30;
        duel.Again();
        yield return 120;
        Check("敗北のあと、やり直せる", duel.Now == Duel.Phase.Fight && !fox.Second && fox.Health == fox.maxHealth && Hp == 100, $"{duel.Now} {fox.Health} {Hp}");
    }
}
