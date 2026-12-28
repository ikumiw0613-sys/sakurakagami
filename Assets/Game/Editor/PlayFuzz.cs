// でたらめな操作を大量に流し、状態の食い違い(行動がないのに手を振る姿のまま滑る等)を探す (-seed 番号)
using System; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class PlayFuzz
{
    static int last = -1, f, bad, seed; static Chapter.Step step; static Chapter tale; static Keyboard kb; static System.Random rnd; static readonly Queue<string> log = new Queue<string>(); static readonly HashSet<Key> held = new HashSet<Key>(); const int End = 9000;
    static readonly Key[] Use = { Key.W, Key.A, Key.S, Key.D, Key.LeftShift, Key.C, Key.Space, Key.R, Key.R, Key.R, Key.Digit1, Key.Escape, Key.J, Key.J, Key.J, Key.K, Key.K, Key.LeftShift, Key.X, Key.Tab, Key.Enter, Key.F, Key.F, Key.E, Key.E, Key.Q };
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-seed"); seed = i >= 0 ? int.Parse(a[i + 1]) : 1; f = bad = 0; kb = null; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; if (Time.frameCount == last) return; last = Time.frameCount;
        try { Step(); f++; } catch (Exception e) { Debug.LogException(e); Quit(1); }
    }
    static void Quit(int code) { EditorApplication.update -= Tick; Debug.Log($"SAKURA fuzz finished seed {seed} {f} frames, bad {bad} | {string.Join(" ", used)}"); EditorApplication.Exit(code); }
    // 行動がないのに剣戟の姿のまま、刀の場所と構えが合わない、時間が止まったまま、場外へ出た
    static readonly Dictionary<string, int> used = new Dictionary<string, int>();
    static int stuck; static bool was; static Vector3 prev;
    static bool Odd(PlayerController p)
    {
        bool free = p.State == PlayerAnimation.Locomotion || p.State == PlayerAnimation.Jump || p.State == PlayerAnimation.Land || p.Anim.Posed || tale && tale.story.Talking;   // 会話の中では、場面の姿勢をとる
        stuck = CombatTime.Player == 0 ? stuck + 1 : 0; var q = p.transform.position;
        return !p.Action && !free || p.Action && free && !(p.Action is WaveAction) || p.Combat.Sword.InHand != p.Combat.Armed || stuck > 60 || float.IsNaN(q.x) || q.y < -1.6f || Mathf.Abs(q.x) > 40 && Mathf.Abs(q.x - 1500) > 42;
    }
    static void Step()
    {
        var p = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        bool pro = Array.IndexOf(Environment.GetCommandLineArgs(), "-pro") >= 0; var opening = UnityEngine.Object.FindFirstObjectByType<Prologue>(); if (kb == null) opening.Choose(pro ? 0 : 1);   // -pro: 序章から始める
        if (kb == null) { rnd = new System.Random(seed); held.Clear(); log.Clear(); var s = InputSystem.settings; s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>(); kb.MakeCurrent(); }
        log.Enqueue($"{f} {p.State} t{p.Anim.StateTime:F2} v{p.Speed:F2} x{p.transform.position.x:F1} y{p.transform.position.y:F2} z{p.transform.position.z:F1} 床{p.Motor.OnGround} act {(p.Action ? p.Action.GetType().Name : "-")} play {p.Session.Playing} [{string.Join(",", held)}]"); if (log.Count > 14) log.Dequeue();
        bool wrong = p.Session.Playing && ((p.State == PlayerAnimation.Wave) != (p.Action is WaveAction) || (p.State == PlayerAnimation.Wave && p.Speed > .6f) || Odd(p) || (p.State == PlayerAnimation.Jump && p.Anim.StateTime > 6) || (p.State == PlayerAnimation.Land && p.Anim.StateTime > 1));
        if (wrong) { bad++; Debug.LogError("SAKURA FAIL 状態の食い違い\nSAKURA " + string.Join("\nSAKURA ", log)); Quit(1); return; }
        if (pro && opening.Running && f % 700 == 699) { var v = opening.village; string to = opening.Now switch { Prologue.Step.Home => "bridge_n", Prologue.Step.Cherry => "cherry", Prologue.Step.Return => "door", Prologue.Step.Night => "bell", Prologue.Step.Torii => "torii", Prologue.Step.Part => "torii_up", Prologue.Step.Mirror => "mirror", _ => null }; if (to != null) p.Motor.Warp(v[to] + Vector3.up * .1f + (to == "torii_up" ? Vector3.forward : Vector3.zero)); }   // でたらめな操作では着かないので、ときどき次の場所へ運ぶ
        if (opening.Charms > 1 || opening.Running && opening.village.Time != Village.Hour.Night && !opening.sister.isActiveAndEnabled) { bad++; Debug.LogError("SAKURA FAIL 序章の食い違い " + opening.Now); Quit(1); return; } if (pro && f % 1500 == 0) Debug.Log($"SAKURA fuzz {f} 序章 {opening.Now}");
        if (f == 60 && !pro) { p.Motor.Warp(new Vector3(6, .1f, 8)); }   // 妖狐のそばから始め、戦いながら試す
        { var q = p.transform.position; bool outside = Mathf.Abs(q.x) > 34.5f || q.z < -26 || q.z > 29.5f && q.y < 1; if (outside && !was) Debug.Log($"SAKURA fuzz {f} 柵の外へ {q} 前 {prev} {p.State} 妖狐 {UnityEngine.Object.FindFirstObjectByType<FoxBoss>().Now}"); was = outside; prev = q; }
        if (f % 1500 == 0) { var d = UnityEngine.Object.FindFirstObjectByType<Duel>(); Debug.Log($"SAKURA fuzz {f} {d.Now} 妖狐 {d.fox.Now} {d.fox.Health:F0} 体力 {p.Combat.Health.Current:F0}"); }
        // 技と第二形態まで必ず通るように、紋をためる・鏡影を出す・崩す・面を割る
        if (f % 400 == 200) p.Combat.Gain(5); if (f % 350 == 100) p.Combat.Mirror.Leave(p.transform.position, p.transform.rotation); { var x = p.Combat.Foe; if (x && x.Lockable && !x.Broken && f % 700 == 300) for (int i = 0; i < 9 && !x.Broken; i++) x.Deflected(false, p.transform.position); if (x && x.Lockable && f % 2500 == 1200) x.TakeDamage(new Damage { amount = 1600, source = p.gameObject }); if (p.Action) used[p.Action.GetType().Name] = used.TryGetValue(p.Action.GetType().Name, out var c0) ? c0 + 1 : 1; if (x) used[x.Doing] = used.TryGetValue(x.Doing, out var c1) ? c1 + 1 : 1; }
        // でたらめでは話の先まで届かないので、ときどき次の所へ運ぶ。鏡鎮めのあいだは E を押し続ける
        tale = opening.duel.chapter; bool calm = opening.duel.Now == Duel.Phase.Quiet || opening.duel.Now == Duel.Phase.Won;
        if (f % 150 == 149 && !opening.Running && calm && tale.Now != Chapter.Step.None && tale.Now != Chapter.Step.Done && !opening.story.Talking && !p.Controls.Muted) { var g = tale.Goal; p.Motor.Warp(new Vector3(g.x + 1.2f, .1f, g.z)); }
        if (tale.Now != step) { step = tale.Now; Debug.Log($"SAKURA fuzz {f} 第一章 {step}"); }
        if (f >= End) { Quit(0); return; }
        Time.captureDeltaTime = seed % 2 == 1 ? 1f / 60 : rnd.NextDouble() < .7 ? .016f + (float)rnd.NextDouble() * .05f : .1f + (float)rnd.NextDouble();   // 偶数の種は処理落ちを混ぜる
        if (rnd.NextDouble() < .01) { p.gameObject.SendMessage("Pause"); if (rnd.NextDouble() < .5) p.gameObject.SendMessage("Begin"); } else if (p.Session.Paused && rnd.NextDouble() < .3) p.gameObject.SendMessage("Begin");   // 起動画面(HTML)からの呼び出し
        for (int i = 0; i < 2; i++) if (rnd.NextDouble() < .18) { var k = Use[rnd.Next(Use.Length)]; if (!held.Remove(k)) held.Add(k); }
        if (rnd.NextDouble() < .05) held.Clear(); if (tale.Now == Chapter.Step.Hold && f % 600 < 300) { held.Clear(); held.Add(Key.E); } InputSystem.QueueStateEvent(kb, new KeyboardState(new List<Key>(held).ToArray()));
    }
}
