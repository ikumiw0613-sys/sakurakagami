/// <summary>手を振る(R)。立ち止まっているときだけ始められ、歩き出すとやめる</summary>
public class WaveAction : PlayerAction
{
    public override int Face => 0;

    public override bool CanStart(in PlayerCommands command) =>
        command.wave && !Player.Anim.Armed && Player.Motor.OnGround && Player.Anim.State == PlayerAnimation.Locomotion && Player.Motor.Speed < .3f;

    public override void Enter() => Player.Anim.Play(PlayerAnimation.Wave, .2f);

    public override bool Tick(float dt) => Player.Anim.StateTime <= 2.4f && Player.Motor.Speed <= .35f;
}
