using System.Collections;
using UnityEngine;

/// <summary>
/// 夜叉鴉。三本の稽古: 一本目は、途中で曲がる風。烏丸の団扇に合わせて短刀を弾き、下の翼を二枚とも縫えば、風はまっすぐになる。
/// 二本目、三本目は長刀との打ち合いで、弾くか、風を越えるたびに隙ができる。
/// </summary>
public class CrowBoss : Boss
{
    [Tooltip("団扇で風を送る仲間")] public PuppetActor fan;
    [Tooltip("岩に刺さった短刀。光っているあいだに斬ると飛ぶ")] public Transform[] knives;
    [Tooltip("短刀のそばで回る風。送られているあいだだけ見える")] public Transform[] breeze;
    [Tooltip("翼に刺さった短刀の見た目")] public Transform[] pins;
    [Tooltip("風の通り道の印")] public Transform[] trail;
    public float glaive = 13, gust = 12;
    [Tooltip("風を送る間 (秒)")] public float pulse = 2.6f;

    public int Pinned { get; private set; }
    public int Bout { get; private set; }
    readonly System.Collections.Generic.List<Part> parts = new System.Collections.Generic.List<Part>();
    float blow;
    bool Blowing => blow < 1.5f;

    protected override void Awake()
    {
        base.Awake();
        for (int i = 0; i < knives.Length; i++)
        {
            int n = i;
            var p = Part.On(knives[i], .8f, d => Flick(n, d));
            p.Live = false;
            parts.Add(p);
        }
    }

    protected override void Clean()
    {
        foreach (var t in knives) t.gameObject.SetActive(false);
        foreach (var t in breeze) t.gameObject.SetActive(false);
        foreach (var t in pins) t.gameObject.SetActive(false);
        foreach (var t in trail) t.gameObject.SetActive(false);
        foreach (var p in parts) p.Live = false;
    }

