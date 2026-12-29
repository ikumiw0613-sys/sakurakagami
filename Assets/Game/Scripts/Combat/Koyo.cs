using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 狐面の小妖。妖狐の使い。すべり寄って小太刀で斬る(弾く)か、離れて狐火を1つ放つ(斬り返す)。
/// 誰がいつ攻めるかは KoyoPack が決め、同時に攻めるのは1体まで。斬られるとひるむ。
/// </summary>
public class Koyo : Foe
{
    public enum Act { Hidden, Appear, Stalk, Slash, Fire, Flinch, Recoil, Broken, Gone, Loiter, Chase, Clash }

    public float maxHealth = 150, maxPosture = 36, slashDamage = 9, fireDamage = 7, brokenBonus = 1.6f;
    public PlayerController player;
    public SkinnedMeshRenderer skin;
    public Material mask, bare;
    public FoxFire firePrefab;
    public Collider body;
    [HideInInspector] public KoyoPack pack;

    const float Strike = .64f, StrikeEnd = .80f, Reach = 1.95f, FireAt = .95f, BrokenTime = 4.0f, AppearTime = .8f, GoneTime = .9f, Thick = .30f;

    public float Health { get; private set; }
    public float Posture { get; private set; }
    public Act Now { get; private set; } = Act.Hidden;
    public override bool Fighting => Now != Act.Hidden && Now != Act.Gone && Now != Act.Loiter;
    public override bool Lockable => Fighting && Now != Act.Appear && Now != Act.Chase;
    public override bool Broken => Now == Act.Broken;
    public override float ActTime => time;
    public override string Doing => "小妖" + Now;
    public override Vector3 LockPoint => transform.position + Vector3.up * 1.0f;
    public override float FireDamage => 60;
    public override float FirePosture => 24;
    public bool Attacking => Now == Act.Slash || Now == Act.Fire;
    public bool CanExecute => Broken && !held;

    KoyoRig rig;
    Vector3 home, velocity, knock;
    float time, clock, flash, calmAt, wait;
    int side = 1, more;
    bool held, struck, glinted, swung;
    FoxFire shot;
    Material[] worn, bared;
    MaterialPropertyBlock block;
    float[] emit;

    void Awake()
    {
        rig = GetComponent<KoyoRig>();
        home = transform.position;
        worn = skin.sharedMaterials;
        bared = (Material[])worn.Clone();
        for (int i = 0; i < bared.Length; i++) if (bared[i] == mask) bared[i] = bare;
        block = new MaterialPropertyBlock();
        emit = new float[worn.Length];
        for (int i = 0; i < worn.Length; i++) emit[i] = worn[i].GetFloat("_Emit");
        Hide();
    }

    // ---- 外からの操作 ----
    /// <summary>姿を消して、元の場所へ戻る</summary>
    public void Hide()
    {
        Go(Act.Hidden);
        transform.position = home;
        Show(false);
    }

    /// <summary>狐火の中から現れる。delay 秒遅らせて順番に</summary>
    public void Appear(Vector3 at, float delay)
    {
        transform.position = at;
        Turn(ToPlayer(), 999);
        Health = maxHealth;
        Posture = maxPosture;
        held = false;
        Floor = 0;
        velocity = knock = Vector3.zero;
        flash = 0;
        skin.SetPropertyBlock(null);
        for (int i = 0; i < worn.Length; i++) skin.SetPropertyBlock(null, i);
        skin.sharedMaterials = worn;
        rig.Snap();
        Go(Act.Appear);
        wait = delay;
        transform.localScale = Vector3.zero;
        Show(true);
        body.enabled = false;
    }
    public Vector3 Home => home;

    void Show(bool on)
    {
        skin.enabled = on;
        body.enabled = on;
    }

    /// <summary>攻める番が回ってきた</summary>
    /// <param name="again">続けて斬る回数。-1 なら、ときどき二度斬る</param>
    public void Attack(bool fire, int again = -1)
    {
        more = fire ? 0 : again >= 0 ? again : Random.value < .35f ? 1 : 0;
        side = Random.value < .5f ? 1 : -1;
        Go(fire ? Act.Fire : Act.Slash);
    }

    /// <summary>体力がこれより減らず、霊障も崩れない(初めての戦いの、手ほどきのあいだ)</summary>
    public float Floor { get; set; }

