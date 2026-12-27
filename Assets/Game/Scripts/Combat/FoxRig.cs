using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 妖狐の体。待機(FoxIdle)の上に、胴の沈み・ひねり、四つ足の接地と歩き、前足の振りを重ねる。
/// 座標は妖狐から見たもの(頭は -Z、足もとが 0)。骨は作ったときの向きがすべて 0 なので、回転をそのまま掛けられる。
/// </summary>
public class FoxRig : MonoBehaviour
{
    class Leg
    {
        public Transform[] bone = new Transform[3];
        public Vector3 p0, p1, p2, paw;      // 立っているときの 付け根・ひじ・手首・足先
        public float phase, gallop;
        public Vector3 now;
    }

    [Header("体のずれと傾き(なめらかに追いかける)")] public Vector3 bodyOffset, bodyTilt, spineTilt, neckTilt;
    public float tailLift;
    public float response = 9;
    /// <summary>体から見た移動の速さ(m/s)と、曲がる速さ(度/s)。足運びに使う</summary>
    public Vector3 Velocity { get; set; }
    public float Turn { get; set; }
    public bool Gallop { get; set; }
    /// <summary>足を地面から離しているか(跳躍中)。値は脚を畳む量</summary>
    public float Tuck { get; set; }

    readonly Leg[] legs = new Leg[4];   // 右前 左前 右後 左後
    readonly Vector3?[] reach = new Vector3?[4];
    readonly float[] weight = new float[4];
    readonly Vector3[] goal = new Vector3[4];
    FoxIdle idle;
    Transform pelvis, spine, neck, head;
    readonly List<Transform> tails = new List<Transform>();
    Vector3 pelvisRest, offset, tilt, back, nape;
    float cycle, lift, gallop, clock;
    bool ready;

    public Transform Head => head;
    public Transform Pelvis => pelvis;

    void Awake() => Setup();

    void Setup()
    {
        if (ready) return;
        ready = true;
        idle = GetComponent<FoxIdle>();
        Transform F(string n) { foreach (var b in idle.bones) if (b.name == n) return b; return null; }
        pelvis = F("pelvis"); spine = F("spine"); neck = F("neck"); head = F("head");
        pelvisRest = pelvis.localPosition;
        foreach (var b in idle.bones) if (b.name.StartsWith("tail") && b.name.EndsWith("_0")) tails.Add(b);
        Vector3 At(Transform b) { var p = b.localPosition; for (b = b.parent; b != transform; b = b.parent) p += b.localPosition; return p; }
        // 足先の位置は Tools/blender/fox.py の LEG と同じ
        (string n, Vector3 paw, float phase, float gallop)[] set = { ("FR", new Vector3(1.46f, .20f, -2.65f), 0, .0f), ("FL", new Vector3(-1.46f, .20f, -1.85f), .5f, .12f), ("HR", new Vector3(1.18f, .20f, 2.425f), .5f, .5f), ("HL", new Vector3(-1.18f, .20f, 2.025f), 0, .62f) };
        for (int i = 0; i < 4; i++)
        {
            var l = legs[i] = new Leg { paw = set[i].paw, phase = set[i].phase, gallop = set[i].gallop };
            for (int j = 0; j < 3; j++) l.bone[j] = F(set[i].n + j);
            l.p0 = At(l.bone[0]); l.p1 = At(l.bone[1]); l.p2 = At(l.bone[2]);
            l.now = l.paw;
        }
    }

    /// <summary>足先を決めた場所へ伸ばす。0=右前 1=左前</summary>
    public void Reach(int leg, Vector3 at) { reach[leg] = at; }
    /// <summary>足先の位置(ワールド)</summary>
    public Vector3 Paw(int leg) => transform.TransformPoint(legs[leg].now);

