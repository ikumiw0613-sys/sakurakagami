// 操作感の記録(剣戟は外し、歩き・跳躍・カメラだけを見る): 決まったキーとマウスの入力を毎フレーム送り、位置・向き・カメラ・アニメを CSV に書く (-trace 名前)。Tools/trace_diff.py で比べる
using System; using System.IO; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.InputSystem.Utilities;
public static class PlayTrace
{
    static int last = -1, f; static Keyboard kb; static Mouse ms; static StringBuilder sb; static Transform body, cam; static Animator an; const int End = 1180;
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; f = 0; last = -1; sb = null; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; Time.captureFramerate = 60; if (Time.frameCount == last) return; last = Time.frameCount;
        try { Step(); f++; } catch (Exception e) { Debug.LogException(e); EditorApplication.update -= Tick; EditorApplication.Exit(1); }
    }
    static void Step()
    {
        if (sb == null)
        {
            sb = new StringBuilder("f,x,y,z,ry,cx,cy,cz,cpitch,cyaw,fov,move,rate,state,ntime\n"); var p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); PlayCombat.Strip(p); body = p.transform; cam = Camera.main.transform; an = p.GetComponentInChildren<Animator>();
            var s = InputSystem.settings; s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>(); ms = InputSystem.AddDevice<Mouse>(); kb.MakeCurrent(); ms.MakeCurrent();
        }
        bool In(int a, int b) => f >= a && f < b; var ks = new KeyboardState();
        if (In(90, 330) || In(470, 640) || In(1000, 1120)) ks.Press(Key.W); if (In(240, 330) || In(860, 960) || In(1040, 1120)) ks.Press(Key.LeftShift); if (In(480, 560)) ks.Press(Key.A); if (In(860, 960)) ks.Press(Key.D); if (In(560, 640)) ks.Press(Key.C);
        if (In(400, 404) || In(500, 520) || In(900, 903) || In(930, 936) || In(1060, 1063)) ks.Press(Key.Space); if (In(700, 703)) ks.Press(Key.R); if (In(790, 793)) ks.Press(Key.Digit1); if (In(820, 823)) ks.Press(Key.S); InputSystem.QueueStateEvent(kb, ks);
        var m = new MouseState { position = new Vector2(400, 300) }; if (In(60, 63)) m = m.WithButton(MouseButton.Left); if (In(260, 320)) m.delta = new Vector2(9, 3); if (In(600, 660)) m.delta = new Vector2(-14, -4); if (In(840, 850)) m.scroll = new Vector2(0, 1); if (In(970, 976)) m.scroll = new Vector2(0, -1); if (In(1000, 1050)) m.delta = new Vector2(6, 0); InputSystem.QueueStateEvent(ms, m);
        var b = body.position; var c = cam.position; var e = cam.eulerAngles; var st = an.GetCurrentAnimatorStateInfo(0); FormattableString line = $"{f},{b.x:R},{b.y:R},{b.z:R},{body.eulerAngles.y:R},{c.x:R},{c.y:R},{c.z:R},{e.x:R},{e.y:R},{Camera.main.fieldOfView:R},{an.GetFloat("Move"):R},{an.GetFloat("Rate"):R},{st.shortNameHash},{st.normalizedTime:R}\n"; sb.Append(FormattableString.Invariant(line));
        if (f < End) return; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-trace"); File.WriteAllText($"Logs/trace_{(i >= 0 ? a[i + 1] : "now")}.csv", sb.ToString()); InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(ms); EditorApplication.update -= Tick; Debug.Log($"SAKURA trace {f} frames"); EditorApplication.Exit(0);
    }
}
