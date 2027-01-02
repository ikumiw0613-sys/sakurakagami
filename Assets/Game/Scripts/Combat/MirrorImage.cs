using System.Collections.Generic;
using UnityEngine;

/// <summary>鏡影: 水面から抜け出した、もう一人のつぐみ。渡された斬撃を順に再現し、しばらく残ってから花びらになって消える</summary>
public class MirrorImage : MonoBehaviour
{
    public const float Power = .4f;                 // 本体に対する威力
    const float Linger = 4.0f, GlideSpeed = 19, GlideMost = 1.1f, Gap = 1.15f, Fade = .22f;

    public Animator animator;
    public Renderer[] skins;
    /// <summary>服ごとの体。skins は、いま着ているもの</summary>
    public Wardrobe.SkinSet[] outfits;
    public int Worn { get; private set; }

    /// <summary>本体と同じ服に着替える</summary>
    public void Dress(int n)
    {
        bool on = skins[0].enabled;
        foreach (var o in outfits) foreach (var s in o.skins) s.enabled = false;
        Worn = n;
        skins = outfits[n].skins;
        foreach (var s in skins) s.enabled = on;
        if (Alive) Tint();
    }

    public bool Alive { get; private set; }
    public bool Anchored { get; private set; }
    public bool Striking => Alive && next <= cuts.Count && stage != Stage.Stay;
    public float Born { get; private set; }

    enum Stage { Glide, Strike, Stay }
    readonly List<(Cut cut, float wait)> cuts = new List<(Cut, float)>();
    readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
    readonly List<Vector3> hits = new List<Vector3>();
    MaterialPropertyBlock look;
    Foe foe;
    MirrorSelf owner;
    Stage stage;
    int next;
    float time, shown, lunge;
    bool swung, trailed;
    int block;

    void Awake()
    {
        look = new MaterialPropertyBlock();
        Show(false);
    }

    void Show(bool on)
    {
        foreach (var s in skins) s.enabled = on;
        animator.enabled = on;
    }

    /// <summary>その場に現れて、斬撃を再現し始める</summary>
    public void Appear(Vector3 at, Quaternion facing, List<(Cut, float)> replay, Foe target, MirrorSelf from, int wallMask)
    {
        transform.SetPositionAndRotation(at, facing);
        foe = target;
        owner = from;
        block = wallMask;
        cuts.Clear();
        Anchored = replay == null;
        if (!Anchored) cuts.AddRange(replay);
        next = 0;
        shown = 0;
        Born = Time.time;
        Alive = true;
        Show(true);
        stage = Anchored ? Stage.Stay : Stage.Glide;
        time = 0;
        animator.Play(Anchored ? PlayerAnimation.Locomotion : "Step", 0, 0);
        Tint();
    }

    /// <summary>花びらになって散る</summary>
    public void Scatter(bool quiet = false)
    {
        if (!Alive) return;
        Anchored = false;
        Alive = false;
        Show(false);
        if (!quiet) CombatFx.Petals(transform.position + Vector3.up, Vector3.up, 36, 3);
    }

    /// <summary>つぐみと入れ替わって、別の場所へ移る。残っていられる時間は変わらない</summary>
    public void Move(Vector3 at, Quaternion facing)
    {
        transform.SetPositionAndRotation(at, facing);
        shown = 0;
    }

