// 水鏡の技と第二形態の自動テスト (PlayCombat.Run -arts)。-shots を付けると Shots/ に撮る
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static readonly Damage Tap = new Damage { amount = 1, direction = Vector3.forward };

    // 突進を引きつけて見切る。前に combo 回だけ斬っておく
    static IEnumerable<int> Evaded(int combo)
    {
        Face(1.0f);
        p.Combat.Draw(false);
        yield return 65;   // やり直した直後の1秒は攻撃を受けない
        if (combo > 0)
        {
            var s = p.GetComponent<SlashAction>();
            for (int i = 0, n = 0; i < 90 && n < combo; i++) { if (s.Step == n && i % 4 == 0) p.Controls.script.attack = true; if (s.Step > n) n = s.Step; yield return 1; }
            yield return 12;
        }
        // 攻撃が当たる瞬間に瞬歩する
        p.Controls.script.move = Vector2.right;
        p.Controls.script.step = true;
        for (int i = 0; i < 30 && Now != "DodgeAction"; i++) yield return 1;
        yield return 3;
        p.Combat.Receive(new Damage { amount = 20, unblockable = true, point = P + Vector3.up, direction = Vector3.back, source = fox.gameObject });
        p.Controls.script.move = Vector2.zero;
    }

    static IEnumerator<int> MirrorBasics()
    {
        yield return 60;
        Find();
        duel.wake = 0;
        fox.Passive = true;
        yield return 30;
        var mirror = p.Combat.Mirror;
        mirror.ReplayUnlocked = false;
        var controls = p.Controls;
        var start = P;
        controls.script.flip = true;
        yield return 2;
        Check("空の鏡転では動かない", mirror.Count == 0 && Now != "FlipAction", Now);
        controls.script.anchor = true;
        yield return 2;
        var image = mirror.Latest;
        Check("納刀したまま一体残す", image && image.Anchored && !image.Striking && !p.Combat.Armed, Now);
        if (!image) yield break;
        controls.script.move = Vector2.right;
        yield return 32;
        controls.script.move = Vector2.zero;
        yield return 300;
        var away = P;
        Check("時間で消えず追従しない", image.Alive && !image.Striking && Vector3.Distance(image.transform.position, start) < .2f && Vector3.Distance(away, start) > .5f, Now);
        Shot("mirror_anchor");
        controls.script.flip = true;
        yield return 3;
        Check("探索中の鏡転で抜刀しない", Vector3.Distance(P, start) < .2f && Vector3.Distance(image.transform.position, away) < .2f && !p.Combat.Armed, Now);
        yield return 55;
        controls.script.flip = true;
        yield return 4;
        Check("同じ鏡影と往復", Vector3.Distance(P, away) < .2f && mirror.Count == 1, Now);
        yield return 25;
        controls.script.anchor = true;
        yield return 3;
        Check("置き直しても一体だけ", mirror.Count == 1 && Vector3.Distance(P, mirror.Latest.transform.position) < .2f, Now);
        foreach (var w in Evaded(0)) yield return w;
        Check("見切りで自動生成しない", CombatTime.Slowed && mirror.Count == 0, Now);
        yield return 90;
        controls.script.anchor = true;
        yield return 3;
        start = P;
        float hp = fox.Health;
        p.Motor.Warp(start + Vector3.left * 1.5f);
        yield return 60;
        controls.script.flip = true;
        yield return 3;
        Check("戦闘中も手動で交換し攻撃しない", p.Combat.Armed && Vector3.Distance(P, start) < .3f && mirror.Count == 1 && !mirror.Latest.Striking && Mathf.Approximately(fox.Health, hp), Now);
        // 幻の橋(Layers.Unseen)の上でも橋面へ正しく置け、水中へ抜けないこと
        var g = UnityEngine.Object.FindFirstObjectByType<Garden>();
        var onBridge = Vector3.Lerp(g.bridgeA, g.bridgeB, .5f) + Vector3.up * .05f;
        p.Motor.Warp(onBridge);
        yield return 16;
        controls.script.anchor = true;
        yield return 3;
        var bridgeImage = mirror.Latest;
        Check("幻の橋の上で橋面へ置ける", bridgeImage && Mathf.Abs(bridgeImage.transform.position.y - P.y) < .15f, $"playerY {P.y:F3} imgY {(bridgeImage ? bridgeImage.transform.position.y.ToString("F3") : "-")}");
        p.Combat.Revive();
        Check("復帰で消去", mirror.Count == 0, Now);
    }

    static IEnumerator<int> Arts()
    {
        yield return 60;
        Find();
        duel.wake = 0;
        yield return 20;
        fox.Passive = true;
        var mirror = p.Combat.Mirror;

        // 視点: 桜の下で引いて見下ろしても、枝に隠れない
        var home = P;
        float reach = p.View.distance;
        p.Motor.Warp(new Vector3(-14.1f, .1f, 4.5f));
        p.View.distance = 9;
        p.View.pitch = 60;
        yield return 130;
        for (int k = 0; k < 3; k++) { p.View.yaw = k * 120; yield return 50; Shot("under_tree" + k); }
        p.View.distance = reach;
        p.View.pitch = 9;
        p.Motor.Warp(home);
        yield return 10;

        // 視点: ロックオン中に見下ろしても戻されない。外すと素直に動く
        Face(3);
        yield return 60;
        float calm = p.View.pitch;
        for (int i = 0; i < 20; i++) { p.Controls.script.look = new Vector2(0, -2); yield return 1; }
        p.Controls.script.look = Vector2.zero;
        float low = p.View.pitch;
        yield return 60;
        Check("ロックオン中に見下ろした角度が残る", p.Combat.Locked && low - calm > 30 && Mathf.Abs(p.View.pitch - low) < 4, $"{calm:F0} → {low:F0} → {p.View.pitch:F0} ロック {p.Combat.Locked}");
        Shot("overhead_lock");
        for (int i = 0; i < 20; i++) { p.Controls.script.look = new Vector2(0, 2); yield return 1; }
        p.Controls.script.look = Vector2.zero;
        yield return 40;

        // 鏡影
        mirror.ReplayUnlocked = true;   // 解放後の再現攻撃も検証する
        foreach (var w in Evaded(3)) yield return w;
        Check("見切ると鏡影が残る", mirror.Count == 1 && CombatTime.Slowed && Hp == 100, $"{mirror.Count}体 体力 {Hp}");
        var image = mirror.Latest;
        float h = fox.Health;
        yield return 6;
        Shot("image1");
        for (int i = 0; i < 100; i++) { if (i == 26 || i == 40 || i == 58) Shot("image_strike" + i); yield return 1; }
        float dealt = h - fox.Health;
        Check("直前の3連撃を4割の力で再現する", Mathf.Abs(dealt - 66 * MirrorImage.Power) < 1, $"{dealt:F1}");
        // 鏡転
        Vector3 mine = P, there = image.transform.position;
        p.Controls.script.flip = true;
        yield return 3;
        Shot("flip");
        Check("鏡影と入れ替わる", (P - there).magnitude < .6f && Flat(image.transform.position - mine).magnitude < .3f, $"自分のずれ {(P - there).magnitude:F2} 鏡影のずれ {Flat(image.transform.position - mine).magnitude:F2}");
        Check("入れ替わる間は当たらない", p.Combat.Receive(new Damage { amount = 20, source = fox.gameObject }) == HitResult.None && Hp == 100, $"{Hp}");
        yield return 40;
        // 空中からも入れ替われる
        p.Controls.script.jump = true;
        yield return 22;
        bool air = !p.Motor.OnGround;
        p.Controls.script.flip = true;
        yield return 40;
        Check("跳んでいても入れ替われる", air && p.State == PlayerAnimation.Locomotion && p.Motor.OnGround, $"空中 {air} {p.State}");
        yield return 260;
        Check("鏡影はやがて消える", mirror.Count == 0, $"{mirror.Count}体");
        p.Controls.script.flip = true;
        mine = P;
        yield return 10;
        Check("鏡影がなければ何も起きない", (P - mine).magnitude < .05f && Now == "-", Now);
        // 2体まで
        mirror.Leave(P + Vector3.right * 2, Quaternion.identity);
        yield return 2;
        mirror.Leave(P + Vector3.left * 2, Quaternion.identity);
        yield return 2;
        mirror.Leave(P + Vector3.back * 2, Quaternion.identity);
        yield return 8;
        Shot("images2");
        Check("鏡影は2体まで", mirror.Count == 2, $"{mirror.Count}体");
        mirror.Clear(true);

        // 断妖
        foreach (float at in new[] { -1f, 1f })
        {
            Face(2.0f);
            p.Motor.Warp(P + Vector3.right * at);
            yield return 10;
            p.Controls.script.finish = true;
            yield return 20;
            Check("崩れていなければ断妖は出ない", Now != "ExecuteAction", Now);
            while (!fox.Broken) { fox.Deflected(false, P); yield return 1; }
            yield return 40;
            Shot("execute_ready");
            h = fox.Health;
            p.Controls.script.finish = true;
            float top = 0;
            for (int i = 0; i < 150; i++)
            {
                if (at < 0 && i % 8 == 0) Shot($"execute{i:000}");
                top = Mathf.Max(top, P.y);
                yield return 1;
            }
            Check("断妖が決まる", Mathf.Abs(h - fox.Health - ExecuteAction.Amount) < 1 && !fox.Broken && top > 3.5f && P.y < .3f && Now == "-", $"{h - fox.Health:F0} 高さ {top:F1} {fox.Now} {Now} y{P.y:F2}");
            Check("体がまっすぐに戻る", Vector3.Angle(p.transform.up, Vector3.up) < .1f && p.GetComponent<CharacterController>().enabled, $"{Vector3.Angle(p.transform.up, Vector3.up):F2}");
        }

        // 奥義
        Face(2.5f);
        p.Combat.Gain(4.5f);
        p.Controls.script.ultimate = true;
        yield return 20;
        Check("紋が足りなければ奥義は出ない", Now != "OugiAction", Now);
        p.Combat.Gain(1);
        yield return 20;
        Shot("ougi_ready");
        h = fox.Health;
        float q = fox.Posture;
        p.Controls.script.ultimate = true;
        bool still = true, early = false;
        for (int i = 0; i < 190; i++)
        {
            if (i % 12 == 4) Shot($"ougi{i:000}");
            if (i > 6 && i < 150) { still &= CombatTime.World == 0; early |= fox.Health < h; }
            yield return 1;
        }
        Check("奥義の間は周りが止まる", still, $"{still}");
        Check("納刀と同時に効く", !early && Mathf.Abs(h - fox.Health - OugiAction.Amount) < 1 && p.Combat.Crest < 1, $"早い {early} {h - fox.Health:F0} 紋 {p.Combat.Crest:F1}");
        Check("時間が動き出す", CombatTime.World == 1 && Now == "-" && !p.Combat.Armed, $"{CombatTime.World} {Now}");
        // 紋は攻撃でもたまる
        float c0 = p.Combat.Crest;
        Face(1);
        p.Combat.Draw(false);
        yield return 10;
        p.Controls.script.attack = true;
        yield return 30;
        Check("斬ると紋がたまる", p.Combat.Crest > 0, $"{p.Combat.Crest:F2}");

        // 第二形態
        Face(3);
        fox.TakeDamage(new Damage { amount = 9999, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject });
        Check("必ず第二形態を通る", fox.Second && fox.Now == FoxBoss.Act.Unmask && fox.Health == fox.maxHealth / 2, $"{fox.Now} {fox.Health}");
        for (int i = 0; i < 190; i++)
        {
            if (i % 20 == 10) Shot($"unmask{i:000}");
            if (i == 60) Check("解放の間は斬れない", !fox.TakeDamage(Tap), $"{fox.Now}");
            yield return 1;
        }
        fox.Passive = false;
        int lurk = 0, dives = 0;
        bool hidden = true, seen = false, pounced = false;
        for (int i = 0; i < 900 && !pounced; i++)
        {
            if (fox.Now == FoxBoss.Act.Sink && i % 15 == 0) Shot($"sink{i:000}");
            if (fox.Lurking)
            {
                lurk++;
                bool off = (p.View.cam.cullingMask & 1 << fox.skin.gameObject.layer) == 0, on = (UnityEngine.Object.FindFirstObjectByType<PlanarReflection>().mirror.cullingMask & 1 << fox.skin.gameObject.layer) != 0;
                hidden &= off;
                seen |= on;
                var to = Flat(fox.transform.position - P);
                p.View.yaw = Mathf.MoveTowardsAngle(p.View.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 5);
                p.View.pitch = Mathf.MoveTowards(p.View.pitch, 14, .5f);
                if (lurk % 25 == 1) Shot($"lurk{lurk:000}");
            }
            if (fox.Now == FoxBoss.Act.Pounce)
            {
                dives++;
                p.transform.rotation = Quaternion.LookRotation(Flat(fox.transform.position - P));
                float imp = 9;
                for (int j = 0; j < 40; j++)
                {
                    if (j % 7 == 1) Shot($"pounce{j:00}");
                    if (fox.ActTime > .30f && imp > 8) { imp = 0; p.Controls.script.guard = true; }
                    yield return 1;
                }
                pounced = true;
            }
            yield return 1;
        }
        Check("水に沈み、映り込みにだけ見える", lurk > 100 && hidden && seen, $"{lurk}フレーム 隠れる {hidden} 映る {seen}");
        Check("飛び出しを弾ける", pounced && Hp == 100 && fox.skin.gameObject.layer == 0, $"体力 {Hp} {fox.Now}");
        fox.Passive = true;
        for (int i = 0; i < 700 && !(fox.Now == FoxBoss.Act.Stalk && p.Combat.Locked); i++) yield return 1;
        Check("現れたら、また目で追う", p.Combat.Locked, $"{fox.Now}");
        // 背を向けていると防げない
        p.Combat.Revive();
        yield return 70;
        p.transform.rotation = Quaternion.LookRotation(Flat(P - fox.transform.position));
        p.Do(p.GetComponent<GuardAction>());
        p.transform.rotation = Quaternion.LookRotation(Flat(P - fox.transform.position));
        var got = p.Combat.Receive(new Damage { amount = 10, sneak = true, point = P, direction = Vector3.forward, source = fox.gameObject });
        Check("飛び出しは背中では防げない", got == HitResult.Hit, $"{got}");
        yield return 90;
        Shot("second");
        // 勝つと闇が晴れる
        fox.TakeDamage(new Damage { amount = 9999, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject });
        Check("第二形態で倒れる", fox.Now == FoxBoss.Act.Beaten, $"{fox.Now}");
        yield return 260;
        Check("闇が晴れる", SakuraWorld.I.Dark == 0, $"{SakuraWorld.I.Dark:F2}");
        Shot("cleared");
        fox.Rouse();
        yield return 5;
        Check("再戦では面が戻る", !fox.Second && fox.skin.sharedMaterials.Contains(fox.mask), $"{fox.Second}");
        int nan = p.GetComponentsInChildren<Transform>().Concat(fox.GetComponentsInChildren<Transform>()).Concat(mirror.images.SelectMany(m => m.GetComponentsInChildren<Transform>())).Count(t => float.IsNaN(t.position.x) || float.IsNaN(t.rotation.x));
        Check("骨の破綻なし", nan == 0, $"{nan}");
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
}
