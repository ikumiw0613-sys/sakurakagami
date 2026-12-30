using UnityEngine;

/// <summary>
/// 白蛇(第二章の大蛇)。とぐろは水面に据え、とぐろから頭までの首だけを通り道に沿わせる。頭には社、社の左右には蓮の飾りが下がる。
/// とぐろの場所と首の長さは Orochi が決める。
/// </summary>
public class SerpentRig : LongRig
{
    static readonly string[] Neck = { "Head", "Neck4", "Neck3", "Neck2", "Neck1" };
    protected override string[] Chain => Neck;
    public enum Clip { Idle, Threat, Strike }

    /// <summary>とぐろの底の場所と、体の向き</summary>
    public Vector3 Base { get; set; }
    public Vector3 Toward { get; set; } = Vector3.forward;
    /// <summary>通り道の先頭から、とぐろに入る所まで (m)</summary>
    public float NeckLong { get; set; } = 3;
    /// <summary>飾りの先が、これより下へは垂れない高さ</summary>
    public float Floor { get; set; } = -99;
    /// <summary>とぐろの底から見た、首の生え際</summary>
    public Vector3 Foot { get { Ready(); return Turn * rest[chain[4]]; } }
    Quaternion Turn => Quaternion.LookRotation(Toward) * Quaternion.Inverse(Quaternion.LookRotation(facing));

    int root, coils, head, jaw, fang, tongue;
    readonly int[,] bead = new int[2, 5];
    readonly Vector3[,] at = new Vector3[2, 5];
    bool hung;

    protected override void Ready()
    {
        if (rest != null) return;
        base.Ready();
        root = Bone("Root"); coils = Bone("Coils"); head = Bone("Head"); jaw = Bone("Jaw"); fang = Bone("Fang"); tongue = Bone("Tongue");
        for (int s = 0; s < 2; s++) for (int i = 0; i < 5; i++) bead[s, i] = Bone((s == 0 ? "L" : "R") + i);
    }

    public void Play(Clip c, float t) { Ready(); Show((int)c, c == Clip.Idle ? Mathf.Repeat(t, ClipLength(0)) : Mathf.Clamp(t, 0, ClipLength((int)c))); }
    /// <summary>飾りを、頭のすぐ下へ垂らし直す(姿を現したとき)</summary>
    public void Rehang() => hung = false;

    public override void Follow(LongBody guide)
    {
        Ready();
        var turn = Turn;
        bones[root].SetPositionAndRotation(Base, turn);
        Delta(coils, out var p, out _);
        bones[coils].SetPositionAndRotation(Base + turn * (rest[coils] + p), turn);
        var along = guide.Head.forward; var top = guide.Head.up;
        float k = (NeckLong - ahead) / Total;
        var face = Hold(guide, k, ref along, ref top);

        // 口: 下顎を下げると、寝ていた牙が起きる
        var h = bones[head]; var hinge = Vector3.Cross(Vector3.up, facing).normalized;
        bones[jaw].SetPositionAndRotation(h.TransformPoint(rest[jaw] - rest[head]), face * Quaternion.AngleAxis(36 * guide.Jaw, hinge));
        bones[fang].SetPositionAndRotation(h.TransformPoint(rest[fang] - rest[head]), face * Quaternion.AngleAxis(-80 * Mathf.SmoothStep(0, 1, guide.Jaw * 1.6f), hinge));
        Delta(head, out _, out var a); Delta(tongue, out _, out var b);
        bones[tongue].SetPositionAndRotation(h.TransformPoint(rest[tongue] - rest[head]), face * (Quaternion.Inverse(a) * b));
        Beads(h);
    }

    // 首の骨は、とぐろに近い方から置く(親が先)。向きは頭から順に送るので、先に数えておく
    readonly Vector3[] place = new Vector3[5];
    readonly Quaternion[] spin = new Quaternion[5];
    Quaternion Hold(LongBody guide, float k, ref Vector3 along, ref Vector3 top)
    {
        for (int i = 0; i < 5; i++) { Set(guide, i, ahead + far[i] * k, ref along, ref top, 0, i == 4 ? 0 : .7f); place[i] = bones[chain[i]].position; spin[i] = bones[chain[i]].rotation; }
        for (int i = 4; i >= 0; i--) bones[chain[i]].SetPositionAndRotation(place[i], spin[i]);
        return bones[head].rotation;
    }

    // 蓮の飾り: 社の腕木から下がり、頭の動きに遅れてついてくる
    void Beads(Transform h)
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        var yaw = Quaternion.LookRotation(Toward) * Quaternion.Inverse(Quaternion.LookRotation(facing));
        for (int s = 0; s < 2; s++)
        {
            var top = h.TransformPoint(rest[bead[s, 4]] - rest[head] + Vector3.up * .45f); var from = top;
            for (int i = 4; i >= 0; i--)
            {
                float seg = i == 4 ? .45f : (rest[bead[s, i + 1]] - rest[bead[s, i]]).magnitude;
                var want = from + Vector3.down * seg;
                if (!hung) at[s, i] = want;
                var q = Vector3.Lerp(at[s, i], want, 1 - Mathf.Exp(-(7 + i * 2) * dt));
                q = from + (q - from).normalized * seg;
                if (q.y < Floor + i * .05f)
                {   // 水面やとぐろに届いた先は、外へ寝る
                    q.y = Floor + i * .05f; var side = q - from; side.y = 0; if (side.sqrMagnitude < .001f) side = h.right * (s == 0 ? -1 : 1);
                    float drop = Mathf.Clamp(from.y - q.y, 0, seg); side = side.normalized * Mathf.Sqrt(seg * seg - drop * drop); q = new Vector3(from.x + side.x, q.y, from.z + side.z);
                }
                at[s, i] = q;
                bones[bead[s, i]].SetPositionAndRotation(q, Quaternion.FromToRotation(Vector3.up, (from - q).normalized) * yaw);
                from = q;
            }
        }
        hung = true;
    }
}
