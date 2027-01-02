using System;
using UnityEngine;

/// <summary>鏡転(F)。鏡影と自分の場所を一瞬で入れ替える。ほとんどの行動の途中からでも出せ、すぐ次の行動へ移れる</summary>
public class FlipAction : PlayerAction
{
    /// <summary>戦闘中の鏡転クールダウン(秒)</summary>
    public const float CombatCooldown = 1.5f;

    const float Length = .26f, Free = .06f, SafeTime = .38f;
    MirrorSelf mirror;
    float time, cooldownRemaining;

    public override int Face => 3;
    /// <summary>これまでに入れ替わった回数。相手が、入れ替わりを見て動きを変えるのに使う</summary>
    public int Uses { get; private set; }

    /// <summary>クールダウンが免除される状態か(非戦闘時、または鏡花解放中)</summary>
    public bool CooldownExempt => !Foe.AnyFighting || Player && Player.Combat && Player.Combat.KyoukaActive;
    /// <summary>戦闘中のクールダウン中か</summary>
    public bool OnCooldown => !CooldownExempt && cooldownRemaining > 0;
    /// <summary>クールダウンの残り秒数(非戦闘時や鏡花解放中は 0)</summary>
    public float CooldownRemaining => OnCooldown ? cooldownRemaining : 0;
    /// <summary>再使用までの充填割合(0 = 発動直後, 1 = 使用可能)</summary>
    public float CooldownFill => OnCooldown ? 1 - Mathf.Clamp01(cooldownRemaining / CombatCooldown) : 1;
    /// <summary>ジャスト回避や完全弾きでクールダウンが即時解除されたときに発火する</summary>
    public event Action CooldownCleared;

    protected override void Awake()
    {
        base.Awake();
        mirror = GetComponent<MirrorSelf>();
    }

    /// <summary>毎フレーム、PlayerCombat.Tick から呼ばれるクールダウン経過</summary>
    public void TickCooldown(float dt)
    {
        if (CooldownExempt) { cooldownRemaining = 0; return; }
        if (cooldownRemaining > 0) cooldownRemaining = Mathf.Max(0, cooldownRemaining - dt);
    }

    /// <summary>クールダウンを即時解除する(ジャスト回避・完全弾き・復帰など)</summary>
    public void ResetCooldown(bool notify = false)
    {
        bool had = cooldownRemaining > 0;
        cooldownRemaining = 0;
        if (notify && had) CooldownCleared?.Invoke();
    }

    /// <summary>いま押せば出るか。画面の案内も、同じ条件で出す</summary>
    public bool Ready => !OnCooldown && Player.Allows(this) && mirror.CanSwap(mirror.Latest);
    public override bool CanStart(in PlayerCommands c) => c.flip && Ready;
    public override bool Overrides(PlayerAction now) => !(now is HurtAction || now is DownAction || now is ExecuteAction || now is RendAction || now is OugiAction);

    public override void Enter()
    {
        time = 0;
        var combat = Player.Combat;
        combat.UseFlip();
        if (!mirror.Swap(mirror.Latest)) { time = Length; return; }
        Uses++;
        if (!CooldownExempt) cooldownRemaining = CombatCooldown;
        Player.Motor.Settle();
        bool battle = combat.Armed || Foe.AnyFighting;
        if (battle && !combat.Armed) combat.Draw(false);
        combat.Protect(SafeTime);
        if (battle) combat.Worry();
        if (battle && combat.Foe && combat.Foe.Lockable)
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