    /// <summary>1フレーム分の姿勢を作る。dt は敵の時間</summary>
    public void Pose(float dt)
    {
        Setup();
        clock += dt;
        idle.Pose(clock, dt);
        float k = 1 - Mathf.Exp(-response * dt);
        offset = Vector3.Lerp(offset, bodyOffset, k);
        tilt = Vector3.Lerp(tilt, bodyTilt, k);
        back = Vector3.Lerp(back, spineTilt, k);
        nape = Vector3.Lerp(nape, neckTilt, k);
        lift = Mathf.Lerp(lift, tailLift, k * .7f);
        gallop = Mathf.MoveTowards(gallop, Gallop ? 1 : 0, dt * 6);

        float pace = Velocity.magnitude + Mathf.Abs(Turn) * .035f, stride = Mathf.Lerp(Mathf.Lerp(1.0f, .62f, Mathf.InverseLerp(1, 7, pace)), .46f, gallop);
        if (pace > .05f) cycle = Mathf.Repeat(cycle + dt / stride, 1);
        float bob = Mathf.Clamp01(pace / 3) * .06f * Mathf.Sin(cycle * 4 * Mathf.PI) + gallop * .22f * Mathf.Sin(cycle * 2 * Mathf.PI + 1), rock = gallop * 9 * Mathf.Sin(cycle * 2 * Mathf.PI);

        pelvis.localPosition = pelvisRest + offset + new Vector3(0, bob, 0);
        pelvis.localRotation = Quaternion.Euler(tilt + new Vector3(rock, 0, 0));
        spine.localRotation = spine.localRotation * Quaternion.Euler(back - new Vector3(rock * .8f, 0, 0));
        neck.localRotation = neck.localRotation * Quaternion.Euler(nape * .5f);
        head.localRotation = head.localRotation * Quaternion.Euler(nape * .5f);
        foreach (var t in tails) t.localRotation = Quaternion.Euler(-lift * 34, 0, 0) * t.localRotation;
        for (int i = 0; i < 4; i++) Step(i, dt, stride);
    }

    // 足運び: 着いている間は地面に置いたまま体だけが進み、離れている間に次の場所へ送る
    void Step(int i, float dt, float stride)
    {
        var l = legs[i];
        float duty = Mathf.Lerp(.62f, .34f, gallop), u = Mathf.Repeat(cycle + Mathf.Lerp(l.phase, l.gallop, gallop), 1);
        float w = Turn * Mathf.Deg2Rad;
        var speed = Velocity + new Vector3(w * l.paw.z, 0, -w * l.paw.x);
        var half = speed * (stride * duty * .5f);
        half = Vector3.ClampMagnitude(half, 1.5f);
        Vector3 p;
        if (u < duty) p = l.paw + half * (1 - 2 * u / duty);
        else
        {
            float s = (u - duty) / (1 - duty), e = s * s * (3 - 2 * s);
            p = l.paw + half * (2 * e - 1) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * Mathf.Min(.55f, speed.magnitude * .22f));
        }
        if (Tuck > 0) p = Vector3.Lerp(p, l.paw + new Vector3(0, 1.0f, i < 2 ? .9f : -.9f) + offset, Tuck);
        weight[i] = Mathf.MoveTowards(weight[i], reach[i].HasValue ? 1 : 0, dt * (reach[i].HasValue ? 9 : 4));
        if (reach[i].HasValue) goal[i] = reach[i].Value;
        reach[i] = null;
        float g = weight[i] * weight[i] * (3 - 2 * weight[i]);
        l.now = Vector3.Lerp(p, goal[i], g);
        Bend(l, l.now, g);
    }

    // 付け根から手首までを2本の骨で届かせ、足先は地面と平行に保つ
    void Bend(Leg l, Vector3 paw, float swing)
    {
        var root = transform.rotation;
        var s = transform.InverseTransformPoint(l.bone[0].position);
        var d0 = paw - s;
        d0.y = 0;
        var foot = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(new Vector3(l.paw.x - l.p0.x, 0, l.paw.z - l.p0.z - 1.2f), d0) * Quaternion.Euler(48, 0, 0), swing);
        var target = paw + foot * (l.p2 - l.paw);
        float a = (l.p1 - l.p0).magnitude, b = (l.p2 - l.p1).magnitude;
        var d = target - s;
        float L = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .05f, (a + b) * .998f);
        d.Normalize();
        target = s + d * L;
        var pole = Vector3.ProjectOnPlane(l.p1 - l.p0, l.p2 - l.p0);
        pole = Vector3.ProjectOnPlane(pelvis.localRotation * pole, d).normalized;
        float x = (a * a - b * b + L * L) / (2 * L);
        var e = s + d * x + pole * Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
        var n0 = Vector3.Cross(l.p1 - l.p0, l.p2 - l.p1);
        var n = Vector3.Cross(e - s, target - e);
        if (n.sqrMagnitude < 1e-6f) n = n0;
        l.bone[0].rotation = root * Quaternion.LookRotation(e - s, n) * Quaternion.Inverse(Quaternion.LookRotation(l.p1 - l.p0, n0));
        l.bone[1].rotation = root * Quaternion.LookRotation(target - e, n) * Quaternion.Inverse(Quaternion.LookRotation(l.p2 - l.p1, n0));
        l.bone[2].rotation = root * foot;
    }
}
