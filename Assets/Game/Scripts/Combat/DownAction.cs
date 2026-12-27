using UnityEngine;

/// <summary>力尽きて膝をつく。立ち上がるのは PlayerCombat.Revive が呼ばれたとき</summary>
public class DownAction : PlayerAction
{
    public override int Face => 2;
    public override bool CanStart(in PlayerCommands c) => false;

    public override void Enter()
    {
        if (!Player.Anim.Armed) Player.Combat.Draw(false);
        Player.Anim.Play("Down", .05f);
        CombatSound.Play("down", .9f);
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt) => true;
}
