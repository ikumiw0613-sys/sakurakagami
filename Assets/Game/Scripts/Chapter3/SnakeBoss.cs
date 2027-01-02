using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 白蛇(第三章)。第二章の大蛇とは別の相手で、id も別にしてある。
/// 尾が左右どちらから来るかを、水しぶきと影で見極めてかわすと隙ができる。弱ると霧に隠れ、霧の中で鏡転したときに胸がよく見える。
/// 最後は、石の上に残した鏡影が爪を受けた一瞬に斬る。
/// </summary>
public class SnakeBoss : Boss
{
    [Tooltip("尾の来る側に出す、水の影")] public Transform shade;
    [Tooltip("惑わす幻")] public PuppetActor[] ghosts;
    [Tooltip("尾を振るまでの秒数")] public float warn = 1.35f;
    public float sweep = 15;
    [Tooltip("霧に隠れる体力の割合")] public float mistAt = .55f;

    /// <summary>爪を受ける鏡影の場所(なければ石の上)</summary>
    public Func<Vector3> Decoy { get; set; }
    public bool Misty { get; private set; }
    public int Dodged { get; private set; }

    Vector3 size = Vector3.one;
    protected override void Awake() { base.Awake(); size = actor.body.transform.localScale; }
    void Veil(bool on) { Hidden = on; actor.body.transform.localScale = on ? Vector3.zero : size; if (on) { CombatFx.Petals(transform.position + Vector3.up, Vector3.up, 24, 2); CombatSound.Play("splash", .5f); } }

    protected override void Clean()
    {
        if (size == Vector3.one && actor.body.transform.localScale != Vector3.zero) size = actor.body.transform.localScale;
        actor.body.transform.localScale = size;
        Misty = false;
        if (shade) shade.gameObject.SetActive(false);
        foreach (var g in ghosts) g.Show(false);
    }

    protected override IEnumerator Fight()
    {
        Dodged = 0;
        bool left = true;   // 一度目は必ず左。アトリの声のとおり
        while (Health > floor)
        {
            Misty = Health < maxHealth * mistAt;
            if (Misty && !Hidden) Veil(true);
            Scatter();
            yield return Misty ? Mist(left) : Plain(left);
            left = UnityEngine.Random.value < .5f;
        }
        Veil(false);
        while (!Done) yield return Claw();
    }

    // 二人の幻が、同じ髪のしぐさをする。影のないほうが幻
    void Scatter()
    {
        for (int i = 0; i < ghosts.Length; i++)
        {
            bool on = !Misty;
            ghosts[i].Show(on);
            if (!on) continue;
            var d = Quaternion.Euler(0, (i * 2 - 1) * 48, 0) * -To.normalized;
            ghosts[i].Place(P + d * 7.5f, P);
            ghosts[i].curious = false;
        }
    }

    IEnumerator Plain(bool left)
    {
        yield return Near(6, 3.2f, 1.6f);
        bool safe = false;
        yield return Tail(left, r => safe = r);
        if (!safe) { yield return Wait(.8f); yield break; }
        Dodged++;
        foreach (var g in ghosts) if (g.Shown) { CombatFx.Petals(g.transform.position + Vector3.up, Vector3.up, 20, 2); g.Show(false); }
        transform.position = Actor.Snap(P - To.normalized * 2.1f);
        actor.Stay(P);
        yield return Gap(2.8f);
        yield return Swing("Slash3", .8f, 2.4f, 60, 11);
        yield return Wait(.5f);
    }

    IEnumerator Mist(bool left)
    {
        Say("霧");
        float t = 0;
        bool flipped = false;
        var at = P;
        IEnumerator tail = null;
        bool safe = false, done = false;
        // 霧の中では、鏡転した瞬間に居場所がわかる
        while (t < 6 && !flipped && !done)
        {
            t += Time.deltaTime;
            if (player.Action is FlipAction) { flipped = true; break; }
            if (tail == null && t > 1.4f) tail = Tail(left, r => { safe = r; done = true; });
            if (tail != null && !Step(tail)) done = true;
            yield return null;
        }
        if (shade) shade.gameObject.SetActive(false);
        Red = false;
        if (!flipped && !safe) { yield return Wait(.9f); yield break; }
        Dodged++;
        yield return Wait(flipped ? .15f : .05f);
        var d = To.sqrMagnitude > .1f ? To.normalized : -player.transform.forward;
        transform.position = Actor.Snap(P - d * 2);
        Veil(false);
        actor.Stay(P);
        CombatFx.Flash(LockPoint, flipped ? 3.4f : 1.0f);
        if (flipped)
        {   // 鏡転で見破ったときだけ、霧が割れて、胸に光が残る。かわしただけなら、短い隙しかない
            CombatSound.Play("mirror", 1);
            CombatSound.Play("break", .7f);
            player.View.Shake(.1f);
            for (int i = 0; i < 10; i++) CombatFx.Spout(transform.position + Quaternion.Euler(0, i * 36, 0) * Vector3.forward * 1.9f, 1.5f);
            StartCoroutine(Heart());
        }
        else CombatSound.Play("splash", .5f);
        player.Combat.Foe = this;
        player.Combat.LockOn();
        yield return Gap(flipped ? 3.2f : 1.3f);
        Veil(Health > floor);
        yield return Wait(.6f);
    }

