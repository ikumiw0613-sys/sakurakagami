using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic;
/// <summary>画質の切り替え(0=軽い 1=標準 2=高 3=最高)と描画速度の計測。HTML から SendMessage で呼ぶ</summary>
public class Quality : MonoBehaviour
{
    public PlanarReflection reflection; public Scatter scatter; public Camera cam, mirror; public GameObject[] highOnly; public MeshRenderer petals; public int level = 2; readonly List<float> ft = new List<float>(); public float Fps { get; private set; }
    UniversalRenderPipelineAsset asset; float keepScale, keepShadow, keepLod; int keepCascades, keepMap;
    // 画質は描画設定のファイルを直接書き換えるので、元の値を控えておき、終わるときに戻す(Unity の再生でプロジェクトの設定が変わったままになるのを防ぐ)
    void Awake() { asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; keepLod = QualitySettings.lodBias; if (asset) { keepScale = asset.renderScale; keepShadow = asset.shadowDistance; keepCascades = asset.shadowCascadeCount; keepMap = asset.mainLightShadowmapResolution; } }
    void OnDestroy() { QualitySettings.lodBias = keepLod; if (asset) { asset.renderScale = keepScale; asset.shadowDistance = keepShadow; asset.shadowCascadeCount = keepCascades; asset.mainLightShadowmapResolution = keepMap; } }
    void Start() { Application.targetFrameRate = -1; SetLevel(level); }
    public void SetLevel(int l)
    {
        level = Mathf.Clamp(l, 0, 3); var a = asset; if (a) { a.renderScale = new[] { .7f, .85f, 1f, 1.25f }[level]; a.shadowDistance = new[] { 28f, 40f, 62f, 75f }[level]; a.shadowCascadeCount = new[] { 1, 2, 3, 4 }[level]; a.mainLightShadowmapResolution = new[] { 1024, 2048, 4096, 4096 }[level]; }
        reflection.scale = new[] { .3f, .42f, .6f, .85f }[level]; scatter.distScale = new[] { .45f, .7f, 1f, 1.4f }[level]; foreach (var g in highOnly) if (g) g.SetActive(level > 0); mirror.GetUniversalAdditionalCameraData().renderShadows = level > 2; cam.GetUniversalAdditionalCameraData().antialiasing = level > 0 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.FastApproximateAntialiasing; QualitySettings.lodBias = new[] { .6f, .9f, 1.3f, 2f }[level];
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkReport(float fps, float x, float y, float z, float speed, string state, int quality, int playing);
#else
    static void SkReport(float fps, float x, float y, float z, float speed, string state, int quality, int playing) { }
#endif
    public PlayerController player; float rep;
    void LateUpdate() { rep += Time.unscaledDeltaTime; if (rep < .25f || !player) return; rep = 0; var p = player.transform.position; SkReport(Fps, p.x, p.y, p.z, player.Speed, player.State, level, player.Session.Playing ? 1 : 0); }
    void Update() { ft.Add(Time.unscaledDeltaTime); if (ft.Count >= 120) { float s = 0; foreach (var f in ft) s += f; Fps = ft.Count / s; ft.Clear(); } }
}
