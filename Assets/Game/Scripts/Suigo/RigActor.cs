using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>妖怪の動き(Tools/blender/yokai.py が書き出した .bytes)。1コマごとに、骨の位置・回転・大きさ</summary>
public class YokaiMotion
{
    public readonly int Bones, Frames, Fps;
    readonly float[] v;
    public float Length => (Frames - 1f) / Fps;

    public YokaiMotion(byte[] b)
    {
        Bones = BitConverter.ToInt32(b, 0); Frames = BitConverter.ToInt32(b, 4); Fps = BitConverter.ToInt32(b, 8);
        v = new float[(b.Length - 12) / 4];
        Buffer.BlockCopy(b, 12, v, 0, v.Length * 4);
        if (v.Length != Bones * Frames * 10) throw new Exception("妖怪の動きの長さが合いません");
    }

    public void Sample(int bone, float t, out Vector3 p, out Quaternion q, out Vector3 s)
    {
        float f = Mathf.Clamp(t * Fps, 0, Frames - 1.001f);
        int i = (int)f, a = (i * Bones + bone) * 10, b = a + Bones * 10;
        f -= i;
        p = Vector3.Lerp(new Vector3(v[a], v[a + 1], v[a + 2]), new Vector3(v[b], v[b + 1], v[b + 2]), f);
        q = Quaternion.Slerp(new Quaternion(v[a + 3], v[a + 4], v[a + 5], v[a + 6]), new Quaternion(v[b + 3], v[b + 4], v[b + 5], v[b + 6]), f);
        s = Vector3.Lerp(new Vector3(v[a + 7], v[a + 8], v[a + 9]), new Vector3(v[b + 7], v[b + 8], v[b + 9]), f);
    }
}

/// <summary>
/// 骨ごとに部品の分かれた妖怪(河童の姉弟、傘海月、鏡獺、水門蟹、鯉)。ふだんは初めの姿勢から、歩き・まばたき・口・首をここで作る。
/// Performing に秒数を入れると、作り込まれた動きをその時刻の姿で見せる。
/// </summary>
public class RigActor : Actor
{
    public TextAsset motion;
    public Transform[] bones;
    [Tooltip("止まっているあいだ、作り込まれた動きを繰り返す(人の形でない妖怪)")] public bool loop;
    [Tooltip("首と表情の動く人物か")] public bool face = true;
    [Header("笑った顔と、案じる顔の時刻 (秒)")] public float smileAt = 4.7f;
    public float worryAt = .66f;

    /// <summary>作り込まれた動きの時刻。負なら使わない</summary>
    public float Performing { get; set; } = -1;
    /// <summary>器を傾けて飲む 0〜1</summary>
    public float Drink { get; set; }
    /// <summary>手を振る</summary>
    public bool Wave { get; set; }
    /// <summary>目を閉じて眠る</summary>
    public bool Asleep { get; set; }

    readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();
    YokaiMotion clip;
    float clock, step, blink = 2, mouth, shut;
    Vector2 turn;
    int head = -1;

    void Awake()
    {
        clip = new YokaiMotion(motion.bytes);
        clock = UnityEngine.Random.value * clip.Length;
        for (int i = 0; i < bones.Length; i++) { named[bones[i].name] = bones[i]; if (bones[i].name == "head") head = i; }
    }

    /// <summary>作り込まれた動きの中の点(柄杓の口、器の水面)</summary>
    public Vector3 Point(string bone) => named[bone].position;
    public override Vector3 Eye => head >= 0 && clip != null ? bones[head].position + transform.up * (eye - .62f) : base.Eye;

    protected override void Pose(float dt)
    {
        clock = Mathf.Repeat(clock + dt, clip.Length);
        bool act = Performing >= 0;
        float t = act ? Performing : loop ? clock : 0;
        step += Speed * dt * 5.2f;
        float walk = Mathf.Clamp01(Speed / 1.2f);
        for (int i = 0; i < bones.Length; i++)
        {
            clip.Sample(i, t, out var p, out var q, out var s);
            bones[i].localPosition = p; bones[i].localRotation = q; bones[i].localScale = s;
        }
        if (act || !face) { if (!act && loop) Hop(walk); return; }
        // 顔: 笑う・案じるは、作り込まれた動きの中の、その瞬間の眉と口もとを借りる
        blink -= dt;
        if (blink < -.18f) blink = UnityEngine.Random.Range(1.8f, 4.8f);
        shut = Asleep ? 1 : blink < 0 ? Mathf.Sin(-blink / .18f * Mathf.PI) : 0;
        mouth = Mathf.Lerp(mouth, Speaking ? .25f + .75f * Mathf.Abs(Mathf.Sin(Time.time * 11) * Mathf.Sin(Time.time * 6.3f)) : .06f, 1 - Mathf.Exp(-22 * dt));
        for (int i = 0; i < bones.Length; i++)
        {
            var n = bones[i].name;
            if (n.StartsWith("brow") || n.StartsWith("smile"))
            {
                if (Mood == 0) continue;
                clip.Sample(i, Mood > 0 ? smileAt : worryAt, out var p, out var q, out _);
                bones[i].localPosition = Vector3.Lerp(bones[i].localPosition, p, Mathf.Abs(Mood)); bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, q, Mathf.Abs(Mood));
            }
            else if (n.StartsWith("eye")) bones[i].localScale = Vector3.Scale(bones[i].localScale, new Vector3(1, 1 - .95f * shut, 1));
        }
        if (named.TryGetValue("voice", out var v)) v.localScale = new Vector3(1, mouth, 1);
        turn = Vector2.Lerp(turn, Asleep ? new Vector2(12, 22) : Look(48), 1 - Mathf.Exp(-6 * dt));
        if (head >= 0) bones[head].localRotation *= Quaternion.Euler(turn.y * .7f - 20 * Drink, turn.x * .85f, Mathf.Sin(Time.time * 1.1f + step) * 1.6f);
        Hop(walk);
        Arm("arm-1", -1, walk); Arm("arm1", 1, walk);
        if (named.TryGetValue("bowl", out var bowl)) { bowl.localPosition += new Vector3(0, .20f, -.03f) * Drink; bowl.localRotation *= Quaternion.Euler(-34 * Drink, 0, 0); }
    }

    // 足は体と一つの部品なので、体ごと左右に揺すって歩く
    void Hop(float walk)
    {
        if (!named.TryGetValue("body", out var b)) return;
        b.localPosition += Vector3.up * (.07f * walk * Mathf.Abs(Mathf.Sin(step)) + .006f * Mathf.Sin(Time.time * 2));
        b.localRotation *= Quaternion.Euler(5 * walk, 0, 7 * walk * Mathf.Sin(step));
    }

    void Arm(string n, int side, float walk)
    {
        if (!named.TryGetValue(n, out var a)) return;
        a.localRotation *= Quaternion.Euler(24 * walk * Mathf.Sin(step) * side - (Wave && side > 0 ? 70 : 0) - 46 * Drink, 0, Wave && side > 0 ? 24 * Mathf.Sin(Time.time * 9) : 0);
    }
}
