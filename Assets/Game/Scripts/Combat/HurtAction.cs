using UnityEngine;

/// <summary>攻撃を受けてのけぞる。途中から瞬歩で逃げられる</summary>
public class HurtAction : PlayerAction
{
    const float Length = .46f, Escape = .26f;
    float time;

    /// <summary>飛ばされる向き</summary>
    public Vector3 Away { get; set; }
    public override int Face => 4;
    public override bool CanStart(in PlayerCommands c) => false;   // 攻撃を受けたときに PlayerCombat が始める

    public override void Enter()
    {
        time = 0;
        if (!Player.Anim.Armed) Player.Combat.Draw(false);
        Player.Anim.Play("Hurt", .03f);
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        time += dt;
        var v = Away;
        v.y = 0;
        Player.Motor.Drift = v.normalized * (8 * Mathf.Exp(-9 * time));
        return time < Length;
    }

    public override bool CanBeReplacedBy(PlayerAction n) => time > Escape && (n is DodgeAction || n is GuardAction);
}
