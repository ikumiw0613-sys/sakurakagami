using UnityEngine;

/// <summary>鏡転(F)。鏡影と自分の場所を一瞬で入れ替える。ほとんどの行動の途中からでも出せ、すぐ次の行動へ移れる</summary>
public class FlipAction : PlayerAction
{
    const float Length = .26f, Free = .06f, SafeTime = .38f;
    MirrorSelf mirror;
    float time;

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        mirror = GetComponent<MirrorSelf>();
    }

    public override bool CanStart(in PlayerCommands c) => c.flip && mirror.Latest;
    public override bool Overrides(PlayerAction now) => !(now is HurtAction || now is DownAction || now is ExecuteAction || now is OugiAction);

    public override void Enter()
    {
        time = 0;
        var combat = Player.Combat;
        combat.UseFlip();
        mirror.Swap(mirror.Latest);
        Player.Motor.Settle();
        if (!combat.Armed) combat.Draw(false);
        combat.Protect(SafeTime);
        combat.Worry();
        if (combat.Foe && combat.Foe.Lockable)
        {
            var d = combat.Foe.LockPoint - transform.position;
            Player.Motor.Face(d, 999, 1);
        }
        Player.Anim.Play("Step", .02f);
        CombatSound.Play("flip", .9f);
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        time += dt;
        return time < Length;
    }

    public override bool CanBeReplacedBy(PlayerAction n) => time >= Free;
}