    void Pop(Vector3 at)
    {
        Appear(at, 0);
        transform.localScale = Vector3.one;
        at.y = pack.arena.y;
        transform.position = at;
    }

    /// <summary>持ち場で、くすくす笑いながら待つ。まだ戦わない</summary>
    public void Loiter() { Pop(home); Go(Act.Loiter); }
    /// <summary>つぐみを追いかける。追いつくと爪でひっかき、少し離れる</summary>
    public void Chase() => Go(Act.Chase);
    /// <summary>at で、襲いかかる前の構えのまま待つ</summary>
    public void Wait(Vector3 at) { Pop(at); Go(Act.Loiter); }
    /// <summary>at で、刀に受け止められた形のまま止まる</summary>
    public void Clash(Vector3 at) { Pop(at); body.enabled = true; Go(Act.Clash); rig.Snap(); }

    // ---- 当たり ----
    public override Vector3 Closest(Vector3 from)
    {
        var c = transform.position;
        c.y = from.y;
        var d = from - c;
        return d.magnitude < Thick ? from : c + d.normalized * Thick;
    }

    public override bool TakeDamage(in Damage d)
    {
        if (!Lockable || held || player.Combat.Health.Dead) return false;
        bool broken = Broken;
        Health = Mathf.Max(Floor, Health - d.amount * (broken ? brokenBonus : 1));
        flash = 1;
        knock = Flat(d.direction).normalized * (broken ? 1.2f : 3.2f);
        if (Health <= 0) { Fall(d.direction); return true; }
        if (broken) return true;
        if (!Weaken(d.posture)) Go(Act.Flinch);
        return true;
    }

    // 霊障を削る。崩れたら true
    bool Weaken(float amount)
    {
        Posture = Mathf.Max(Floor > 0 ? 1 : 0, Posture - amount);
        calmAt = clock + 3;
        if (Posture > 0) return false;
        Go(Act.Broken);
        CombatFx.Petals(LockPoint, Vector3.up, 36, 4);
        CombatFx.Flash(LockPoint, 1.8f);
        CombatSound.Play("break", .7f);
        CombatTime.Stop(.06f);
        player.View.Shake(.08f);
        return true;
    }

    public override void Deflected(bool perfect, Vector3 from)
    {
        if (!Lockable || Broken) return;
        more = 0;
        knock = Flat(transform.position - from).normalized * (perfect ? 5 : 3);
        if (!Weaken(perfect ? 36 : 18)) Go(Act.Recoil);
    }

    /// <summary>断妖を受けるあいだ、崩れた姿のまま待つ</summary>
    public void Hold(bool on) => held = on && Broken;

    /// <summary>断妖でとどめを刺される</summary>
    public void Execute(Vector3 direction)
    {
        held = false;
        if (Fighting) Fall(direction);
    }

    void Fall(Vector3 direction)
    {
        Health = 0;
        Go(Act.Gone);
        body.enabled = false;
        if (shot) shot.Fizzle();
        MaskShard.Shatter(skin, mask, Flat(direction).normalized * .5f, 7);
        skin.sharedMaterials = bared;
        CombatFx.Petals(LockPoint, Vector3.up, 60, 5);
        CombatFx.FireBurst(LockPoint);
        CombatSound.Play("crack", .8f);
        CombatTime.Stop(.05f);
        pack.Fallen(this);
    }

