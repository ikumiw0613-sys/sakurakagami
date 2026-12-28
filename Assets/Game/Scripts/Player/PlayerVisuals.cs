using System.Collections.Generic;
using UniGLTF.SpringBoneJobs.Blittables;
using UnityEngine;
using UniVRM10;

/// <summary>
/// つぐみ(および序章のひわ)のモデルの見た目:
/// 輪郭線パス管理、髪と服に当たる風、そして昼の里・夜の社・第二形態の闇に合わせた MToon10 ライティング調和(#7/#15)。
/// 元の VRM / マテリアルアセットは書き換えず、実行時コピーに対してのみ調整する。
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    public Vrm10Instance vrm;
    public Sister sister;

    enum Kind { Ignore, Face, Skin, Hair, Cloth }

    readonly Dictionary<Material, Material> clones = new Dictionary<Material, Material>();
    readonly List<(Material mat, Kind kind)> tracked = new List<(Material, Kind)>();
    readonly HashSet<Material> trackedSet = new HashSet<Material>();

    static Texture2D hairCap;
    bool paused, lastDay, hasState;
    float lastDark = -1;
    int lastCheckFrame = -99;

    void Awake() => Tidy(vrm);

    void Start()
    {
        EnsureHairMatcap();
        SyncCharacters(force: true);
    }

    void OnDestroy()
    {
        foreach (var kv in clones) if (kv.Value) Destroy(kv.Value);
        clones.Clear();
        tracked.Clear();
        trackedSet.Clear();
    }

    public static void Tidy(Vrm10Instance vrm)
    {
        if (!vrm) return;
        // 輪郭線なしの材質は輪郭線パスで描かない(WebGL2 で描画エラーになるため)
        foreach (var r in vrm.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && !m.IsKeywordEnabled("_MTOON_OUTLINE_WORLD") && !m.IsKeywordEnabled("_MTOON_OUTLINE_SCREEN")) m.SetShaderPassEnabled("MToonOutline", false);
    }

    public void Tick()
    {
        if (!vrm || vrm.Runtime == null || !SakuraWorld.I) return;
        vrm.Runtime.SpringBone.SetModelLevel(vrm.transform, new BlittableModelLevel(SakuraWorld.I.Wind * (.10f + .24f * Mathf.PerlinNoise(Time.time * 1.1f, 3))));
        SyncCharacters(force: false);
    }

    /// <summary>揺れものは時間を止めても惰性で動き続けるので、ポーズ中は計算ごと止める</summary>
    public void SetPaused(bool on)
    {
        paused = on;
        if (vrm) vrm.enabled = !on;
    }

    /// <summary>着ている服のモデルを替える。着ていない方は揺れの計算も止まる</summary>
    public void Dress(Vrm10Instance next)
    {
        if (vrm && vrm != next) vrm.enabled = false;
        vrm = next;
        if (vrm) vrm.enabled = !paused;
        SyncCharacters(force: true);
    }

    /// <summary>現在の世界光(昼の里 / 夜の社 / 第二形態の闇)に合わせて MToon10 マテリアルを調和させる</summary>
    public void SyncCharacters(bool force)
    {
        if (!Application.isPlaying || !SakuraWorld.I) return;
        bool day = SakuraWorld.I.Place != null;
        float dark = SakuraWorld.I.Dark;
        bool needScan = force || Time.frameCount - lastCheckFrame >= 15;
        bool added = false;
        if (needScan)
        {
            lastCheckFrame = Time.frameCount;
            if (vrm) added |= BindHierarchy(vrm.gameObject);
            if (sister) added |= BindHierarchy(sister.gameObject);
        }
        if (!force && !added && hasState && day == lastDay && Mathf.Abs(dark - lastDark) < .01f) return;
        hasState = true;
        lastDay = day;
        lastDark = dark;
        EnsureHairMatcap();
        foreach (var (m, kind) in tracked)
            if (m) ApplyLook(m, kind, day, dark);
    }

    bool BindHierarchy(GameObject root)
    {
        bool added = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool replaced = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (!src || !src.shader || !src.shader.name.Contains("MToon")) continue;
                var kind = Classify(src);
                if (kind == Kind.Ignore) continue;
                if (trackedSet.Contains(src)) continue;
                if (!clones.TryGetValue(src, out var inst) || !inst)
                {
                    inst = new Material(src) { name = src.name };   // 元の名前(kimono_* 等)を維持して他処理と互換を保つ
                    if (!inst.IsKeywordEnabled("_MTOON_OUTLINE_WORLD") && !inst.IsKeywordEnabled("_MTOON_OUTLINE_SCREEN"))
                        inst.SetShaderPassEnabled("MToonOutline", false);
                    clones[src] = inst;
                    tracked.Add((inst, kind));
                    trackedSet.Add(inst);
                    added = true;
                }
                mats[i] = inst;
                replaced = true;
            }
            if (replaced) r.sharedMaterials = mats;
        }
        return added;
    }

    static Kind Classify(Material m)
    {
        string n = m.name.ToLowerInvariant();
        if (n.Contains("eye") || n.Contains("brow") || n.Contains("lash") || n.Contains("none") || n.Contains("glow") || n.Contains("petal")) return Kind.Ignore;
        if (n.Contains("face")) return Kind.Face;
        if (n.Contains("skin") || n.Contains("body")) return Kind.Skin;
        if (n.Contains("hair")) return Kind.Hair;
        if (n.Contains("cloth") || n.Contains("kimono") || n.Contains("pattern") || n.Contains("ribbon") || n.Contains("shoe") || n.Contains("boot")) return Kind.Cloth;
        return Kind.Cloth;
    }

    static void ApplyLook(Material m, Kind kind, bool day, float dark)
    {
        void SetC(string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        void SetF(string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }

        switch (kind)
        {
            case Kind.Face:
                // 可愛さを保ちつつ白飛びを抑え、頬・顎・前髪下に柔らかい桃色の陰影を入れる
                SetC("_Color", day ? new Color(.92f, .90f, .89f) : new Color(.97f, .96f, 1.00f));
                SetC("_ShadeColor", day ? new Color(.85f, .69f, .68f) : Color.Lerp(new Color(.76f, .70f, .88f), new Color(.74f, .54f, .64f), dark));
                SetF("_ShadingToonyFactor", day ? .52f : .62f);
                SetF("_ShadingShiftFactor", day ? .04f : .08f);
                SetF("_GiEqualization", day ? .52f : .60f);
                SetC("_RimColor", day ? new Color(.26f, .24f, .21f) : Color.Lerp(new Color(.26f, .34f, .54f), new Color(.52f, .22f, .32f), dark));
                SetF("_RimLightingMix", .85f);
                SetF("_RimFresnelPower", 4.8f);
                SetF("_OutlineWidth", day ? .0010f : .0011f);
                SetC("_OutlineColor", day ? new Color(.48f, .30f, .28f) : new Color(.30f, .24f, .38f));
                break;

            case Kind.Skin:
                SetC("_Color", day ? new Color(.92f, .90f, .89f) : new Color(.96f, .95f, .99f));
                SetC("_ShadeColor", day ? new Color(.84f, .69f, .68f) : Color.Lerp(new Color(.72f, .66f, .84f), new Color(.68f, .48f, .60f), dark));
                SetF("_ShadingToonyFactor", .70f);
                SetF("_ShadingShiftFactor", 0f);
                SetF("_GiEqualization", day ? .54f : .58f);
                SetC("_RimColor", day ? new Color(.24f, .22f, .19f) : Color.Lerp(new Color(.26f, .34f, .54f), new Color(.50f, .22f, .32f), dark));
                SetF("_RimLightingMix", .85f);
                SetF("_RimFresnelPower", 4.6f);
                SetF("_OutlineWidth", .0011f);
                SetC("_OutlineColor", day ? new Color(.50f, .33f, .30f) : new Color(.30f, .24f, .38f));
                break;

            case Kind.Hair:
                // 空色の柔らかい影と控えめな天使の輪 MatCap を入れ、細毛の輪郭を細く馴染ませてジャギーを抑える
                SetC("_Color", day ? new Color(.94f, .95f, .97f) : new Color(.96f, .98f, 1.00f));
                SetC("_ShadeColor", day ? new Color(.50f, .62f, .84f) : Color.Lerp(new Color(.46f, .55f, .84f), new Color(.50f, .32f, .48f), dark));
                SetF("_ShadingToonyFactor", .74f);
                SetF("_ShadingShiftFactor", -.05f);
                SetF("_GiEqualization", .40f);
                if (m.HasProperty("_MatcapTex") && hairCap) m.SetTexture("_MatcapTex", hairCap);
                SetC("_MatcapColor", day ? new Color(.36f, .34f, .30f) : Color.Lerp(new Color(.26f, .32f, .46f), new Color(.36f, .20f, .26f), dark));
                SetC("_RimColor", day ? new Color(.40f, .38f, .33f) : Color.Lerp(new Color(.34f, .44f, .70f), new Color(.64f, .26f, .36f), dark));
                SetF("_RimLightingMix", .85f);
                SetF("_RimFresnelPower", 4.0f);
                SetF("_OutlineWidth", day ? .0008f : .0009f);
                SetC("_OutlineColor", day ? new Color(.42f, .52f, .68f) : new Color(.24f, .28f, .48f));
                break;

            case Kind.Cloth:
                // 衣装の皺と立体感を引き出し、昼は空色寄り・夜は藍紫寄りの影色で背景へ馴染ませる
                SetC("_Color", day ? new Color(.94f, .94f, .94f) : new Color(.96f, .96f, 1.00f));
                SetC("_ShadeColor", day ? new Color(.60f, .60f, .78f) : Color.Lerp(new Color(.50f, .52f, .78f), new Color(.48f, .30f, .44f), dark));
                SetF("_ShadingToonyFactor", .74f);
                SetF("_ShadingShiftFactor", -.04f);
                SetF("_GiEqualization", .42f);
                SetC("_RimColor", day ? new Color(.28f, .27f, .24f) : Color.Lerp(new Color(.28f, .36f, .58f), new Color(.56f, .24f, .34f), dark));
                SetF("_RimLightingMix", .85f);
                SetF("_RimFresnelPower", 4.6f);
                SetF("_OutlineWidth", .0011f);
                SetC("_OutlineColor", day ? new Color(.32f, .26f, .34f) : new Color(.22f, .20f, .36f));
                break;
        }
    }

    // 髪用の柔らかな横帯ハイライト MatCap(64x64)を1回だけ生成する
    static void EnsureHairMatcap()
    {
        if (hairCap) return;
        const int S = 64;
        hairCap = new Texture2D(S, S, TextureFormat.RGBA32, false, false) { name = "HairSheenMatcap", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
        {
            float ny = (y + .5f) / S * 2f - 1f;   // -1..1
            for (int x = 0; x < S; x++)
            {
                float nx = (x + .5f) / S * 2f - 1f;
                float r2 = nx * nx + ny * ny;
                float mask = Mathf.Clamp01((1f - r2) * 3f);
                // 頭頂よりやや上に柔らかい天使の輪の帯を配置
                float band = Mathf.Exp(-Mathf.Pow((ny - .34f) / .17f, 2f)) * Mathf.Exp(-Mathf.Pow(nx / .72f, 2f));
                float softTop = Mathf.Exp(-Mathf.Pow((ny - .58f) / .35f, 2f)) * .22f;
                float v = Mathf.Clamp01((band * .88f + softTop) * mask);
                px[y * S + x] = new Color(v, v, v, 1f);
            }
        }
        hairCap.SetPixels(px);
        hairCap.Apply(false, true);
    }
}
