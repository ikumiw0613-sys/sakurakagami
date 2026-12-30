using System;
using UnityEngine;

/// <summary>
/// 第二章の水。渇水と通水後の2つの水位と、堰を開いてから 淵 → 川 → 湖 → 西の水車 の順に水が巡るあいだを受け持つ。
/// 一度通した水は、章のあいだ引かない。どの場所がどの水面かは、地形と一緒に作った升目(zones)で引く。
/// </summary>
public class SuikyoWater : MonoBehaviour
{
    public enum Body { None, Lake, Marsh, Inlet, West, Pond, Intake }

    [Header("水面の板")] public Transform lake;
    public Transform marsh, inlet, west, pond, intake, stream;
    [Header("水と動くもの")] public Transform lotus, wheel, sluice;
    public Transform[] rafts;
    public Vector3[] raftDry, raftWet;      // 浮き板: 渇水時に泊まっている所 / 通水後に流れ着く所
    public float[] raftDryTurn, raftWetTurn;
    public Transform[] boats;               // 川底に座っている小舟。水が来ると浮く
    public AudioSource falls, flow;
    public PlanarReflection reflection;
    public bool ReflectPond { get; set; }
    public PlayerController player;
    public TextAsset zones;
    public Vector4 zoneRect;                // x0, z0, 幅, 奥行き (1 m の升目)
    [Header("水位 (m)")] public float dry = 0;
    public float full = 2.2f, marshDry = 1.2f, pondDry = 7.2f, pondWet = 7.0f, intakeDry = .95f;

    /// <summary>堰を開いてからの秒数で、それぞれが動く区間</summary>
    static readonly Vector2 SluiceT = new Vector2(.4f, 2.4f), StreamT = new Vector2(1.4f, 4.4f), LakeT = new Vector2(4, 13), WestT = new Vector2(9.5f, 14.5f), WheelT = new Vector2(12.5f, 16.5f);
    public const float Length = 17;

    byte[] map;
    float time;
    bool running;
    Vector3 sluiceAt;
    float[] boatY;
    float spin;

    /// <summary>通水が済んだか</summary>
    public bool Flooded { get; private set; }
    public bool Running => running && time < Limit;
    /// <summary>水を進めるのは、この秒数まで。物語が堰を外してから、大蛇との決着がつくまで、流れをそこで待たせる</summary>
    public float Limit { get; set; } = 99;
    public float Clock => time;
    public float Lake { get; private set; }
    public float Marsh => Mathf.Max(marshDry, Lake);
    public float West { get; private set; }
    /// <summary>水車の回る勢い 0〜1</summary>
    public float Turning { get; private set; }
    public event Action Filled;
    /// <summary>通水後から渇水へ戻した(確認用のキーだけ)</summary>
    public event Action Drained;

    void Awake()
    {
        map = zones.bytes;
        sluiceAt = sluice.localPosition;
        boatY = new float[boats.Length];
        for (int i = 0; i < boats.Length; i++) boatY[i] = boats[i].position.y;
        Pose();
    }

    /// <summary>堰を開く</summary>
    public void Open()
    {
        if (Flooded || running) return;
        running = true;
        time = 0;
    }

    /// <summary>堰を開いてから at 秒たった姿にして、そこから先へ流す</summary>
    public void Begin(float at)
    {
        running = true;
        Flooded = false;
        time = at;
        Pose();
    }

    /// <summary>途中を飛ばして、渇水(false)か通水後(true)にする。確認用と、見せ場を飛ばすとき</summary>
    public void Set(bool wet)
    {
        bool fresh = wet && !Flooded, back = !wet && (Flooded || running);
        running = false;
        Flooded = wet;
        time = wet ? Length : 0;
        Pose();
        if (fresh) Filled?.Invoke();
        if (back) Drained?.Invoke();
    }

    static float Ease(Vector2 span, float t) { t = Mathf.InverseLerp(span.x, span.y, t); return t * t * (3 - 2 * t); }

    void Update()
    {
        if (Running && (time += Time.deltaTime) >= Length) { running = false; time = Length; Flooded = true; Pose(); Filled?.Invoke(); }
        Pose();
        spin += Turning * 26 * Time.deltaTime;
        wheel.localRotation = Quaternion.Euler(0, 0, spin);
    }

    static void Level(Transform t, float y) { if (t) t.position = new Vector3(t.position.x, y, t.position.z); }

    void Pose()
    {
        float t = time;
        Lake = Mathf.Lerp(dry, full, Ease(LakeT, t));
        West = Mathf.Lerp(-.6f, full, Ease(WestT, t));
        Turning = Ease(WheelT, t);
        float open = Ease(SluiceT, t), run = Ease(StreamT, t);
        Level(lake, Lake); Level(marsh, Marsh); Level(inlet, Marsh); Level(west, West); Level(pond, Mathf.Lerp(pondDry, pondWet, run)); Level(lotus, Marsh);
        Level(stream, Mathf.Lerp(-1.6f, 0, run));
        if (stream.gameObject.activeSelf != run > .01f) stream.gameObject.SetActive(run > .01f);
        bool west_ = West > -.4f;
        if (west.gameObject.activeSelf != west_) west.gameObject.SetActive(west_);
        Level(intake, intakeDry);
        if (intake.gameObject.activeSelf != Lake < intakeDry) intake.gameObject.SetActive(Lake < intakeDry);
        sluice.localPosition = sluiceAt + Vector3.up * (2.6f * open);
        float drift = Mathf.InverseLerp(marshDry + .1f, full, Marsh);
        drift = drift * drift * (3 - 2 * drift);
        for (int i = 0; i < rafts.Length; i++)
        {
            var p = Vector3.Lerp(raftDry[i], raftWet[i], drift);
            p.y = Marsh + .12f;
            rafts[i].SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.LerpAngle(raftDryTurn[i], raftWetTurn[i], drift), 0));
        }
        if (boatY != null) for (int i = 0; i < boats.Length; i++)
        {
            float y = Mathf.Max(boatY[i], Lake - .05f);
            boats[i].position = new Vector3(boats[i].position.x, y + (y > boatY[i] ? .04f * Mathf.Sin(Time.time * 1.2f + i * 2) : 0), boats[i].position.z);
        }
        Shader.SetGlobalFloat("_SkShore", Lake);
        if (flow) flow.volume = .7f * run;
        // 映り込みは1つの高さしか描けないので、いまいる所の水面に合わせる
        if (reflection && player) { var b = At(player.transform.position); reflection.height = ReflectPond ? pond.position.y : (b is Body.Marsh or Body.Inlet ? Marsh : Lake); }
    }

    /// <summary>その場所は、どの水面の範囲か</summary>
    public Body At(Vector3 p)
    {
        if (map == null) return Body.None;
        int x = Mathf.FloorToInt(p.x - zoneRect.x), z = Mathf.FloorToInt(p.z - zoneRect.y), w = (int)zoneRect.z, d = (int)zoneRect.w;
        return x < 0 || z < 0 || x >= w || z >= d ? Body.None : (Body)map[z * w + x];
    }

    /// <summary>その場所の水面の高さ。水のない所と、水面のずっと下(地下水路)では、とても低い値</summary>
    public float Surface(Vector3 p)
    {
        if (p.y < -3) return -6.51f;
        switch (At(p))
        {
            case Body.Lake: return Lake;
            case Body.Marsh: case Body.Inlet: return Marsh;
            case Body.West: return West;
            case Body.Pond: return pond.position.y;
            case Body.Intake: return Mathf.Max(intakeDry, Lake);
            default: return -99;
        }
    }
}
