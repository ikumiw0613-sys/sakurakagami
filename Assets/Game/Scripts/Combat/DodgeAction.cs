using UnityEngine;

/// <summary>瞬歩(Shift)。入力の向きへ一瞬で滑り、入力がなければ後ろへ下がる。押し続けるとダッシュにつながる</summary>
public class DodgeAction : PlayerAction
{
    const float Move = .24f, Free = .27f, End = .34f, SafeUntil = .27f, JustUntil = .20f;
    const float Forward = 3.5f, Back = 2.8f;   // 進む距離 (m)

    PlayerCombat combat;
    Vector3 direction;
    float time, distance;
    bool just;

    /// <summary>瞬歩を始めた場所。見切ると、ここに鏡影が残る</summary>
    public Vector3 From { get; private set; }

    /// <summary>攻撃をすり抜けるあいだか</summary>
    public bool Safe => time < SafeUntil;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
    }

    public override bool CanStart(in PlayerCommands c) => c.step && Player.Motor.OnGround && Player.Anim.State != PlayerAnimation.Jump;

    public override void Enter() => Go();

    void Go()
    {
        combat.UseStep();
        time = 0;
        From = transform.position;
        just = false;
        bool back = !combat.Moving;
        direction = back ? -transform.forward : combat.StepDirection;
        distance = back ? Back : Forward;
        if (!back) transform.rotation = Quaternion.LookRotation(direction);
        Player.Anim.Play(back ? "StepBack" : "Step", .04f);
        CombatFx.Step(transform.position, direction);
        CombatSound.Play("step", .6f);
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        float before = time;
        time += dt;
        if (dt > 0 && before < Move) Player.Motor.Drift = direction * (distance * (Ease(time / Move) - Ease(before / Move)) / dt);
        if (time >= Free && combat.StepWaiting) Go();
        return time < End && !(time >= Free && combat.Moving);
    }
    static float Ease(float u) { u = 1 - Mathf.Clamp01(u); return 1 - u * u; }

    /// <summary>当たる寸前にかわしたか。1回の瞬歩で1度だけ true</summary>
    public bool TakeJust()
    {
        if (just || time > JustUntil) return false;
        return just = true;
    }

    public override void Exit(bool interrupted)
    {
        if (!interrupted && combat.Moving) Player.Motor.SetSpeed(combat.HoldingDash ? Player.Motor.dashSpeed : Player.Motor.jogSpeed);
    }

    public override bool CanBeReplacedBy(PlayerAction n) => just && n is IaiAction || time >= .18f && n is SwordAction || time >= .16f && n is GuardAction;
}
