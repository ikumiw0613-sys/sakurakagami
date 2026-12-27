using UnityEngine;

/// <summary>断妖(E)・小妖。崩れた小妖へ駆け抜けざまに斬り、背を向けて納刀した音とともに面が割れる</summary>
public class RendAction : PlayerAction
{
    const float Range = 6, Dash = .20f, Passed = .34f, Click = .72f, End = 1.0f, Beyond = 2.4f;

    PlayerCombat combat;
    Koyo foe;
    Vector3 start, goal, way;
    float time;
    bool done;
    Vector3 side;   // カメラを置く側。いまのカメラに近い方

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
    }

    Koyo Target => combat.Foe is Koyo k && k.CanExecute && k.Distance(transform.position) < Range ? k : Foe.Nearest(transform.position, Range, f => f is Koyo o && o.CanExecute) as Koyo;
    /// <summary>いま押せば出るか。画面の案内も、同じ条件で出す</summary>
    public bool Ready => Player.Motor.OnGround && Player.Allows(this) && Target;
    public override bool CanStart(in PlayerCommands c) => c.finish && Ready;
    public override bool Overrides(PlayerAction now) => !(now is HurtAction || now is DownAction || now is OugiAction || now is ExecuteAction);

    public override void Enter()
    {
        foe = Target;
        combat.UseFinish();
        foe.Hold(true);
        combat.Mirror.Still = true;
        time = 0;
        done = false;
        combat.Protect(End + .4f);
        combat.Draw(false);
        Player.Motor.Settle();
        start = transform.position;
        way = foe.transform.position - start;
        way.y = 0;
        way = way.sqrMagnitude < .04f ? transform.forward : way.normalized;
        // 駆け抜けた先に物があれば、その手前で止まる
        var at = foe.transform.position;
        at.y = start.y;
        float past = Physics.SphereCast(at + Vector3.up * .9f, .3f, way, out var h, Beyond, combat.Mirror.Solid, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, h.distance - .15f) : Beyond;
        goal = at + way * past;
        goal.y = MirrorSelf.Floor(goal, combat.Mirror.Solid) + .02f;
        side = Vector3.Cross(Vector3.up, way);
        if (Vector3.Dot(Player.View.cam.transform.position - at, side) < 0) side = -side;
        if (Blocked(at + side * 3.4f) && !Blocked(at - side * 3.4f)) side = -side;
        Player.Motor.Face(way, 999, 1);
        Player.Anim.Play("IaiStance", .06f);
        CombatTime.Slow(Click, .12f);
        CombatSound.Play("charge", .4f);
        CombatHud.Say(CombatHud.Word.Execute);
    }

    // ほかの小妖が、カメラの前をふさぐか
    bool Blocked(Vector3 spot) => Foe.Nearest(spot, 2.2f, f => f != foe && f.Lockable);

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        float before = time;
        time += dt;
        float u = Mathf.Clamp01((time - Dash) / (Passed - Dash));
        Player.Motor.Path = Vector3.Lerp(start, goal, 1 - (1 - u) * (1 - u));
        if (before < Dash && time >= Dash)
        {
            Player.Anim.Play("Iai", .02f);
            CombatFx.Step(start, way);
            CombatSound.Play("ougi", .7f);
            Trails.Slash(foe.LockPoint, Quaternion.LookRotation(way), 2.1f, 1.5f, -101, -100, 100, .12f);
            Player.View.Shake(.10f);
        }
        if (before < Passed && time >= Passed) Player.Anim.Play("Sheathe", .10f, .74f);
        if (!done && time >= Click) Finish();
        var centre = Vector3.Lerp(foe.transform.position, transform.position, .5f);
        Player.View.Stage(centre + side * 3.6f + way * 1.5f + Vector3.up * 1.25f, centre + Vector3.up * 1.0f, 46, 9);
        return time < End;
    }

    void Finish()
    {
        done = true;
        combat.Sheathe(true);
        combat.Mirror.Still = false;
        CombatTime.Slow(0, 1);
        var at = foe.LockPoint;
        CombatFx.Hit(at, way, true);
        CombatFx.Flash(at, 3);
        CombatSound.Play("hit2", .9f);
        Player.View.Shake(.16f);
        foe.Execute(way);
        combat.Gain(1);
        combat.Health.Heal(10);
    }

    public override void Exit(bool interrupted)
    {
        combat.Mirror.Still = false;
        foe.Hold(false);
        Player.Motor.Path = null;
        if (!done) { CombatTime.Slow(0, 1); if (interrupted) combat.Draw(false); }
        Player.View.Behind();
    }

    public override bool CanBeReplacedBy(PlayerAction n) => done && time > Click + .1f;
}
