using UnityEngine;

/// <summary>澪の龍形態。胸から尾の先までを通り道に沿わせ、首と頭は胸から立ち上げて、進む向きや見る物へ向ける。手足は胴についていく。泳ぐ・漂うは進む速さで選び、突進は言われたときに一度だけ</summary>
public class DragonRig : LongRig
{
    static readonly string[] Spine = { "Chest", "Spine01", "Spine02", "Spine03", "Spine04", "Spine05", "Spine06", "Spine07", "Spine08", "Spine09", "Spine10", "Tail0", "Tail1", "Tail2", "Tail3" };
    static readonly string[] Limbs = { "FrontL", "FrontR", "BackL", "BackR" };
    static readonly string[] Holds = { "Chest", "Chest", "Spine08", "Spine07" };
    protected override string[] Chain => Spine;

    protected override Vector3 Lead() => (rest[chain[0]] - rest[chain[1]]).normalized;

    int[] limb, paw, hold;
    int neck, head;
    Quaternion level;
    float clock, dash = -1, speed;
    Vector3 last;

    /// <summary>突進の動きを、頭から一度だけ流す</summary>
    public void Dash() => dash = 0;
    /// <summary>前足を伸ばして、二つの所をつかむ。Lay のあとに、毎コマ呼ぶ</summary>
    public void Grip(Vector3 a, Vector3 b, float k)
    {
        var x = bones[limb[0]].position; var y = bones[limb[1]].position;
        if ((x - a).sqrMagnitude + (y - b).sqrMagnitude > (x - b).sqrMagnitude + (y - a).sqrMagnitude) (a, b) = (b, a);
        Point(0, a, k); Point(1, b, k);
    }
    void Point(int i, Vector3 at, float k)
    {
        Transform l = bones[limb[i]], w = bones[paw[i]]; var hand = w.rotation;
        l.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(w.position - l.position, at - l.position), k) * l.rotation;
        w.SetPositionAndRotation(l.TransformPoint(rest[paw[i]] - rest[limb[i]]), hand);
    }
    public string Doing { get; private set; } = "Idle";

    protected override void Ready()
    {
        if (rest != null) return;
        base.Ready();
        neck = Bone("Neck"); head = Bone("Head"); level = Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(facing, Vector3.up)));
        limb = System.Array.ConvertAll(Limbs, Bone); paw = System.Array.ConvertAll(Limbs, n => Bone(n + "Paw")); hold = System.Array.ConvertAll(Holds, Bone);
    }

    public override void Follow(LongBody guide)
    {
        Ready();
        float dt = Time.deltaTime;
        var front = guide.Head.position; var aim = guide.Head.rotation;
        var step = (front - last).magnitude; last = front;
        if (dt > 0 && step < 4) speed = Mathf.Lerp(speed, step / dt, 1 - Mathf.Exp(-6 * dt));
        bool swim = speed > (Doing == "Swim" ? .8f : 1.4f);
        clock += dt * (swim ? Mathf.Clamp(speed / 6, .8f, 1.8f) : 1);
        if (dash >= 0) { Doing = "Dash"; Show(2, dash); dash += dt; if (dash >= ClipLength(2)) dash = -1; }
        else { Doing = swim ? "Swim" : "Idle"; int c = swim ? 1 : 0; Show(c, Mathf.Repeat(clock, ClipLength(c))); }

        var along = guide.Head.forward; var top = guide.Head.up;
        for (int i = 0; i < chain.Length; i++) Set(guide, i, ahead + far[i], ref along, ref top, .30f, 1);
        // 首と頭: 胸についたまま、頭だけを向けたい方へ回す
        Rise(neck, chain[0], aim, .25f); Rise(head, neck, aim, .7f);
        guide.Head.SetPositionAndRotation(bones[head].position, aim);
        for (int i = 0; i < limb.Length; i++) { Hang(limb[i], hold[i]); Hang(paw[i], limb[i]); }
    }

    void Rise(int bone, int parent, Quaternion aim, float k)
    {
        Hang(bone, parent);
        var t = bones[bone]; Delta(bone, out _, out var q);
        t.rotation = Quaternion.Slerp(t.rotation, aim * level * q, k);
    }

    // 手足: 付け根の骨から見た、作り込まれた動きの回転だけを使う
    void Hang(int bone, int parent)
    {
        Delta(parent, out _, out var a); Delta(bone, out _, out var b);
        var t = bones[parent];
        bones[bone].SetPositionAndRotation(t.TransformPoint(rest[bone] - rest[parent]), t.rotation * (Quaternion.Inverse(a) * b));
    }
}
