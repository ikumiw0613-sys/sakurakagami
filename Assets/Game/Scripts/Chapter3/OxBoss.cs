using System.Collections;
using UnityEngine;

/// <summary>
/// 獄門。山獄と二人がかりの相手。前半は手首の鎖を斬り、山獄の拳で崩れたところを打つ。
/// 後半は突進を山獄の正面へ誘い、両腕を止めてもらっているあいだに、腹の錠前を斬る。
/// </summary>
public class OxBoss : Boss
{
    public PuppetActor partner;
    [Tooltip("手首の鎖。2本とも斬ると、大きく崩れる")] public Transform[] chains;
    public Transform lockPlate;
    public float hammer = 16, rush = 20, speed = 12;
    [Tooltip("錠前を斬る回数")] public int locks = 3;
    [Tooltip("突進を止められる、山獄からの距離 (m)")] public float catchAt = 2.6f;

    /// <summary>進行役の会話が終わるのを待っているか</summary>
    public bool Held { get; set; }
    public int Cuts { get; private set; }
    public int Caught { get; private set; }
    public int Missed { get; private set; }
    int chain;
    bool pinned;

    protected override void Clean()
    {
        foreach (var c in chains) c.gameObject.SetActive(false);
        if (lockPlate) lockPlate.gameObject.SetActive(Active);
        Held = pinned = false;
    }

    protected override bool Parries(in Damage d) => doing == "突進";

    protected override void Hurt(in Damage d)
    {
        if (pinned) { Cuts++; CombatSound.Play("crack", .9f); CombatFx.Sparks(d.point, -d.direction, 34, 1.3f); player.View.Shake(.08f); pinned = false; }
    }

    protected override IEnumerator Fight()
    {
        Cuts = Caught = Missed = chain = 0;
        foreach (var c in chains) c.gameObject.SetActive(true);
        // ---- 前半: 挟み撃ち ----
        float half = maxHealth * .5f;
        floor = half;
        int turn = 0;
        while (Health > half)
        {
            yield return Flank();
            yield return Near(2.9f, 3.4f, 2.5f);
            yield return Swing(turn % 2 == 0 ? "Slash5" : "Slash4", 1.05f, 3.3f, turn % 2 == 0 ? 42 : 100, hammer, turn % 2 == 0, turn % 2 == 0 ? 90 : 8, 1.1f);
            if (turn % 2 == 0) { CombatFx.Slam(transform.position + transform.forward * 1.9f, transform.forward); CombatSound.Play("burst", .6f); player.View.Shake(.14f); }
            turn++;
            yield return Wait(.25f);
            yield return Punch();
        }
        // ---- 会話をはさむ ----
        floor = 1;
        Hidden = true;
        actor.Idle();
        actor.Stay(P);
        Held = true;
        Cry?.Invoke("half");
        while (Held) yield return null;
        Hidden = false;
        player.Combat.Foe = this;
        player.Combat.LockOn();
        // ---- 後半: 突進を誘う ----
        while (!Done) yield return Rush();
    }

    /// <summary>山獄は、獄門をはさんで、つぐみの反対側へ回る</summary>
    IEnumerator Flank()
    {
        partner.Walk(transform.position - To.normalized * 2.6f, transform.position, 5);
        yield return Wait(.5f);
    }
    IEnumerator Punch()
    {
        for (float t = 0; t < 1.2f && Flat(partner.transform.position - transform.position).magnitude > 3.2f; t += Time.deltaTime) { partner.Walk(transform.position - To.normalized * 2, transform.position, 7); yield return null; }
        partner.Stay(transform.position);
        partner.Play("Slash5", .06f, 1.1f);
        yield return Wait(.32f);
        CombatSound.Play("hit2", .8f);
        CombatFx.Hit(LockPoint, partner.transform.forward, true);
        player.View.Shake(.1f);
        if (chain < chains.Length) { chains[chain].gameObject.SetActive(false); CombatSound.Play("crack", .7f); chain++; }   // 鎖が1本ずつ切れる
        yield return Gap(chain == chains.Length ? 2.6f : 2);
        partner.Idle();
        yield return Wait(.3f);
    }

    IEnumerator Rush()
    {
        // 山獄は、つぐみの後ろへ回って待つ。つぐみが間に立てば、突進はその正面へ向かう
        Say("角を下げる");
        actor.Play("Guard", .15f);
        if (To.magnitude < 6) { var back = Actor.Snap(transform.position - To.normalized * (7 - To.magnitude)); if (!Physics.Linecast(transform.position + Vector3.up, back + Vector3.up, 1, QueryTriggerInteraction.Ignore)) actor.Walk(back, P, 5); }
        for (float t = 0; t < 1.9f; t += Time.deltaTime * CombatTime.World)
        {
            partner.Walk(P + To.normalized * 4.2f, transform.position, 7);
            if (t > 1) actor.Stay(P);
            yield return null;
        }
        Red = true;
        time = 0;
        CombatSound.Play("roar", .7f);
        CombatFx.Glint(LockPoint + Vector3.up * .5f, true);
        var aim = To.normalized;
        for (float t = 0; t < .75f; t += Time.deltaTime * CombatTime.World) { if (t < .4f) { aim = To.normalized; actor.Stay(P); } yield return null; }
        partner.Stay(transform.position);
        Red = false;
        Say("突進");
        actor.Play(PlayerAnimation.Locomotion, .05f, 2);
        bool hit = false, held = false;
        for (float gone = 0; gone < 17;)
        {
            float step = speed * Time.deltaTime * CombatTime.World;
            gone += step;
            var next = transform.position + aim * step;
            if (Physics.Raycast(transform.position + Vector3.up * 1.2f, aim, 1.1f, 1, QueryTriggerInteraction.Ignore)) break;
            transform.position = Actor.Snap(next);
            transform.rotation = Quaternion.LookRotation(aim);
            actor.Stay(transform.position + aim * 3);
            if (!hit && To.magnitude < 1.35f) { hit = true; if (Strike(rush, aim, true) == HitResult.Hit) player.Combat.Protect(1.2f); }
            if (Flat(partner.transform.position - transform.position).magnitude < catchAt) { held = true; break; }
            yield return null;
        }
        if (!held) { Missed++; actor.Idle(); CombatFx.Slam(transform.position, aim); player.View.Shake(.12f); yield return Gap(1.1f); yield break; }

        // 両腕を止めた。名を呼ぶあいだだけ、腹が空く
        Caught++;
        partner.Stay(transform.position);
        partner.Play("Guard", .05f);
        actor.Play("GuardHit", .05f, .05f);
        CombatSound.Play("guard", 1);
        CombatSound.Play("hit2", .7f);
        player.View.Shake(.18f);
        Cry?.Invoke("name");
        Say("止められた");
        bool last = Cuts >= locks - 1 || Health <= floor + 1;
        if (last) { floor = 0; Health = Mathf.Min(Health, 1); }
        pinned = Open = true;
        int before = Cuts;
        for (float t = 0; t < 3.4f && Health > 0; t += Time.deltaTime * CombatTime.World) { player.Combat.Foe = this; yield return null; }
        pinned = Open = false;
        if (Health <= 0) { Finish(); yield break; }
        floor = 1;
        if (Cuts == before) Missed++;
        // 二人の位置を戻して、もう一度
        partner.Idle();
        actor.Idle();
        transform.position = Actor.Snap(transform.position - aim * 2.5f);
        yield return Wait(.5f);
    }
}
