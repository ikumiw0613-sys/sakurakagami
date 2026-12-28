// 確認用の撮影: 再生モードで一定時間動かしてから、決めた視点で PNG を書き出す (-shots "title,play")
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class Shots
{
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.ScenePath); SessionState.SetBool("shots", true); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    public static void BuildAndRun() { SceneBuilder.Build(); Run(); }
    static int frame, idx, fails; static Village sato; static List<string> todo;
    static readonly Dictionary<string, (Vector3 p, Vector3 look, float fov)> V = new Dictionary<string, (Vector3, Vector3, float)> {
        ["title"] = default, ["map"] = (new Vector3(-2, 62, 0), new Vector3(-2, 0, .1f), 58), ["se"] = (new Vector3(2, 3.2f, -8), new Vector3(16, .5f, -20), 62), ["sw"] = (new Vector3(-8, 3.2f, -8), new Vector3(-23, .5f, -20), 62), ["south"] = (new Vector3(-1, 4, -6), new Vector3(-1, .5f, -22), 66), ["east"] = (new Vector3(12, 3, -2), new Vector3(26, .8f, -4), 62), ["wide"] = (new Vector3(-6, 5, -16), new Vector3(3, 4, 14), 58), ["fox"] = (new Vector3(5.6f, 1.6f, 9.5f), new Vector3(10, 3.0f, 18), 52), ["foxface"] = (new Vector3(8.2f, 2.1f, 11.6f), new Vector3(9.3f, 2.2f, 15.5f), 36), ["shrine"] = (new Vector3(-4, 19, 58), new Vector3(-4, 24, 80), 60), ["stairs"] = (new Vector3(-6, 2.2f, 19), new Vector3(-5, 9, 50), 55), ["back"] = (new Vector3(-4, 21, 60), new Vector3(2, 6, 10), 55), ["tree"] = (new Vector3(-6, 1.6f, -7.5f), new Vector3(-11.5f, 4, 0), 60), ["lantern"] = (new Vector3(-2.5f, 1.4f, 7.2f), new Vector3(-4.6f, 1.6f, 9.8f), 45), ["fall"] = (new Vector3(-14.5f, 2, 25), new Vector3(-19, 6, 42), 60), ["face"] = (Vector3.zero, Vector3.zero, 26), ["body"] = (Vector3.zero, Vector3.zero, 34), 
        ["v_first"] = (S(0, 2.80f, -17.2f), S(.9f, 2.45f, 0), 48), ["v_south"] = (S(-1.2f, 2.65f, -26), S(-1, 2.05f, -6), 52), ["v_home"] = (S(-3.5f, 2.85f, -24), S(-14, 2.65f, -31), 55), ["v_bridge"] = (S(-.6f, 2.45f, -4), S(6, 1.65f, 12), 55), ["v_river"] = (S(1.4f, 2.55f, 1), S(14, 0.05f, -2), 55), ["v_west"] = (S(-1.4f, 2.55f, 1), S(-16, 1.45f, 7), 55), ["v_cherry"] = (S(13, 3.05f, 13), S(23, 6.65f, 24), 60), ["v_under"] = (S(17.4f, 4.45f, 14.4f), S(22.5f, 4.25f, 22), 58), ["v_torii"] = (S(-9.5f, 2.85f, 9.5f), S(-12, 4.05f, 24), 55), ["v_shrine"] = (S(-12.5f, 6.45f, 31), S(-19, 7.25f, 42), 58), ["v_basin"] = (S(-18.6f, 7.65f, 37), S(-23, 6.45f, 38.8f), 50), ["v_back"] = (S(18, 4.05f, 31), S(-8, 2.05f, 14), 58), ["v_valley"] = (S(9, 4.65f, 33), S(14, 4.45f, 70), 58), ["v_top"] = (S(4, 62.00f, -40), S(4, -0.55f, 6), 60),
        ["top"] = (new Vector3(0, 70, -40), new Vector3(0, 0, 25), 60) };
    static Vector3 S(float x, float y, float z) => new Vector3(1500 + x, y, z);   // 灯野の里
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; frame++; Time.captureFramerate = 30; if (frame < 50) return; todo ??= Arg("-shots", "title,play").Split(',').ToList(); if (idx >= todo.Count) { EditorApplication.update -= Tick; Debug.Log("SHOTS done"); EditorApplication.Exit(fails == 0 ? 0 : 1); return; }
        if (todo[idx].StartsWith("v_") && !sato) { sato = UnityEngine.Object.FindFirstObjectByType<Prologue>().village; sato.Show(true); frame = 40; return; }
        try { Shoot(todo[idx]); } catch (Exception e) { Debug.LogException(e); fails++; } idx++;
    }
    static void Shoot(string n)
    {
        var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); var cam = pc.View.cam; Vector3 op = cam.transform.position; var oq = cam.transform.rotation; float of = cam.fieldOfView; var pt = pc.transform;
        if (n == "play") { pc.View.yaw = 25; pc.View.pitch = 7; cam.transform.SetPositionAndRotation(pt.position + new Vector3(.4f, 1.2f, 0) - Quaternion.Euler(7, 25, 0) * Vector3.forward * 4.2f, Quaternion.Euler(7, 25, 0)); cam.fieldOfView = 48; }
        else if (n == "face" || n == "body") { float d = n == "face" ? 1.5f : 4.2f; float h = n == "face" ? 1.38f : .95f; cam.transform.position = pt.position + pt.rotation * Quaternion.Euler(0, 24, 0) * Vector3.forward * d + Vector3.up * (h + .08f); cam.transform.LookAt(pt.position + Vector3.up * h); cam.fieldOfView = V[n].fov; }
        else if (n != "title") { var v = V[n]; cam.transform.position = v.p; cam.transform.LookAt(v.look); cam.fieldOfView = v.fov; }
        int w = 1600, h_ = 900; var rt = new RenderTexture(w, h_, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; SakuraWorld.I.Push(); var pr = UnityEngine.Object.FindFirstObjectByType<PlanarReflection>(); pr.Refresh(); foreach (var sc in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None)) sc.Draw(cam); pr.mirror.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h_, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h_), 0, 0); t.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes("Shots/" + n + ".jpg", t.EncodeToJPG(90)); cam.targetTexture = null; RenderTexture.active = null; rt.Release(); cam.transform.SetPositionAndRotation(op, oq); cam.fieldOfView = of; Debug.Log("SHOT " + n);
    }
}
