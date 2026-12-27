using UnityEngine;

/// <summary>防御・弾き(右クリック)。当たる直前に押すと弾き、さらに引きつけると完全弾き。判定は PlayerCombat が行う</summary>
public class GuardAction : PlayerAction
{
    const float Least = .24f;   // 軽く押しただけでも、弾きの受付が終わるまでは構える
    PlayerCombat combat;
    float time, busy;
    bool held, flip;
    Vector3 push;

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
    }

    public override bool CanStart(in PlayerCommands c) => (c.guard || c.guardHeld) && Player.Motor.OnGround && Player.Anim.State != PlayerAnimation.Jump;

    public override void Enter()
    {
        time = busy = 0;
        held = true;
        push = Vector3.zero;
        if (!combat.Armed) combat.Draw();
        Player.Anim.Play("Guard", .05f);
    }

    public override void Filter(ref PlayerCommands c)
    {
        held = c.guardHeld;
        if (c.guard) time = 0;
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        time += dt;
        if (combat.Foe && combat.Foe.Lockable) Player.Motor.Face(combat.Foe.LockPoint - transform.position, 16, dt);
        Player.Motor.Drift = push;
        push *= Mathf.Exp(-9 * dt);
        if (busy > 0 && (busy -= dt) <= 0) Player.Anim.Play("Guard", .12f);
        return held || time < Least || busy > 0;
    }

    /// <summary>防御で受け止めた: 押されて下がる</summary>
    public void Take()
    {
        busy = .30f;
        push = -transform.forward * 5;
        Player.Anim.Play("GuardHit", .02f);
    }

    /// <summary>弾いた: 左右交互に刃を返す</summary>
    public void Deflect(bool perfect)
    {
        busy = .34f;
        push = -transform.forward * (perfect ? .8f : 2);
        flip = !flip;
        Player.Anim.Play(flip ? "Parry1" : "Parry2", .02f);
    }

    public override bool CanBeReplacedBy(PlayerAction n) => n is DodgeAction || n is SwordAction;
}
