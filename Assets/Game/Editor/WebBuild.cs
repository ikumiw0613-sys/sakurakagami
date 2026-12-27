// ブラウザ向けの書き出し: メニュー 桜鏡 → Web に書き出す (Builds/web)
using System; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering;
public static class WebBuild
{
    [MenuItem("桜鏡/Web に書き出す")] public static void Menu() => Make();
    public static void Run() { var ok = Make(); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }
    static bool Make()
    {
        var w = NamedBuildTarget.WebGL; PlayerSettings.companyName = "Sakurakagami"; PlayerSettings.productName = "SAKURAKAGAMI"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.WebGL.template = "PROJECT:Sakura"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        PlayerSettings.runInBackground = true; PlayerSettings.SetManagedStrippingLevel(w, ManagedStrippingLevel.Low); PlayerSettings.stripEngineCode = true; PlayerSettings.gcIncremental = true; QualitySettings.vSyncCount = 1;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SceneBuilder.ScenePath }, locationPathName = "Builds/web", target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None }); Debug.Log($"BUILD {r.summary.result} {r.summary.totalSize / 1048576}MB {r.summary.totalTime.TotalSeconds:F0}s errors {r.summary.totalErrors}"); return r.summary.result == BuildResult.Succeeded;
    }
}
