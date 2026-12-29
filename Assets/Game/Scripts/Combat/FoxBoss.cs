using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 白面の妖狐。間合いを見て、前足の薙ぎ払い(弾く)・突進(瞬歩でかわす)・狐火(斬るか弾いて返す)を使い分ける。
/// 体力と別に霊障(体勢)を持ち、0 になるとしばらく崩れて動けない。第二形態と断妖は FoxBoss.Second.cs。
/// </summary>
public partial class FoxBoss : Foe
{
    public enum Act { Rest, Rouse, Stalk, Sweep, Charge, Fire, Hop, Recoil, Broken, Beaten, Unmask, Sink, Lurk, Pounce, Emerge }

    [Header("強さ")] public float maxHealth = 3000, maxPosture = 100;
    public float sweepDamage = 15, chargeDamage = 26, fireDamage = 9, brokenBonus = 1.6f;
    [Header("戦う場所")] public Vector3 arena = new Vector3(3, 0, 0);
    public float arenaRadius = 10.5f;
    public PlayerController player;
    public SkinnedMeshRenderer skin;
    public FoxFire firePrefab;

    const float Ground = -.09f, SweepStrike = .62f, SweepEnd = .82f, ChargeStart = 1.05f, ChargeSpeed = 24, FireStart = .85f, FireGap = .30f, BrokenTime = 5.2f, HopTime = .78f;
    const float ReadyWait = 2.6f;   // やり直しで、画面が明けてから最初の技まで1.5秒ほど空ける
    const int FireCount = 5;
    int Fires => Second ? FireCount + 2 : FireCount;

    public float Health { get; private set; }
    public float Posture { get; private set; }
    public Act Now { get; private set; } = Act.Rest;
    public override bool Fighting => Now != Act.Rest && Now != Act.Beaten && Now != Act.Emerge;
    public override bool Lockable => Fighting && !Untouchable;
    public override bool Broken => Now == Act.Broken;
    /// <summary>防げない攻撃の予兆が出ているか(赤い印)</summary>
    public override bool Danger => Now == Act.Charge && time < ChargeStart;
    public override float ActTime => time;
    public override string Doing => Now.ToString();
    public event Action Defeated, Struck;
    /// <summary>自動テスト用: 次に出す技を決める。null なら自分で選ぶ</summary>
    public Act? Order { get; set; }
    public bool Passive { get; set; }

    FoxRig rig;
    Vector3 home, velocity, hopFrom, hopTo, chargeDir, pawBefore;
    Quaternion homeRotation;
    float time, clock, think, yawSpeed, flash, calmPosture, chargeLeft, roll;
    int side, sweeps, fired, sinceHop;
    bool entering, again, struck, glinted, landed;
    Act last;
    MaterialPropertyBlock block;
    float[] emit;

    Vector3 Forward => -transform.forward;   // モデルの顔は -Z を向いている
    public override Vector3 LockPoint => rig.Head.position + Vector3.down * .35f;

    void Awake()
    {
        rig = GetComponent<FoxRig>();
        home = transform.position;
        homeRotation = transform.rotation;
        Health = maxHealth;
        Posture = maxPosture;
        block = new MaterialPropertyBlock();
        var m = skin.sharedMaterials;
        emit = new float[m.Length];
        for (int i = 0; i < m.Length; i++) emit[i] = m[i].HasProperty("_Emit") ? m[i].GetFloat("_Emit") : 0;
        WakeSecond();
        Physics.IgnoreLayerCollision(player.gameObject.layer, gameObject.layer, true);   // 動く体に押される処理は PushPlayer で行う
    }

    // ---- 外からの操作 ----
    /// <summary>戦いを始める: 吠えてから、つぐみの前へ跳ぶ</summary>
    public void Rouse()
    {
        if (Fighting) return;
        Health = maxHealth;
        Posture = maxPosture;
        sweeps = sinceHop = 0;
        Mend();
        entering = true;
        Go(Act.Rouse);
        CombatSound.Play("roar", 1);
    }

    /// <summary>元の場所へ戻して眠らせる</summary>
    public void Settle()
    {
        if (vanished) Show(true);
        transform.SetPositionAndRotation(home, homeRotation);
        velocity = Vector3.zero;
        yawSpeed = 0;
        Mend();
        Health = maxHealth;
        Posture = maxPosture;
        Go(Act.Rest);
        FoxFire.ClearAll();
    }

