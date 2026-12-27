using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 第二形態「白面解放」。体力が半分になると面が割れ、世界が赤黒く変わる。
/// 水に沈むと、水面の映り込みにだけ姿が見える。どこにいるかを水で読み、飛び出してくるところを弾くか見切る。
/// </summary>
public partial class FoxBoss
{
    [Header("第二形態")] public float pounceDamage = 24;
    [Tooltip("第二形態で速くなる割合")] public float haste = 1.15f;
    public Material mask, bare;          // 面の材質と、面が割れたあとに使う何も描かない材質
    public Transform[] tailFires;        // 尾の先の火
    public GameObject[] bodies;          // 水の中にいる間、映り込みにだけ描くもの

    /// <summary>映り込みにだけ写る層(いつものカメラは描かない)</summary>
    public const int MirrorLayer = Layers.MirrorOnly;
    const float CrackAt = .75f, RoarAt = 1.05f, UnmaskEnd = 2.7f, SinkTime = 1.05f, RiseTime = .5f, AimTime = .85f, PounceFly = .60f, Deep = -6.5f;

    /// <summary>面が割れたか</summary>
    public bool Second { get; private set; }
    /// <summary>水の中にいて、映り込みでしか見えないか</summary>
    public bool Lurking => Now == Act.Lurk;
    /// <summary>断妖を受けられる状態か</summary>
    public bool CanExecute => Broken && !held && !executed;
    /// <summary>会話のあいだ、面が割れたあとの姿のまま待たせる</summary>
    public bool Hushed { get; set; }
    /// <summary>吠え終わり、話し始められるか</summary>
    public bool Unveiled => Now == Act.Unmask && time > UnmaskEnd - .4f;
    bool Untouchable => Now == Act.Rouse || Now == Act.Unmask || Now == Act.Sink || Now == Act.Lurk;

    bool held, executed;
    float lurkTime, circle, turnAt, ripple, fires;
    int dives, sinceDive;
    Material[] worn, bared;

    void WakeSecond()
    {
        worn = skin.sharedMaterials;
        bared = (Material[])worn.Clone();
        for (int i = 0; i < bared.Length; i++) if (bared[i] == mask) bared[i] = bare;
        foreach (var f in tailFires) f.localScale = Vector3.zero;
    }

    // 面を付け直し、水の上へ戻す
    void Mend()
    {
        Second = held = executed = false;
        dives = sinceDive = 0;
        fires = 0;
        skin.sharedMaterials = worn;
        foreach (var f in tailFires) f.localScale = Vector3.zero;
        Mirrored(false);
        SakuraWorld.I.Darken(0, true);
    }

    void Mirrored(bool on)
    {
        foreach (var b in bodies) b.layer = on ? MirrorLayer : 0;
    }

    public Vector3 Paw(int leg) => rig.Paw(leg);

    // ---- 断妖 ----
    /// <summary>斬られ終わるまで、崩れた姿のまま待たせる</summary>
    public void Hold(bool on)
    {
        if (on) { held = true; time = Mathf.Clamp(time, 0, BrokenTime - .6f); }
        else held = false;
    }

    public void Execute(Damage d)
    {
        if (!Broken) return;
        executed = true;
        d.amount /= brokenBonus;
        TakeDamage(d);
        if (!Broken) return;
        Posture = maxPosture;
        side = Random.value < .5f ? 1 : -1;
        Go(Act.Recoil);
    }

    // ---- 面が割れる ----
    void Unmask()
    {
        Second = true;
        held = false;
        Posture = maxPosture;
        FoxFire.ClearAll();
        Go(Act.Unmask);
        player.Combat.Health.Heal(25);   // 次の形態の前の息継ぎ
        CombatTime.Stop(.12f);
        CombatTime.Slow(.5f, .35f);
        CombatSound.Play("whine", .9f);
    }

