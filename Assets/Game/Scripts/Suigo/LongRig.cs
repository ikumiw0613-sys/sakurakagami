using System;
using UnityEngine;

/// <summary>
/// 骨の並びが LongBody と違う長い体(白蛇・澪の龍形態)を、LongBody の通り道に沿わせる。
/// どこへ動くかは通り道が決め、作り込まれた動き(.bytes)は、その上に小さな揺れや首の傾きとして重ねる。骨を動かすのはここだけ。
/// 骨は初めの姿勢で回っていないので、初めの姿勢と今とで「頭から順に送った向き」を比べれば、そのまま骨の回転になる。
/// </summary>
public abstract class LongRig : MonoBehaviour
{
    public Transform[] bones;
    public SkinnedMeshRenderer skin;
    public TextAsset[] clips;
    [Tooltip("初めの姿勢で、頭が向いている向き")] public Vector3 facing = Vector3.forward;
    [Tooltip("通り道の先頭から、頭の骨まで (m)")] public float ahead = .6f;

    protected Vector3[] rest;
    protected int[] chain;            // 頭から順の骨
    protected float[] far;            // 頭の骨からの、初めの姿勢での道のり
    Quaternion[] home;                // 初めの姿勢の向き(逆向き)
    Vector3[] back;                   // 初めの姿勢で、体に沿う向き
    YokaiMotion[] motion;
    int now, was;
    float at, wasAt, mix = 1;

    protected abstract string[] Chain { get; }
    protected float Total => far[far.Length - 1];
    /// <summary>体を通り道に合わせる。LongBody.Lay の最後に呼ばれる</summary>
    public abstract void Follow(LongBody guide);

    protected int Bone(string n) { int i = Array.FindIndex(bones, b => b.name == n); if (i < 0) throw new Exception(name + " に骨がありません: " + n); return i; }

    /// <summary>初めの姿勢で、chain の先頭の骨が体に沿って向いている向き</summary>
    protected virtual Vector3 Lead() => facing.normalized;
    void Awake() => Ready();
    protected virtual void Ready()
    {
        if (rest != null) return;
        rest = Array.ConvertAll(bones, b => transform.InverseTransformPoint(b.position));
        motion = Array.ConvertAll(clips, c => new YokaiMotion(c.bytes));
        chain = Array.ConvertAll(Chain, Bone);
        int n = chain.Length;
        far = new float[n]; home = new Quaternion[n]; back = new Vector3[n];
        var along = Lead(); var top = Upright(along);
        for (int i = 0; i < n; i++)
        {
            if (i > 0)
            {
                far[i] = far[i - 1] + (rest[chain[i]] - rest[chain[i - 1]]).magnitude;
                var to = (rest[chain[i - 1]] - rest[chain[Mathf.Min(i + 1, n - 1)]]).normalized;
                top = Quaternion.FromToRotation(along, to) * top; along = to;
            }
            back[i] = along;
            home[i] = Quaternion.Inverse(Quaternion.LookRotation(along, top));
        }
    }

    protected static Vector3 Upright(Vector3 along) { var t = Vector3.ProjectOnPlane(Vector3.up, along); return t.sqrMagnitude < .01f ? Vector3.back : t.normalized; }

    // ---- 作り込まれた動き ----
    /// <summary>clip を時刻 t の姿にする。違う動きへ移るときは、少しのあいだ混ぜる</summary>
    protected void Show(int clip, float t)
    {
        if (clip != now) { was = now; wasAt = at; mix = 0; now = clip; }
        at = t;
        mix = Mathf.MoveTowards(mix, 1, Time.deltaTime / .25f);
    }
    protected float ClipLength(int clip) => motion[clip].Length;
    protected void Delta(int bone, out Vector3 p, out Quaternion q)
    {
        motion[now].Sample(bone, at, out p, out q, out _);
        if (mix >= 1) return;
        motion[was].Sample(bone, wasAt, out var p0, out var q0, out _);
        p = Vector3.Lerp(p0, p, mix); q = Quaternion.Slerp(q0, q, mix);
    }

    /// <summary>通り道の s m の所へ、chain の i 番目の骨を置く。along と top は、頭から順に送っていく向き</summary>
    protected void Set(LongBody guide, int i, float s, ref Vector3 along, ref Vector3 top, float level, float sway)
    {
        var p = guide.Along(s);
        if (i > 0)
        {
            var to = guide.Along(Mathf.Max(0, s - .4f)) - guide.Along(s + .4f);
            to = to.sqrMagnitude < 1e-6f ? along : to.normalized;
            top = Quaternion.FromToRotation(along, to) * top; along = to;
            if (level > 0)
            {   // 宙返りのあと裏返ったままにならないよう、背を少しずつ上へ戻す
                var up = Vector3.ProjectOnPlane(Vector3.up, along); float k = level * up.sqrMagnitude;
                if (k > .001f) top = Vector3.ProjectOnPlane(Quaternion.AngleAxis(Vector3.SignedAngle(top, up, along) * k, along) * top, along).normalized;
            }
        }
        var turn = Quaternion.LookRotation(along, top) * home[i];
        Delta(chain[i], out var off, out var q);
        off = Vector3.ProjectOnPlane(off, back[i]) * sway;      // 前へ進む分は通り道が受け持つので、横の揺れだけを使う
        bones[chain[i]].SetPositionAndRotation(p + turn * off, turn * Quaternion.Slerp(Quaternion.identity, q, sway));
    }
}