    // ---- 毎フレーム ----
    void Update()
    {
        if (Now == Act.Hidden) return;
        float dt = Mathf.Min(Time.deltaTime, .05f) * CombatTime.World;
        if (dt > 0)
        {
            clock += dt;
            time += dt;
            if (!Broken && clock > calmAt) Posture = Mathf.Min(maxPosture, Posture + 6 * dt);
            rig.Relax();
            var want = Vector3.zero;
            switch (Now)
            {
                case Act.Appear: DoAppear(); break;
                case Act.Stalk: want = DoStalk(dt); break;
                case Act.Slash: want = DoSlash(dt); break;
                case Act.Fire: want = DoFire(dt); break;
                case Act.Flinch: Reel(.42f, 1); break;
                case Act.Recoil: Reel(1.0f, 1.5f); break;
                case Act.Broken: DoBroken(); break;
                case Act.Gone: DoGone(dt); break;
                case Act.Loiter: Turn(ToPlayer(), 120 * dt); rig.lean = new Vector3(8, 0, Mathf.Sin(clock * 2.1f) * 5); rig.nod = new Vector3(Mathf.Abs(Mathf.Sin(clock * 9)) * 7 * Mathf.Max(0, Mathf.Sin(clock * 1.3f)), 0, Mathf.Sin(clock * 1.7f) * 10); break;
                case Act.Chase: want = DoChase(dt); break;
                case Act.Clash: DoClash(); break;
            }
            if (Now == Act.Hidden) return;
            velocity = Vector3.Lerp(velocity, want, 1 - Mathf.Exp(-(Now == Act.Slash ? 16 : 6) * dt));
            knock *= Mathf.Exp(-6 * dt);
            if (Now != Act.Appear) Slide((velocity + knock + Crowd()) * dt);
            rig.Velocity = transform.InverseTransformDirection(velocity + knock);
        }
        Glow();
    }

    void LateUpdate()
    {
        if (Now != Act.Hidden) rig.Pose(Mathf.Min(Time.deltaTime, .05f) * CombatTime.World);
    }

    void Go(Act a)
    {
        if (Now == Act.Fire && a != Act.Gone && shot) shot.Fizzle();   // 溜めの途中で崩されたら、火も消える
        if (a != Act.Fire) shot = null;
        Now = a;
        time = 0;
        struck = glinted = swung = false;
        if (a == Act.Fire) CombatSound.Play("gather", .4f);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static float S(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }
    Vector3 ToPlayer() => Flat(player.transform.position - transform.position);

    void Turn(Vector3 to, float degrees)
    {
        if (to.sqrMagnitude > .001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), degrees);
    }

    // 仲間とつぐみに重ならないよう、少しずつ離れる
    Vector3 Crowd()
    {
        var push = Vector3.zero;
        foreach (var k in pack.members)
        {
            if (k == this || !k.Fighting) continue;
            var d = Flat(transform.position - k.transform.position);
            if (d.magnitude < 2.2f) push += (d.sqrMagnitude < .01f ? transform.right : d.normalized) * (2.2f - d.magnitude) * 1.8f;
        }
        var p = -ToPlayer();
        float near = .85f - p.magnitude;
        if (near > 0 && player.transform.position.y - pack.arena.y < 1.4f && !held) push += (p.sqrMagnitude < .001f ? -transform.forward : p.normalized) * near * 14;
        return push;
    }

    // 灯籠や柱の手前で止まり、広場の外へは出ない
    void Slide(Vector3 d)
    {
        var p = transform.position;
        float far = d.magnitude;
        if (far > 1e-5f && Physics.SphereCast(p + Vector3.up * .9f, .28f, d / far, out var h, far + .1f, player.Combat.Mirror.Solid, QueryTriggerInteraction.Ignore)) d = Vector3.ProjectOnPlane(d, Flat(h.normal).normalized) * .8f;
        p += d;
        var off = Flat(p - pack.arena);
        if (off.magnitude > pack.arenaRadius) p = pack.arena + off.normalized * pack.arenaRadius;
        p.y = pack.arena.y;
        transform.position = p;
    }

    void DoAppear()
    {
        Turn(ToPlayer(), 999);
        if (time < wait) return;
        if (!swung)
        {
            swung = true;
            CombatFx.FireBurst(LockPoint);
            CombatSound.Play("burst", .6f);
            SakuraWorld.Ripple(transform.position, 1);
        }
        float u = S(0, .45f, time - wait);
        transform.localScale = new Vector3(u, Mathf.Lerp(.2f, 1, u), u);
        rig.lean = new Vector3(18 * (1 - u), 0, 0);
        if (time < wait + AppearTime) return;
        transform.localScale = Vector3.one;
        body.enabled = true;
        Go(Act.Stalk);
    }

    Vector3 DoStalk(float dt)
    {
        var d = ToPlayer();
        float far = d.magnitude;
        Turn(d, 260 * dt);
        rig.lean = new Vector3(6, 0, 0);
        float around = Mathf.Sin(clock * .7f + home.x * 2) * 1.1f;
        return d.normalized * Mathf.Clamp((far - 4.0f) * 1.6f, -2.6f, 4.5f) + Vector3.Cross(Vector3.up, d.normalized) * around;
    }

