using System.Collections.Generic;
using UniGLTF.SpringBoneJobs.Blittables;
using UnityEngine;
using UniVRM10;

/// <summary>つぐみ(およびひわ・母)の VRM モデルの見た目: 輪郭線、世界ライティングへの MToon 同期、髪と服に当たる風、敗北時の収まり</summary>
public class PlayerVisuals : MonoBehaviour
{
    public Vrm10Instance vrm;

    enum Role { Other, Face, Skin, Eyes, Hair, Cloth }

    class MatSlot
    {
        public Material mat;
        public Role role;
        public Color baseShade, baseRim, baseOutline;
        public float baseRimPower, baseRimLift;
        public bool hasShade, hasRim, hasOutline, hasMatcap, hadMatcapTex;
    }

    class RigLook
    {
        public Vrm10Instance vrm;
        public readonly List<MatSlot> slots = new List<MatSlot>();
    }

    static readonly int ShadeColorId = Shader.PropertyToID("_ShadeColor");
    static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    static readonly int RimPowerId = Shader.PropertyToID("_RimFresnelPower");
    static readonly int RimLiftId = Shader.PropertyToID("_RimLift");
    static readonly int RimMixId = Shader.PropertyToID("_RimLightingMix");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    static readonly int OutlineMixId = Shader.PropertyToID("_OutlineLightingMix");
    static readonly int MatcapTexId = Shader.PropertyToID("_MatcapTex");
    static readonly int MatcapColorId = Shader.PropertyToID("_MatcapColor");

    // 社の夜(Sakura/Ink 藍紫)・春の昼・第二形態(紅黒闇)の基準色
    static readonly Color NightInk = new Color(.20f, .17f, .34f, 1);
    static readonly Color DayInk = new Color(.34f, .27f, .32f, 1);
    static readonly Color DarkInk = new Color(.24f, .09f, .18f, 1);
    static readonly Color NightShadeTint = new Color(.64f, .67f, .96f, 1);
    static readonly Color DayShadeTint = new Color(.92f, .87f, .93f, 1);
    static readonly Color DarkShadeTint = new Color(.62f, .28f, .38f, 1);
    static readonly Color NightRim = new Color(.56f, .74f, 1.00f, 1);
    static readonly Color DayRim = new Color(.98f, .92f, .84f, 1);
    static readonly Color DarkRim = new Color(.96f, .38f, .52f, 1);
    static readonly Color BlossomRim = new Color(1.00f, .74f, .86f, 1);

    static readonly List<RigLook> Rigs = new List<RigLook>();
    static Texture2D hairMatcap;

