using UnityEngine;

/// <summary>
/// 居合・溜め斬り(左クリック長押し)。納刀中は、短く押せば抜き打ち、溜めるほど遠くまで踏み込んで強く斬る。
/// 完全弾きか見切りの直後に攻撃すると、溜めずに最大の居合で反撃する。
/// </summary>
public class IaiAction : SwordAction
{
    const float Level1 = .45f, Level2 = 1.0f, HoldToStart = .30f;
    static readonly Cut[] Cuts =
    {
        new Cut { state = "Iai", plane = -101, a0 = -100, a1 = 100, t0 = .045f, t1 = .135f, from = .05f, to = .15f, cancel = .27f, end = .62f, damage = 26, posture = 5, reach = 2.3f, angle = 85, lunge = 1.4f, stop = .055f, shake = .05f, power = 1.0f },
        new Cut { state = "Iai", plane = -101, a0 = -100, a1 = 100, t0 = .045f, t1 = .135f, from = .05f, to = .15f, cancel = .34f, end = .66f, damage = 66, posture = 11, reach = 2.7f, angle = 85, lunge = 3.4f, stop = .075f, shake = .09f, power = 1.3f },
        new Cut { state = "Iai", plane = -101, a0 = -100, a1 = 100, t0 = .045f, t1 = .135f, from = .05f, to = .16f, cancel = .40f, end = .70f, damage = 135, posture = 24, reach = 3.1f, angle = 95, lunge = 6.5f, stop = .10f, shake = .16f, power = 1.8f },
    };

    bool charging, counter;
    float charge;
    int level;

    public bool Charging => charging && Player.Action == this;
    public int Level => level;

    public override bool CanStart(in PlayerCommands c)
    {
        if (!Player.Motor.OnGround || Player.Anim.State == PlayerAnimation.Jump) return false;
        counter = c.attack && Combat.CounterReady;
        return counter || (Combat.Armed ? Combat.HeldTime > HoldToStart : c.attack);
    }

    public override void Enter()
    {
        Combat.UseAttack();
        charge = 0;
        level = 0;
        if (counter)
        {
            Combat.UseCounter();
            level = 2;
            Release();
            return;
        }
        charging = true;
        if (Combat.Armed) Combat.Sheathe(true);
        Player.Anim.Play("IaiStance", .10f);
    }

    public override bool Tick(float dt)
    {
        if (!charging)
        {
            Strike(Cuts[level], dt);
            return time < Cuts[level].end;
        }
        charge += dt;
        Player.Motor.Face(Combat.AimDirection(12), 10, dt);
        int now = charge >= Level2 ? 2 : charge >= Level1 ? 1 : 0;
        if (now > level)
        {
            level = now;
            CombatFx.Flash(Combat.Sword.saya.position, now == 2 ? 1.3f : .7f);
            CombatSound.Play("charge", now == 2 ? .8f : .45f);
        }
        if (Combat.HeldTime <= 0 && charge >= .08f) Release();
        return true;
    }

    void Release()
    {
        charging = false;
        Combat.Draw(false);
        Combat.Sword.ToHand();
        CombatSound.Play("draw", .7f);
        Swing(Cuts[level], .03f);
        if (level == 2) CombatFx.Petals(transform.position + Vector3.up * .6f, -transform.forward, 40, 4);
    }

    public override void Exit(bool interrupted)
    {
        if (charging) Combat.Draw(false);   // 溜めをやめたら、抜いた構えへ戻る
        charging = counter = false;
    }

    public override bool CanBeReplacedBy(PlayerAction n)
    {
        if (n is DodgeAction || n is GuardAction) return charging || time > Cuts[level].to;
        return n is SlashAction && !charging && time >= Cuts[level].cancel;
    }
}
