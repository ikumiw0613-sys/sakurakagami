// Unity を普通の窓で開いて再生し、Game 画面をそのまま撮る確認: Unity.exe -projectPath . -executeMethod EditorPlayCheck.Run (-batchmode は付けない)
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class EditorPlayCheck
{
    const string Key_ = "sakura_editorplay"; static int last = -1, step; static float t0, next; static int f0; static Keyboard kb;
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); SessionState.SetBool(Key_, true); EditorSettings.enterPlayModeOptionsEnabled = false; EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Hook() { if (SessionState.GetBool(Key_, false)) EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == last) return; last = Time.frameCount; float t = Time.timeSinceLevelLoad; var p = Object.FindFirstObjectByType<PlayerController>(); if (!p) return;
        if (step == 0 && t > 4) { step++; System.IO.Directory.CreateDirectory("Shots"); ScreenCapture.CaptureScreenshot("Shots/editor_wait.png"); var s = InputSystem.settings; s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kb = InputSystem.AddDevice<Keyboard>(); kb.MakeCurrent(); }
        if (step >= 2 && step < 4 && t > next) { next = t + .5f; var k = Keyboard.current; Debug.Log($"SAKURA t {t:F1} step {step} speed {p.Speed:F2} z {p.transform.position.z:F2} mine {k == kb} W {k?.wKey.isPressed} real {string.Join(",", InputSystem.devices)}"); }
        if (step == 1 && t > 5) { step++; InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W)); }
        else if (step == 2 && t > 7.5f) { step++; InputSystem.QueueStateEvent(kb, new KeyboardState()); t0 = Time.realtimeSinceStartup; f0 = Time.frameCount; }
        else if (step == 3 && t > 10.5f) { step++; Debug.Log($"SAKURA editor play: playing {p.Session.Playing} pos {p.transform.position} fps {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):F0} screen {Screen.width}x{Screen.height}"); ScreenCapture.CaptureScreenshot("Shots/editor_play.png"); }
        else if (step == 4 && t > 11.5f) { SessionState.SetBool(Key_, false); InputSystem.RemoveDevice(kb); EditorApplication.Exit(p.Session.Playing ? 0 : 1); }
    }
}
