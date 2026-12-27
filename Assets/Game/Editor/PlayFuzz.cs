// でたらめな操作を大量に流し、状態の食い違い(行動がないのに手を振る姿のまま滑る等)を探す (-seed 番号)
using System; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class PlayFuzz
{
    static int last = -1, f, bad, seed; static Keyboard kb; static System.Random rnd; static readonly Queue<string> log = new Queue<string>(); static readonly HashSet<Key> held = new HashSet<Key>(); const int End = 9000;
    static readonly Key[] Use = { Key.W, Key.A, Key.S, Key.D, Key.LeftShift, Key.C, Key.Space, Key.R, Key.R, Key.R, Key.Digit1, Key.Escape };
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-seed"); seed = i >= 0 ? int.Parse(a[i + 1]) : 1; f = bad = 0; kb = null; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; if (Time.frameCount == last) return; last = Time.frameCount;
        try { Step(); f++; } catch (Exception e) { Debug.LogException(e); Quit(1); }
    }
    static void Quit(int code) { EditorApplication.update -= Tick; Debug.Log($"SAKURA fuzz seed {seed} {f} frames, bad {bad}"); EditorApplication.Exit(code); }
    static void Step()
    {
        var p = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if (kb == null) { rnd = new System.Random(seed); held.Clear(); log.Clear(); var s = InputSystem.settings; s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>(); kb.MakeCurrent(); }
        log.Enqueue($"{f} {p.State} t{p.Anim.StateTime:F2} v{p.Speed:F2} y{p.transform.position.y:F2} 床{p.Motor.OnGround} act {(p.Action ? p.Action.GetType().Name : "-")} play {p.Session.Playing} [{string.Join(",", held)}]"); if (log.Count > 14) log.Dequeue();
        bool wrong = p.Session.Playing && ((p.State == PlayerAnimation.Wave) != (p.Action is WaveAction) || (p.State == PlayerAnimation.Wave && p.Speed > .6f) || (p.State == PlayerAnimation.Jump && p.Anim.StateTime > 6) || (p.State == PlayerAnimation.Land && p.Anim.StateTime > 1));
        if (wrong) { bad++; Debug.LogError("SAKURA FAIL 状態の食い違い\nSAKURA " + string.Join("\nSAKURA ", log)); Quit(1); return; }
        if (f >= End) { Quit(0); return; }
        Time.captureDeltaTime = seed % 2 == 1 ? 1f / 60 : rnd.NextDouble() < .7 ? .016f + (float)rnd.NextDouble() * .05f : .1f + (float)rnd.NextDouble();   // 偶数の種は処理落ちを混ぜる
        if (rnd.NextDouble() < .01) { p.gameObject.SendMessage("Pause"); if (rnd.NextDouble() < .5) p.gameObject.SendMessage("Begin"); } else if (p.Session.Paused && rnd.NextDouble() < .3) p.gameObject.SendMessage("Begin");   // 起動画面(HTML)からの呼び出し
        for (int i = 0; i < 2; i++) if (rnd.NextDouble() < .18) { var k = Use[rnd.Next(Use.Length)]; if (!held.Remove(k)) held.Add(k); }
        if (rnd.NextDouble() < .05) held.Clear(); InputSystem.QueueStateEvent(kb, new KeyboardState(new List<Key>(held).ToArray()));
    }
}