    bool Flick(int n, in Damage d)
    {
        if (!Blowing) { CombatSound.Play("guard", .5f); CombatFx.Sparks(d.point, Vector3.up, 8, .6f); return true; }
        parts[n].Live = false;
        knives[n].gameObject.SetActive(false);
        breeze[n].gameObject.SetActive(false);
        StartCoroutine(Fly(n));
        return true;
    }
    IEnumerator Fly(int n)
    {
        var from = knives[n].position + Vector3.up * .6f;
        var k = pins[n];
        k.gameObject.SetActive(true);
        CombatSound.Play("swing2", .6f);
        for (float t = 0; t < 1; t += Time.deltaTime * 2.6f) { k.position = Vector3.Lerp(from, Wing(n), t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f; k.rotation = Quaternion.LookRotation(Wing(n) - from); yield return null; }
        Pinned++;
        CombatSound.Play("crack", .9f);
        CombatFx.Hit(Wing(n), Vector3.up, true);
        while (Active) { k.position = Wing(n); yield return null; }
    }
    Vector3 Wing(int n) => transform.position + Vector3.up * .95f - transform.forward * .2f + transform.right * (n == 0 ? -.55f : .55f);

    void Update()
    {
        if (!Active || Done) return;
        blow += Time.deltaTime * CombatTime.World;
        if (blow > pulse) { blow = 0; if (Bout == 1 && Pinned < 2 && fan.Shown) { fan.Play("Slash2", .1f, .8f); CombatSound.Play("swing", .25f); } }
        for (int i = 0; i < breeze.Length; i++)
        {
            bool on = knives[i].gameObject.activeSelf && Blowing;
            if (breeze[i].gameObject.activeSelf != on) breeze[i].gameObject.SetActive(on);
            if (on) breeze[i].Rotate(0, 420 * Time.deltaTime, 0);
        }
    }

    /// <summary>影の刀も長刀を押し上げる稽古なので、影の一撃で決まってもよい</summary>
    protected override bool Sealed => false;
    protected override bool Parries(in Damage d) => Bout == 1 && Pinned < 2 && d.amount < 30;

    protected override IEnumerator Fight()
    {
        // ---- 一本目: 下の翼を縫う ----
        Bout = 1;
        Pinned = 0;
        blow = 0;
        floor = maxHealth * .6f;
        for (int i = 0; i < knives.Length; i++) { knives[i].gameObject.SetActive(true); parts[i].Live = true; }
        int n = 0;
        while (Pinned < 2 || Health > floor)
        {
            yield return n % 3 == 1 ? Gust(true) : Cut(n);
            n++;
        }
        // ---- 二本目 ----
        Bout = 2;
        floor = maxHealth * .25f;
        Cry?.Invoke("second");
        while (Health > floor) { yield return n % 2 == 0 ? Gust(false) : Cut(n); n++; }
        // ---- 三本目 ----
        Bout = 3;
        floor = 1;
        Cry?.Invoke("third");
        while (!Done)
        {
            while (Health > floor) { yield return Cut(n++); if (Health > floor) yield return Gust(false); }
            yield return Last();
        }
    }

    IEnumerator Cut(int n)
    {
        yield return Near(2.9f, 5.2f, 2);
        for (int i = 0; i < (Bout == 1 ? 1 : 2); i++)
        {
            bool low = (n + i) % 2 == 0;
            float before = player.Combat.Crest;
            yield return Swing(low ? "Slash4" : "Slash5", i == 0 ? .85f : .6f, 3.3f, low ? 95 : 30, glaive, false, low ? 6 : 92, .9f);
            if (player.Combat.Crest > before + .3f) { yield return Gap(1.7f); yield break; }   // 弾くか、見切った
            yield return Wait(.12f);
        }
        yield return Gap(Bout == 1 ? .8f : 1.1f, "Guard");
    }

    /// <summary>風。曲がるあいだは、印の先が途中で横へそれる</summary>
    IEnumerator Gust(bool bend)
    {
        bend &= Pinned < 2;
        Say("風");
        var back = Actor.Snap(transform.position - To.normalized * 3);
        if (To.magnitude < 5 && Mathf.Abs(back.y - transform.position.y) < .8f && !Physics.Linecast(transform.position + Vector3.up, back + Vector3.up, 1, QueryTriggerInteraction.Ignore)) actor.Walk(back, P, 7);
        yield return Wait(.45f);
        actor.Stay(P);
        actor.Play("Reach", .1f);
        Red = true;
        CombatSound.Play("danger", .5f);
        var from = transform.position;
        var aim = To.normalized;
        float far = Mathf.Max(To.magnitude, 4), swing = bend ? (Random.value < .5f ? -1 : 1) * 2.4f : 0;
        var side = Vector3.Cross(Vector3.up, aim);
        Vector3 On(float u) => from + aim * (far * 1.15f * u) + side * (swing * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1, u)));
        for (int i = 0; i < trail.Length; i++) { trail[i].gameObject.SetActive(true); trail[i].position = Actor.Snap(On((i + 1f) / trail.Length)) + Vector3.up * .08f; trail[i].rotation = Quaternion.LookRotation(aim); }
        yield return Wait(1.05f);
        Red = false;
        CombatSound.Play("swing2", 1);
        bool hit = false;
        for (float t = 0; t < 1; t += Time.deltaTime * CombatTime.World * 3)
        {
            var at = On(t);
            CombatFx.Step(Actor.Snap(at), aim);
            if (!hit && Flat(P - at).magnitude < 1.25f) { hit = true; Strike(gust, aim, true); }
            yield return null;
        }
        foreach (var t in trail) t.gameObject.SetActive(false);
        if (!hit) player.Combat.Graze();
        // まっすぐになった風は、越えれば懐へ入れる
        if (bend) { actor.Idle(); yield return Wait(.35f); } else yield return Gap(hit ? .6f : 2.1f);
    }

    /// <summary>三本目の決着。紅葉の拳と、影の刀が長刀を押し上げたところへ入る</summary>
    IEnumerator Last()
    {
        Say("拳");
        Cry?.Invoke("fist");
        actor.Play("GuardHit", .05f, .05f);
        CombatSound.Play("hit2", 1);
        player.View.Shake(.12f);
        floor = 0;
        Health = Mathf.Min(Health, 1);
        Open = true;
        for (float t = 0; t < 3.4f && Health > 0; t += Time.deltaTime) yield return null;
        Open = false;
        if (Health <= 0) { Finish(); yield break; }
        floor = 1;
        Health = maxHealth * .12f;
        actor.Idle();
    }
}
