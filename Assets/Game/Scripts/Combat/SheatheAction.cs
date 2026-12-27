/// <summary>抜刀と納刀(X)。戦いのあと、しばらく立ち止まっていると自分から納める</summary>
public class SheatheAction : PlayerAction
{
    const float DrawAt = .13f, DrawEnd = .46f, ClickAt = 1.30f, SheatheEnd = 1.52f;
    PlayerCombat combat;
    bool drawing, done;
    float time;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
    }

    public override bool CanStart(in PlayerCommands c) =>
        Player.Motor.OnGround && Player.Anim.State == PlayerAnimation.Locomotion && Player.Motor.Speed < .3f && (c.sheathe || combat.Armed && combat.Calm && c.move.sqrMagnitude < .01f);

    public override void Enter()
    {
        time = 0;
        done = false;
        drawing = !combat.Armed;
        Player.Anim.Play(drawing ? "Draw" : "Sheathe", .12f);
    }

    public override bool Tick(float dt)
    {
        time += dt;
        if (!done && time >= (drawing ? DrawAt : ClickAt))
        {
            done = true;
            if (drawing) combat.Draw();
            else combat.Sheathe(true);
        }
        return time < (drawing ? DrawEnd : SheatheEnd) && Player.Motor.Speed < .5f;   // 歩き出すとやめる
    }

    public override bool CanBeReplacedBy(PlayerAction n) => !(n is WaveAction);
}