    PlayerController player;
    bool paused, sayaSaved;
    Vector3 sayaBasePos;
    Quaternion sayaBaseRot;
    float downBlend;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        Tidy(vrm);
    }

    public static void Tidy(Vrm10Instance vrm)
    {
        if (!vrm) return;
        // 輪郭線なしの材質は輪郭線パスで描かない(WebGL2 で描画エラーになるため)
        foreach (var r in vrm.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && !m.IsKeywordEnabled("_MTOON_OUTLINE_WORLD") && !m.IsKeywordEnabled("_MTOON_OUTLINE_SCREEN")) m.SetShaderPassEnabled("MToonOutline", false);
        if (Application.isPlaying) Register(vrm);
    }

    static void Register(Vrm10Instance vrm)
    {
        PruneRigs();
        for (int i = 0; i < Rigs.Count; i++) if (Rigs[i].vrm == vrm) return;

        var rig = new RigLook { vrm = vrm };
        var seen = new HashSet<Material>();
        foreach (var r in vrm.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;   // 元の .mat アセットは書き換えず実行時インスタンスのみ補正
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m || !seen.Add(m)) continue;
                if (!m.HasProperty(ShadeColorId) && !m.HasProperty(RimColorId)) continue;
                var slot = new MatSlot
                {
                    mat = m,
                    role = Classify(m.name),
                    hasShade = m.HasProperty(ShadeColorId),
                    hasRim = m.HasProperty(RimColorId),
                    hasOutline = m.HasProperty(OutlineColorId),
                    hasMatcap = m.HasProperty(MatcapTexId) && m.HasProperty(MatcapColorId),
                };
                if (slot.hasShade) slot.baseShade = m.GetColor(ShadeColorId);
                if (slot.hasRim)
                {
                    slot.baseRim = m.GetColor(RimColorId);
                    slot.baseRimPower = m.HasProperty(RimPowerId) ? m.GetFloat(RimPowerId) : 3f;
                    slot.baseRimLift = m.HasProperty(RimLiftId) ? m.GetFloat(RimLiftId) : 0f;
                }
                if (slot.hasOutline) slot.baseOutline = m.GetColor(OutlineColorId);
                if (slot.hasMatcap)
                {
                    slot.hadMatcapTex = m.GetTexture(MatcapTexId) != null;
                    if (slot.role == Role.Hair && !slot.hadMatcapTex) m.SetTexture(MatcapTexId, HairMatcap());
                }
                rig.slots.Add(slot);
            }
        }
        Rigs.Add(rig);
        if (SakuraWorld.I) SyncRig(rig, SakuraWorld.I);
    }

    static Role Classify(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("eye") || n.Contains("lid") || n.Contains("feature")) return Role.Eyes;
        if (n.Contains("face")) return Role.Face;
        if (n.Contains("skin")) return Role.Skin;
        if (n.Contains("hair")) return Role.Hair;
        if (n.Contains("cloth") || n.Contains("obi") || n.Contains("kimono") || n.Contains("petal")) return Role.Cloth;
        return Role.Other;
    }

    // 髪用のやわらかな天使の輪 MatCap(実行時生成・全 VRM で共有)
    static Texture2D HairMatcap()
    {
        if (hairMatcap) return hairMatcap;
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1;
                float r2 = u * u + v * v;
                float band = Mathf.Exp(-Mathf.Pow((v - .42f) / .20f, 2)) * Mathf.Exp(-Mathf.Pow(u / .68f, 2));
                float edge = Mathf.Clamp01(1 - Mathf.InverseLerp(.75f, 1.0f, r2));
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(band * edge) * 255);
                px[y * S + x] = new Color32(b, b, b, 255);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return hairMatcap = tex;
    }

    void OnDestroy() => PruneRigs();

    static void PruneRigs()
    {
        for (int i = Rigs.Count - 1; i >= 0; i--)
        {
            if (Rigs[i].vrm) continue;
            foreach (var s in Rigs[i].slots) if (s.mat) Destroy(s.mat);
            Rigs.RemoveAt(i);
        }
    }

    /// <summary>登録されている全 VRM(つぐみ・ひわ・母)の MToon 材質を SakuraWorld の光・闇・狐火へ同期する</summary>
    public static void SyncAll()
    {
        var w = SakuraWorld.I;
        if (!w || Rigs.Count == 0) return;
        PruneRigs();
        for (int i = 0; i < Rigs.Count; i++)
        {
            var rig = Rigs[i];
            if (!rig.vrm.gameObject.activeInHierarchy) continue;
            SyncRig(rig, w);
        }
    }

    static void SyncRig(RigLook rig, SakuraWorld w)
    {
        bool day = w.Place != null;
        float dark = w.Dark;
        float bloom = day ? 0 : w.Blossom;

        var worldShade = Color.Lerp(day ? DayShadeTint : NightShadeTint, DarkShadeTint, dark);
        if (bloom > .001f) worldShade = Color.Lerp(worldShade, new Color(.84f, .72f, .92f, 1), bloom * .35f);

        var worldOutline = Color.Lerp(day ? DayInk : NightInk, DarkInk, dark);
        var worldRim = Color.Lerp(day ? DayRim : NightRim, DarkRim, dark);
        if (bloom > .001f) worldRim = Color.Lerp(worldRim, BlossomRim, bloom * .45f);

        // 狐火(シアン)や灯籠・囲炉裏(暖色)の照り返しをリムへ柔らかく足す
        w.SampleLocalGlow(rig.vrm.transform.position, out var localCol, out var localAmt);
        var activeRim = localAmt > .001f ? Color.Lerp(worldRim, localCol, Mathf.Clamp01(localAmt * .75f)) : worldRim;
        float rimScale = Mathf.Lerp(day ? .22f : .34f, .44f, dark) + localAmt * .20f;
        var hairSheen = Color.Lerp(day ? new Color(.22f, .20f, .17f, 1) : new Color(.14f, .17f, .26f, 1), new Color(.22f, .11f, .16f, 1), dark);
        if (localAmt > .001f) hairSheen = Color.Lerp(hairSheen, localCol * .28f, localAmt * .45f);

        for (int i = 0; i < rig.slots.Count; i++)
        {
            var s = rig.slots[i];
            if (!s.mat) continue;

            if (s.hasShade && s.role != Role.Eyes)
            {
                // 顔・肌は可愛さと血色を保つため控えめに馴染ませ、髪・衣装は世界色へしっかり寄せる
                float k = s.role == Role.Face ? .14f : s.role == Role.Skin ? .18f : s.role == Role.Hair ? .42f : .38f;
                var mul = s.baseShade * worldShade;
                var target = Color.Lerp(s.baseShade, new Color(mul.r, mul.g, mul.b, s.baseShade.a), k);
                if (dark > .001f && (s.role == Role.Hair || s.role == Role.Cloth))
                    target = Color.Lerp(target, Color.Lerp(s.baseShade, DarkShadeTint, .55f), dark * .45f);
                s.mat.SetColor(ShadeColorId, target);
            }

            if (s.hasRim && s.role != Role.Eyes)
            {
                float rk = s.role == Role.Face ? .32f : s.role == Role.Skin ? .45f : s.role == Role.Hair ? 1.0f : .85f;
                var rim = activeRim * (rimScale * rk);
                rim.a = 1;
                s.mat.SetColor(RimColorId, Color.Lerp(s.baseRim * .5f, rim, .82f));
                if (s.mat.HasProperty(RimPowerId)) s.mat.SetFloat(RimPowerId, s.role == Role.Face ? Mathf.Max(s.baseRimPower, 4.2f) : 3.4f);
                if (s.mat.HasProperty(RimLiftId)) s.mat.SetFloat(RimLiftId, s.role == Role.Face ? 0f : .05f);
                if (s.mat.HasProperty(RimMixId)) s.mat.SetFloat(RimMixId, .75f);
            }

            if (s.hasOutline && s.role != Role.Eyes)
            {
                float ok = s.role == Role.Face || s.role == Role.Skin ? .22f : .58f;
                var ol = Color.Lerp(s.baseOutline, worldOutline, ok);
                ol.a = s.baseOutline.a;
                s.mat.SetColor(OutlineColorId, ol);
                if (s.mat.HasProperty(OutlineMixId)) s.mat.SetFloat(OutlineMixId, .25f);
            }

            if (s.hasMatcap && s.role == Role.Hair && !s.hadMatcapTex)
                s.mat.SetColor(MatcapColorId, hairSheen);
        }
    }

    public void Tick()
    {
        if (!vrm || vrm.Runtime == null || !SakuraWorld.I) return;
        bool down = player && player.Action is DownAction;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        downBlend = Mathf.MoveTowards(downBlend, down ? 1 : 0, dt * 5f);

        // 敗北ポーズ時は風力を弱め、袖・裾が外へ硬く張り出さず自然に落ち着くようにする
        float windScale = Mathf.Lerp(.10f + .24f * Mathf.PerlinNoise(Time.time * 1.1f, 3), .02f, downBlend);
        vrm.Runtime.SpringBone.SetModelLevel(vrm.transform, new BlittableModelLevel(SakuraWorld.I.Wind * windScale));

        // 敗北ポーズ時に腰の鞘がスカートから浮かないよう、わずかに腰へ寄せて戻す
        var saya = player && player.Combat && player.Combat.Sword ? player.Combat.Sword.saya : null;
        if (saya)
        {
            if (!sayaSaved) { sayaSaved = true; sayaBasePos = saya.localPosition; sayaBaseRot = saya.localRotation; }
            saya.localPosition = Vector3.Lerp(sayaBasePos, sayaBasePos + new Vector3(.035f, -.03f, .02f), downBlend);
            saya.localRotation = Quaternion.Slerp(sayaBaseRot, sayaBaseRot * Quaternion.Euler(8f, 6f, -5f), downBlend);
        }
    }

    /// <summary>揺れものは時間を止めても惰性で動き続けるので、ポーズ中は計算ごと止める</summary>
    public void SetPaused(bool on)
    {
        paused = on;
        vrm.enabled = !on;
    }

    /// <summary>着ている服のモデルを替える。着ていない方は揺れの計算も止まる</summary>
    public void Dress(Vrm10Instance next)
    {
        if (vrm && vrm != next) vrm.enabled = false;
        vrm = next;
        vrm.enabled = !paused;
        Tidy(vrm);
    }
}
