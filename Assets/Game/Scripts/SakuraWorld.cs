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
    [System.Serializable] public class Mood { [ColorUsage(false, true)] public Color fogAway, fogToward, sky, ground, fill, sun; public float density, low, height, start; }
    /// <summary>別の場所の光と空気(序章の、春の昼の里)。null なら社の夜</summary>
    public Mood Place { get; set; }
    float dark, darkWant; Color moonDay, lampDay, ambSky, ambEq, ambGnd; bool kept;
    static readonly Vector4[] ripples = new Vector4[16]; static int next; float fall; readonly Vector4[] f = new Vector4[8];
    /// <summary>水庭の後から灯る灯籠。組ごとの灯り具合</summary>
    public Vector4 GardenLight { get; set; }
    [Header("水庭")] public Texture2D lampMapB; [Tooltip("よく映る水の線分 (x, z, x, z)")] public Vector4[] calmLine = new Vector4[2]; [Tooltip("半径, ぼかし, 強さ")] public Vector4[] calmPower = new Vector4[2];
    public Vector3 Wind { get; private set; }
    void OnEnable() { I = this; for (int i = 0; i < 16; i++) ripples[i] = new Vector4(0, 0, -99, 0); Push(); }
    public static void Ripple(Vector3 p, float power) { ripples[next] = new Vector4(p.x, p.z, Time.timeSinceLevelLoad, power); next = (next + 1) % 16; }
    /// <summary>世界を赤黒く染める(1)、元へ戻す(0)。now ならすぐに</summary>
    public void Darken(float to, bool now = false) { darkWant = to; if (now) dark = to; }
    public float Dark => dark;
    /// <summary>水が波を止め、鏡のように映す度合い(0〜1)</summary>
    public float Still { get; set; }
    // 光そのものの色は、変わっている間だけ書き換える
    void Shade()
    {
        if (!Application.isPlaying || !moon) return;
        if (!kept) { kept = true; moonDay = moon.color; lampDay = lampLight.color; ambSky = RenderSettings.ambientSkyColor; ambEq = RenderSettings.ambientEquatorColor; ambGnd = RenderSettings.ambientGroundColor; }
        dark = Mathf.MoveTowards(dark, darkWant, Time.deltaTime * (darkWant > dark ? .8f : .35f)); moon.color = Color.Lerp(Place != null ? Place.sun : moonDay, darkMoon, dark); lampLight.color = Color.Lerp(lampDay, new Color(.25f, .6f, 1), dark);
        // MToon などの標準環境光も、昼の里・夜の社・第二形態の闇と同期させる(#7)
        Color sSky = Place != null ? Place.sky * .92f : ambSky;
        Color sGnd = Place != null ? Place.ground * .95f : ambGnd;
        Color sEq = Place != null ? Color.Lerp(sGnd, sSky, .48f) : ambEq;
        RenderSettings.ambientSkyColor = Color.Lerp(sSky, darkSky * .65f, dark);
        RenderSettings.ambientEquatorColor = Color.Lerp(sEq, Color.Lerp(darkGround, darkSky, .45f) * .65f, dark);
        RenderSettings.ambientGroundColor = Color.Lerp(sGnd, darkGround * .70f, dark);
    }
    void OnDestroy() { if (kept) { RenderSettings.ambientSkyColor = ambSky; RenderSettings.ambientEquatorColor = ambEq; RenderSettings.ambientGroundColor = ambGnd; } }
    void LateUpdate() { Shade(); if (Application.isPlaying) fall += Time.deltaTime * CombatTime.World * Mathf.Lerp(1, -1.5f, dark); else fall = Time.realtimeSinceStartup % 600; Push(); }   // 舞う花びらは、見切りのあいだ遅くなり、闇では逆に舞い上がる
    public void Push()
    {
        float t = Application.isPlaying ? Time.time : 3; float g = windPower * (.65f + .35f * Mathf.Sin(t * .31f) + .25f * Mathf.Max(0, Mathf.Sin(t * .83f + 1))); Wind = windDir.normalized * g;
        Shader.SetGlobalFloat("_SkFall", fall); Shader.SetGlobalFloat("_SkDark", dark); Shader.SetGlobalFloat("_SkNightLights", Place != null ? 0f : 1f); Shader.SetGlobalFloat("_SkStill", Still); Shader.SetGlobalTexture("_SkNoise", noise); Shader.SetGlobalTexture("_SkLamp", lampMap); Shader.SetGlobalVector("_SkLampRect", lampRect); Shader.SetGlobalVector("_SkWind", windDir.normalized * windPower);
        Shader.SetGlobalVector("_SkFogA", Color.Lerp(Place != null ? Place.fogAway : fogAway, darkFogAway, dark)); Shader.SetGlobalVector("_SkFogB", Color.Lerp(Place != null ? Place.fogToward : fogToward, darkFogToward, dark)); Shader.SetGlobalVector("_SkFogP", Place != null ? new Vector4(Place.density, Place.low, Place.height, Place.start) : new Vector4(fogDensity, fogLow, fogHeight, fogStart)); Shader.SetGlobalVector("_SkSky", Color.Lerp(Place != null ? Place.sky : sky, darkSky, dark)); Shader.SetGlobalVector("_SkGround", Color.Lerp(Place != null ? Place.ground : ground, darkGround, dark)); Shader.SetGlobalVector("_SkLampColor", Place != null ? Color.black : Color.Lerp(lamp, darkLamp, dark)); Shader.SetGlobalVector("_SkFireColor", fire); Shader.SetGlobalVector("_SkFill", Color.Lerp(Place != null ? Place.fill : fill, darkFill, dark));
        Shader.SetGlobalVectorArray("_SkCalm", calmLine); Shader.SetGlobalVectorArray("_SkCalmP", calmPower); Shader.SetGlobalVector("_SkLampOn", lampMapB ? GardenLight : Vector4.zero); if (lampMapB) Shader.SetGlobalTexture("_SkLampB", lampMapB);
        for (int i = 0; i < 8; i++) f[i] = fires != null && i < fires.Length && fires[i] ? new Vector4(fires[i].position.x, fires[i].position.y + .35f, fires[i].position.z, firePower[i] * (.85f + .15f * Mathf.Sin(t * 5 + i * 2))) : Vector4.zero;
        Shader.SetGlobalVectorArray("_SkFire", f); Shader.SetGlobalVectorArray("_SkRipple", ripples); if (player) Shader.SetGlobalVector("_SkPlayer", player.position); var c = Camera.main; if (c) Shader.SetGlobalVector("_SkCam", c.transform.position);
    }
}
