using System.Collections;
using UnityEngine;

/// <summary>
/// 白衣の女との、最初の立ち合い。勝てない戦い(敗北イベント)として作ってある: 斬っても受け流され、こちらは倒れない。
/// 一度でも刃が届くか、ひととおり振り終えるか、時間が来れば終わり。終わったあとの芝居は HyakkiStory が続ける。
/// </summary>
public class Executioner : Foe
{
    public PlayerController player;
    public PuppetActor actor;
    [Header("間合いと速さ")] public float reach = 2.6f;
    public float pace = 3.4f, wound = 18;
    [Tooltip("振りかぶりの秒数。最後ほど速い")] public float[] winds = { .95f, .80f, .70f, .60f };
    [Tooltip("長くてもこの秒数で、刃が届いたことにして終える")] public float limit = 34;
    [Tooltip("つぐみの体力は、これより減らない(%)")] public float floor = 30;

    public bool Active { get; private set; }
    /// <summary>立ち合いが終わったか</summary>
    public bool Done { get; private set; }
    /// <summary>刃が届いて終わったか(false なら、ひととおりしのいだ)</summary>
    public bool Touched { get; private set; }
    public int Swings { get; private set; }
    /// <summary>受け流された、つぐみの攻撃の数</summary>
    public int Turned { get; private set; }

    float time, turnedAt = -9;
    Collider body;
    string doing = "待つ";

    void Awake()
    {
        gameObject.layer = Cut.FoeLayer;
        var c = gameObject.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        c.center = Vector3.up * .85f;
        c.radius = .34f;
        c.height = 1.7f;
        body = c;
        body.enabled = Active;
    }

    public override bool Fighting => Active;
    public override bool Lockable => Active;
    public override bool Broken => false;
    public override string Doing => "白衣の女 " + doing;
    public override float ActTime => time;
    public override Vector3 LockPoint => transform.position + Vector3.up * 1.2f;
    public override Vector3 Closest(Vector3 from)
    {
        var c = transform.position;
        c.y = from.y;
        var d = from - c;
        return d.magnitude < .34f ? from : c + d.normalized * .34f;
    }

    // どこから斬っても、二刀で受け流す
    public override bool TakeDamage(in Damage d)
    {
        if (!Active) return false;
        Turned++;
        if (Time.time - turnedAt > .25f)
        {
            turnedAt = Time.time;
            CombatFx.Sparks(d.point, -d.direction, 24, 1.1f);
            CombatSound.Play("parry", .9f);
            if (doing == "間合い") actor.Play("Parry1", .05f);
        }
        return false;
    }
    public override void Deflected(bool perfect, Vector3 from) { }

    public void On(bool on)
    {
        StopAllCoroutines();
        Active = on;
        if (body) body.enabled = on;
        if (!on) return;
        Done = Touched = false;
        Swings = Turned = 0;
        time = 0;
        player.Combat.Health.floor = player.Combat.Health.max * floor / 100;
        StartCoroutine(Fight());
    }

    void Update() { if (Active) time += Time.deltaTime * CombatTime.World; }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime * CombatTime.World) yield return null; }

    IEnumerator Fight()
    {
        actor.Armed = true;
        foreach (float wind in winds)
        {
            // 歩いて間合いを詰める。離れても、急がない
            doing = "間合い";
            for (float t = 0; (t < .7f || Flat(player.transform.position - transform.position).magnitude > reach * .8f) && time < limit; t += Time.deltaTime)
            {
                var to = Flat(player.transform.position - transform.position);
                if (to.magnitude > reach * .7f) actor.Walk(player.transform.position - to.normalized * (reach * .6f), player.transform.position, pace);
                else actor.Stay(player.transform.position);
                if (actor.State != PlayerAnimation.Locomotion && t > .35f) actor.Idle(.15f);
                yield return null;
            }
            yield return Swing(wind);
            if (Touched || time >= limit) break;
            yield return Wait(.45f);
        }
        if (time >= limit) Touched = true;
        doing = "終わり";
        actor.Idle();
        actor.Stay(player.transform.position);
        Done = true;
    }

    IEnumerator Swing(float wind)
    {
        doing = "振りかぶり";
        string state = Swings % 2 == 0 ? "Slash3" : "Slash2";
        actor.Play(state, .12f, .08f);
        bool glint = false;
        for (float t = 0; t < wind; t += Time.deltaTime * CombatTime.World)
        {
            actor.Stay(player.transform.position);
            if (!glint && t > wind - .28f) { glint = true; CombatFx.Glint(actor.Hand + Vector3.up * .3f, false); CombatSound.Play("glint", .6f); }
            yield return null;
        }
        doing = "斬る";
        Swings++;
        actor.Rate(1.2f);
        CombatSound.Play("swing2", .9f);
        yield return Wait(.08f);
        var aim = Flat(player.transform.position - transform.position).normalized;
        transform.position += aim * .35f;
        Trails.Slash(transform.position + Vector3.up * 1.05f, Quaternion.LookRotation(aim), 1.8f, .8f, Swings % 2 == 0 ? 20 : 152, -108, 104, .12f);
        var d = Flat(player.transform.position - transform.position);
        var got = HitResult.None;
        if (d.magnitude < reach) got = player.Combat.Receive(new Damage { amount = wound, point = player.transform.position + Vector3.up * 1.1f, direction = aim, source = gameObject });
        if (got == HitResult.None && d.magnitude < reach + 1) player.Combat.Graze();
        if (got == HitResult.Hit || got == HitResult.Guarded) Touched = true;
        yield return Wait(.5f);
    }
}
