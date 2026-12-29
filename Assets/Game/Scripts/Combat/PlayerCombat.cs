using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// つぐみの剣戟のまとめ役。刀を抜いているか、体力、ロックオン、攻撃を受けたときの判定を持つ。
/// 斬る・避ける・受けるの中身は、それぞれの PlayerAction が受け持つ。
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("弾きの受付 (押してから当たるまでの秒)")] public float parryWindow = .20f;
    public float perfectWindow = .08f;
    [Header("防御で受けたときに通る割合")] public float guardChip = .2f;

    const float AttackBuffer = .22f, StepBuffer = .15f, ArtBuffer = .25f, CounterTime = 1.0f, CalmTime = 4;
    /// <summary>奥義に要る桜の紋の数</summary>
    public const int CrestMost = 5;

    public Health Health { get; private set; }
    public Sword Sword { get; private set; }
    /// <summary>鏡影と、その元になる直前の攻撃</summary>
    public MirrorSelf Mirror { get; private set; }
    /// <summary>たまった桜の紋(0〜5)。斬る・弾く・見切るとたまる</summary>
    public float Crest { get; private set; }
    /// <summary>いま向き合っている相手。ロックオン中は固定し、そうでなければ近さと向きで選び直す</summary>
    public Foe Foe { get; set; }
    public bool Armed => player.Anim.Armed;
    /// <summary>刀を持っているか。第一章で父の刀を見つけるまでは持たず、見た目からも消える</summary>
    public bool HasSword
    {
        get => hasSword;
        set
        {
            hasSword = value;
            if (!value && Armed) Sheathe(false);
            foreach (var s in new[] { Sword.hand, Sword.saya }) foreach (var r in s.GetComponentsInChildren<Renderer>(true)) r.enabled = value;
        }
    }
    bool hasSword = true;
    /// <summary>ロックオン中か</summary>
    public bool Locked { get; private set; }
    /// <summary>攻撃ボタンを押し続けている時間</summary>
    public float HeldTime { get; private set; }
    /// <summary>完全弾き・見切りの直後で、専用の反撃を出せるか</summary>
    public bool CounterReady => clock < counterUntil;
    /// <summary>瞬歩の向き(カメラから見た入力。0 なら後ろへ下がる)</summary>
    public Vector3 StepDirection { get; private set; }
    public bool Moving { get; private set; }
    public bool HoldingDash { get; private set; }
    /// <summary>戦いから離れて落ち着いているか(自動で納刀する)</summary>
    public bool Calm => clock > calmAt && !Foe.AnyFighting;
    /// <summary>鏡花解放中か(未実装の将来拡張用。true のあいだ鏡転クールダウンを無効化する)</summary>
    public bool KyoukaActive { get; set; }
    /// <summary>加護による補正(既定は等倍・加算0)</summary>
    public float DamageScale { get; private set; } = 1;
    public float PostureScale { get; private set; } = 1;
    public float StartCrest { get; private set; }
    public float CrestGainScale { get; private set; } = 1;
    public float ParryBonus { get; private set; }
    public float HealBonus { get; private set; }
    /// <summary>敵の攻撃を受けた・しのいだ結果を通知する(被弾数や戦績の集計用)</summary>
    public event Action<HitResult> Received;
    /// <summary>見切った</summary>
    public event Action Evaded;

    PlayerController player;
    FlipAction flip;
    DodgeAction dodge;
    GuardAction guard;
    HurtAction hurt;
    DownAction down;
    float clock, attackAt = -9, stepAt = -9, guardAt = -9, flipAt = -9, finishAt = -9, ultimateAt = -9, counterUntil = -9, safeUntil = -9, calmAt;
    bool relock;
    readonly HashSet<Foe> seen = new HashSet<Foe>();   // ロックオンの切り替えで、もう回った相手

    void Awake()
    {
        player = GetComponent<PlayerController>();
        Health = GetComponent<Health>();
        Sword = GetComponent<Sword>();
        Mirror = GetComponent<MirrorSelf>();
        flip = GetComponent<FlipAction>();
        dodge = GetComponent<DodgeAction>();
        guard = GetComponent<GuardAction>();
        hurt = GetComponent<HurtAction>();
        down = GetComponent<DownAction>();
    }

    /// <summary>毎フレーム、行動より先に呼ばれる。押した瞬間の入力を少しだけ覚えておき、早押しを取りこぼさない</summary>
    public void Tick(float dt, ref PlayerCommands c)
    {
        clock += dt;
        Mirror.Tick(dt);
        if (flip) flip.TickCooldown(dt);
        if (c.attack) attackAt = clock;
        if (c.step) stepAt = clock;
        if (c.guard) guardAt = clock;
        if (c.anchor)
        {
            Mirror.Anchor();
            UseFlip();
        }
        else if (c.flip && Mirror.Latest) flipAt = clock;
        if (c.finish) finishAt = clock;
        if (c.ultimate) ultimateAt = clock;
        if (c.attack || c.guardHeld) calmAt = clock + CalmTime;
        HeldTime = c.attackHeld ? HeldTime + dt : 0;
        c.attack = clock - attackAt < AttackBuffer;
        c.step = clock - stepAt < StepBuffer;
        c.flip = clock - flipAt < ArtBuffer;
        c.finish = clock - finishAt < ArtBuffer;
        c.ultimate = clock - ultimateAt < ArtBuffer;
        Moving = c.move.sqrMagnitude > .02f;
        HoldingDash = c.dash;
        StepDirection = Moving ? Quaternion.Euler(0, player.View.Heading, 0) * new Vector3(c.move.x, 0, c.move.y).normalized : Vector3.zero;

        if (c.lockOn) NextLock();
        if (Locked && !(Foe && Foe.Lockable))
        {
            Locked = false;
            relock = Foe && Foe.Fighting;   // 水の中へ消えた相手は、また現れたら追う
            var next = relock ? null : Foe.Nearest(transform.position, 20, f => f.Lockable);
            if (next) { Foe = next; Locked = true; seen.Clear(); seen.Add(next); }   // 倒したら、次の相手へ
        }
        if (relock && !(Foe && Foe.Fighting)) relock = false;
        if (relock && Foe.Lockable) { Locked = true; relock = false; }
        if (!Locked && !relock) Pick();
        player.View.Target = Locked ? Foe.LockPoint : (Vector3?)null;
    }

    public void LockOn()
    {
        if (!(Foe && Foe.Lockable)) Pick();
        Locked = Foe && Foe.Lockable;
        seen.Clear();
        if (Locked) seen.Add(Foe);
    }

    // ロックオンのボタン: 押すたびに次の相手へ移り、ひと回りすると外れる
    void NextLock()
    {
        if (!Locked) { Pick(); LockOn(); return; }
        var next = Foe.Nearest(transform.position, 20, f => f.Lockable && !seen.Contains(f));
        if (!next) { Locked = false; return; }
        Foe = next;
        seen.Add(next);
    }

    // 進もうとしている(または向いている)方の、近い相手を選ぶ。いまの相手を少しひいきして、目移りを防ぐ
    void Pick()
    {
        var way = StepDirection == Vector3.zero ? transform.forward : StepDirection;
        Foe best = null;
        float least = 99;
        foreach (var f in Foe.All)
        {
            if (!f.Lockable) continue;
            float score = f.Distance(transform.position) + Vector3.Angle(way, Flat(f.transform.position - transform.position)) * .035f - (f == Foe ? 1 : 0);
            if (score >= least) continue;
            least = score;
            best = f;
        }
        if (best) Foe = best;
    }
    /// <summary>まだ使っていない攻撃・瞬歩の入力があるか</summary>
    public bool AttackWaiting => clock - attackAt < AttackBuffer;
    public bool StepWaiting => clock - stepAt < StepBuffer;
    public void UseAttack() => attackAt = -9;
    public void UseStep() => stepAt = -9;
    public void UseCounter() => counterUntil = -9;
    public void UseFlip() => flipAt = -9;
    public void UseFinish() => finishAt = -9;
    public void UseUltimate() { ultimateAt = -9; Crest = 0; }
    public void Gain(float amount) => Crest = Mathf.Min(CrestMost, Crest + amount * CrestGainScale);
    public void ApplyStats(in PlayerStats stats)
    {
        DamageScale = stats.damageScale;
        PostureScale = stats.postureScale;
        StartCrest = stats.startCrest;
        CrestGainScale = stats.crestGainScale;
        ParryBonus = stats.parryBonus;
        HealBonus = stats.healBonus;
    }
    /// <summary>戦いの始まりに、加護で決まった初期の桜の紋を灯す</summary>
    public void PrepareFight()
    {
        if (StartCrest > 0 && Crest < StartCrest) Crest = StartCrest;
    }
    /// <summary>つぐみの時間。見せ場で止まっている間は進まない</summary>
    public float Clock => clock;
    public float Since(float at) => clock - at;
    public void Remember(in Cut c) => Mirror.Remember(c);
    /// <summary>この秒数のあいだ、攻撃を受けない</summary>
    public void Protect(float seconds) => safeUntil = Mathf.Max(safeUntil, clock + seconds);
    public void Worry() => calmAt = clock + CalmTime;

    // ---- 刀 ----
    public void Draw(bool sound = true)
    {
        if (Armed || !hasSword) return;
        player.Anim.Armed = true;
        Sword.ToHand();
        Worry();
        if (sound) CombatSound.Play("draw", .8f);
    }

    public void Sheathe(bool sound)
    {
        player.Anim.Armed = false;
        Sword.ToSaya();
        if (sound) CombatSound.Play("sheathe", .8f);
    }

    /// <summary>斬る相手の方を向くための向き。近くに相手がいなければ入力か体の向き</summary>
    public Vector3 AimDirection(float range)
    {
        if (Foe && Foe.Lockable)
        {
            var d = Foe.Closest(transform.position) - transform.position;
            d.y = 0;
            bool facing = Vector3.Angle(StepDirection == Vector3.zero ? transform.forward : StepDirection, d) < 80;
            if (d.magnitude < range && (Locked || facing)) return (Locked ? Vector3.Lerp(d.normalized, Flat(Foe.LockPoint - transform.position), .35f) : d).normalized;
        }
        return StepDirection == Vector3.zero ? transform.forward : StepDirection;
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }

    /// <summary>踏み込む距離。相手の体の手前で止まる</summary>
    public float Lunge(float want, float gap)
    {
        if (!Foe || !Foe.Lockable) return want;
        var d = Foe.Closest(transform.position) - transform.position;
        d.y = 0;
        if (Vector3.Angle(transform.forward, d) > 60) return want;
        return Mathf.Clamp(d.magnitude - gap, 0, want);
    }

    // ---- 受ける ----
    /// <summary>敵の攻撃が当たる瞬間に呼ばれ、どうしのいだかを返す</summary>
    public HitResult Receive(in Damage d)
    {
        var r = ReceiveCore(d);
        if (r != HitResult.None) Received?.Invoke(r);
        return r;
    }

    HitResult ReceiveCore(in Damage d)
    {
        if (Health.Dead || clock < safeUntil) return HitResult.None;
        Worry();
        var from = d.source ? d.source.transform.position : d.point;
        if (player.Action == dodge && dodge.Safe)
        {
            if (dodge.TakeJust()) Evade();
            return HitResult.Dodged;
        }
        bool facing = !d.sneak || Vector3.Angle(transform.forward, Flat(from - transform.position)) < 75;   // 水から飛び出す攻撃は、そちらを向いていないと防げない
        if (player.Action == guard && !d.unblockable && facing)
        {
            float since = clock - guardAt;
            if (since <= parryWindow + ParryBonus)
            {
                bool perfect = since <= perfectWindow + ParryBonus * .5f;
                Parry(d, perfect);
                return perfect ? HitResult.Perfect : HitResult.Parried;
            }
            guard.Take();
            CombatFx.Sparks(Sword.Middle, -d.direction, 10, .7f);
            CombatSound.Play("guard", .7f);
            CombatTime.Stop(.03f);
            player.View.Shake(.05f);
            Hurt(d, d.amount * guardChip);
            if (Health.Dead) player.Do(down);
            return HitResult.Guarded;
        }
        Hurt(d, d.amount);
        CombatFx.Hit(d.point, d.direction, false);
        CombatSound.Play("hurt", .9f);
        CombatTime.Stop(.07f);
        player.View.Shake(.16f);
        safeUntil = clock + .9f;
        if (Health.Dead) player.Do(down);
        else { hurt.Away = d.direction; player.Do(hurt); }
        return HitResult.Hit;
    }

    /// <summary>攻撃がすぐそばを通った: 瞬歩でかわした直後なら見切りになる</summary>
    public bool Graze()
    {
        if (Health.Dead || player.Action != dodge || !dodge.TakeJust()) return false;
        Evade();
        return true;
    }

    void Hurt(Damage d, float amount)
    {
        d.amount = amount;
        Health.TakeDamage(d);
    }

    void Parry(in Damage d, bool perfect)
    {
        guard.Deflect(perfect);
        Gain(perfect ? 1 : .5f);
        guardAt = -9;   // 1回押して弾けるのは1回。続けて弾くには押し直す
        CombatFx.Sparks(Sword.Middle, -d.direction, perfect ? 60 : 26, perfect ? 1.5f : 1);
        CombatSound.Play(perfect ? "perfect" : "parry", 1);
        CombatTime.Stop(perfect ? .10f : .05f);
        player.View.Shake(perfect ? .14f : .07f);
        if (!perfect) return;
        if (flip) flip.ResetCooldown(true);
        CombatFx.Petals(Sword.Middle, -d.direction, 46, 5);
        CombatFx.Flash(Sword.Middle, 2.4f);
        counterUntil = clock + CounterTime;
        Health.Heal(8 + HealBonus);   // うまくしのぐほど立て直せる
        CombatHud.Say(CombatHud.Word.Perfect);
    }

    void Evade()
    {
        Evaded?.Invoke();
        if (flip) flip.ResetCooldown(true);
        CombatTime.Slow(1.1f, .22f);
        Gain(1);
        if (Mirror.ReplayUnlocked) Mirror.Leave(dodge.From, transform.rotation);
        CombatFx.Petals(transform.position + Vector3.up, -transform.forward, 70, 4);
        CombatSound.Play("evade", .9f);
        counterUntil = clock + CounterTime + .3f;
        Health.Heal(8 + HealBonus);
        CombatHud.Say(CombatHud.Word.Evade);
    }

    /// <summary>倒れたところから、もう一度立つ</summary>
    public void Revive()
    {
        Health.Restore();
        player.CancelAction();
        player.Anim.Play(PlayerAnimation.Locomotion, .05f);
        attackAt = stepAt = guardAt = flipAt = finishAt = ultimateAt = counterUntil = -9;
        Crest = StartCrest;
        relock = false;
        Mirror.Clear(true);
        if (flip) flip.ResetCooldown(false);
        safeUntil = clock + 1;
        CombatTime.Clear();
    }
}
