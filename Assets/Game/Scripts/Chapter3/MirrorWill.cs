using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// G で置いた鏡影の、自我と成長(第三章)。初めから、つぐみを目で追うなどの小さなしぐさがあり、討伐が重なるほど自由に動く。
/// 置いた場所、数、冷却時間、鏡転の決まりは変えない: 鏡影はその場を離れず、足もとの向きと刀だけが変わる。
/// 育ち具合は画面に出さない。
/// </summary>
public class MirrorWill : MonoBehaviour
{
    public PlayerController player;
    [Tooltip("敵の方へ向き直る・届く敵を斬る・続けて斬る、になる討伐数")] public int[] steps = { 15, 60, 160 };
    [Tooltip("斬る間 (秒)。段階ごと")] public float[] rests = { 3.2f, 2.0f };
    public float reach = 2.4f;

    /// <summary>討伐の合計。進行役がつなぐ</summary>
    public System.Func<int> Count { get; set; }
    /// <summary>0 しぐさだけ、1 向き直る、2 斬る、3 続けて斬る</summary>
    public int Level { get { int n = Count?.Invoke() ?? 0, k = 0; foreach (int s in steps) if (n >= s) k++; return k; } }
    public int Strikes { get; private set; }

    readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
    readonly List<Vector3> hits = new List<Vector3>();
    MirrorImage now;
    float time, wait, idle;
    int left;
    bool swinging, swung;

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    void Update()
    {
        var m = player.Combat.Mirror.Latest;
        if (!m || !m.Anchored || player.Combat.Mirror.Still) { now = null; return; }
        if (m != now) { now = m; swinging = false; wait = .8f; idle = 0; }
        float dt = Time.deltaTime * CombatTime.World;
        time += dt;
        wait -= dt;
        idle += dt;
        if (swinging) { Swing(m); return; }
        int level = Level;
        var foe = level > 0 ? Foe.Nearest(m.transform.position, 9, f => f.Lockable) : null;
        if (foe)
        {
            Turn(m, foe.transform.position, 7, dt);
            if (level < 2 || wait > 0 || foe.Distance(m.transform.position) > reach || Mathf.Abs(foe.transform.position.y - m.transform.position.y) > 2) return;
            left = level > 2 ? 2 : 1;
            Begin(m);
            return;
        }
        // 自我のしるし: ときどき、つぐみの方を見る。近くにいれば、ずっと目で追う
        var to = Flat(player.transform.position - m.transform.position);
        bool near = to.magnitude < 5;
        if (near || Mathf.Repeat(idle, 7) > 5) Turn(m, player.transform.position, near ? 3 : 1.5f, dt);
    }

    static void Turn(MirrorImage m, Vector3 at, float sharp, float dt)
    {
        var d = Flat(at - m.transform.position);
        if (d.sqrMagnitude > .04f) m.transform.rotation = Quaternion.Slerp(m.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-sharp * dt));
    }

    static readonly Cut Blow = new Cut { state = "Slash2", from = .09f, to = .19f, damage = 60, posture = 3, reach = 2.6f, angle = 95 };

    void Begin(MirrorImage m)
    {
        swinging = true;
        swung = false;
        time = 0;
        hit.Clear();
        m.animator.CrossFadeInFixedTime(left == 2 ? "Slash2" : "Slash3", .05f, 0, 0);
    }

    void Swing(MirrorImage m)
    {
        if (!swung && time > Blow.from)
        {
            swung = true;
            Strikes++;
            Trails.Cut(m.transform, true, .8f, left == 2 ? -103 : 152, -108, 100, .1f);
            CombatSound.Play("swing", .3f);
            Blow.Sweep(m.transform, player.gameObject, MirrorImage.Power, hit, hits, echo: true);
            foreach (var p in hits) CombatFx.MirrorHit(p, m.transform.forward);
        }
        if (time < .46f) return;
        if (--left > 0) { Begin(m); return; }
        swinging = false;
        wait = rests[Mathf.Clamp(Level - 2, 0, rests.Length - 1)];
        m.animator.CrossFadeInFixedTime(PlayerAnimation.Locomotion, .25f, 0, 0);
    }
}
