// 剣戟の自動テスト: 斬る・受ける・弾く・かわす・倒れる・やり直すを順に確かめる。-bot を付けると、人の反応の遅れをまねた模擬戦闘で強さの釣り合いを見る
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static partial class PlayCombat
{
    static IEnumerator<int> run;
    static int wait, fails, last;
    static RenderTexture rt;
    static PlayerController p;
    static FoxBoss fox;
    static Duel duel;

    /// <summary>剣戟の部品をすべて外す(歩き・跳躍・カメラだけの比較用)</summary>
    public static void Strip(PlayerController p)
    {
        foreach (var o in new UnityEngine.Object[] { UnityEngine.Object.FindFirstObjectByType<Duel>().gameObject, UnityEngine.Object.FindFirstObjectByType<CombatHud>().gameObject, UnityEngine.Object.FindFirstObjectByType<FoxBoss>(), UnityEngine.Object.FindFirstObjectByType<KoyoPack>().gameObject }.Concat(UnityEngine.Object.FindObjectsByType<Koyo>(FindObjectsSortMode.None).Select(k => k.gameObject)).ToArray()) UnityEngine.Object.DestroyImmediate(o);
        Physics.IgnoreLayerCollision(p.gameObject.layer, 10, false);   // 妖狐との衝突を、剣戟を足す前の状態へ戻す
        foreach (var a in p.GetComponents<PlayerAction>()) if (!(a is WaveAction)) UnityEngine.Object.DestroyImmediate(a);
        UnityEngine.Object.DestroyImmediate(p.GetComponent<MirrorSelf>());
        UnityEngine.Object.DestroyImmediate(p.GetComponent<PlayerCombat>());
        p.RefreshActions();
    }

    static bool Has(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    public static void BuildAndRun() { SceneBuilder.Build(); Run(); }
    public static void Run()
    {
        EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        run = Has("-film") ? Film() : Has("-mirror") ? MirrorBasics() : Has("-prologue") ? Opening() : Has("-progress") ? Progress() : Has("-gardenhint") ? Hint() : Has("-gardenlook") ? Look() : Has("-gardenstep") ? Close() : Has("-gardenwalk") ? Round() : Has("-garden") ? Stroll() : Has("-retry") ? Retry() : Has("-clothes") ? Clothes() : Has("-story") ? Has("-skip") ? Hurry() : Tale() : Has("-koyo") ? Pack() : Has("-bot") ? Bot() : Has("-arts") ? Arts() : Has("-edge") ? Edge() : Steps();
        wait = fails = 0;
        Chapter.Onward = Has("-onward"); SuikyoStory.Silent = SuikyoStory.Onward = false;
        last = -1;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception && !st.Contains("UnityEditor.Search.") || t == LogType.Error && (st + m).Contains("Assets/Game")) fails++; };
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        Time.captureFramerate = filmRate;
        if (Time.frameCount == last) return;
        last = Time.frameCount;
        if (--wait > 0) return;
        try { if (run.MoveNext()) { wait = run.Current; return; } } catch (Exception e) { Debug.LogException(e); fails++; }
        EditorApplication.update -= Tick;
        Debug.Log($"SAKURA combat finished, fails {fails}");
        EditorApplication.Exit(fails == 0 ? 0 : 1);
    }
    static void Check(string n, bool ok, string v) { if (!ok) fails++; Debug.Log($"SAKURA {(ok ? "OK  " : "FAIL")} {n}: {v}"); }

    static void Find()
    {
        p = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        fox = UnityEngine.Object.FindFirstObjectByType<FoxBoss>();
        duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        if (GameProgress.I) GameProgress.I.UseMemoryStore(true);
        p.Controls.scripted = true;
        duel.prologue.Choose(Has("-prologue") ? 0 : 1);   // ほかのテストは、第一章から始める
        duel.story.Off = !Has("-story") && !Has("-prologue");
        if (Has("-story") || Has("-prologue")) duel.pack.Passive = true;
        else if (Has("-koyo")) duel.pack.Passive = true; else duel.pack.Dismiss();   // 妖狐のテストでは、小妖を出さない
        if (!Has("-shots")) return;
        rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        p.View.cam.targetTexture = rt;
        var c = UnityEngine.Object.FindFirstObjectByType<CombatHud>().GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = p.View.cam;
        c.planeDistance = .12f;
        var s = duel.story.GetComponent<Canvas>();
        s.renderMode = RenderMode.ScreenSpaceCamera;
        s.worldCamera = p.View.cam;
        s.planeDistance = .11f;
    }
    static void Shot(string n)
    {
        if (!rt) return;
        RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory("Shots");
        File.WriteAllBytes("Shots/c_" + n + ".jpg", t.EncodeToJPG(88));
        UnityEngine.Object.Destroy(t);
    }

    static Vector3 P => p.transform.position;
    static float Hp => p.Combat.Health.Current;
    static string Now => p.Action ? p.Action.GetType().Name : "-";

    // 妖狐の鼻先から gap m に立たせ、向かい合わせる
    static void Face(float gap)
    {
        p.CancelAction();
        p.Combat.Revive();
        fox.Ready(new Vector3(3, 0, 4));
        fox.transform.rotation = Quaternion.identity;
        p.Motor.Warp(new Vector3(3, .05f, 4 - 4.35f - gap));
        p.transform.rotation = Quaternion.identity;
        p.View.yaw = 0;
        p.Combat.LockOn();
    }

    static IEnumerator<int> Steps()
    {
        yield return 60;
        Find();
        yield return 30;
        Check("はじめは納刀している", !p.Combat.Armed && !p.Combat.Sword.InHand && fox.Now == FoxBoss.Act.Rest, $"{fox.Now}");
        Shot("sheathed");
        // 近づくと始まる
        p.Motor.Warp(new Vector3(6, .1f, 9));
        fox.Passive = true;
        yield return 40;
        Check("近づくと目を覚ます", duel.Now == Duel.Phase.Fight && fox.Now == FoxBoss.Act.Rouse, $"{duel.Now} {fox.Now}");
        yield return 35;
        Shot("rouse");
        yield return 40;
        Shot("leap");
        yield return 90;
        float side = (fox.transform.position - P).magnitude;
        Check("広場へ跳んで向き合う", fox.Now == FoxBoss.Act.Stalk && p.Combat.Locked && side > 5 && side < 11, $"{fox.Now} 距離 {side:F1} 固定 {p.Combat.Locked}");

        // 納刀からの抜き打ち → 5段
        Face(1.0f);
        yield return 20;
        Shot("face");
        float h = fox.Health;
        p.Controls.script.attack = true;
        yield return 25;
        Check("納刀から抜き打ちで斬る", p.Combat.Armed && p.Combat.Sword.InHand && fox.Health < h, $"{h - fox.Health:F0} {Now}");
        yield return 60;
        h = fox.Health;
        float q = fox.Posture;
        int top = 0, shot = 0;
        for (int i = 0; i < 200; i++)
        {
            var s = p.GetComponent<SlashAction>();
            if (s.Step == top && top < 5 && i % 6 == 0) p.Controls.script.attack = true;
            if (s.Step > top) { top = s.Step; shot = top == 5 ? 23 : top == 4 ? 14 : 9; }
            if (rt && s.Step == top && top > 0 && i % 2 == 0 && p.Anim.StateTime < .45f) Shot($"seq{top}_{Mathf.RoundToInt(p.Anim.StateTime * 100):00}");
            yield return 1;
        }
        Check("5段つながる", top == 5 && Mathf.Abs(h - fox.Health - 148) < 1, $"{top}段 {h - fox.Health:F0}");
        Check("斬ると霊障が削れる", fox.Posture < q && !fox.Broken, $"{q:F0}→{fox.Posture:F0}");
        // 長押しで居合
        h = fox.Health;
        p.Controls.script.attack = p.Controls.script.attackHeld = true;
        yield return 60;
        Check("長押しで溜めに入る", Now == "IaiAction" && !p.Combat.Armed, Now);
        yield return 50;
        Shot("stance");
        float before = fox.Health;
        p.Controls.script.attackHeld = false;
        yield return 9;
        Shot("iai");
        yield return 40;
        Check("溜めた居合", Mathf.Abs(before - fox.Health - 135) < 1, $"{before - fox.Health:F0}");
        p.Controls.script.attackHeld = false;
        yield return 40;

        // 薙ぎ払い: 受けない、防ぐ、弾く、完全弾き
        foreach (var (name, at, want, loss) in new[] { ("受けない", 9f, "Hit", 15f), ("防ぐ", 0f, "Guard", 3f), ("弾く", .56f, "Parry", 0f), ("完全弾き", .69f, "Perfect", 0f) })
        {
            Face(1.4f);
            fox.Order = FoxBoss.Act.Sweep;
            fox.Passive = false;
            for (int i = 0; i < 200 && fox.Now != FoxBoss.Act.Sweep; i++) yield return 1;
            fox.Passive = true;
            q = fox.Posture;
            bool pressed = false;
            string got = "";
            float hitAt = 0;
            for (int i = 0; i < 75; i++)
            {
                if (!pressed && fox.ActTime >= at && fox.Now == FoxBoss.Act.Sweep) { pressed = true; p.Controls.script.guard = p.Controls.script.guardHeld = true; }
                else if (at > .1f) p.Controls.script.guardHeld = false;
                if (got == "")
                {
                    if (Now == "HurtAction") got = "Hit";
                    else if (p.State == "GuardHit") got = "Guard";
                    else if (p.State.StartsWith("Parry")) got = fox.Now == FoxBoss.Act.Recoil ? "Perfect" : "Parry";
                    if (got != "") { hitAt = fox.ActTime; Shot("sweep_" + got + "0"); }
                }
                if (want == "Hit" && i == 30) Shot("sweep_windup");
                yield return 1;
                if (got != "" && shot != i && Mathf.Abs(100 - Hp - loss) < 9 && i % 60 == 50) Shot("sweep_" + got);
            }
            p.Controls.script.guardHeld = false;
            Check("薙ぎ払いを" + name, got == want && Mathf.Abs(100 - Hp - loss) < .1f && (want.StartsWith("P") ? fox.Posture < q - 10 : true), $"{got} 体力 {Hp:F1} 霊障 {q:F0}→{fox.Posture:F0} 当たり {hitAt:F2}秒");
            if (want == "Perfect")
            {
                h = fox.Health;
                p.Controls.script.attack = true;
                yield return 14;
                Shot("counter");
                yield return 30;
                Check("完全弾きから即座に最大の居合", h - fox.Health > 130, $"{h - fox.Health:F0}");
            }
            yield return 40;
        }

        // 突進: 防いでも当たる、瞬歩でかわすと見切り
        foreach (bool dodge in new[] { false, true })
        {
            Face(5);
            fox.Order = FoxBoss.Act.Charge;
            fox.Passive = false;
            for (int i = 0; i < 200 && fox.Now != FoxBoss.Act.Charge; i++) yield return 1;
            fox.Passive = true;
            if (!dodge) p.Controls.script.guard = p.Controls.script.guardHeld = true;
            bool slow = false, went = false;
            for (int i = 0; i < 130; i++)
            {
                float far = (fox.Closest(P) - P).magnitude;
                if (dodge && !went && fox.ActTime > 1.05f && far < 3.6f) { went = true; p.Controls.script.move = Vector2.right; p.Controls.script.step = true; }
                if (CombatTime.Slowed && !slow) { slow = true; }
                if (!dodge && i == 45) Shot("charge_windup");
                if (dodge && slow && shot != -77) { shot = -77; yield return 8; Shot("evade"); }
                yield return 1;
            }
            p.Controls.script.move = Vector2.zero;
            p.Controls.script.guardHeld = false;
            if (dodge) Check("突進を見切る", slow && Hp == 100, $"遅くなる {slow} 体力 {Hp}");
            else Check("突進は防げない", Hp == 74, $"体力 {Hp}");
            yield return 60;
        }

        // 狐火: 斬り返す、受ける
        foreach (bool cut in new[] { false, true })
        {
            Face(6);
            fox.Order = FoxBoss.Act.Fire;
            fox.Passive = false;
            for (int i = 0; i < 200 && fox.Now != FoxBoss.Act.Fire; i++) yield return 1;
            fox.Passive = true;
            h = fox.Health;
            int most = 0;
            for (int i = 0; i < 420; i++)
            {
                most = Mathf.Max(most, FoxFire.Count);
                if (cut && FoxFire.Count > 0 && i % 5 == 0 && UnityEngine.Object.FindObjectsByType<FoxFire>(FindObjectsSortMode.None).Any(f => (f.transform.position - P).magnitude < 3.2f)) p.Controls.script.attack = true;
                if (cut && i == 75) Shot("fire");
                yield return 1;
            }
            if (cut) Check("狐火を斬り返す", fox.Health < h - 40 && Hp > 70, $"妖狐 -{h - fox.Health:F0} 体力 {Hp:F0} 火 {most}");
            else Check("狐火が追ってくる", Hp < 100 && FoxFire.Count == 0 && most >= 2, $"体力 {Hp:F0} 火 {most}");
        }

        // 霊障を崩す
        Face(1.0f);
        yield return 10;
        fox.Deflected(false, P);
        for (int i = 0; i < 12 && !fox.Broken; i++) fox.Deflected(false, P);
        yield return 50;
        Check("霊障が尽きると崩れる", fox.Broken, $"{fox.Now}");
        Shot("broken");
        h = fox.Health;
        fox.TakeDamage(new Damage { amount = 100, posture = 10, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject });
        Check("崩れている間は大きく効く", Mathf.Abs(h - fox.Health - 160) < 1, $"{h - fox.Health:F0}");
        for (int i = 0; i < 420 && fox.Broken; i++) yield return 1;
        yield return 20;
        Check("やがて立ち直る", !fox.Broken && fox.Posture > 90, $"{fox.Now} {fox.Posture:F0}");

        // 体をすり抜けない
        Face(1);
        p.Combat.Tick(0, ref p.Controls.script);
        p.View.yaw = 0;
        p.Controls.script.move = Vector2.up;
        float near = 9;
        for (int i = 0; i < 90; i++) { yield return 1; near = Mathf.Min(near, (fox.Closest(P) - P).magnitude); }
        p.Controls.script.move = Vector2.zero;
        Check("妖狐の体をすり抜けない", near > .05f, $"いちばん近くて {near:F2}m");

        // 倒れて、やり直す
        Face(2);
        yield return 5;
        p.Combat.Receive(new Damage { amount = 40, point = P + Vector3.up, direction = Vector3.back, source = fox.gameObject });
        yield return 70;
        p.Combat.Receive(new Damage { amount = 999, point = P + Vector3.up, direction = Vector3.back, source = fox.gameObject });
        yield return 90;
        Check("力尽きる", duel.Now == Duel.Phase.Lost && Now == "DownAction" && p.State == "Down", $"{duel.Now} {Now}");
        Shot("lost");
        yield return 60;
        fox.Passive = false;
        p.Controls.script.attack = true;
        yield return 100;
        Check("すぐやり直せる", duel.Now == Duel.Phase.Fight && Hp == 100 && fox.Health == fox.maxHealth && p.State != "Down", $"{duel.Now} 体力 {Hp} {p.State}");
        Shot("again");
        // 勝つ
        fox.Passive = true;
        for (int i = 0; i < 1500 && fox.Now != FoxBoss.Act.Beaten; i++) { p.Combat.Protect(1); fox.TakeDamage(new Damage { amount = 99999, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject }); yield return 1; }   // 面が割れるところを挟む
        yield return 200;
        Check("妖狐が鎮まる", duel.Now == Duel.Phase.Won && fox.Now == FoxBoss.Act.Beaten && !p.Combat.Locked, $"{duel.Now} {fox.Now}");
        Shot("won");
        for (int i = 0; i < 420 && p.Combat.Armed; i++) yield return 1;
        Check("戦いが終わると納刀する", !p.Combat.Armed && !p.Combat.Sword.InHand, $"{p.State}");
        duel.Rematch();
        yield return 90;
        Check("もう一度戦える", duel.Now == Duel.Phase.Fight && fox.Health == fox.maxHealth, $"{duel.Now}");
        // 離れると終わる
        p.Motor.Warp(new Vector3(-4, 20, 72));
        yield return 330;
        Check("離れると終わる", duel.Now == Duel.Phase.Quiet && fox.Now == FoxBoss.Act.Rest, $"{duel.Now} {fox.Now}");
        int nan = p.GetComponentsInChildren<Transform>().Concat(fox.GetComponentsInChildren<Transform>()).Count(t => float.IsNaN(t.position.x) || float.IsNaN(t.rotation.x));
        Check("骨の破綻なし", nan == 0, $"{nan}");
        Check("時間が元に戻る", CombatTime.World == 1 && CombatTime.Player == 1 && Time.timeScale == 1, $"{CombatTime.World}");
    }

    // 模擬戦闘: 上手さ(反応の遅れとばらつき、見逃す割合)を変えて戦わせる
    static IEnumerator<int> Bot()
    {
        yield return 60;
        Find();
        Time.captureFramerate = filmRate;
        yield return 5;
        foreach (var (name, jitter, miss, greed) in new[] { ("初めて", .13f, .45f, .55f), ("慣れた", .07f, .15f, .75f), ("上手", .035f, .04f, .9f) })
        {
            int wins = 0;
            const int Rounds = 3;
            float total = 0, left = 0;
            var used = new Dictionary<FoxBoss.Act, int>();
            int finishes = 0, ougis = 0, flips = 0; float half = 0;
            int perfect = 0, parry = 0, evade = 0, hurt = 0, broken = 0;
            for (int round = 0; round < Rounds; round++)
            {
                UnityEngine.Random.InitState(round * 31 + 5);
                p.Combat.Revive();
                fox.Passive = false;
                p.Motor.Warp(new Vector3(0, .1f, -7));
                fox.Ready(new Vector3(1.5f, 0, 4));
                p.Combat.LockOn();
                duel.enabled = false;
                var act = fox.Now;
                float plan = 9, t = 0, seen = -1;
                bool did = false, wasSlow = false;
                string state = "";
                while (fox.Fighting && !p.Combat.Health.Dead && t < 300)
                {
                    t += 1 / 60f;
                    float far = (fox.Closest(P) - P).magnitude;
                    if (fox.Now != act || fox.ActTime < seen)
                    {
                        act = fox.Now;
                        did = false;
                        used[act] = (used.TryGetValue(act, out var n) ? n : 0) + 1;
                        if (act == FoxBoss.Act.Broken) broken++;
                        plan = (act == FoxBoss.Act.Sweep ? .62f : act == FoxBoss.Act.Pounce ? .36f : 9) + UnityEngine.Random.Range(-jitter, jitter);
                        if (UnityEngine.Random.value < miss) plan = 99;
                    }
                    seen = fox.ActTime;
                    var c = p.Controls.script;
                    c.guardHeld = false;
                    c.move = Vector2.zero;
                    if ((act == FoxBoss.Act.Sweep || act == FoxBoss.Act.Pounce) && !did && fox.ActTime >= plan) { did = true; c.guard = true; }
                    else if (fox.Lurking)
                    {
                        // 映り込みを目で追って、そちらへ体を向ける
                        var to = Flat(fox.transform.position - P);
                        if (plan < 50 && Vector3.Angle(p.transform.forward, to) > 25) { p.View.yaw = Mathf.MoveTowardsAngle(p.View.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 3); c.move = Vector2.up; c.slow = true; }
                    }
                    else if (act == FoxBoss.Act.Pounce || act == FoxBoss.Act.Sink || act == FoxBoss.Act.Unmask) { }
                    else if (fox.CanExecute && fox.ActTime > .6f && fox.ActTime < .8f + greed && Now != "ExecuteAction") { if (far > 2) c.move = Vector2.up; c.finish = true; }
                    else if (p.Combat.Crest >= 5 && UnityEngine.Random.value < greed * .05f) c.ultimate = true;
                    else if (act == FoxBoss.Act.Charge)
                    {
                        if (!did && plan < 50 && fox.ActTime > 1.05f && far < 4 + UnityEngine.Random.Range(-14, 14) * jitter) { did = true; c.move = Vector2.right; c.step = true; }
                    }
                    else if (act != FoxBoss.Act.Sweep || fox.ActTime > .95f)
                    {
                        bool fire = FoxFire.Count > 0 && UnityEngine.Object.FindObjectsByType<FoxFire>(FindObjectsSortMode.None).Any(f => (f.transform.position - P).magnitude < 3);
                        if (far > 2.2f && !fire) c.move = Vector2.up;
                        else if (UnityEngine.Random.value < greed * .16f && (far < 2.4f || fire)) c.attack = true;
                    }
                    if (p.Combat.Mirror.Count > 0 && far > 3 && UnityEngine.Random.value < greed * .02f) { c.flip = true; }
                    p.Controls.script = c;
                    if (!fox.Second) half = t;
                    if (p.State != state)
                    {
                        state = p.State;
                        if (state == "Climb") finishes++;
                        if (Now == "OugiAction" && state == "IaiStance") ougis++;
                        if (Now == "FlipAction") flips++;
                        if (state.StartsWith("Parry")) { if (p.Combat.CounterReady) perfect++; else parry++; }
                        if (state == "Hurt") hurt++;
                    }
                    if (CombatTime.Slowed && !wasSlow && Now == "DodgeAction") evade++;
                    wasSlow = CombatTime.Slowed;
                    yield return 1;
                }
                if (p.Combat.Health.Dead) left += fox.Health / fox.maxHealth; else wins++;
                total += t;
                p.Controls.script = new PlayerCommands { face = -1 };
                fox.Settle();
                yield return 5;
            }
            Debug.Log($"SAKURA BOT {name}: 勝ち {wins}/{Rounds} 平均 {total / Rounds:F0}秒 負けたときの残り {(wins < Rounds ? left / (Rounds - wins) : 0):P0} 弾き {parry} 完全 {perfect} 見切り {evade} 被弾 {hurt} 崩し {broken} 断妖 {finishes} 奥義 {ougis} 鏡転 {flips} 最後の回の第一形態 {half:F0}秒 技 {string.Join(" ", used.Where(u => u.Key != FoxBoss.Act.Stalk).Select(u => u.Key + ":" + u.Value))}");
        }
    }
}
