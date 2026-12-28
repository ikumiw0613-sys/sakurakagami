// Phase 1〜3 比較検証用ベンチマーク＆撮影ツール:
// Unity -batchmode -executeMethod GraphicsBench.Run -tag before -level 2
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GraphicsBench
{
    static string Arg(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    static IEnumerator<int> run;
    static int wait, lastFrame, fails;
    static string tag;
    static int level;

    static ProfilerRecorder recDraw, recSetPass, recTris, recShadowCasters;

    public static void Run()
    {
        tag = Arg("-tag", "before");
        level = int.Parse(Arg("-level", "2"));
        EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        run = Routine();
        wait = fails = 0;
        lastFrame = -1;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        if (--wait > 0) return;
        try
        {
            if (run.MoveNext()) { wait = run.Current; return; }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            fails++;
        }
        CleanupRecorders();
        EditorApplication.update -= Tick;
        Debug.Log($"BENCH done tag={tag} level={level} fails={fails}");
        EditorApplication.Exit(fails == 0 ? 0 : 1);
    }

    static void StartRecorders()
    {
        recDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        recSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        recTris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        recShadowCasters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
    }

    static void CleanupRecorders()
    {
        if (recDraw.Valid) recDraw.Dispose();
        if (recSetPass.Valid) recSetPass.Dispose();
        if (recTris.Valid) recTris.Dispose();
        if (recShadowCasters.Valid) recShadowCasters.Dispose();
    }

    static IEnumerator<int> Routine()
    {
        StartRecorders();
        yield return 15;

        var p = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        var duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        var pro = duel.prologue;
        var quality = UnityEngine.Object.FindFirstObjectByType<Quality>();
        var world = UnityEngine.Object.FindFirstObjectByType<SakuraWorld>();

        p.Controls.scripted = true;
        duel.story.Off = true;
        pro.Choose(0);
        if (!p.Session.Playing) p.Session.Begin();
        quality.SetLevel(level);
        yield return 25;

        if (duel.story.Talking) { duel.story.PressSkip = true; yield return 5; }
        yield return 10;

        DumpDiagnostics(p, quality, world);

        string dir = Path.Combine("Shots", $"bench_{tag}_L{level}");
        Directory.CreateDirectory(dir);
        var csv = new List<string> { "scene,level,renderScale,resW,resH,avgFps,avgMs,p95Ms,drawCalls,setPassCalls,triangles,shadowCasters" };

        Vector3 V(float x, float y, float z) => pro.village.World(new Vector3(x, y, z));

        // 1. 序章開始時の村の全景
        foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "01_village",
            tsugumiAt: V(-6.3f, 1.20f, -26.2f), tsugumiYaw: 28,
            hiwaAt: V(-5.1f, 1.20f, -25.4f), hiwaYaw: -110,
            camPos: V(-8.0f, 2.35f, -29.2f), camLook: V(1.5f, 2.0f, -10f), fov: 50,
            runMove: false)) yield return w;

        // 2. つぐみの顔のアップ（昼の里）
        {
            var tAt = V(-6.3f, 1.20f, -26.2f);
            var eye = tAt + Vector3.up * 1.40f;
            var fwd = Quaternion.Euler(0, 155, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, 155, 0) * Vector3.right;
            foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "02_face",
                tsugumiAt: tAt, tsugumiYaw: 155,
                hiwaAt: V(-10f, 1.2f, -29f), hiwaYaw: 0,
                camPos: eye + fwd * 1.15f + right * 0.16f + Vector3.up * 0.02f, camLook: eye - Vector3.up * 0.04f, fov: 30,
                runMove: false)) yield return w;
        }

        // 3. 姉妹が木橋を渡る場面（足元の接地感）
        foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "03_bridge",
            tsugumiAt: V(-0.35f, 1.05f, 0.2f), tsugumiYaw: 5,
            hiwaAt: V(0.55f, 1.05f, -0.7f), hiwaYaw: 5,
            camPos: V(-0.9f, 2.15f, -4.6f), camLook: V(0.15f, 1.45f, 1.8f), fov: 48,
            runMove: true)) yield return w;

        Vector3 Snap(Vector3 q) => Physics.Raycast(q + Vector3.up * 4, Vector3.down, out var h, 10, 1, QueryTriggerInteraction.Ignore) ? h.point : q;

        // 4. 一本桜へ走る坂道（足元と影・草地）
        foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "04_slope",
            tsugumiAt: Snap(V(11.4f, 1.85f, 15.6f)), tsugumiYaw: 72,
            hiwaAt: Snap(V(13.8f, 2.05f, 16.4f)), hiwaYaw: 72,
            camPos: V(7.6f, 2.75f, 13.8f), camLook: V(14.5f, 2.35f, 17.0f), fov: 50,
            runMove: true)) yield return w;

        // 5. 一本桜の下のピクニック（敷物・弁当・籠・姉妹の足元）
        foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "05_picnic",
            tsugumiAt: pro.village["cherry"], tsugumiYaw: 35,
            hiwaAt: pro.village["cherry_sis"], hiwaYaw: 110,
            camPos: V(17.1f, 3.65f, 15.8f), camLook: V(20.6f, 2.95f, 19.2f), fov: 46,
            runMove: false)) yield return w;

        // 6. 木陰と日向の境界（一本桜の木陰と日向の境界に姉妹を並べる）
        {
            var t6 = Snap(V(17.0f, 3f, 17.0f));   // 日向側
            var h6 = Snap(V(18.7f, 3f, 18.4f));   // 木陰側
            foreach (var w in PlaceAndMeasure(p, pro, dir, csv, "06_border",
                tsugumiAt: t6, tsugumiYaw: 215,
                hiwaAt: h6, hiwaYaw: 225,
                camPos: Snap(V(14.8f, 3f, 14.6f)) + Vector3.up * 1.65f, camLook: (t6 + h6) * .5f + Vector3.up * 0.95f, fov: 46,
                runMove: false)) yield return w;
        }

        // 7. 第一章・夜の桜の社（回帰確認）
        pro.enabled = false;
        pro.village.Show(false);
        pro.sister.gameObject.SetActive(false);
        yield return 10;
        p.Motor.Warp(new Vector3(-4.3f, .08f, -3.2f));
        p.transform.rotation = Quaternion.Euler(0, 32, 0);
        p.Anim.animator.Play(PlayerAnimation.Locomotion, 0, 0f);
        p.Anim.animator.SetFloat("Move", 0f);
        p.Anim.animator.Update(0);
        foreach (var w in MeasureAndShoot(p, dir, csv, "07_ch1_shrine",
            camPos: new Vector3(-2.8f, 1.45f, -6.5f), camLook: new Vector3(-3.8f, 1.15f, -2.5f), fov: 46)) yield return w;

        File.WriteAllLines(Path.Combine(dir, "metrics.csv"), csv);
        Debug.Log($"BENCH saved metrics to {dir}/metrics.csv");
    }

    static IEnumerable<int> PlaceAndMeasure(PlayerController p, Prologue pro, string dir, List<string> csv,
        string name, Vector3 tsugumiAt, float tsugumiYaw, Vector3 hiwaAt, float hiwaYaw,
        Vector3 camPos, Vector3 camLook, float fov, bool runMove)
    {
        p.CancelAction();
        p.Controls.script.move = Vector2.zero;
        p.Controls.script.dash = false;
        p.Motor.Warp(tsugumiAt);
        p.transform.rotation = Quaternion.Euler(0, tsugumiYaw, 0);
        pro.sister.gameObject.SetActive(true);
        pro.sister.Place(hiwaAt, hiwaAt + Quaternion.Euler(0, hiwaYaw, 0) * Vector3.forward * 2);

        // 歩行/走行ポーズの固定フレームを再現
        var an = p.Anim.animator;
        an.speed = runMove ? 0f : 1f;
        an.Play(PlayerAnimation.Locomotion, 0, runMove ? .22f : 0f);
        an.SetFloat("Move", runMove ? 4.2f : 0f);
        an.Update(0);
        pro.sister.animator.speed = runMove ? 0f : 1f;
        pro.sister.animator.Play(PlayerAnimation.Locomotion, 0, runMove ? .55f : 0f);
        pro.sister.animator.SetFloat("Move", runMove ? 3.8f : 0f);
        pro.sister.animator.Update(0);

        foreach (var w in MeasureAndShoot(p, dir, csv, name, camPos, camLook, fov)) yield return w;

        an.speed = 1f;
        pro.sister.animator.speed = 1f;
    }

    static IEnumerable<int> MeasureAndShoot(PlayerController p, string dir, List<string> csv,
        string name, Vector3 camPos, Vector3 camLook, float fov)
    {
        var cam = p.View.cam;
        p.View.Stage(camPos, camLook, fov, 99);
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float rScale = rp ? rp.renderScale : 1f;
        int outW = 1280, outH = 720;
        int effW = Mathf.RoundToInt(outW * rScale), effH = Mathf.RoundToInt(outH * rScale);

        var rt = new RenderTexture(outW, outH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prevRT = cam.targetTexture;
        cam.targetTexture = rt;

        // 5フレーム安定待ちしてから 25 フレーム実測
        for (int i = 0; i < 5; i++)
        {
            p.View.Stage(camPos, camLook, fov, 99);
            yield return 1;
        }

        var times = new List<float>(25);
        long drawSum = 0, setPassSum = 0, triSum = 0, shadowSum = 0;
        for (int i = 0; i < 25; i++)
        {
            p.View.Stage(camPos, camLook, fov, 99);
            yield return 1;
            times.Add(Time.unscaledDeltaTime * 1000f);
            drawSum += recDraw.Valid ? recDraw.LastValue : -1;
            setPassSum += recSetPass.Valid ? recSetPass.LastValue : -1;
            triSum += recTris.Valid ? recTris.LastValue : -1;
            shadowSum += recShadowCasters.Valid ? recShadowCasters.LastValue : -1;
        }

        // 確定フレームを撮影
        cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(camLook - camPos));
        cam.fieldOfView = fov;
        SakuraWorld.I.Push();
        var refl = UnityEngine.Object.FindFirstObjectByType<PlanarReflection>();
        if (refl && refl.mirror && refl.mirror.enabled) { refl.Refresh(); refl.mirror.Render(); }
        foreach (var sc in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None))
            if (sc.isActiveAndEnabled) sc.Draw(cam);
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(outW, outH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, outW, outH), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, $"{name}.png"), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        cam.targetTexture = prevRT;
        rt.Release();

        times.Sort();
        float avgMs = times.Average();
        float p95Ms = times[Mathf.Clamp((int)(times.Count * 0.95f), 0, times.Count - 1)];
        float avgFps = avgMs > 0.001f ? 1000f / avgMs : 0f;
        int n = times.Count;
        long avgDraw = drawSum / n, avgSetPass = setPassSum / n, avgTri = triSum / n, avgShadow = shadowSum / n;

        string line = $"{name},{level},{rScale:F2},{effW},{effH},{avgFps:F1},{avgMs:F2},{p95Ms:F2},{avgDraw},{avgSetPass},{avgTri},{avgShadow}";
        csv.Add(line);
        Debug.Log($"BENCH {tag} {line}");
    }

    static void DumpDiagnostics(PlayerController p, Quality q, SakuraWorld w)
    {
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var cam = p.View.cam;
        var cd = cam.GetUniversalAdditionalCameraData();
        Debug.Log($"DIAG Unity={Application.unityVersion} ColorSpace={QualitySettings.activeColorSpace} RP={rp?.name} level={q.level}");
        if (rp)
            Debug.Log($"DIAG URP renderScale={rp.renderScale} MSAA={rp.msaaSampleCount} shadowDist={rp.shadowDistance} cascades={rp.shadowCascadeCount} split2={rp.cascade2Split} map={rp.mainLightShadowmapResolution} depthBias={rp.shadowDepthBias} normalBias={rp.shadowNormalBias}");
        Debug.Log($"DIAG Light intensity={w.moon.intensity} color={w.moon.color} rot={w.moon.transform.eulerAngles} shadowStrength={w.moon.shadowStrength} shadows={w.moon.shadows}");
        Debug.Log($"DIAG Ambient mode={RenderSettings.ambientMode} sky={RenderSettings.ambientSkyColor} eq={RenderSettings.ambientEquatorColor} gnd={RenderSettings.ambientGroundColor}");
        Debug.Log($"DIAG Camera AA={cd.antialiasing} AAQ={cd.antialiasingQuality} post={cd.renderPostProcessing} hdr={cam.allowHDR} fov={cam.fieldOfView}");

        var seen = new HashSet<Material>();
        foreach (var r in p.GetComponent<Wardrobe>().Now.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !seen.Add(m)) continue;
                string col = m.HasProperty("_Color") ? m.GetColor("_Color").ToString("F2") : "-";
                string shd = m.HasProperty("_ShadeColor") ? m.GetColor("_ShadeColor").ToString("F2") : "-";
                string toony = m.HasProperty("_ShadingToonyFactor") ? m.GetFloat("_ShadingToonyFactor").ToString("F2") : "-";
                string shift = m.HasProperty("_ShadingShiftFactor") ? m.GetFloat("_ShadingShiftFactor").ToString("F2") : "-";
                string gi = m.HasProperty("_GiEqualization") ? m.GetFloat("_GiEqualization").ToString("F2") : "-";
                string rim = m.HasProperty("_RimColor") ? m.GetColor("_RimColor").ToString("F2") : "-";
                string outW = m.HasProperty("_OutlineWidth") ? m.GetFloat("_OutlineWidth").ToString("F4") : "-";
                string outC = m.HasProperty("_OutlineColor") ? m.GetColor("_OutlineColor").ToString("F2") : "-";
                string kws = string.Join(",", m.shaderKeywords);
                Debug.Log($"DIAG MAT {m.name} shader={m.shader.name} col={col} shade={shd} toony={toony} shift={shift} gi={gi} rim={rim} outW={outW} outC={outC} kw=[{kws}]");
            }
        }
    }
}