    /// <summary>やり直し: 広場でにらみ合うところから始める</summary>
    public void Ready(Vector3 at)
    {
        Settle();
        transform.position = new Vector3(at.x, Ground, at.z);
        Turn(ToPlayer(), 999);
        Go(Act.Stalk);
        think = ReadyWait;
    }

    /// <summary>体力がこれより減らない(刀を弾く場面まで)</summary>
    public float Floor { get; set; }
    /// <summary>光になって消えていく途中か、消えたあとか</summary>
    public bool Fading => leaving || vanished;

    /// <summary>戦いの途中で、その場に立ったまま話を始める</summary>
    public void Halt()
    {
        FoxFire.ClearAll();
        velocity = Vector3.zero;
        Go(Act.Stalk);
    }
    /// <summary>話のあと、また動き出す</summary>
    public void Resume() => think = 1.8f;

    // ---- 当たり ----
    /// <summary>体の表面でいちばん近いところ(高さは無視)</summary>
    public override Vector3 Closest(Vector3 from)
    {
        Vector3 a = transform.TransformPoint(0, 0, 2.2f), b = transform.TransformPoint(0, 0, -3.5f);
        a.y = b.y = from.y;
        var ab = b - a;
        float u = Mathf.Clamp01(Vector3.Dot(from - a, ab) / ab.sqrMagnitude);
        var c = a + ab * u;
        var d = from - c;
        return d.magnitude < Girth(u) ? from : c + d.normalized * Girth(u);
    }
    static float Girth(float u) => Mathf.Lerp(1.35f, .85f, Mathf.InverseLerp(.6f, 1, u));

    public override bool TakeDamage(in Damage d)
    {
        if (!Lockable || held || player.Combat.Health.Dead) return false;   // 断妖を受けている間と、つぐみが倒れたあとは、ほかの攻撃で決着しない
        bool broken = Broken;
        Health = Mathf.Max(Floor, Health - d.amount * (broken ? brokenBonus : 1));
        flash = 1;
        Struck?.Invoke();
        if (!Second && Health <= maxHealth / 2)
        {
            Health = maxHealth / 2;   // どんなに強い一撃でも、必ず第二形態を通る
            Unmask();
            return true;
        }
        if (Health <= 0) { Fall(); return true; }
        if (!broken) Weaken(d.posture);
        return true;
    }

    void Weaken(float amount)
    {
        Posture = Mathf.Max(0, Posture - amount);
        calmPosture = clock + 3;
        if (Posture > 0) return;
        Go(Act.Broken);
        CombatFx.Petals(LockPoint, Vector3.up, 90, 6);
        CombatFx.Flash(LockPoint, 4);
        CombatSound.Play("break", 1);
        CombatSound.Play("whine", .8f);
        CombatTime.Stop(.12f);
        player.View.Shake(.2f);
        CombatHud.Say(CombatHud.Word.Break);
        player.Combat.Health.Heal(15);
    }

    void Fall()
    {
        Go(Act.Beaten);
        FoxFire.ClearAll();
        CombatTime.Stop(.12f);
        CombatTime.Slow(1.6f, .3f);
        SakuraWorld.I.Darken(0);
        CombatFx.Petals(LockPoint, Vector3.up, 160, 7);
        CombatSound.Play("whine", 1);
        player.View.Shake(.25f);
        Defeated?.Invoke();
    }

    /// <summary>弾かれた: 霊障が削れ、完全弾きなら大きくのけぞる</summary>
    public override void Deflected(bool perfect, Vector3 from)
    {
        if (!Lockable || Broken) return;
        Weaken(perfect ? 26 : 13);
        if (!perfect || Broken) return;
        Go(Act.Recoil);
    }

