using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Collections.Generic;
/// <summary>画質の切り替え(0=軽い 1=標準 2=高 3=最高)と描画速度の計測。HTML から SendMessage で呼ぶ</summary>
public class Quality : MonoBehaviour
{
    public PlanarReflection reflection; public Scatter scatter; public Scatter[] others; public Camera cam, mirror; public GameObject[] highOnly; public MeshRenderer petals; public int level = 2; readonly List<float> ft = new List<float>(); public float Fps { get; private set; }
    UniversalRenderPipelineAsset asset; float keepScale, keepShadow, keepLod, keepCoarse, keepSplit; int keepCascades, keepMap;
    // 画質は描画設定のファイルを直接書き換えるので、元の値を控えておき、終わるときに戻す(Unity の再生でプロジェクトの設定が変わったままになるのを防ぐ)
    void Awake() { asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; keepLod = QualitySettings.lodBias; keepCoarse = QualitySettings.meshLodThreshold; if (asset) { keepScale = asset.renderScale; keepShadow = asset.shadowDistance; keepCascades = asset.shadowCascadeCount; keepMap = asset.mainLightShadowmapResolution; keepSplit = asset.cascade2Split; } }
    void OnDestroy() { QualitySettings.lodBias = keepLod; QualitySettings.meshLodThreshold = keepCoarse; if (asset) { asset.renderScale = keepScale; asset.shadowDistance = keepShadow; asset.shadowCascadeCount = keepCascades; asset.mainLightShadowmapResolution = keepMap; asset.cascade2Split = keepSplit; } }
    void Start() { Application.targetFrameRate = -1; SetLevel(level); }
    void OnEnable() => RenderPipelineManager.beginCameraRendering += Before;
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Before;
    // 揺れて映る水の中は、形を粗くしても気づかない
    void Before(ScriptableRenderContext _, Camera c) { if (c != cam && c != mirror) return; bool m = c == mirror; QualitySettings.lodBias = Bias[level] * (m ? .6f : 1); QualitySettings.meshLodThreshold = Coarse[level] * (m ? 2.5f : 1); }
    static readonly float[] Bias = { .45f, .9f, 1.3f, 2f }, Coarse = { 4, 2, 1, 1 }, Scale = { .6f, .85f, 1f, 1.25f };
    public void SetLevel(int l) { strain = 0; Apply(l); }
    void Apply(int l)
    {
        rest = 2.5f; level = Mathf.Clamp(l, 0, 3); var a = asset; if (a) { a.renderScale = Scale[level] * Mathf.Pow(.85f, strain); a.shadowDistance = new[] { 22f, 40f, 62f, 75f }[level]; a.shadowCascadeCount = new[] { 1, 2, 2, 4 }[level]; a.mainLightShadowmapResolution = new[] { 512, 2048, 2048, 4096 }[level]; a.cascade2Split = level == 2 ? .12f : .25f; }   // 「高」は遠くまで影を出すので、細かい方の範囲を足もとの約7mに絞る
        reflection.every = level == 0 ? 2 : 1; reflection.scale = new[] { .3f, .42f, .6f, .85f }[level]; scatter.distScale = new[] { .45f, .7f, 1f, 1.4f }[level]; scatter.coarse = new[] { 2.5f, 1.5f, 1f, .7f }[level]; foreach (var o in others) { o.distScale = scatter.distScale; o.coarse = scatter.coarse; } foreach (var g in highOnly) if (g) g.SetActive(level > 0); mirror.GetUniversalAdditionalCameraData().renderShadows = level > 2; cam.GetUniversalAdditionalCameraData().antialiasing = level > 0 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.FastApproximateAntialiasing;
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkReport(float fps, float x, float y, float z, float speed, string state, int quality, int playing);
#else
    static void SkReport(float fps, float x, float y, float z, float speed, string state, int quality, int playing) { }
#endif
    public PlayerController player; float rep;
    void LateUpdate() { rep += Time.unscaledDeltaTime; if (rep < .25f || !player) return; rep = 0; var p = player.transform.position; SkReport(Fps, p.x, p.y, p.z, player.Speed, player.Controls.Muted ? "Talk" : player.State, level, player.Session.Playing ? 1 : 0); }
    /// <summary>自動で下げた解像度の段(0〜2)</summary>
    public int Strain => strain;
    int strain; float rest = 4, sum; int count;
    /// <summary>遊んでいる間の速さを3秒ごとに見る。遅ければ、解像度を2段、それでも遅ければ画質を1つ下げる。熱で遅くなった場合も含む。上げ直しはしない(行き来して見た目が落ち着かないため)</summary>
    void Ease(float dt)
    {
        if (!player || !player.Session.Playing || dt > 1.5f) { sum = count = 0; rest = Mathf.Max(rest, 1.5f); return; }   // 止めた直後や、別のタブから戻った直後は数えない
        if ((rest -= dt) > 0) return;
        sum += dt; count++;
        if (sum < 3) return;
        float fps = count / sum; sum = count = 0;
        if (fps > 46 || strain > 1 && level == 0) return;
        if (strain < 2 && (fps > 28 || level == 0)) { strain++; Apply(level); } else { strain = 1; Apply(level - 1); }
    }
#if !UNITY_EDITOR
    void LateEase() => Ease(Time.unscaledDeltaTime);
#else
    void LateEase() { }   // 自動テストは速さが実時間と合わない
#endif
    void Update() { LateEase();  ft.Add(Time.unscaledDeltaTime); if (ft.Count >= 120) { float s = 0; foreach (var f in ft) s += f; Fps = ft.Count / s; ft.Clear(); } }
}
