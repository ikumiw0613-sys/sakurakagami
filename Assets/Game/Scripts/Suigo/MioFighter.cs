using System;
using System.Collections;
using UnityEngine;

/// <summary>稽古の相手としての澪。振り方と、振り終わりの隙だけを持つ。何を合格とするかは SuikyoStory が決める。見た目は HumanActor のまま替えられる</summary>
public class MioFighter : Foe
{
    public PlayerController player;
    public HumanActor actor;
    public float reach = 3.0f, wound = 5;

    public enum Act { Idle, Wind, Swing, Recover, Stagger }
    public Act Now { get; private set; }
    /// <summary>木刀が届いたとき。払いのける最中なら false を返して受ける</summary>
    public Func<Damage, bool> Touched { get; set; }
    public HitResult Last { get; private set; }
    public bool Active { get; set; }
    float time;
    Collider body;

    void Awake()
    {
        gameObject.layer = Cut.FoeLayer;
        var c = gameObject.AddComponent<CapsuleCollider>();
        c.isTrigger = true; c.center = Vector3.up * .85f; c.radius = .32f; c.height = 1.7f;
        body = c;
        body.enabled = false;
    }

    public override bool Fighting => Active;
    public override bool Lockable => Active;
    public override bool Broken => false;
    public override string Doing => "澪" + Now;
    public override float ActTime => time;
    public override Vector3 LockPoint => transform.position + Vector3.up * 1.2f;
    public override Vector3 Closest(Vector3 from)
    {
        var c = transform.position; c.y = from.y;
        var d = from - c;
        return d.magnitude < .32f ? from : c + d.normalized * .32f;
    }
    public override bool TakeDamage(in Damage d) => Active && Touched != null && Touched(d);
    public override void Deflected(bool perfect, Vector3 from) { }

    public void On(bool on) { Active = body.enabled = on; Go(Act.Idle); if (!on) { StopAllCoroutines(); actor.Idle(); } }
    void Go(Act a) { Now = a; time = 0; }
    void Update() => time += Time.deltaTime * CombatTime.World;
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    public IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime * CombatTime.World) yield return null; }

    /// <summary>薙刀のひと振り。wind 秒かけて振りかぶり、穂先が光ってから当たる。at があれば、つぐみではなくそこを薙ぐ</summary>
    public IEnumerator Swing(float wind, float rest, Vector3? at = null, bool blunt = true)
    {
        Go(Act.Wind);
        Last = HitResult.None;
        actor.Rest = false;
        actor.Play("Slash3", .12f, .06f);
        bool glint = false;
        for (float t = 0; t < wind; t += Time.deltaTime * CombatTime.World)
        {
            actor.Stay(at ?? player.transform.position);
            if (!glint && t > wind - .30f) { glint = true; CombatFx.Glint(actor.Tip, false); CombatSound.Play("glint", .6f); }
            yield return null;
        }
        Go(Act.Swing);
        actor.Rate(1);
        CombatSound.Play("swing2", .8f);
        yield return Wait(.10f);
        var aim = Flat((at ?? player.transform.position) - transform.position).normalized;
        Trails.Slash(transform.position + Vector3.up * 1.05f, Quaternion.LookRotation(aim), 1.9f, .8f, 152, -108, 104, .12f);
        var d = Flat(player.transform.position - transform.position);
        if (d.magnitude < reach && Vector3.Angle(aim, d) < 80)
            Last = player.Combat.Receive(new Damage { amount = wound, point = player.transform.position + Vector3.up * 1.1f, direction = aim, source = gameObject });
        if (Last == HitResult.None && d.magnitude < reach + 1 && player.Combat.Graze()) Last = HitResult.Dodged;
        if (Last == HitResult.Perfect) { Go(Act.Stagger); actor.Play("Hurt", .05f); actor.Walk(transform.position - aim * .7f, player.transform.position, 3); yield return Wait(.8f); }
        else { Go(Act.Recover); yield return Wait(.45f); actor.Rate(.25f); yield return Wait(Mathf.Max(0, rest - .45f)); }
        actor.Idle();
        actor.Rest = true;
        Go(Act.Idle);
    }

    /// <summary>石突で軽く小突く</summary>
    public void Poke()
    {
        actor.Rest = false;
        actor.Play("GuardHit", .06f);
        var aim = Flat(player.transform.position - transform.position).normalized;
        CombatSound.Play("guard", .7f);
        CombatFx.Sparks(player.transform.position + Vector3.up * 1.45f, -aim, 8, .5f);
        player.Motor.Nudge(aim * 1.1f);
        player.View.Shake(.06f);
        Invoke(nameof(Calm), .7f);
    }
    void Calm() { actor.Idle(); actor.Rest = true; }
}
