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
    static readonly Vector4[] ripples = new Vector4[16]; static int next; float fall; readonly Vector4[] f = new Vector4[8];
    public Vector3 Wind { get; private set; }
    void OnEnable() { I = this; for (int i = 0; i < 16; i++) ripples[i] = new Vector4(0, 0, -99, 0); Push(); }
    public static void Ripple(Vector3 p, float power) { ripples[next] = new Vector4(p.x, p.z, Time.timeSinceLevelLoad, power); next = (next + 1) % 16; }
    void LateUpdate() { if (Application.isPlaying) fall += Time.deltaTime * CombatTime.World; else fall = Time.realtimeSinceStartup % 600; Push(); }   // 舞う花びらは、見切りのあいだ遅くなる
    public void Push()
    {
        float t = Application.isPlaying ? Time.time : 3; float g = windPower * (.65f + .35f * Mathf.Sin(t * .31f) + .25f * Mathf.Max(0, Mathf.Sin(t * .83f + 1))); Wind = windDir.normalized * g;
        Shader.SetGlobalFloat("_SkFall", fall); Shader.SetGlobalTexture("_SkNoise", noise); Shader.SetGlobalTexture("_SkLamp", lampMap); Shader.SetGlobalVector("_SkLampRect", lampRect); Shader.SetGlobalVector("_SkWind", windDir.normalized * windPower);
        Shader.SetGlobalVector("_SkFogA", fogAway); Shader.SetGlobalVector("_SkFogB", fogToward); Shader.SetGlobalVector("_SkFogP", new Vector4(fogDensity, fogLow, fogHeight, fogStart)); Shader.SetGlobalVector("_SkSky", sky); Shader.SetGlobalVector("_SkGround", ground); Shader.SetGlobalVector("_SkLampColor", lamp); Shader.SetGlobalVector("_SkFireColor", fire); Shader.SetGlobalVector("_SkFill", fill);
        for (int i = 0; i < 8; i++) f[i] = fires != null && i < fires.Length && fires[i] ? new Vector4(fires[i].position.x, fires[i].position.y + .35f, fires[i].position.z, firePower[i] * (.85f + .15f * Mathf.Sin(t * 5 + i * 2))) : Vector4.zero;
        Shader.SetGlobalVectorArray("_SkFire", f); Shader.SetGlobalVectorArray("_SkRipple", ripples); if (player) Shader.SetGlobalVector("_SkPlayer", player.position); var c = Camera.main; if (c) Shader.SetGlobalVector("_SkCam", c.transform.position);
    }
}
