using System.Collections;
using UnityEngine;

/// <summary>
/// 四天王の共通の土台。体は PuppetActor(仮)で、戦い方はそれぞれの Fight が決める。
/// 隙(Open)のあいだだけ刃が深く通る。体力は floor より減らず、そこから先は、その相手だけの決着になる。
/// </summary>
public abstract class Boss : Foe
{
    public PlayerController player;
    public PuppetActor actor;
    [Tooltip("記録に使う名前。第二章の大蛇とは別のもの")] public string id;
    public Texture2D title;
    public float maxHealth = 620;
    [Tooltip("隙でないときに通る割合")] public float guard = .22f;
    public float radius = .45f;

    public float Health { get; protected set; }
    public bool Active { get; private set; }
    public bool Done { get; protected set; }
    /// <summary>刃が深く通る隙か</summary>
    public bool Open { get; protected set; }
    /// <summary>防げない攻撃の前ぶれか</summary>
    protected bool Red { get; set; }
    /// <summary>姿を隠していて、狙えないか</summary>
    protected bool Hidden { get; set; }
    public int Hits { get; private set; }
    /// <summary>進行役へ知らせる: 決まった所で出す掛け声など</summary>
    public System.Action<string> Cry { get; set; }

    protected float time, floor;
    protected string doing = "待つ";
    Collider body;

    protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    protected Vector3 P => player.transform.position;
    protected Vector3 To => Flat(P - transform.position);

    protected virtual void Awake()
    {
        gameObject.layer = Cut.FoeLayer;
        var c = gameObject.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        c.radius = radius;
        c.height = 1.9f * actor.tall;
        c.center = Vector3.up * .95f * actor.tall;
        body = c;
        body.enabled = Active;
    }

    public override bool Fighting => Active && !Done;
    public override bool Lockable => Active && !Done && !Hidden;
    public override bool Broken => false;
    public override bool Danger => Red;
    public override string Doing => id + " " + doing;
    public override float ActTime => time;
    public override Vector3 LockPoint => transform.position + Vector3.up * 1.2f * actor.tall;
    public override Vector3 Closest(Vector3 from)
    {
        var c = transform.position;
        c.y = from.y;
        var d = from - c;
        return d.magnitude < radius ? from : c + d.normalized * radius;
    }

    public void On(bool on)
    {
        StopAllCoroutines();
        Active = on;
        Red = Open = Hidden = false;
        if (body) body.enabled = on;
        Clean();
        if (!on) return;
        Done = false;
        Hits = 0;
        Health = maxHealth;
        floor = 1;
        actor.Armed = true;
        player.Combat.Foe = this;
        player.Combat.PrepareFight();
        player.Combat.Draw(false);
        player.Combat.LockOn();
        StartCoroutine(Fight());
    }

    /// <summary>決着。倒れたことにして、記録と芝居は進行役に任せる</summary>
    public void Finish() { Done = true; Red = Open = false; Health = 0; StopAllCoroutines(); if (body) body.enabled = false; Clean(); }

    /// <summary>途中で止めても、自分の出した物が残らないようにする</summary>
    protected virtual void Clean() { }
    protected abstract IEnumerator Fight();

    public override bool TakeDamage(in Damage d)
    {
        if (!Lockable) return false;
        if (!Open && Parries(d)) { CombatFx.Sparks(d.point, -d.direction, 18, 1); CombatSound.Play("guard", .6f); return false; }
        Hits++;
        var by = Horde.By(d, player.gameObject);
        Health = Mathf.Max(Sealed && by != Slayer.Self ? Mathf.Max(floor, Mathf.Min(1, Health)) : floor, Health - d.amount * (Open ? 1 : guard));
        if (Health <= 0) Slain = by;
        CombatFx.Hit(d.point, d.direction, Open);
        if (!Open) CombatFx.Sparks(d.point, -d.direction, 8, .6f);
        Hurt(d);
        return true;
    }
    /// <summary>最後の一撃を入れた者</summary>
    public Slayer Slain { get; private set; }
    /// <summary>物語の上で、最後の一撃がつぐみ本人のものと決まっているか。影や仲間の刃は、あと一太刀までで止まる</summary>
    protected virtual bool Sealed => true;
    /// <summary>隙でないとき、刃をはじくか</summary>
    protected virtual bool Parries(in Damage d) => false;
    protected virtual void Hurt(in Damage d) { }
    public override void Deflected(bool perfect, Vector3 from) { }

    // ---- 動きの部品 ----
    void LateUpdate() { if (Active) time += Time.deltaTime * CombatTime.World; }
    protected void Say(string what) { doing = what; time = 0; }
    protected IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime * CombatTime.World) yield return null; }

    /// <summary>間合いへ入るまで歩く。長くても most 秒</summary>
    protected IEnumerator Near(float d, float speed, float most = 3)
    {
        Say("間合い");
        for (float t = 0; t < most && To.magnitude > d; t += Time.deltaTime) { actor.Walk(P - To.normalized * (d * .8f), P, speed); yield return null; }
        actor.Stay(P);
    }

    /// <summary>1回の攻撃: 振りかぶり、光り、斬る。red なら防げない</summary>
    protected IEnumerator Swing(string state, float wind, float reach, float wide, float amount, bool red = false, float plane = 20, float step = .5f)
    {
        Say("振りかぶり");
        Red = red;
        actor.Play(state, .1f, .08f);
        bool glint = false;
        var aim = To.normalized;
        for (float t = 0; t < wind; t += Time.deltaTime * CombatTime.World)
        {
            if (t < wind - .2f) { actor.Stay(P); aim = To.normalized; }
            if (!glint && t > wind - .34f) { glint = true; CombatFx.Glint(actor.Hand + Vector3.up * .3f, red); CombatSound.Play(red ? "danger" : "glint", .6f); }
            yield return null;
        }
        Say("斬る");
        Red = false;
        actor.Rate(1.25f);
        CombatSound.Play("swing2", .9f);
        transform.position = Actor.Snap(transform.position + aim * Mathf.Min(step, Mathf.Max(0, To.magnitude - 1)));
        Trails.Slash(transform.position + Vector3.up * 1.05f * actor.tall, Quaternion.LookRotation(aim), 1.8f * actor.tall, .8f, plane, -110, 106, .12f);
        Land(reach, wide, amount, aim, red);
    }

    /// <summary>前の扇の中にいれば当てる。弾かれたかどうかを返す</summary>
    protected HitResult Land(float reach, float wide, float amount, Vector3 aim, bool red = false)
    {
        var d = To;
        if (d.magnitude > reach || Mathf.Abs(P.y - transform.position.y) > 2.5f || d.magnitude > .6f && Vector3.Angle(aim, d) > wide) { if (d.magnitude < reach + 1) player.Combat.Graze(); return HitResult.None; }
        return Strike(amount, aim, red);
    }
    protected HitResult Strike(float amount, Vector3 aim, bool red = false) => player.Combat.Receive(new Damage { amount = amount, point = P + Vector3.up * 1.1f, direction = aim.sqrMagnitude < .01f ? transform.forward : aim.normalized, source = gameObject, unblockable = red });

    /// <summary>隙を見せる。ここで斬る</summary>
    protected IEnumerator Gap(float seconds, string pose = "Hurt")
    {
        Say("隙");
        Open = true;
        actor.Play(pose, .08f, pose == "Hurt" ? .35f : 1);
        for (float t = 0; t < seconds && Health > floor; t += Time.deltaTime * CombatTime.World) yield return null;
        Open = false;
        actor.Idle(.2f);
    }
}
