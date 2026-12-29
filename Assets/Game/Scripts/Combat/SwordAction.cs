using System.Collections.Generic;
using UnityEngine;

/// <summary>刀を使う行動に共通するもの: 踏み込み、当たり判定、斬りつけたときの手応え</summary>
public abstract class SwordAction : PlayerAction
{
    readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
    readonly List<Vector3> hits = new List<Vector3>();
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
        float go = Combat.Lunge(c.lunge, 1.15f);
        Player.Anim.animator.SetFloat(PlayerAnimation.Lunge, go / c.lunge);
        lungeSpeed = go / Mathf.Max(.02f, c.to - c.from * .5f);
        Player.Anim.Play(c.state, fade);
        Combat.Remember(c);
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
        if (!shown && time >= c.t0) { shown = true; Trails.Cut(transform, false, c.power, c.plane, c.a0, c.a1, c.t1 - c.t0); }
    }

    // ひと振りにつき、同じ相手には1回だけ当てる
    void Sweep(in Cut c)
    {
        c.Sweep(transform, gameObject, Combat.DamageScale, hit, hits, Combat.PostureScale);
        foreach (var p in hits)
        {
            CombatFx.Hit(p, Combat.Sword.TipPoint - Combat.Sword.Middle, c.power > 1.2f);
            CombatSound.Play(c.power > 1.2f ? "hit2" : "hit", .9f);
            CombatTime.Stop(c.stop);
            Player.View.Shake(c.shake);
            Combat.Gain(c.damage * .0022f);   // 斬るほど桜の紋がたまる
        }
    }
}
