using UnityEngine;

/// <summary>通常攻撃の5段コンボ(左クリック)。時間は MotionForge.Keys.cs のモーションと合わせてある</summary>
public class SlashAction : SwordAction
{
    static readonly Cut[] Cuts =
    {
        new Cut { state = "Slash1", plane = 42, a0 = -115, a1 = 88, t0 = .09f, t1 = .19f, from = .10f, to = .18f, cancel = .25f, end = .50f, damage = 20, posture = 3.0f, reach = 2.1f, angle = 75, lunge = 1.0f, stop = .045f, shake = .035f, power = .8f },
        new Cut { state = "Slash2", plane = -103, a0 = -108, a1 = 98, t0 = .08f, t1 = .18f, from = .09f, to = .17f, cancel = .25f, end = .50f, damage = 20, posture = 3.0f, reach = 2.2f, angle = 95, lunge = .8f, stop = .045f, shake = .035f, power = .8f },
        new Cut { state = "Slash3", plane = 152, a0 = -108, a1 = 104, t0 = .09f, t1 = .20f, from = .10f, to = .19f, cancel = .28f, end = .54f, damage = 26, posture = 4.0f, reach = 2.1f, angle = 70, lunge = 1.0f, stop = .055f, shake = .045f, power = 1.0f },
        new Cut { state = "Slash4", plane = 97, a0 = -70, a1 = 425, t0 = .12f, t1 = .32f, from = .13f, to = .31f, cancel = .36f, end = .64f, damage = 30, posture = 4.5f, reach = 2.3f, angle = 180, lunge = 1.2f, stop = .055f, shake = .05f, power = 1.1f },
        new Cut { state = "Slash5", plane = 2, a0 = -140, a1 = 36, t0 = .285f, t1 = .375f, from = .29f, to = .39f, cancel = .60f, end = .88f, damage = 52, posture = 10, reach = 2.4f, angle = 65, lunge = 1.8f, stop = .10f, shake = .13f, power = 1.6f },
    };
    const float Rhythm = .40f;   // 終わってからこの時間のうちに押せば、続きの段から出る

    /// <summary>いま何段目か(1〜5)</summary>
    public int Step { get; private set; }
    int next;
    float endedAt = -9;
    bool splashed;

    public override bool CanStart(in PlayerCommands c) => c.attack && Combat.Armed && Player.Motor.OnGround && Player.Anim.State != PlayerAnimation.Jump;

    public override void Enter()
    {
        if (Time.time - endedAt > Rhythm) next = 0;
        Go(next, next == 0 ? .05f : .08f);   // 構えへ戻ってから続ける段は、少し長めになじませる
    }

    void Go(int i, float fade)
    {
        Combat.UseAttack();
        Step = i + 1;
        next = (i + 1) % Cuts.Length;
        splashed = false;
        Swing(Cuts[i], fade);
    }

    public override bool Tick(float dt)
    {
        var c = Cuts[Step - 1];
        Strike(c, dt);
        if (Step == 5 && !splashed && time > .37f)
        {
            splashed = true;
            CombatFx.Slam(transform.position + transform.forward * 1.3f, transform.forward);
        }
        if (time >= c.cancel && Combat.AttackWaiting) Go(next, Mathf.Lerp(.04f, .08f, Mathf.InverseLerp(c.cancel, c.end, time)));   // 構えへ戻りかけているほど、長めになじませる
        return time < c.end;
    }

    public override void Exit(bool interrupted)
    {
        endedAt = Time.time;
        if (interrupted) next = 0;
        Step = 0;
    }

    // 刃が届いている間のほかは、いつでも瞬歩と防御へ移れる。振り終わってから押し続けていれば居合の溜めへ
    public override bool CanBeReplacedBy(PlayerAction n)
    {
        var c = Cuts[Step - 1];
        if (n is DodgeAction || n is GuardAction) return time < c.from * .8f || time > c.to;
        return n is IaiAction && time >= c.cancel;
    }
}
