// 第二章の撮影: 再生して、決めた場所と水位で Shots/ に書き出す (-shots "dry:hill,wet:hill")。「dry:」は渇水、「wet:」は通水後
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class SuikyoShots
{
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    public static void Run() { SuikyoStory.Silent = true; EditorSceneManager.OpenScene(SceneBuilder.SuikyoPath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; frame = idx = fails = 0; todo = null; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    public static void BuildAndRun() { SceneBuilder.BuildSuikyo(); Run(); }
    static int frame, idx, fails, settle; static List<string> todo;
    // つぐみの位置(場所の名前か座標)と、向き。座標のあとに見る先があれば、つぐみを写さない決まった視点
    static readonly Dictionary<string, (string place, float yaw, float pitch)> Stand = new Dictionary<string, (string, float, float)> {
        ["start"] = ("sando", 2, 4), ["hill"] = ("hill", 12, 9), ["hill_left"] = ("hill", -46, 9), ["hill_right"] = ("hill", 38, 9), ["village"] = ("village", 150, 8), ["bed"] = ("bed", 110, 5), ["intake"] = ("intake", 50, 8), ["marsh"] = ("marsh", 62, 8), ["cloister"] = ("cloister", 80, 6), ["shrine"] = ("shrine", 0, 8), ["under"] = ("under", -50, 5), ["gate"] = ("gate", 0, -6), ["pool"] = ("pool", 70, 4), ["terrace"] = ("terrace", 135, 8), ["grove"] = ("grove", 200, 4), ["ruin"] = ("ruin", 330, 10) };
    static readonly Dictionary<string, (Vector3 p, Vector3 look, float fov)> Fixed = new Dictionary<string, (Vector3, Vector3, float)> {
        ["hole"] = (new Vector3(5.2f, 6.4f, 10.5f), new Vector3(8, 1.5f, 15.5f), 55), ["hole2"] = (new Vector3(-22, 7, 74), new Vector3(-25, 2, 68.5f), 55),
        ["all"] = (new Vector3(-6, 120, -150), new Vector3(-2, 0, 8), 60), ["top"] = (new Vector3(-6, 230, -10), new Vector3(-6, 0, -9.9f), 62), ["view"] = (new Vector3(78, 7.8f, 11.5f), new Vector3(-17, 0, 18), 40), ["wheel"] = (new Vector3(-78, 5.5f, -6), new Vector3(-95, 4, 8), 50), ["door"] = (new Vector3(-6.4f, 14.2f, -103), new Vector3(-4.6f, 15.2f, -92), 55), ["rope"] = (new Vector3(-31, 7, -109), new Vector3(-39, 6, -104), 50), ["weir"] = (new Vector3(60, 12, 70), new Vector3(76, 6, 79), 55), ["pier"] = (new Vector3(-50, 8, 60), new Vector3(-68, 3, 66), 55), ["halls"] = (new Vector3(80, 11, -6), new Vector3(101, 4, 8), 60), ["draw"] = (new Vector3(84, 9.5f, 20), new Vector3(92, 5, 10), 60), ["stones"] = (new Vector3(20, 6, -44), new Vector3(44, 1, -26), 60), ["isle"] = (new Vector3(-8, 9, -2), new Vector3(8, 2, 16), 60), ["dock"] = (new Vector3(-66, 7, 20), new Vector3(-78, 3, 30), 55), ["gatefar"] = (new Vector3(-20, 6, 40), new Vector3(-25, 12, 84), 55), ["bgate"] = (new Vector3(88, 7, -7), new Vector3(94, 5, -13), 55) };
    // 場所の名前がない所に立つ、つぐみの視点
    static readonly Dictionary<string, (Vector3 p, float yaw, float pitch)> Spot = new Dictionary<string, (Vector3, float, float)> { ["upper"] = (new Vector3(96.5f, 5.4f, 10.2f), 84, 13), ["ledge"] = (new Vector3(98.4f, 3.3f, 9.9f), 82, 16), ["upper2"] = (new Vector3(95.2f, 5.4f, 13.3f), -72, 10), ["lower"] = (new Vector3(96, .95f, .9f), 82, 6), ["court"] = (new Vector3(103.0f, .95f, 6.4f), -40, -7), ["look"] = (new Vector3(78.4f, 6.2f, 12.2f), -82, 8), ["calm"] = (new Vector3(5.6f, 3.0f, 12.4f), -40, 7), ["door"] = (new Vector3(-5.6f, 10.6f, -101), 8, 4), ["tunnel"] = (new Vector3(26.8f, -6.6f, 51), -20, 6), ["hall"] = (new Vector3(95.4f, 5.4f, 11), 100, 14), ["down"] = (new Vector3(-6, 17, -66), -60, 10) };
    static bool Has(string k) => Environment.GetCommandLineArgs().Contains(k);
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; frame++; Time.captureFramerate = 30; if (frame == 5) UnityEngine.Object.FindFirstObjectByType<PlayerController>().Controls.scripted = true; if (frame < 85) return;   // 起動画面の構図から移り終わるまで待つ
        todo ??= Arg("-shots", "dry:hill,wet:hill").Split(',').ToList();
        if (idx >= todo.Count) { EditorApplication.update -= Tick; Debug.Log("SHOTS done"); EditorApplication.Exit(fails == 0 ? 0 : 1); return; }
        var n = todo[idx]; bool wet = n.StartsWith("wet:"); var key = n.Substring(n.IndexOf(':') + 1); var ch = UnityEngine.Object.FindFirstObjectByType<Suikyo>(); var pc = ch.player;
        try
        {
            if (settle == 0)
            {
                pc.Controls.scripted = true; if (ch.water.Flooded != wet) ch.water.Set(wet);
                if (Spot.TryGetValue(key, out var at)) { if (!Has("-guide")) ch.Visit("cloister"); pc.Motor.Warp(at.p + Vector3.up * .05f); pc.transform.rotation = Quaternion.Euler(0, at.yaw, 0); pc.View.yaw = at.yaw; pc.View.Snap(); }
                if (Stand.TryGetValue(key, out var s)) { ch.Visit(s.place); pc.transform.rotation = Quaternion.Euler(0, s.yaw, 0); } settle = 1; return;
            }
            if (Spot.TryGetValue(key, out var o)) { pc.View.yaw = o.yaw; pc.View.pitch = o.pitch; }
            if (Stand.TryGetValue(key, out var q)) { pc.View.yaw = q.yaw; pc.View.pitch = q.pitch; }
            if (Has("-guide")) { var g = UnityEngine.Object.FindFirstObjectByType<Guide>(); g.patience = .1f; foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = pc.View.cam; c.planeDistance = .5f; } }   // 画面の案内と、導きの灯りも写す
            if (++settle < (Has("-guide") ? 75 : 24)) return;
            settle = 0; idx++; Shoot(n.Replace(':', '_'), pc, key);
        }
        catch (Exception e) { Debug.LogException(e); fails++; settle = 0; idx++; }
    }
    static void Shoot(string n, PlayerController pc, string key)
    {
        var cam = pc.View.cam; Vector3 op = cam.transform.position; var oq = cam.transform.rotation; float of = cam.fieldOfView; var refl = UnityEngine.Object.FindFirstObjectByType<PlanarReflection>(); var ch = UnityEngine.Object.FindFirstObjectByType<Suikyo>();
        if (Fixed.TryGetValue(key, out var v)) { cam.transform.position = v.p; cam.transform.LookAt(v.look); cam.fieldOfView = v.fov; Shader.SetGlobalVector("_SkVeil", Vector4.zero); refl.height = key is "stones" or "halls" or "draw" ? ch.water.Marsh : ch.water.Lake; }
        int w = 1600, h = 900; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; SakuraWorld.I.Push(); refl.Refresh(); foreach (var sc in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None)) sc.Draw(cam); refl.mirror.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes("Shots/s_" + n + ".jpg", t.EncodeToJPG(90)); cam.targetTexture = null; RenderTexture.active = null; rt.Release(); cam.transform.SetPositionAndRotation(op, oq); cam.fieldOfView = of; Debug.Log($"SHOT {n} {pc.transform.position} カメラ {op}");
    }
}
