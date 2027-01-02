using UnityEngine;

/// <summary>
/// 百鬼衆の雑兵ひとり。体は PuppetActor(仮)で、出し入れと攻める順番は Horde が決める。
/// 倒れても壊さず、隠して使い回す。
/// </summary>
public class Grunt : Foe
{
    public enum Kind { Blade, Spear, Bow, Captain, Shield }
    enum Act { Off, Come, Wind, Recover, Stagger, Fall }

    public PuppetActor actor;
    public PlayerController player;
    public Kind kind;
    [Header("強さ")] public float maxHealth = 38;
    public float damage = 7, reach = 2.1f, pace = 3.8f;
    [Tooltip("振りかぶりの秒数")] public float wind = .75f;
    [Tooltip("弓の矢。ほかの者には無い")] public Transform arrow;

    public Horde Pack { get; set; }
    public float Health { get; private set; }
    /// <summary>攻めてよい番か</summary>
    public bool Turn { get; private set; }
    public bool Alive => act != Act.Off && act != Act.Fall;
    public bool Officer => kind == Kind.Captain;
    /// <summary>取り囲むときの、自分の方角</summary>
    public float Seat { get; set; }

    Act act;
    Collider body;
    float time, rest, glide;
    bool glinted;
    int braced;
    Vector3 push, aim, shot;

    void Awake()
    {
        gameObject.layer = Cut.FoeLayer;
        var c = gameObject.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        c.radius = .36f;
        c.height = 1.7f;
        c.center = Vector3.up * .85f;
        body = c;
    }