    // 走るつぐみには追いつけず、小走りなら追いつく速さ
    Vector3 DoChase(float dt)
    {
        var d = ToPlayer();
        float far = d.magnitude, swing = S(0, .12f, time) * (1 - S(.3f, .6f, time));
        Turn(d, 320 * dt);
        rig.lean = new Vector3(18 - 8 * swing, 0, 0);
        rig.right = Vector3.Lerp(new Vector3(.40f, 1.0f, .18f), new Vector3(-.10f, .95f, .50f), swing);
        rig.blade = new Vector3(.3f - swing, .5f, .8f);
        if (time > 1.5f && far < 1.6f && player.transform.position.y - pack.arena.y < 1.3f)
        {
            time = 0;
            CombatSound.Play("claw", .6f);
            Trails.Slash(transform.position + Vector3.up, transform.rotation, 1.15f, .7f, 97, -95, 80, .10f);
            player.Combat.Receive(new Damage { amount = player.Combat.Health.Current > 40 ? 8 : 1, point = player.transform.position + Vector3.up * 1.1f, direction = transform.forward, source = gameObject });
        }
        return d.normalized * (time < 1.1f ? 1 : far > 13 ? 8.5f : Mathf.Clamp(3.0f + far * .5f, 3, 6));
    }

    void DoClash()
    {
        rig.response = 40;
        rig.lean = new Vector3(18, 0, 0);
        rig.turn = new Vector3(0, -8, 0);
        rig.right = new Vector3(.10f, 1.22f + .01f * Mathf.Sin(time * 40), .50f);
        rig.blade = new Vector3(-.75f, .25f, .60f);
    }

    // 斬り込み: 刀を引いてすべり寄り、光った直後に横へ払う
    Vector3 DoSlash(float dt)
    {
        var d = ToPlayer();
        float far = d.magnitude, up = S(0, .34f, time), cut = S(Strike - .06f, StrikeEnd, time), back = S(StrikeEnd + .10f, StrikeEnd + .35f, time);
        if (time < Strike) Turn(d, 420 * dt);
        rig.response = time < Strike - .06f ? 13 : 30;
        rig.turn = new Vector3(0, side * Mathf.Lerp(48 * up, -58, cut) * (1 - back), 0);
        rig.lean = new Vector3(Mathf.Lerp(-4, 20, cut) * (1 - back), 0, 0);
        float a = side * Mathf.Lerp(115 * up, -75, cut) * (1 - back) * Mathf.Deg2Rad;
        rig.right = Vector3.Lerp(KoyoRig.RestRight, new Vector3(Mathf.Sin(a) * .42f + .06f, Mathf.Lerp(1.12f, .82f, cut), .16f + Mathf.Cos(a) * .34f), up * (1 - back));
        rig.left = Vector3.Lerp(KoyoRig.RestLeft, new Vector3(-.30f, .95f, -.10f), up * (1 - back));
        rig.blade = new Vector3(Mathf.Sin(a * 1.15f), Mathf.Lerp(.35f, .02f, cut), Mathf.Cos(a * 1.15f));
        if (!glinted && time > Strike - .20f)
        {
            glinted = true;
            CombatFx.Glint(rig.Tip, false);
            CombatSound.Play("glint", .35f);
        }
        if (!swung && time > Strike - .03f)
        {
            swung = true;
            CombatSound.Play("swing", .6f);
            Trails.Slash(transform.position + Vector3.up * 1.0f, transform.rotation, 1.15f, .7f, side > 0 ? 97 : -83, -95, 80, .10f);
        }
        if (!struck && time > Strike && time < StrikeEnd)
        {
            bool faces = Vector3.Angle(transform.forward, d) < 75, low = player.transform.position.y - pack.arena.y < 1.3f;
            if (faces && low && far < Reach)
            {
                struck = true;
                var r = player.Combat.Receive(new Damage { amount = slashDamage, point = Vector3.Lerp(rig.Tip, player.transform.position + Vector3.up * 1.1f, .7f), direction = transform.forward, source = gameObject });
                if (r == HitResult.Parried || r == HitResult.Perfect) { Deflected(r == HitResult.Perfect, player.transform.position); return Vector3.zero; }
            }
            else if (far < Reach + .8f && player.Combat.Graze()) struck = true;
        }
        if (more > 0 && time > StrikeEnd + .12f)
        {
            more--;
            side = -side;
            Go(Act.Slash);
            time = .12f;
            return Vector3.zero;
        }
        if (time > StrikeEnd + .50f) Go(Act.Stalk);
        if (time < .10f || time > StrikeEnd) return Vector3.zero;
        return time < Strike - .12f ? d.normalized * Mathf.Clamp((far - 2.3f) * 5, -1.5f, 8) : transform.forward * Mathf.Clamp((far - 1.15f) * 9, 0, 9);
    }