    void DoUnmask(float dt)
    {
        float bow = S(0, .35f, time) * (1 - S(CrackAt, RoarAt, time)), roar = S(RoarAt, RoarAt + .3f, time) * (1 - S(UnmaskEnd - .45f, UnmaskEnd, time));
        Turn(ToPlayer(), 60 * dt);
        rig.response = 12;
        rig.bodyOffset = new Vector3(0, -.45f * bow, .3f * bow);
        rig.bodyTilt = new Vector3(-9 * bow + 11 * roar, 0, Mathf.Sin(time * 38) * 1.2f * bow);
        rig.neckTilt = new Vector3(-22 * bow + 30 * roar, Mathf.Sin(time * 31) * 8 * bow, Mathf.Sin(time * 34) * 4 * roar);
        rig.tailLift = roar * 1.2f;
        if (!glinted && time >= CrackAt)
        {
            glinted = true;
            MaskShard.Shatter(skin, mask, Forward);
            skin.sharedMaterials = bared;
            CombatFx.Flash(LockPoint + Forward, 5);
            CombatFx.Petals(LockPoint, Vector3.up, 60, 6);
            CombatSound.Play("crack", 1);
            CombatTime.Stop(.10f);
            player.View.Shake(.2f);
        }
        if (!landed && time >= RoarAt)
        {
            landed = true;
            CombatSound.Play("roar", 1);
            CombatHud.Say(CombatHud.Word.Unmask);
            SakuraWorld.I.Darken(1);
            player.View.Shake(.22f);
            for (int i = 0; i < 4; i++) SakuraWorld.Ripple(transform.position + Forward * i, 1.6f);
        }
        if (Hushed) { time = Mathf.Min(time, UnmaskEnd); return; }
        var right = transform.right;
        player.View.Stage(transform.position + Forward * Mathf.Lerp(9.2f, 8.2f, time / UnmaskEnd) + right * 2.4f + Vector3.up * 1.2f, LockPoint + Vector3.up * Mathf.Lerp(-.1f, .7f, roar), 40);
        if (time > UnmaskEnd) Dive();
    }

    // ---- 水に沈み、映り込みの中を回る ----
    void Dive()
    {
        sinceDive = 0;
        dives = Random.value < .4f ? 2 : 1;
        Go(Act.Sink);
        CombatSound.Play("sink", .9f);
    }

    Vector3 DoSink(float dt)
    {
        float u = Mathf.Clamp01(time / SinkTime);
        SetHeight(Mathf.Lerp(Ground, Deep, u * u));
        rig.bodyTilt = new Vector3(-10 * u, 0, 0);
        Stir(.12f, 1.2f);
        if (u < 1) return Vector3.zero;
        if (!landed)
        {
            landed = true;
            Mirrored(true);   // ここから先は、映り込みの中だけの姿
        }
        lurkTime = Random.Range(2.1f, 3.3f);
        circle = Random.value < .5f ? 1 : -1;
        turnAt = Random.Range(.8f, lurkTime - .4f);
        Go(Act.Lurk);
        return Vector3.zero;
    }

    Vector3 DoLurk(float dt)
    {
        SetHeight(Mathf.Lerp(Deep, Ground, S(0, RiseTime, time)));
        Stir(.34f, .55f);
        if (time < .9f) player.View.Nod(15, dt);   // 水面が見えるように、少し見下ろす
        var away = -ToPlayer();
        if (time < lurkTime)
        {
            if (time - dt < turnAt && time >= turnAt && Random.value < .6f) circle = -circle;
            var goal = player.transform.position + Quaternion.Euler(0, 60 * circle, 0) * away.normalized * 7.6f;
            var go = goal - transform.position;
            go.y = 0;
            var v = Vector3.ClampMagnitude(go * 1.5f, 8.5f) * S(0, RiseTime, time);
            Turn(v, 220 * dt);
            rig.bodyOffset = new Vector3(0, -.3f, 0);
            return v;
        }
        // 止まって、こちらへ狙いを定める
        float c = S(lurkTime, lurkTime + .4f, time);
        Turn(-away, 420 * dt);
        rig.bodyOffset = new Vector3(0, -.7f * c, .7f * c);
        rig.tailLift = c;
        if (!glinted)
        {
            glinted = true;
            CombatSound.Play("growl", .9f);
            for (int i = 0; i < 3; i++) SakuraWorld.Ripple(transform.position + Forward * (1.5f * i), 1.8f);
        }
        if (time > lurkTime + AimTime) Pounce();
        return Vector3.zero;
    }

