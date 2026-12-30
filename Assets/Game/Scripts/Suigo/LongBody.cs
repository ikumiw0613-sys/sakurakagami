using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蛇や龍の長い体の見た目だけを受け持つ。頭から尾までの通り道(背骨の点)をもらい、1 m おきの骨をその上に並べる。
/// 当たり判定・戦い方・物語は、頭と首と尾の位置(Head, Along, Belly)だけを使う。骨の並びが違うモデルは、LongRig がこの通り道に沿わせて描く。
/// </summary>
public class LongBody : MonoBehaviour
{
    [Tooltip("頭、下あご、1 m おきの胴")] public Transform[] bones;
    public SkinnedMeshRenderer skin;
    [Tooltip("骨の並びが違うモデルのとき、実際に描く体。上の bones は道しるべとしてだけ使う")] public LongRig rig;

    /// <summary>口の開き 0〜1</summary>
    public float Jaw { get; set; }
    public int Length => bones.Length - 2;
    public Transform Head => bones[0];
    public bool Shown { get => Skin.enabled; set => Skin.enabled = value; }
    SkinnedMeshRenderer Skin => rig ? rig.skin : skin;

    readonly List<Vector3> line = new List<Vector3>();
    readonly List<float> far = new List<float>();
    readonly Vector3[] up = new Vector3[64];

    /// <summary>通り道に体を沿わせる。points は頭から尾の順。facing は頭の向き</summary>
    public void Lay(IReadOnlyList<Vector3> points, Vector3 facing)
    {
        line.Clear(); far.Clear();
        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector3 a = points[Mathf.Max(i - 1, 0)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Count - 1)];
            for (int k = 0; k < Fine; k++)
            {
                float t = k / (float)Fine;
                Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t));
            }
        }
        Add(points[points.Count - 1]);
        var along = facing.normalized;
        var top = Vector3.Cross(Vector3.Cross(along, Vector3.up), along).normalized;
        if (top.sqrMagnitude < .1f) top = Vector3.back;
        Head.SetPositionAndRotation(points[0], Quaternion.LookRotation(along, top));
        for (int i = 0; i < Length; i++)
        {
            var p = Along(i + 1f);
            var to = Along(i + .5f) - Along(i + 1.5f);
            to = to.sqrMagnitude < 1e-6f ? along : to.normalized;
            top = Quaternion.FromToRotation(along, to) * top;   // ねじれないように、頭から順に上向きを送る
            along = to;
            up[i] = top;
            bones[i + 2].SetPositionAndRotation(p, Quaternion.LookRotation(to, top));
        }
        bones[1].localRotation = Quaternion.Euler(38 * Jaw, 0, 0);
        Skin.localBounds = new Bounds(transform.InverseTransformPoint(points[0]), Vector3.one * 60);
        if (rig) rig.Follow(this);
    }

    void Add(Vector3 p) { far.Add(line.Count == 0 ? 0 : far[far.Count - 1] + (p - line[line.Count - 1]).magnitude); line.Add(p); }

    /// <summary>points の i 番目が、頭から何 m の所にあるか</summary>
    public float Far(int i) => far[Mathf.Min(i * Fine, far.Count - 1)];
    const int Fine = 8;

    /// <summary>頭から s m の所</summary>
    public Vector3 Along(float s)
    {
        int n = line.Count;
        if (s >= far[n - 1]) return line[n - 1] + (line[n - 1] - line[n - 2]).normalized * (s - far[n - 1]);
        int i = far.BinarySearch(s);
        if (i < 0) i = ~i;
        i = Mathf.Clamp(i, 1, n - 1);
        return Vector3.Lerp(line[i - 1], line[i], Mathf.InverseLerp(far[i - 1], far[i], s));
    }

    /// <summary>頭から s m の所の、腹の側へ down m</summary>
    public Vector3 Belly(float s, float down) { int i = Mathf.Clamp(Mathf.RoundToInt(s) - 1, 0, Length - 1); return Along(s) - up[i] * down; }
}
