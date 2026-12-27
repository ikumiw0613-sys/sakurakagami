using System.Collections.Generic;
using UnityEngine;

/// <summary>刀を使う行動に共通するもの: 踏み込み、当たり判定、斬りつけたときの手応え</summary>
public abstract class SwordAction : PlayerAction
{
    protected struct Cut
    {
        public string state;
        public float from, to, cancel, end;        // 当たり始め・終わり、次へ移れる時刻、終わりの時刻 (秒)
        public float plane, a0, a1, t0, t1;         // 剣閃の面と角度、出し始め・終わりの時刻
        public float damage, posture, reach, angle; // 角度は正面から片側
        public float lunge, stop, shake, power;
    }

    protected const int FoeLayer = 10;
    static readonly Collider[] found = new Collider[32];
    readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
    protected PlayerCombat Combat { get; private set; }
    protected float time;
    float lungeSpeed;
    bool swung, shown;

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        Combat = GetComponent<PlayerCombat>();
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    protected void Swing(in Cut c, float fade)
    {
        time = 0;
        swung = shown = false;
        hit.Clear();
        var aim = Combat.AimDirection(c.lunge + c.reach + 2);
        Player.Motor.Face(aim, 60, .05f);
        lungeSpeed = Combat.Lunge(c.lunge, 1.15f) / Mathf.Max(.02f, c.to - c.from * .5f);
        Player.Anim.Play(c.state, fade);
    }

    protected void Strike(in Cut c, float dt)
    {
        float before = time;
        time += dt;
        if (before < c.from) Player.Motor.Face(Combat.AimDirection(c.lunge + c.reach + 2), 22, dt);
        if (time > c.from * .5f && time < c.to) Player.Motor.Drift = transform.forward * lungeSpeed;
        if (time >= c.from && !swung)
        {
            swung = true;
            CombatSound.Play(c.power > 1.2f ? "swing2" : "swing", .55f);
        }
        if (swung && before <= c.to) Sweep(c);
        if (!shown && time >= c.t0) { shown = true; Combat.Sword.Cut(c.power, c.plane, c.a0, c.a1, c.t1 - c.t0); }
    }

    // 正面の扇の中にいる相手へ、ひと振りにつき1回だけ当てる
    void Sweep(in Cut c)
    {
        var center = transform.position + Vector3.up * 1.1f;
        Physics.SyncTransforms();
        int n = Physics.OverlapSphereNonAlloc(center, c.reach, found, 1 << FoeLayer, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var target = found[i].GetComponentInParent<IDamageable>();
            if (target == null || hit.Contains(target)) continue;
            var p = found[i].ClosestPoint(center);
            var to = p - transform.position;
            to.y = 0;
            if (to.magnitude > .7f && Vector3.Angle(transform.forward, to) > c.angle) continue;
            hit.Add(target);
            var d = new Damage { amount = c.damage, posture = c.posture, point = p, direction = transform.forward, source = gameObject };
            if (!target.TakeDamage(d)) continue;
            CombatFx.Hit(p, Combat.Sword.TipPoint - Combat.Sword.Middle, c.power > 1.2f);
            CombatSound.Play(c.power > 1.2f ? "hit2" : "hit", .9f);
            CombatTime.Stop(c.stop);
            Player.View.Shake(c.shake);
        }
    }
}