    // ---- 毎フレーム ----
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f) * CombatTime.World * (Second ? haste : 1);
        clock += dt;
        time += dt;
        if (Fighting && !Broken && clock > calmPosture) Posture = Mathf.Min(maxPosture, Posture + 4 * dt);
        if (dt > 0)
        {
            rig.bodyOffset = rig.bodyTilt = rig.spineTilt = rig.neckTilt = Vector3.zero;
            rig.tailLift = 0;
            rig.response = 9;
            rig.Gallop = false;
            rig.Tuck = 0;
            yawSpeed = 0;
            var want = Vector3.zero;
            switch (Now)
            {
                case Act.Rest: break;
                case Act.Rouse: DoRouse(dt); break;
                case Act.Stalk: want = DoStalk(dt); break;
                case Act.Sweep: want = DoSweep(dt); break;
                case Act.Charge: want = DoCharge(dt); break;
                case Act.Fire: DoFire(dt); break;
                case Act.Hop: DoHop(dt); break;
                case Act.Recoil: want = DoRecoil(dt); break;
                case Act.Broken: DoBroken(); break;
                case Act.Beaten: DoBeaten(); break;
                case Act.Unmask: DoUnmask(dt); break;
                case Act.Sink: want = DoSink(dt); break;
                case Act.Lurk: want = DoLurk(dt); break;
                case Act.Pounce: want = DoPounce(dt); break;
                case Act.Emerge: DoEmerge(); break;
            }
            velocity = Now == Act.Hop || Now == Act.Pounce ? Vector3.zero : Vector3.Lerp(velocity, want, 1 - Mathf.Exp(-(Now == Act.Charge ? 14 : 5) * dt));
            if (Now != Act.Rest && Now != Act.Emerge && Now != Act.Hop && Now != Act.Rouse && Now != Act.Sink && Now != Act.Pounce) Travel(dt);
            rig.Velocity = transform.InverseTransformDirection(velocity);
            rig.Turn = yawSpeed;
        }
        PushPlayer(dt);
        Glow();
        Burn();
    }

    void LateUpdate() => rig.Pose(Mathf.Min(Time.deltaTime, .05f) * CombatTime.World);

    void Travel(float dt)
    {
        var p = transform.position + velocity * dt;
        var off = p - arena;
        off.y = 0;
        if (off.magnitude > arenaRadius) p = arena + off.normalized * arenaRadius;
        if (Now != Act.Lurk) p.y = Mathf.MoveTowards(p.y, Ground, 16 * dt);   // 跳んでいる途中で崩れたら、落ちる
        transform.position = p;
    }

    void Go(Act a)
    {
        if (a != Act.Stalk) last = a;
        Now = a;
        time = 0;
        struck = glinted = landed = false;
        fired = 0;
        if (a == Act.Broken) executed = false;
        if (a == Act.Stalk) think = Random.Range(.3f, .9f);
        if (a == Act.Charge) CombatSound.Play("growl", .9f);
        if (a == Act.Fire) CombatSound.Play("gather", .8f);
    }

    Vector3 ToPlayer()
    {
        var d = player.transform.position - transform.position;
        d.y = 0;
        return d;
    }

    void Turn(Vector3 to, float degrees)
    {
        if (to.sqrMagnitude < .01f) return;
        float want = Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg, before = transform.eulerAngles.y, now = Mathf.MoveTowardsAngle(before, want, degrees);
        transform.rotation = Quaternion.Euler(0, now, 0);
        yawSpeed = degrees > 900 ? 0 : Mathf.DeltaAngle(before, now) / Mathf.Max(.001f, Mathf.Min(Time.deltaTime, .05f) * CombatTime.World);
    }

    static float S(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }

    void DoRouse(float dt)
    {
        Turn(ToPlayer(), 80 * dt);
        float r = S(.1f, .45f, time) * (1 - S(1.1f, 1.4f, time));
        rig.bodyTilt = new Vector3(9 * r, 0, 0);
        rig.neckTilt = new Vector3(26 * r, 0, Mathf.Sin(time * 34) * 3 * r);
        rig.tailLift = r;
        if (time < 1.4f) return;
        // つぐみから離れた広場の側へ跳ぶ
        var p = player.transform.position;
        var d = arena - p;
        d.y = 0;
        HopTo(p + (d.magnitude < 2 ? transform.forward : d.normalized) * 8.5f);
    }

    Vector3 DoStalk(float dt)
    {
        var d = ToPlayer();
        float far = d.magnitude, angle = Vector3.Angle(Forward, d);
        Turn(d, 105 * dt);
        rig.bodyOffset = new Vector3(0, -.18f, 0);
        if (Hushed) return Vector3.zero;
        think -= dt;
        if (think <= 0 && !Passive && player.Combat && !player.Combat.Health.Dead && (angle < 40 || Order.HasValue)) Choose(far);
        else if (think <= 0 && !Passive && angle > 95 && sinceHop > 0) HopAway();
        // 間合い 7m を保ちながら、横へ回り込む
        float drift = Mathf.Sin(clock * .5f) > 0 ? 1 : -1;
        return d.normalized * Mathf.Clamp((far - 7) * 1.3f, -2.4f, 3.4f) + Vector3.Cross(Vector3.up, d.normalized) * (1.3f * drift);
    }

    void Choose(float far)
    {
        sinceHop++;
        sinceDive++;
        Act next;
        if (Order.HasValue) { next = Order.Value; Order = null; }
        else
        {
            float s = far < 8.2f ? 3.4f : .5f, c = far > 6 ? 2.8f : 1.7f, f = far > 7 ? 2.8f : 1.5f, h = far < 5.5f || sinceHop > 4 ? 1.8f : 0;
            if (last == Act.Sweep) s *= .55f;
            if (last == Act.Charge) c = 0;
            if (last == Act.Fire) f = 0;
            if (last == Act.Hop) h = 0;
            float r = Random.value * (s + c + f + h);
            if (Second && sinceDive > 4) { Dive(); return; }
            next = r < s ? Act.Sweep : r < s + c ? Act.Charge : r < s + c + f ? Act.Fire : Act.Hop;
        }
        if (next == Act.Hop) { HopAway(); return; }
        if (next == Act.Sink) { Dive(); return; }
        if (next == Act.Sweep)
        {
            side = transform.InverseTransformPoint(player.transform.position).x > 0 ? 1 : -1;
            sweeps = Random.value < .35f ? 1 : Random.value < .6f ? 2 : 3;
        }
        Go(next);
    }

    // 前足の薙ぎ払い: 振りかぶって外から内へ。1〜3回続ける
    Vector3 DoSweep(float dt)
    {
        int leg = side > 0 ? 0 : 1;
        var d = ToPlayer();
        float up = S(0, .40f, time), swing = S(SweepStrike, SweepEnd, time), back = S(SweepEnd + .14f, SweepEnd + .42f, time);
        if (time < SweepStrike) Turn(d, 150 * dt);
        rig.response = time < SweepStrike ? 9 : 20;
        rig.bodyOffset = new Vector3(-side * .30f * up, Mathf.Lerp(-.05f, -.45f, swing), Mathf.Lerp(.35f * up, -.75f, swing)) * (1 - back);
        rig.bodyTilt = new Vector3(Mathf.Lerp(7 * up, -5, swing), Mathf.Lerp(side * 9 * up, -side * 15, swing), side * 5 * up * (1 - swing)) * (1 - back);
        rig.neckTilt = new Vector3(6 * up * (1 - swing), 0, 0);
        if (back < .7f)
        {
            // 肩を中心にした弧
            float a = Mathf.Lerp(86, -52, swing) * Mathf.Deg2Rad, r = Mathf.Lerp(2.5f, 3.75f, Mathf.Sin(swing * Mathf.PI)), h = Mathf.Lerp(2.35f, .75f, S(0, .55f, swing)) + .25f * swing;
            var paw = new Vector3(side * .5f + side * Mathf.Sin(a) * r, h, -1.5f - Mathf.Cos(a) * r);
            rig.Reach(leg, Vector3.Lerp(new Vector3(side * 1.46f, .9f, -2.4f), paw, up));
        }
        if (!glinted && time > SweepStrike - .20f)
        {
            glinted = true;
            CombatFx.Glint(rig.Paw(leg), false);
            CombatSound.Play("glint", .35f);
        }
        var now = rig.Paw(leg);
        if (time > SweepStrike - .02f && !landed) { landed = true; CombatSound.Play("claw", .8f); }
        if (time > SweepStrike + .05f && time < SweepEnd + .02f)
        {
            CombatFx.Claw(pawBefore, now);
            if (!struck && Touch(pawBefore, now, 1.05f)) Hit(sweepDamage, false, now, Quaternion.Euler(0, -side * 55, 0) * Forward);
            else if (!struck && Touch(pawBefore, now, 1.7f) && player.Combat && player.Combat.Graze()) struck = true;
        }
        pawBefore = now;
        if (time > SweepEnd + (sweeps > 1 ? .20f : .62f) && Now == Act.Sweep)
        {
            if (--sweeps > 0 && d.magnitude < 9.5f) { side = -side; int n = sweeps; Go(Act.Sweep); time = .14f; sweeps = n; }
            else Go(Act.Stalk);
        }
        // 届かない分だけ踏み込む
        return time > SweepStrike - .14f && time < SweepEnd ? Forward * Mathf.Clamp((d.magnitude - 4.5f) * 5.5f, 0, 13) : Vector3.zero;
    }

    // 突進: 沈んで力をため、まっすぐ駆け抜ける。防御できない
    Vector3 DoCharge(float dt)
    {
        var d = ToPlayer();
        if (time < ChargeStart)
        {
            float c = S(0, .5f, time);
            if (time < ChargeStart - .14f) Turn(d, 170 * dt);
            rig.bodyOffset = new Vector3(0, -.62f * c, .75f * c);
            rig.bodyTilt = new Vector3(-7 * c, 0, Mathf.Sin(time * 40) * .7f * c);
            rig.neckTilt = new Vector3(8 * c, 0, 0);
            rig.tailLift = .8f * c;
            if (!glinted && time > .12f) { glinted = true; CombatFx.Glint(LockPoint, true); CombatSound.Play("danger", .8f); }
            chargeDir = Forward;
            chargeLeft = Mathf.Min(d.magnitude + 6.5f, 19);
            return Vector3.zero;
        }
        if (chargeLeft > 0)
        {
            if (!landed) { landed = true; CombatSound.Play("dash", 1); }
            rig.Gallop = true;
            rig.bodyOffset = new Vector3(0, -.25f, 0);
            rig.neckTilt = new Vector3(4, 0, 0);
            chargeLeft -= velocity.magnitude * dt;
            CombatFx.Wake(transform.position + Forward * 1.5f, chargeDir);
            var off = transform.position + chargeDir - arena;
            off.y = 0;
            if (off.magnitude > arenaRadius - .2f && Vector3.Dot(off, chargeDir) > 0) chargeLeft = 0;
            if (chargeLeft <= 0) time = 50;
            Vector3 nose = transform.position + Forward * 4.4f + Vector3.up, mid = transform.position + Forward * .8f + Vector3.up;
            if (!struck && Touch(nose, mid, 1.45f)) Hit(chargeDamage, true, player.transform.position + Vector3.up, chargeDir);
            else if (!struck && Touch(nose, mid, 3.0f) && player.Combat && player.Combat.Graze()) struck = true;   // 紙一重のすれ違いも見切り
            return chargeDir * ChargeSpeed;
        }
        float s = S(50, 50.35f, time) * (1 - S(50.6f, 51, time));
        rig.bodyOffset = new Vector3(0, -.45f * s, -.3f * s);
        if (time > 50.35f) Turn(d, 130 * dt);
        if (time > 51.0f)
        {
            // 第二形態は、振り返ってもう一度来ることがある
            bool twice = Second && !again && Random.value < .5f;
            again = twice;
            Go(twice ? Act.Charge : Act.Stalk);
        }
        return Vector3.zero;
    }

    // 狐火: 尾を扇のように立て、5つの火を順に放つ
    void DoFire(float dt)
    {
        Turn(ToPlayer(), 90 * dt);
        float end = FireStart + FireGap * (Fires - 1), r = S(0, .6f, time) * (1 - S(end + .2f, end + .6f, time));
        rig.bodyOffset = new Vector3(0, .05f * r, .35f * r);
        rig.bodyTilt = new Vector3(8 * r, 0, 0);
        rig.neckTilt = new Vector3(14 * r, 0, 0);
        rig.tailLift = r;
        while (fired < Fires && time > FireStart + FireGap * fired - .55f)
        {
            float a = (fired - (Fires - 1) / 2f) / (Fires / 2);
            var f = Instantiate(firePrefab);
            f.gameObject.SetActive(true);
            f.Launch(this, player, transform, new Vector3(a * 2.6f, 5.4f - Mathf.Abs(a) * .9f, .6f), .55f, fireDamage);
            fired++;
        }
        if (time > end + .75f) Go(Act.Stalk);
    }

    void HopAway()
    {
        sinceHop = 0;
        var p = player.transform.position;
        var d = arena - p;
        d.y = 0;
        if (d.magnitude < 3) d = -ToPlayer();
        HopTo(p + d.normalized * 9);
    }

    void HopTo(Vector3 to)
    {
        var off = to - arena;
        off.y = 0;
        if (off.magnitude > arenaRadius - 1) to = arena + off.normalized * (arenaRadius - 1);
        hopFrom = transform.position;
        hopTo = new Vector3(to.x, Ground, to.z);
        Go(Act.Hop);
        CombatSound.Play("leap", .7f);
    }

    void DoHop(float dt)
    {
        const float crouch = .22f;
        float u = Mathf.Clamp01((time - crouch) / HopTime), far = (hopTo - hopFrom).magnitude;
        if (u < 1)
        {
            transform.position = Vector3.Lerp(hopFrom, hopTo, u) + Vector3.up * (4 * u * (1 - u) * Mathf.Clamp(far * .24f, 1.2f, 4.2f));
            Turn(ToPlayer(), 260 * dt);
            float air = Mathf.Sin(u * Mathf.PI);
            rig.Tuck = Mathf.Clamp01(air * 1.6f);
            rig.bodyOffset = new Vector3(0, time < crouch ? -.7f : .1f, 0);
            rig.bodyTilt = new Vector3(Mathf.Lerp(16, -14, u) * air, 0, 0);
            return;
        }
        if (!landed)
        {
            landed = true;
            transform.position = hopTo;
            CombatFx.Slam(hopTo + Forward, Forward);
            CombatSound.Play("land", .9f);
            player.View.Shake(.10f);
        }
        rig.response = 16;
        rig.bodyOffset = new Vector3(0, -.8f * (1 - S(crouch + HopTime + .05f, crouch + HopTime + .4f, time)), 0);
        if (time < crouch + HopTime + .45f) return;
        Go(Act.Stalk);
        if (entering) think = 2.2f;   // 登場した直後は、相手が構えるのを待つ
        entering = false;
    }

    Vector3 DoRecoil(float dt)
    {
        float r = S(0, .10f, time) * (1 - S(.75f, 1.15f, time));
        rig.response = 18;
        rig.bodyOffset = new Vector3(side * .25f, .28f, .85f) * r;
        rig.bodyTilt = new Vector3(17, side * 12, 0) * r;
        rig.neckTilt = new Vector3(24, side * 14, 0) * r;
        if (time < .8f) rig.Reach(side > 0 ? 0 : 1, new Vector3(side * 2.2f, 2.9f, -2.6f));
        if (time > 1.25f) Go(Act.Stalk);
        return time < .25f ? -Forward * 5 : Vector3.zero;
    }

    void DoBroken()
    {
        if (held) time = Mathf.Min(time, BrokenTime - .6f);
        float r = S(0, .35f, time) * (1 - S(BrokenTime - .5f, BrokenTime, time));
        rig.bodyOffset = new Vector3(0, -1.25f, -.1f) * r;
        rig.bodyTilt = new Vector3(-6, 0, 5) * r;
        rig.neckTilt = new Vector3(-7, 0, 10 + Mathf.Sin(time * 2.2f) * 4) * r;
        rig.tailLift = -.8f * r;
        if (time < BrokenTime) return;
        Posture = maxPosture;
        HopAway();
    }

    void DoBeaten()
    {
        DoVanish();
        float r = S(0, 1.1f, time);
        rig.response = 4;
        rig.bodyOffset = new Vector3(0, -1.55f, 0) * r;
        rig.neckTilt = new Vector3(-4, 0, 7) * r;
        rig.tailLift = -.9f * r;
    }

    // ---- 倒れたあと、光になって消える ----
    [Header("消えるときの体(鏡影と同じ、水の材質)")] public Material spirit;
    Material fading;
    bool vanished, leaving;
    float leave, leaveTake, motes;

    /// <summary>倒れた体を、頭から光の粒にほどく。0 なら、すぐに消す</summary>
    public void Vanish(float take)
    {
        if (Now != Act.Beaten || Hidden || leaving && take > 0) return;
        if (take <= 0) { Gone(); return; }
        leaving = vanished = true;
        leave = 0;
        leaveTake = take;
        if (!fading) fading = new Material(spirit);
        fading.SetFloat("_Show", 1);
        fading.SetFloat("_Foot", transform.position.y + .35f);
        skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, _ => fading);
        Solid(false);
        CombatSound.Play("mirror", .5f);
    }

    void DoVanish()
    {
        if (!leaving || player == null) return;
        leave += Time.deltaTime;
        fading.SetFloat("_Show", 1 - Mathf.SmoothStep(0, 1, leave / leaveTake));
        motes -= Time.deltaTime;
        if (motes < 0)
        {
            motes = .05f;
            var at = transform.TransformPoint(Random.Range(-.9f, .9f), 0, Random.Range(-3.6f, 2.6f));
            CombatFx.Petals(new Vector3(at.x, Random.Range(.3f, 1.6f), at.z), Vector3.up, 4, 1.3f);
            CombatFx.Mote(new Vector3(at.x, Random.Range(.2f, 1.4f), at.z));
        }
        if (leave >= leaveTake) Gone();
    }

    void Gone()
    {
        leaving = false;
        vanished = true;
        Solid(false);
        Show(false);
    }

    void Solid(bool on) { foreach (var c in GetComponents<Collider>()) c.enabled = on; }

    // 消えかけた体を、元に戻す
    void Whole()
    {
        if (!vanished) return;
        vanished = leaving = false;
        skin.sharedMaterials = worn;
        Solid(true);
    }

    // ---- つぐみに当てる ----
    bool Touch(Vector3 a, Vector3 b, float radius)
    {
        var p = player.transform.position;
        for (int i = 0; i <= 4; i++)
        {
            var c = Vector3.Lerp(a, b, i / 4f);
            var q = p + Vector3.up * Mathf.Clamp(c.y - p.y, .2f, 1.45f);
            if ((c - q).magnitude < radius) return true;
        }
        return false;
    }

    void Hit(float amount, bool unblockable, Vector3 at, Vector3 direction, bool sneak = false)
    {
        struck = true;
        if (!player.Combat) return;
        var body = player.transform.position + Vector3.up * 1.1f;
        var r = player.Combat.Receive(new Damage { amount = amount, unblockable = unblockable, sneak = sneak, point = Vector3.Lerp(at, body, .7f), direction = direction.normalized, source = gameObject });
        if (r == HitResult.Parried || r == HitResult.Perfect) Deflected(r == HitResult.Perfect, player.transform.position);
    }

    // 体の中へ入り込んだら外へ押し出す。突進中は、かわした相手を引きずらないように止める
    void PushPlayer(float dt)
    {
        if (Hidden || Now == Act.Emerge) return;
        if (Now == Act.Charge && time > ChargeStart && chargeLeft > 0 || (Now == Act.Hop || Now == Act.Pounce) && !landed || Now == Act.Rouse || Now == Act.Lurk || Now == Act.Sink || held) return;
        var p = player.transform.position;
        if (p.y > 2.6f) return;
        Vector3 a = transform.TransformPoint(0, 0, 2.2f), b = transform.TransformPoint(0, 0, -3.5f);
        a.y = b.y = p.y;
        var ab = b - a;
        float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
        var d = p - (a + ab * u);
        float need = Girth(u) + .3f - d.magnitude;
        if (need <= 0) return;
        player.Motor.Nudge((d.sqrMagnitude < .001f ? transform.right : d.normalized) * Mathf.Min(need, 9 * Mathf.Min(Time.deltaTime, .05f)));
    }

    // 斬られた瞬間に白く光る
    void Glow()
    {
        if (flash <= 0) return;
        flash = Mathf.Max(0, flash - Time.deltaTime * 7);
        for (int i = 0; i < emit.Length; i++)
        {
            block.SetFloat("_Emit", emit[i] + flash * .55f);
            skin.SetPropertyBlock(flash > 0 ? block : null, i);
        }
    }
}