    public override bool Fighting => Alive;
    public override bool Lockable => Alive;
    public override bool Broken => false;
    public override string Doing => kind + " " + act;
    public override float ActTime => time;
    public override Vector3 LockPoint => transform.position + Vector3.up * 1.15f * actor.tall;
    public override Vector3 Closest(Vector3 from)
    {
        var c = transform.position;
        c.y = from.y;
        var d = from - c;
        return d.magnitude < .36f ? from : c + d.normalized * .36f;
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    Vector3 To => Flat(player.transform.position - transform.position);

    public void Rise(Vector3 at, float seat)
    {
        Health = maxHealth;
        Seat = seat;
        Turn = glinted = false;
        braced = 0;
        push = Vector3.zero;
        rest = Random.Range(.3f, 1.2f);
        if (arrow) arrow.gameObject.SetActive(false);
        actor.Place(at, player.transform.position);
        actor.Armed = true;
        body.enabled = true;
        Go(Act.Come);
    }

    public void Away()
    {
        act = Act.Off;
        Turn = false;
        if (arrow) arrow.gameObject.SetActive(false);
        actor.Show(false);
    }

    public bool Ready => act == Act.Come && rest <= 0 && (kind == Kind.Bow ? To.magnitude < 15 : To.magnitude < 5.5f);
    public void Attack() => Turn = true;

    void Go(Act a) { act = a; time = 0; glinted = false; }

    /// <summary>仲間どうしが重ならないように、少し押しのける</summary>
    public void Nudge(Vector3 d) => transform.position += d;

    void Update()
    {
        float dt = Time.deltaTime * CombatTime.World;
        if (act == Act.Off || dt <= 0) return;
        time += dt;
        rest -= dt;
        if (push.sqrMagnitude > .01f) { transform.position += push * dt; push *= Mathf.Exp(-7 * dt); }
        if (arrow && arrow.gameObject.activeSelf) Fly(dt);
        switch (act)
        {
            case Act.Come: Come(); break;
            case Act.Wind: Wind(); break;
            case Act.Recover: if (time > .7f) { actor.Idle(.2f); rest = Random.Range(1.2f, 2.6f); Go(Act.Come); } break;
            case Act.Stagger: if (time > glide) { actor.Idle(.15f); Go(Act.Come); } break;
            case Act.Fall:
                if (time > .85f && !glinted) { glinted = true; CombatFx.Petals(transform.position + Vector3.up * .4f, Vector3.up, 14, 2.5f); }
                if (time > 1) Away();
                break;
        }
    }

    void Come()
    {
        var to = To;
        float d = to.magnitude, keep = kind == Kind.Bow ? 9.5f : Turn ? reach * .7f : 3.9f + Seat % 1.3f;
        var me = player.transform.position;
        if (Turn && d < reach || kind == Kind.Bow && Turn) { actor.Stay(me); actor.Play(kind == Kind.Bow ? "Reach" : kind == Kind.Spear ? "Slash5" : "Slash3", .12f, .12f); Go(Act.Wind); return; }
        if (Turn) { actor.Walk(me - to.normalized * keep, me, pace + 1.4f); if (time > 5) Turn = false; return; }
        // 番が来るまでは、それぞれの方角から取り囲む。踏み込まれたら、逃げずにその場で受ける(逃げると、追う側がどこまでも引き離される)
        if (Pack && Pack.Still && kind == Kind.Bow) actor.Stay(me);   // 屋根や狭間の射手は、持ち場を動かない
        else if (d > keep + 1.5f) actor.Walk(me + Quaternion.Euler(0, Seat, 0) * Vector3.forward * keep, me, d > 9 ? pace + 1.5f : pace);
        else actor.Stay(me);
    }

    void Wind()
    {
        if (time < wind * .7f) { actor.Stay(player.transform.position); aim = To.normalized; }
        if (!glinted && time > wind - .3f) { glinted = true; CombatFx.Glint(actor.Hand + Vector3.up * .25f, false); if (Random.value < .5f) CombatSound.Play("glint", .25f); }
        if (time < wind) return;
        actor.Rate(1.3f);
        Turn = false;
        Go(Act.Recover);
        if (kind == Kind.Bow) { shot = transform.position + Vector3.up * 1.25f; arrow.gameObject.SetActive(true); arrow.SetPositionAndRotation(shot, Quaternion.LookRotation(aim)); glide = 0; CombatSound.Play("swing", .3f); return; }
        CombatSound.Play("swing", .4f);
        Trails.Slash(transform.position + Vector3.up * 1.05f * actor.tall, Quaternion.LookRotation(aim), kind == Kind.Captain ? 2.1f : 1.5f, .6f, kind == Kind.Spear ? 90 : 24, -100, 96, .12f);
        var to = To;
        if (to.magnitude > reach + .5f || Mathf.Abs(player.transform.position.y - transform.position.y) > 2 || to.magnitude > .5f && Vector3.Angle(aim, to) > (kind == Kind.Spear ? 24 : 62)) { if (to.magnitude < reach + 1.4f) player.Combat.Graze(); return; }
        Land(aim);
    }

    void Land(Vector3 way)
    {
        var r = player.Combat.Receive(new Damage { amount = damage, point = player.transform.position + Vector3.up * 1.1f, direction = way, source = gameObject });
        if (r is HitResult.Parried or HitResult.Perfect) Deflected(r == HitResult.Perfect, player.transform.position);
    }

    // 矢は、放ったときの向きへまっすぐ飛ぶ
    void Fly(float dt)
    {
        glide += dt;
        var step = arrow.forward * (20 * dt);
        bool wall = Physics.Raycast(arrow.position, arrow.forward, out _, step.magnitude + .2f, 1, QueryTriggerInteraction.Ignore);
        arrow.position += step;
        var d = player.transform.position + Vector3.up * 1.1f - arrow.position;
        bool hit = Flat(d).magnitude < .55f && Mathf.Abs(d.y) < 1.2f;
        if (hit) Land(arrow.forward);
        if (hit || wall || glide > 1.3f) arrow.gameObject.SetActive(false);
    }

    public override bool TakeDamage(in Damage d)
    {
        if (!Alive) return false;
        // 盾は、構えているあいだ、正面からの刃を受け止める。横と後ろ、振りかぶりと、よろけたところは空いている
        if (kind == Kind.Shield && act is Act.Come or Act.Recover && !d.unblockable && d.amount < 90 && Vector3.Angle(transform.forward, -Flat(d.direction)) < 62)
        {
            CombatFx.Sparks(d.point, -d.direction, 14, .8f);
            CombatSound.Play("guard", .5f);
            push = Flat(d.direction).normalized * 1.6f;
            if (++braced < 3) return false;
            braced = 0;   // 三度続けて受ければ、盾が下がる
            actor.Play("Hurt", .04f);
            glide = 1.3f;
            Turn = false;
            Go(Act.Stagger);
            return false;
        }
        Health -= d.amount;
        CombatFx.Hit(d.point, d.direction, Health <= 0);
        push = Flat(d.direction).normalized * (Health <= 0 ? 7 : 3);
        bool heavy = kind != Kind.Captain || d.amount > 30;
        if (Health > 0)
        {
            if (heavy) { actor.Play("Hurt", .04f); glide = .42f; Turn = false; Go(Act.Stagger); }
            return true;
        }
        body.enabled = false;
        Turn = false;
        actor.Stay(null);
        actor.Play("Down", .05f, 1.5f);
        Go(Act.Fall);
        Pack?.Fell(this, d);
        return true;
    }

    public override void Deflected(bool perfect, Vector3 from)
    {
        if (!Alive) return;
        push = Flat(transform.position - from).normalized * 4;
        actor.Play("Hurt", .04f);
        glide = perfect ? 1.3f : .8f;
        Turn = false;
        Go(Act.Stagger);
    }
}