    void Pounce()
    {
        var d = ToPlayer();
        hopFrom = transform.position;
        hopTo = player.transform.position - d.normalized * 3.3f;
        hopTo.y = Ground;
        Mirrored(false);
        Go(Act.Pounce);
        CombatFx.Slam(hopFrom + Forward, Forward);
        CombatFx.Slam(hopFrom + Forward * 2.5f, Forward);
        CombatSound.Play("splash", 1);
        CombatFx.Glint(transform.position + Forward * 3 + Vector3.up * 1.5f, false);
    }

    Vector3 DoPounce(float dt)
    {
        if (time < PounceFly)
        {
            float u = time / PounceFly, air = 4 * u * (1 - u);
            var p = Vector3.Lerp(hopFrom, hopTo, u);
            p.y = Mathf.Lerp(-3.4f, Ground, S(0, .38f, u)) + air * 1.5f;
            transform.position = p;
            Turn(ToPlayer(), 200 * dt);
            rig.Tuck = Mathf.Clamp01(air * 1.2f) * (1 - S(.6f, 1, u));
            rig.bodyTilt = new Vector3(Mathf.Lerp(24, -12, u), 0, 0);
            if (u > .55f) rig.Reach(0, new Vector3(.9f, 1.5f, -4.1f));
            if (u > .55f) rig.Reach(1, new Vector3(-.9f, 1.5f, -4.1f));
            Vector3 nose = transform.position + Forward * 4.2f + Vector3.up * .9f, chest = transform.position + Forward * 1.6f + Vector3.up;
            if (u > .6f && !struck && Touch(nose, chest, 1.5f)) Hit(pounceDamage, false, nose, Forward, true);
            else if (u > .6f && !struck && Touch(nose, chest, 3.0f) && player.Combat.Graze()) struck = true;
            return Vector3.zero;
        }
        if (!landed)
        {
            landed = true;
            SetHeight(Ground);
            CombatFx.Slam(transform.position + Forward * 2.4f, Forward);
            CombatSound.Play("land", .9f);
            player.View.Shake(.14f);
        }
        rig.response = 15;
        rig.bodyOffset = new Vector3(0, -.7f * (1 - S(PounceFly + .15f, PounceFly + .7f, time)), 0);
        if (time < PounceFly + .95f) return Vector3.zero;
        if (--dives > 0) { Go(Act.Sink); CombatSound.Play("sink", .9f); }
        else Go(Act.Stalk);
        return Vector3.zero;
    }

    void SetHeight(float y)
    {
        var p = transform.position;
        p.y = y;
        transform.position = p;
    }

    // 足もとの波紋。水の中にいるときの、もう1つの手がかり
    void Stir(float every, float power)
    {
        if (clock < ripple) return;
        ripple = clock + every;
        var at = transform.position + Forward * Random.Range(-1.5f, 2.5f) + transform.right * Random.Range(-1f, 1f);
        SakuraWorld.Ripple(new Vector3(at.x, 0, at.z), power);
    }

    void Burn()
    {
        float want = Second && Now != Act.Beaten && (Now != Act.Unmask || time > RoarAt) ? 1 : 0;
        if (fires == want) return;
        fires = Mathf.MoveTowards(fires, want, Time.deltaTime * 1.4f);
        foreach (var f in tailFires) f.localScale = Vector3.one * fires;
    }
}
