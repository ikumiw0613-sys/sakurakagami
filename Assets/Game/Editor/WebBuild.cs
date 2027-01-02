// ブラウザ向けの書き出し: メニュー 桜鏡 → Web に書き出す (Builds/web)
using System; using System.Collections.Generic; using System.IO; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
public static class WebBuild
{
    [MenuItem("桜鏡/Web に書き出す")] public static void Menu() => Make();
    public static void Run() { var ok = false; try { ok = Make(); } catch (Exception e) { Debug.LogException(e); } if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }
    static bool Make()
    {
        var w = NamedBuildTarget.WebGL; PlayerSettings.companyName = "Sakurakagami"; PlayerSettings.productName = "SAKURAKAGAMI"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.WebGL.template = "PROJECT:Sakura"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        PlayerSettings.runInBackground = true; PlayerSettings.SetManagedStrippingLevel(w, ManagedStrippingLevel.Low); PlayerSettings.stripEngineCode = true; PlayerSettings.gcIncremental = true; QualitySettings.vSyncCount = 1;
        BuildReport r; using (new ShaderSwap()) r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SceneBuilder.ScenePath, SceneBuilder.SuikyoPath, SceneBuilder.HyakkiPath }, locationPathName = "Builds/web", target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None }); Debug.Log($"BUILD {r.summary.result} {r.summary.totalSize / 1048576}MB {r.summary.totalTime.TotalSeconds:F0}s errors {r.summary.totalErrors}"); if (r.summary.result != BuildResult.Succeeded || r.summary.totalErrors > 0) return false;
        foreach (var f in new[] { "index.html", "Build/web.loader.js", "Build/web.framework.js.unityweb", "Build/web.wasm.unityweb", "Build/web.data.unityweb" }) if (!File.Exists("Builds/web/" + f)) { Debug.LogError("BUILD 書き出したはずのファイルがない: " + f); return false; }
        return true;
    }
    /// <summary>
    /// WebGL2 で動かない URP 付属シェーダー3つを、書き出しのあいだだけ空のシェーダーに差し替える。
    /// どれもこのゲームでは使われないが、入れておくと起動のたびに「not supported on this GPU」と記録される。設定ファイルは終わると元に戻す
    /// </summary>
    class ShaderSwap : IDisposable
    {
        static readonly string[] Unsupported = {
            "Packages/com.unity.render-pipelines.core/Shaders/CoreCopy.shader",                    // フレームバッファ読み取りと MSAA テクスチャが要る
            "Packages/com.unity.render-pipelines.universal/Shaders/Utils/StencilDitherMaskSeed.shader",   // シェーダーモデル 4.5 が要る
            "Packages/com.unity.render-pipelines.universal/Shaders/Debug/HDRDebugView.shader" };        // 同上。開発用の HDR 表示
        readonly Dictionary<string, byte[]> keep = new Dictionary<string, byte[]>();
        public ShaderSwap()
        {
            AssetDatabase.SaveAssets(); var stub = AssetDatabase.AssetPathToGUID("Assets/Game/Shaders/SakuraUnsupported.shader"); if (string.IsNullOrEmpty(stub)) throw new Exception("SakuraUnsupported.shader がない");
            foreach (var f in Directory.GetFiles("Assets/Settings", "*.asset")) { var s = File.ReadAllText(f); var t = s; foreach (var u in Unsupported) t = t.Replace(AssetDatabase.AssetPathToGUID(u), stub); if (t == s) continue; keep[f] = File.ReadAllBytes(f); File.WriteAllText(f, t); }
            Import();
        }
        void Import() { foreach (var f in keep.Keys) AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); }
        public void Dispose() { foreach (var k in keep) File.WriteAllBytes(k.Key, k.Value); Import(); }
    }
}
