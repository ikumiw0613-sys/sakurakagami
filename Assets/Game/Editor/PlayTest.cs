// 動作テスト: 再生モードで主人公を自動操作し、位置と状態を確かめる
using System; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class PlayTest
{
    static IEnumerator<int> run; static int wait, fails; static void Check(string n, bool ok, string v) { if (!ok) fails++; Debug.Log($"SAKURA {(ok ? "OK  " : "FAIL")} {n}: {v}"); }
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; run = Steps(); wait = 0; fails = 0; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    static int last = -1;
    static void Tick() { if (!EditorApplication.isPlaying) return; Time.captureFramerate = 60; if (Time.frameCount == last) return; last = Time.frameCount; if (--wait > 0) return; try { if (run.MoveNext()) { wait = run.Current; return; } } catch (Exception e) { Debug.LogException(e); fails++; } EditorApplication.update -= Tick; Debug.Log($"SAKURA test finished, fails {fails}"); EditorApplication.Exit(fails == 0 ? 0 : 1); }
    static void Tp(PlayerController p, Vector3 v) { var c = p.GetComponent<CharacterController>(); c.enabled = false; p.transform.position = v; c.enabled = true; }
    static IEnumerator<int> Steps()
    {
        yield return 60; var p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); Vector3 P() => p.transform.position;
        // 本物のキー入力で、始める、歩く、止める、再開する
        var st = InputSystem.settings; st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var kb = InputSystem.AddDevice<Keyboard>(); kb.MakeCurrent(); void Keys(params Key[] ks) { InputSystem.QueueStateEvent(kb, new KeyboardState(ks)); }
        Check("始める前は待つ", !p.playing, $"{p.playing}"); var b = P(); Keys(Key.W); yield return 90; Check("キーで始まり歩く", p.playing && (P() - b).magnitude > 3, $"{p.playing} {(P() - b).magnitude:F1}m"); Keys(); yield return 40; Keys(Key.Escape); yield return 5; Check("Escで止まる", !p.playing, $"{p.playing}"); Keys(); yield return 5; Keys(Key.Space); yield return 5; Check("再開する", p.playing, $"{p.playing}"); Keys(); yield return 90; InputSystem.RemoveDevice(kb);
        p.scripted = true; yield return 60; Check("接地", p.Grounded && Mathf.Abs(P().y) < .15f, $"y={P().y:F3}");
        p.yaw = 0; var a = P(); p.sMove = Vector2.up; yield return 120; Check("移動", (P() - a).z > 5 && p.Speed > 3, $"{(P() - a).magnitude:F1}m speed {p.Speed:F2}"); p.sRun = true; yield return 60; Check("ダッシュ", p.Speed > 5.5f, $"{p.Speed:F2}"); p.sRun = false; p.sMove = Vector2.zero; yield return 60; Check("停止", p.Speed < .05f, $"{p.Speed:F2}");
        float y = P().y, m = y; p.sJump = true; for (int i = 0; i < 80; i++) { m = Mathf.Max(m, P().y); yield return 1; } Check("ジャンプ", m - y > .6f && m - y < 1.5f && p.Grounded, $"高さ {m - y:F2}m 着地 {p.Grounded}");
        Tp(p, new Vector3(-4, .1f, 26)); p.sMove = Vector2.up; p.sRun = true; p.yaw = 0; for (int i = 0; i < 700 && P().z < 68; i++) yield return 1; Check("石段を上る", P().y > 16 && P().z > 65, $"{P()}");
        Tp(p, new Vector3(20, .1f, 24)); for (int i = 0; i < 240; i++) yield return 1; Check("玉垣で止まる", P().z < 29.2f, $"{P()}"); Tp(p, new Vector3(-20, .1f, -20)); p.yaw = 180; for (int i = 0; i < 200; i++) yield return 1; Check("手前の玉垣", P().z > -25.4f, $"{P()}");
        Tp(p, new Vector3(4.65f, .1f, 8)); p.yaw = 0; for (int i = 0; i < 150; i++) yield return 1; Check("鳥居の柱", new Vector2(P().x - 4.7f, P().z - 14.9f).magnitude > .95f, $"{P()}"); p.sMove = Vector2.zero; yield return 60; var cam = p.cam.transform.position; Check("カメラ", cam.y > .1f && (cam - P()).magnitude < 7, $"{cam} 距離 {(cam - P()).magnitude:F1}");
        int nan = 0; foreach (var t in p.GetComponentsInChildren<Transform>()) if (float.IsNaN(t.position.x) || (t.position - P()).magnitude > 4) nan++; Check("骨の破綻なし", nan == 0, $"{nan}");
    }
}