    // 狐火: 左手に火を灯して、1つ放つ
    Vector3 DoFire(float dt)
    {
        var d = ToPlayer();
        Turn(d, 300 * dt);
        float up = S(0, .4f, time) * (1 - S(FireAt + .15f, FireAt + .45f, time)), cast = S(FireAt - .08f, FireAt + .04f, time);
        rig.left = Vector3.Lerp(KoyoRig.RestLeft, Vector3.Lerp(new Vector3(-.22f, 1.38f, .10f), new Vector3(-.10f, 1.05f, .46f), cast), up);
        rig.turn = new Vector3(0, Mathf.Lerp(-22, 26, cast) * up, 0);
        rig.lean = new Vector3(Mathf.Lerp(-8, 12, cast) * up, 0, 0);
        if (!glinted && time > .25f)
        {
            glinted = true;
            shot = Instantiate(firePrefab);
            shot.gameObject.SetActive(true);
            shot.Launch(this, player, transform, new Vector3(-.22f, 1.75f, .15f), FireAt - .25f, fireDamage);
        }
        if (time > FireAt) shot = null;
        if (time > FireAt + .6f) Go(Act.Stalk);
        return d.normalized * Mathf.Clamp((d.magnitude - 6) * 1.2f, -2.8f, 1.5f);
    }

    void Reel(float length, float power)
    {
        float r = S(0, .07f, time) * (1 - S(length * .45f, length, time)) * power;
        rig.response = 24;
        rig.lean = new Vector3(-20, 0, side * 7) * r;
        rig.nod = new Vector3(-16, side * 12, 0) * r;
        rig.right = KoyoRig.RestRight + new Vector3(.14f, .16f, -.20f) * r;
        rig.left = KoyoRig.RestLeft + new Vector3(-.14f, .20f, -.10f) * r;
        rig.blade = new Vector3(.8f, .6f, .1f);
        if (time > length) Go(Act.Stalk);
    }

    void DoBroken()
    {
        if (held) time = Mathf.Min(time, BrokenTime - 1);
        float r = S(0, .30f, time) * (1 - S(BrokenTime - .4f, BrokenTime, time));
        rig.sink = .34f * r;
        rig.lean = new Vector3(20, 0, Mathf.Sin(time * 2.4f) * 6) * r;
        rig.nod = new Vector3(24, 0, 9 + Mathf.Sin(time * 3) * 4) * r;
        rig.right = Vector3.Lerp(KoyoRig.RestRight, new Vector3(.34f, .62f, .28f), r);
        rig.left = Vector3.Lerp(KoyoRig.RestLeft, new Vector3(-.30f, .60f, .22f), r);
        rig.blade = new Vector3(.5f, -.35f, .8f);
        if (time < BrokenTime) return;
        Posture = maxPosture;
        Go(Act.Stalk);
    }

    // 面が割れると、体は火の粉になってほどける
    void DoGone(float dt)
    {
        float u = S(0, GoneTime, time);
        rig.lean = new Vector3(-24 * u, 0, 0);
        transform.localScale = new Vector3(1 - u, 1 + .35f * u, 1 - u);
        if (Random.value < dt * 50) CombatFx.Ember(transform.position + Vector3.up * Random.Range(.2f, 1.4f) + Random.insideUnitSphere * .25f);
        if (time > GoneTime) Hide();
    }

    // 斬られた瞬間に白く光る
    void Glow()
    {
        if (flash <= 0) return;
        flash = Mathf.Max(0, flash - Time.deltaTime * 6);
        for (int i = 0; i < emit.Length; i++)
        {
            block.SetFloat("_Emit", emit[i] + flash * 1.1f);
            skin.SetPropertyBlock(flash > 0 ? block : null, i);
        }
    }
}