    /// <summary>ある動きの、ある瞬間の姿を1つの形として写し取る(奥義で大勢を描くため)</summary>
    public Mesh Capture(string state, float at)
    {
        bool was = animator.enabled;
        var before = animator.GetCurrentAnimatorStateInfo(0);
        animator.enabled = true;
        animator.PlayInFixedTime(state, 0, at);
        animator.Update(0);
        int total = 0;
        foreach (var s in skins) total += s.sharedMaterials.Length;
        var parts = new CombineInstance[total];
        var baked = new List<Mesh>();
        int n = 0;
        foreach (var s in skins)
        {
            var m = new Mesh();
            ((SkinnedMeshRenderer)s).BakeMesh(m, true);
            baked.Add(m);
            for (int i = 0; i < m.subMeshCount; i++) parts[n++] = new CombineInstance { mesh = m, subMeshIndex = i, transform = transform.worldToLocalMatrix * s.transform.localToWorldMatrix };
        }
        var all = new Mesh { name = "鏡影 " + state, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        all.CombineMeshes(parts, true, true);
        foreach (var m in baked) Destroy(m);
        if (was) animator.Play(before.fullPathHash, 0, before.normalizedTime);
        animator.enabled = was;
        return all;
    }

    void Go(Stage s)
    {
        stage = s;
        time = 0;
        if (s == Stage.Stay) animator.CrossFadeInFixedTime("ArmedMove", .25f, 0, 0);
    }

    void Begun(int i)
    {
        next = i + 1;
        time = 0;
        swung = trailed = false;
        hit.Clear();
        stage = Stage.Strike;
        Aim(999);
        var c = cuts[i].cut;
        float go = Mathf.Clamp(Distance() - Gap, 0, c.lunge + 1);
        animator.SetFloat(PlayerAnimation.Lunge, Mathf.Clamp01(go / c.lunge));
        lunge = go / Mathf.Max(.02f, c.to - c.from * .5f);
        animator.CrossFadeInFixedTime(c.state, .04f, 0, 0);
    }

    // 狙っていた相手が倒れたら、いちばん近い相手へ移る
    bool Target
    {
        get
        {
            if (foe && !foe.Fighting) { var next = Foe.Nearest(transform.position, 14, f => f.Lockable); if (next) foe = next; }
            return foe && foe.Lockable;
        }
    }
    Vector3 ToFoe()
    {
        var d = Target ? foe.Closest(transform.position) - transform.position : Vector3.zero;
        d.y = 0;
        return d;
    }
    float Distance() => Target ? ToFoe().magnitude : Gap;

    void Aim(float sharp)
    {
        var d = ToFoe();
        if (d.sqrMagnitude < .01f && Target) { d = foe.transform.position - transform.position; d.y = 0; }
        if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), sharp);
    }

    // 水面を滑る。柱や灯籠の手前で止まる
    void Slide(Vector3 d)
    {
        float far = d.magnitude;
        if (far < 1e-4f || Physics.SphereCast(transform.position + Vector3.up * .8f, .25f, d / far, out _, far + .15f, block, QueryTriggerInteraction.Ignore)) return;
        var p = transform.position + d;
        p.y = MirrorSelf.Floor(p, block);
        transform.position = p;
    }

    void Update()
    {
        if (!Alive) return;
        float dt = owner.Still ? 0 : Mathf.Min(Time.deltaTime, .05f) * CombatTime.Player;
        animator.speed = owner.Still ? 0 : CombatTime.Player;
        if (dt <= 0) return;
        time += dt;
        shown += dt;
        if (Anchored)
        {
            if (shown - dt <= Fade) Tint();
            return;
        }
        if (stage == Stage.Glide)
        {
            Aim(1 - Mathf.Exp(-20 * dt));
            float left = Distance() - Gap - .2f;
            if (left > 0 && time < GlideMost) Slide(transform.forward * Mathf.Min(left, GlideSpeed * dt));
            else if (cuts.Count > 0) Begun(0);
            else Go(Stage.Stay);
        }
        else if (stage == Stage.Strike) Strike(dt);
        else
        {
            Aim(1 - Mathf.Exp(-6 * dt));
            if (time > Linger) { Scatter(); return; }
        }
        Tint();
    }

    void Strike(float dt)
    {
        var c = cuts[next - 1].cut;
        if (time > c.from * .5f && time < c.to && Distance() > Gap) Slide(transform.forward * (lunge * dt));
        if (!trailed && time >= c.t0) { trailed = true; Trails.Cut(transform, true, c.power, c.plane, c.a0, c.a1, c.t1 - c.t0); }
        if (time >= c.from && !swung) { swung = true; CombatSound.Play("swing", .3f); }
        if (swung && time - dt <= c.to)
        {
            c.Sweep(transform, owner.gameObject, Power, hit, hits, echo: true);
            foreach (var p in hits)
            {
                CombatFx.MirrorHit(p, transform.forward);
                CombatSound.Play("hit", .5f);
            }
        }
        if (time < cuts[next - 1].wait) return;
        if (next < cuts.Count) Begun(next);
        else Go(Stage.Stay);
    }

    // 現れるときと消えるときは、下から水が満ちるように
    void Tint()
    {
        float gone = !Anchored && stage == Stage.Stay ? Mathf.Clamp01((time - Linger + .7f) / .7f) : 0;
        look.SetFloat("_Show", Mathf.Clamp01(shown / Fade) * (1 - gone));
        look.SetFloat("_Foot", transform.position.y);
        foreach (var s in skins) s.SetPropertyBlock(look);
    }
}