    /// <summary>見破られているあいだ、胸に白い光が脈打つ</summary>
    IEnumerator Heart()
    {
        yield return null;
        while (Open) { CombatFx.Glint(LockPoint, false); yield return Wait(.3f); }
    }

    // 入れ子の待ちも1歩ずつ進める
    readonly System.Collections.Generic.Stack<IEnumerator> deep = new System.Collections.Generic.Stack<IEnumerator>();
    bool Step(IEnumerator root)
    {
        if (deep.Count == 0 || !deep.Contains(root)) { deep.Clear(); deep.Push(root); }
        while (deep.Count > 0)
        {
            var top = deep.Peek();
            if (!top.MoveNext()) { deep.Pop(); continue; }
            if (top.Current is IEnumerator inner) { deep.Push(inner); continue; }
            return true;
        }
        return false;
    }

    /// <summary>尾のひと振り。つぐみから見た左か右の、半分を払う</summary>
    IEnumerator Tail(bool left, Action<bool> safe)
    {
        Say("尾の影");
        var from = P;
        var f = -To.normalized;
        var side = Vector3.Cross(Vector3.up, f) * (left ? -1 : 1);
        Cry?.Invoke(left ? "left" : "right");
        Red = true;
        if (shade) { shade.gameObject.SetActive(true); shade.SetPositionAndRotation(Actor.Snap(from + side * 2.1f) + Vector3.up * .12f, Quaternion.LookRotation(f)); }
        CombatSound.Play("danger", .5f);
        float splash = 0, spout = 0;
        bool last = false;
        for (float t = 0; t < warn; t += Time.deltaTime * CombatTime.World)
        {
            if (shade) shade.localScale = new Vector3(Mathf.Clamp01(t * 3), 1, 1);
            if ((splash -= Time.deltaTime) < 0) { splash = .16f; SakuraWorld.Ripple(from + side * 3, 1.4f); CombatFx.Step(Actor.Snap(from + side * UnityEngine.Random.Range(1.5f, 3.5f) + f * UnityEngine.Random.Range(-2f, 2f)), Vector3.up); }
            // 草に隠れない高さの水柱が、尾の来る側に並ぶ。振る直前は高くそろい、音も変わる
            if ((spout -= Time.deltaTime * CombatTime.World) < 0)
            {
                bool soon = t > warn - .4f;
                spout = soon ? .1f : .2f;
                for (int i = -1; i <= 1; i++) CombatFx.Spout(Actor.Snap(from + side * 2.3f + f * (i * 1.7f)), soon ? 2.2f : .9f + .5f * t);
                if (soon && !last) { last = true; CombatSound.Play("splash", .9f); CombatSound.Play("glint", .7f); }
            }
            yield return null;
        }
        Red = false;
        if (shade) shade.gameObject.SetActive(false);
        CombatSound.Play("swing2", 1);
        CombatSound.Play("splash", .8f);
        Trails.Slash(from + side * 1.6f + Vector3.up * .8f, Quaternion.LookRotation(f), 3.2f, 1.2f, 4, -120, 120, .16f);
        bool inside = Vector3.Dot(Flat(P - from), side) > -.75f && Flat(P - from).magnitude < 7;
        if (inside) { var r = Strike(sweep, -side, true); safe(r is HitResult.Dodged or HitResult.None); }
        else { player.Combat.Graze(); safe(true); }
    }

    /// <summary>決着。本体の爪は、つぐみではなく石の上の影へ向かう</summary>
    IEnumerator Claw()
    {
        Say("爪");
        var at = Decoy != null ? Decoy() : P;
        var d = Flat(P - at);
        d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized;
        transform.position = Actor.Snap(at - d * 4.5f);
        actor.Stay(at);
        yield return Wait(.7f);
        actor.Walk(at - d * 1.0f, at, 9);
        for (float t = 0; t < 1 && Flat(transform.position - at).magnitude > 1.3f; t += Time.deltaTime) yield return null;
        actor.Stay(at);
        actor.Play("Slash4", .05f);
        yield return Wait(.15f);
        CombatSound.Play("parry", 1);
        CombatFx.Sparks(at + Vector3.up * 1.2f, d, 50, 1.4f);
        player.View.Shake(.12f);
        actor.Rate(.05f);
        Cry?.Invoke("covers");
        player.Combat.Foe = this;
        player.Combat.LockOn();
        floor = 0;
        Health = Mathf.Min(Health, 1);
        Open = true;
        for (float t = 0; t < 4.5f && Health > 0; t += Time.deltaTime) yield return null;
        Open = false;
        if (Health <= 0) { Finish(); yield break; }
        floor = 1;
        actor.Idle();
        yield return Plain(UnityEngine.Random.value < .5f);
    }
}
