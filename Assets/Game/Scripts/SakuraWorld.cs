using UnityEngine;
/// <summary>場面全体の色・風・波紋・狐火の明かりをシェーダーへ渡す</summary>
[ExecuteAlways, DefaultExecutionOrder(200)]
public class SakuraWorld : MonoBehaviour
{
    public static SakuraWorld I { get; private set; }
    public Texture2D noise, lampMap; public Vector4 lampRect; public Transform[] fires; public float[] firePower; public Transform player;
    [Header("空気")] [ColorUsage(false, true)] public Color fogAway = new Color(.09f, .18f, .47f), fogToward = new Color(.27f, .38f, .74f); public float fogDensity = .0030f, fogLow = 2.2f, fogHeight = .085f, fogStart = 14;
    [Header("環境光")] [ColorUsage(false, true)] public Color sky = new Color(.27f, .38f, .78f), ground = new Color(.15f, .16f, .34f), fill = new Color(.36f, .34f, .42f), lamp = new Color(1.0f, .44f, .15f), fire = new Color(.10f, .75f, 1.0f);
    [Header("風")] public Vector3 windDir = new Vector3(1, 0, .25f); public float windPower = 1;
    [Header("第二形態の闇")] public Light moon; public Light lampLight; [ColorUsage(false, true)] public Color darkFogAway = new Color(.045f, .006f, .016f), darkFogToward = new Color(.30f, .035f, .05f), darkSky = new Color(.34f, .13f, .22f), darkGround = new Color(.15f, .05f, .10f), darkFill = new Color(.42f, .22f, .32f), darkLamp = new Color(.10f, .50f, 1.25f), darkMoon = new Color(1f, .76f, .80f);
    [System.Serializable] public class Mood { [ColorUsage(false, true)] public Color fogAway, fogToward, sky, ground, fill, sun; public float density, low, height, start; [Tooltip("その場の火の明かり (x, y, z, 強さ)")] public Vector4[] glow; [ColorUsage(false, true)] public Color fire; [Tooltip("人物に当たる環境光の倍率。暗い場所で、人物だけ沈まないようにする (0 なら 1)")] public float people; }
    /// <summary>別の場所の光と空気(序章の、春の昼の里)。null なら社の夜</summary>
    public Mood Place { get; set; }
    float dark, darkWant; Color moonDay, lampDay; bool kept;
    static readonly Vector4[] ripples = new Vector4[16]; static int next; float fall; readonly Vector4[] f = new Vector4[8];
    const int ContactMax = 12;
    readonly Vector4[] contactPos = new Vector4[ContactMax];
    readonly Vector4[] contactParam = new Vector4[ContactMax];
    Animator playerAnim;
    Transform playerLeftFoot, playerRightFoot, hiwaLeftFoot, hiwaRightFoot;
    Prologue prologueRef;
    MirrorSelf mirrorRef;
    bool contactCached;
    /// <summary>水庭の後から灯る灯籠。組ごとの灯り具合</summary>
    public Vector4 GardenLight { get; set; }
    [Header("水庭")] public Texture2D lampMapB; [Tooltip("よく映る水の線分 (x, z, x, z)")] public Vector4[] calmLine = new Vector4[2]; [Tooltip("半径, ぼかし, 強さ")] public Vector4[] calmPower = new Vector4[2];
    public Vector3 Wind { get; private set; }
    void OnEnable() { I = this; for (int i = 0; i < 16; i++) ripples[i] = new Vector4(0, 0, -99, 0); Push(); }
    public static void Ripple(Vector3 p, float power) { ripples[next] = new Vector4(p.x, p.z, Time.timeSinceLevelLoad, power); next = (next + 1) % 16; }
    /// <summary>世界を赤黒く染める(1)、元へ戻す(0)。now ならすぐに</summary>
    public void Darken(float to, bool now = false) { darkWant = to; if (now) dark = to; }
    public float Dark => dark;
    /// <summary>花あかり: 封が解けて桜がひらいたあとの、やわらかな明るさ(0〜1)</summary>
    public float Blossom { get; set; }
    /// <summary>水が波を止め、鏡のように映す度合い(0〜1)</summary>
    public float Still { get; set; }
    // 光そのものの色は、変わっている間だけ書き換える
    void Shade()
    {
        if (!Application.isPlaying || !moon) return; if (!kept) { kept = true; moonDay = moon.color; lampDay = lampLight.color; }
        dark = Mathf.MoveTowards(dark, darkWant, Time.deltaTime * (darkWant > dark ? .8f : .35f)); moon.color = Color.Lerp(Place != null ? Place.sun : moonDay, darkMoon, dark); lampLight.color = Color.Lerp(lampDay, new Color(.25f, .6f, 1), dark);
    }
    void LateUpdate() { Shade(); if (Application.isPlaying) fall += Time.deltaTime * CombatTime.World * Mathf.Lerp(1, -1.5f, dark); else fall = Time.realtimeSinceStartup % 600; Push(); }   // 舞う花びらは、見切りのあいだ遅くなり、闇では逆に舞い上がる
    public void Push()
    {
        float t = Application.isPlaying ? Time.time : 3; float g = windPower * (.65f + .35f * Mathf.Sin(t * .31f) + .25f * Mathf.Max(0, Mathf.Sin(t * .83f + 1))); Wind = windDir.normalized * g;
        Shader.SetGlobalFloat("_SkFall", fall); Shader.SetGlobalFloat("_SkDark", dark); Shader.SetGlobalFloat("_SkStill", Still); Shader.SetGlobalTexture("_SkNoise", noise); Shader.SetGlobalTexture("_SkLamp", lampMap); Shader.SetGlobalVector("_SkLampRect", lampRect); Shader.SetGlobalVector("_SkWind", windDir.normalized * windPower);
        Shader.SetGlobalVector("_SkFogA", Color.Lerp(Place != null ? Place.fogAway : fogAway, darkFogAway, dark)); Shader.SetGlobalVector("_SkFogB", Color.Lerp(Place != null ? Place.fogToward : fogToward, darkFogToward, dark)); Shader.SetGlobalVector("_SkFogP", Place != null ? new Vector4(Place.density, Place.low, Place.height, Place.start) : new Vector4(fogDensity, fogLow, fogHeight, fogStart));
        var bloom = new Color(.13f, .07f, .10f, 0) * Blossom;
        var curSky = Color.Lerp((Place != null ? Place.sky : sky) + bloom, darkSky, dark);
        var curGround = Color.Lerp((Place != null ? Place.ground : ground) + bloom, darkGround, dark);
        var curFill = Color.Lerp(Place != null ? Place.fill : fill, darkFill, dark);
        Shader.SetGlobalVector("_SkSky", curSky); Shader.SetGlobalVector("_SkGround", curGround); Shader.SetGlobalVector("_SkLampColor", Place != null ? Color.black : Color.Lerp(lamp, darkLamp, dark)); Shader.SetGlobalVector("_SkFireColor", Place?.glow?.Length > 0 ? Place.fire : fire); Shader.SetGlobalVector("_SkFill", curFill);
        if (Application.isPlaying)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            float lift = Place != null && Place.people > 0 ? Place.people : 1;
            RenderSettings.ambientSkyColor = curSky * (.72f * lift);
            RenderSettings.ambientEquatorColor = Color.Lerp(curSky, curFill, .55f) * (.62f * lift);
            RenderSettings.ambientGroundColor = curGround * (.78f * lift);
        }
        Shader.SetGlobalVectorArray("_SkCalm", calmLine); Shader.SetGlobalVectorArray("_SkCalmP", calmPower); Shader.SetGlobalVector("_SkLampOn", lampMapB ? GardenLight : Vector4.zero); if (lampMapB) Shader.SetGlobalTexture("_SkLampB", lampMapB);
        for (int i = 0; i < 8; i++) f[i] = fires != null && i < fires.Length && fires[i] ? new Vector4(fires[i].position.x, fires[i].position.y + .35f, fires[i].position.z, firePower[i] * (.85f + .15f * Mathf.Sin(t * 5 + i * 2))) : Vector4.zero;
        if (Place?.glow?.Length > 0) for (int i = 0; i < 8; i++) { f[i] = i < Place.glow.Length ? Place.glow[i] : Vector4.zero; f[i].w *= .92f + .05f * Mathf.Sin(t * 9 + i) + .03f * Mathf.Sin(t * 23); }   // 囲炉裏のゆらぎ
        Shader.SetGlobalVectorArray("_SkFire", f); Shader.SetGlobalVectorArray("_SkRipple", ripples); if (player) Shader.SetGlobalVector("_SkPlayer", player.position); var c = Camera.main; if (c) Shader.SetGlobalVector("_SkCam", c.transform.position);
        PushContactShadows();
        if (Application.isPlaying) PlayerVisuals.SyncAll();
    }

    // つぐみ・ひわ・母・ピクニック小物・鏡影の足元接地影(Contact Shadow)を毎フレーム渡す
    void PushContactShadows()
    {
        for (int i = 0; i < ContactMax; i++) { contactPos[i] = Vector4.zero; contactParam[i] = Vector4.zero; }
        if (!Application.isPlaying)
        {
            Shader.SetGlobalVectorArray("_SkContact", contactPos);
            Shader.SetGlobalVectorArray("_SkContactP", contactParam);
            return;
        }
        if (!contactCached)
        {
            contactCached = true;
            if (player)
            {
                playerAnim = player.GetComponent<Animator>();
                if (playerAnim)
                {
                    playerLeftFoot = playerAnim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    playerRightFoot = playerAnim.GetBoneTransform(HumanBodyBones.RightFoot);
                }
                mirrorRef = player.GetComponent<MirrorSelf>();
            }
            prologueRef = FindFirstObjectByType<Prologue>();
            if (prologueRef && prologueRef.sister && prologueRef.sister.animator)
            {
                hiwaLeftFoot = prologueRef.sister.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                hiwaRightFoot = prologueRef.sister.animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }
        const int groundMask = 1 | (1 << Layers.Unseen);
        int slot = 0;
        void AddContact(Vector3 at, float radius, float strength, float fade, float halfH)
        {
            if (slot >= ContactMax || fade <= .01f || strength <= .01f) return;
            contactPos[slot] = new Vector4(at.x, at.y, at.z, radius);
            contactParam[slot] = new Vector4(strength, fade, halfH, 0);
            slot++;
        }
        void AddFoot(Transform foot, float radius, float strength, float soleOffset)
        {
            if (!foot || slot >= ContactMax) return;
            var pos = foot.position;
            if (!Physics.Raycast(pos + Vector3.up * .30f, Vector3.down, out var hit, 1.5f, groundMask, QueryTriggerInteraction.Ignore)) return;
            float clear = Mathf.Max(0, pos.y - hit.point.y - soleOffset);
            float fade = Mathf.Clamp01(1 - clear / .42f);
            AddContact(hit.point, radius, strength, fade * fade, .26f);
        }
        void AddActorBase(Transform tr, float radius, float strength, float maxAir)
        {
            if (!tr || !tr.gameObject.activeInHierarchy || slot >= ContactMax) return;
            var pos = tr.position;
            if (!Physics.Raycast(pos + Vector3.up * .45f, Vector3.down, out var hit, 2.0f, groundMask, QueryTriggerInteraction.Ignore)) return;
            float clear = Mathf.Max(0, pos.y - hit.point.y);
            float fade = Mathf.Clamp01(1 - clear / maxAir);
            AddContact(hit.point, radius, strength, fade * fade, .32f);
        }

        if (player && player.gameObject.activeInHierarchy)
        {
            AddFoot(playerLeftFoot, .25f, .54f, .11f);
            AddFoot(playerRightFoot, .25f, .54f, .11f);
            AddActorBase(player, .44f, .24f, .85f);
        }
        if (prologueRef)
        {
            if (prologueRef.sister && prologueRef.sister.gameObject.activeInHierarchy)
            {
                if (hiwaLeftFoot || hiwaRightFoot)
                {
                    AddFoot(hiwaLeftFoot, .21f, .52f, .09f);
                    AddFoot(hiwaRightFoot, .21f, .52f, .09f);
                }
                AddActorBase(prologueRef.sister.transform, .36f, .22f, .75f);
            }
            if (prologueRef.mother && prologueRef.mother.gameObject.activeInHierarchy)
                AddActorBase(prologueRef.mother.transform, .46f, .44f, .75f);
            if (prologueRef.picnic && prologueRef.picnic.activeInHierarchy)
            {
                var pt = prologueRef.picnic.transform;
                // 籠・重箱・湯呑みの底に薄い接地影を置く(village.py の sato_picnic 座標に一致)
                AddContact(pt.TransformPoint(new Vector3(.62f, .04f, .36f)), .29f, .44f, 1, .18f);
                AddContact(pt.TransformPoint(new Vector3(-.03f, .04f, .09f)), .24f, .38f, 1, .18f);
                AddContact(pt.TransformPoint(new Vector3(-.45f, .04f, .20f)), .10f, .42f, 1, .14f);
            }
        }
        if (mirrorRef && mirrorRef.Latest)
            AddActorBase(mirrorRef.Latest.transform, .38f, .22f, .75f);

        Shader.SetGlobalVectorArray("_SkContact", contactPos);
        Shader.SetGlobalVectorArray("_SkContactP", contactParam);
    }

    /// <summary>指定位置での狐火・囲炉裏・灯籠の照り返し色と強さ(0〜1)を返す(VRM キャラクターのリム同期用)</summary>
    public void SampleLocalGlow(Vector3 at, out Color color, out float strength)
    {
        Color acc = Color.black;
        float total = 0;
        var fireCol = Place?.glow?.Length > 0 ? Place.fire : fire;
        for (int i = 0; i < f.Length; i++)
        {
            float pw = f[i].w;
            if (pw <= .001f) continue;
            var d = new Vector3(f[i].x - at.x, f[i].y - (at.y + .9f), f[i].z - at.z);
            float w = pw / (1 + d.sqrMagnitude * .28f);
            if (w < .03f) continue;
            acc += fireCol * w;
            total += w;
        }
        if (lampLight && lampLight.enabled && lampLight.intensity > .05f)
        {
            var d = lampLight.transform.position - (at + Vector3.up * .9f);
            float r = Mathf.Max(lampLight.range, 1f);
            float k = Mathf.Clamp01(1 - d.magnitude / r);
            float w = k * k * Mathf.Clamp01(lampLight.intensity / 3f) * .85f;
            if (w > .02f) { acc += lampLight.color * w; total += w; }
        }
        if (total > .001f)
        {
            color = acc / total;
            color.a = 1;
            strength = Mathf.Clamp01(total * .65f);
        }
        else { color = Color.black; strength = 0; }
    }
}
