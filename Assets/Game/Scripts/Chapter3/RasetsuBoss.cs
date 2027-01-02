using System.Collections;
using UnityEngine;

/// <summary>
/// 羅刹。天守の最上階での一騎打ち。金棒、四つの拳、最後の一拍の三つの形を、進行役が順に始める(形のあいだの芝居は HyakkiStory.King)。
/// どの形も、鏡影を置いた場所と、入れ替わる時が要になる。とどめは、つぐみ本人の刀だけ。
/// </summary>
public class RasetsuBoss : Boss
{
    public enum Form { Club, Fists, Beat }

    [Header("最上階")] public Vector3 center;
    [Tooltip("動き回る広さの半分 (m)")] public float half = 6.2f;
    [Tooltip("割れる床。割れた所は穴になる")] public Transform[] tiles;
    [Tooltip("割れる床の数の上限")] public int most = 8;
    [Tooltip("床を割る前ぶれ")] public Transform warn;
    [Tooltip("揺れを減らす設定のとき、揺れの代わりに足もとへ出す輪")] public Transform ring;
    [Tooltip("四打目で外れる肩当て")] public Worn shoulder;
    [Header("強さ")] public float club = 15, fist = 9, heavy = 15;

    [Header("一拍 (入れ替わってからの秒)")]
    [Tooltip("これより早い二度目の鏡転は、弾かれる")] public float early = 1.5f;
    [Tooltip("これより遅いと、王が構え直す")] public float late = 2.8f;
    [Tooltip("桶の拍。最後の次の拍は、鳴らさない")] public float[] beats = { 0, .42f, .63f, .84f, 1.26f };

    /// <summary>次に始める形</summary>
    public Form Shape { get; set; }
    /// <summary>いまの形が終わり、進行役を待っているか</summary>
    public bool Over { get; private set; }
    /// <summary>肩当てが外れたか</summary>
    public bool Bare { get; private set; }
    /// <summary>喉を掴んでいる鏡影。王の手についていく</summary>
    public MirrorImage Carrying { get; set; }
    /// <summary>最後の攻防で、しくじった回数</summary>
    public int Missed { get; private set; }
    /// <summary>直前の構えへ戻すのを、進行役に頼んでいるか</summary>
    public bool Rewind { get; private set; }
    /// <summary>最後の攻防で、二度目の鏡転を待つ時間。待っていなければ -1</summary>
    public float Breath { get; private set; } = -1;
    public int Holes { get; private set; }

    FlipAction flip;
    Vector3? spot;      // 前に入れ替わって現れた所
    Vector3 arrived;
    int seen;
    MirrorSelf Mirror => player.Combat.Mirror;
    MirrorImage Image { get { var m = Mirror.Latest; return m && m.Anchored ? m : null; } }

    protected override void Awake() { base.Awake(); flip = player.GetComponent<FlipAction>(); }

    void Update()
    {
        if (flip.Uses != seen) { seen = flip.Uses; arrived = P; }
        if (Carrying && Carrying.Alive) Carrying.transform.SetPositionAndRotation(transform.position + transform.forward * .95f + Vector3.up * .16f, Quaternion.LookRotation(-transform.forward));
        if (!Active) return;
        var p = transform.position;
        transform.position = new Vector3(Mathf.Clamp(p.x, center.x - half, center.x + half), center.y, Mathf.Clamp(p.z, center.z - half, center.z + half));
    }

    protected override void Clean()
    {
        if (warn) warn.gameObject.SetActive(false);
        if (ring) ring.gameObject.SetActive(false);
        Breath = -1;
        Rewind = false;
    }

    protected override IEnumerator Fight()
    {
        Over = Bare = false;
        Holes = Missed = 0;
        spot = null;
        seen = flip.Uses;
        actor.Grounded = false;
        actor.Armed = Shape == Form.Club;
        Health = maxHealth * (Shape == Form.Club ? 1 : Shape == Form.Fists ? .66f : .33f);
        floor = maxHealth * (Shape == Form.Club ? .66f : Shape == Form.Fists ? .33f : .04f);
        yield return Shape == Form.Club ? Clubbing() : Shape == Form.Fists ? Boxing() : Last();
    }

    // ---- 部品 ----
    /// <summary>ふりかぶり。途中で入れ替わられたら true で、そのときの構えのまま終わる</summary>
    bool slipped;
    IEnumerator Wind(string state, float wind, bool red = false, bool stop = false)
    {
        int used = flip.Uses;
        slipped = false;
        Red = red;
        actor.Play(state, .1f, .08f);
        bool glint = false;
        for (float t = 0; t < wind; t += Time.deltaTime * CombatTime.World)
        {
            if (flip.Uses == used) { if (t < wind - .2f) actor.Stay(P); }
            else { if (!slipped) { slipped = true; actor.Stay(transform.position + transform.forward); } if (stop) break; }
            if (!glint && t > wind - .36f) { glint = true; CombatFx.Glint(actor.Hand + Vector3.up * .3f, red); CombatSound.Play(red ? "danger" : "glint", .7f); }
            yield return null;
        }
        Red = false;
    }

    /// <summary>振り抜く。入れ替わられていれば、もとの向きのまま空を切る</summary>
    HitResult Sweep(string what, float reach, float wide, float amount, float plane, float step = .5f, float size = 1.8f, float trail = .12f)
    {
        Say(what);
        actor.Rate(1.25f);
        CombatSound.Play("swing2", 1);
        var aim = slipped ? transform.forward : To.sqrMagnitude < .01f ? transform.forward : To.normalized;
        transform.position += aim * Mathf.Min(step, Mathf.Max(0, To.magnitude - 1.2f));
        Trails.Slash(transform.position + Vector3.up * 1.1f * actor.tall, Quaternion.LookRotation(aim), size * actor.tall, .9f, plane, -112, 108, trail);
        return Land(reach, wide, amount, aim);
    }

    IEnumerator Jab(int n, float wind)
    {
        Say("拳");
        yield return Wind(n % 2 == 0 ? "Slash2" : "Slash3", wind);
        Sweep("殴る", 2.7f, 62, fist, n % 2 == 0 ? 8 : 168, .7f, 1.1f);
        yield return Wait(.2f);
    }

    void Quake(float power, Vector3 at)
    {
        player.View.Shake(power);
        if (player.View.Calm && ring) StartCoroutine(Round());
        CombatFx.Slam(at, Vector3.up);
    }
    IEnumerator Round()
    {
        ring.gameObject.SetActive(true);
        for (float t = 0; t < 1; t += Time.deltaTime / .45f) { ring.position = P + Vector3.up * .04f; ring.localScale = new Vector3(1, 1, 1) * Mathf.Lerp(.3f, 1.3f, t); yield return null; }
        ring.gameObject.SetActive(false);
    }

    // ---- 金棒 ----
    IEnumerator Clubbing()
    {
        for (int n = 0; Health > floor; n++)
        {
            if (n % 3 == 1) { yield return Crack(); continue; }
            yield return Near(3.5f, 4.4f, 2.4f);
            bool down = n % 3 == 2;
            Say(down ? "振り下ろし" : "横薙ぎ");
            yield return Wind(down ? "Slash5" : "Slash4", down ? 1.1f : 1.0f);
            var got = down ? Sweep("叩く", 4.3f, 24, club + 4, 92, .8f, 2.3f) : Sweep("薙ぐ", 4.1f, 100, club, 6, .5f, 2.4f);
            if (down) { Quake(.16f, transform.position + transform.forward * 2.6f); CombatSound.Play("burst", .7f); }
            if (slipped) yield return Slip();
            else if (down && got == HitResult.None) yield return Gap(1.8f, "Reach");   // 金棒が床に食い込む
            else yield return Gap(.6f, "Guard");
        }
        Say("刺さった金棒");
        yield return Near(3.2f, 4, 1.2f);
        yield return Wind("Slash5", .8f);
        Sweep("叩く", 4.3f, 24, club, 92, .2f, 2.3f);
        Quake(.3f, transform.position + transform.forward * 2.2f);
        CombatSound.Play("burst", 1);
        actor.Play("Reach", .1f);
        Say("金棒が抜けない");
        Over = true;
        while (true) yield return null;
    }

    /// <summary>入れ替わりで、両腕の内側へ入られた。前と同じ所へ現れたときは、読んで影ごと薙ぐ</summary>
    IEnumerator Slip()
    {
        bool again = spot.HasValue && Flat(spot.Value - arrived).magnitude < 1.8f;
        spot = again ? (Vector3?)null : arrived;
        if (!again) { Cry?.Invoke("k.so1"); yield return Gap(To.magnitude < 3.4f ? 2.4f : 1.5f); yield break; }
        Cry?.Invoke("k.so2");
        Say("読む");
        if (Image is { } m) { CombatFx.Sparks(m.transform.position + Vector3.up * 1.2f, Vector3.up, 26, 1.2f); CombatSound.Play("crack", .7f); m.Scatter(); }
        actor.Stay(P);
        yield return Wind("Slash3", .65f);
        Sweep("薙ぐ", 4.1f, 80, club, 168, 1.2f, 2.3f);
        yield return Gap(.9f, "Guard");
    }

    /// <summary>床を割る。輪の出た所は穴になり、落ちると梁まで引き上げられる</summary>
    IEnumerator Crack()
    {
        Say("床割り");
        var at = P; at.y = center.y;
        if (To.magnitude > 4) { actor.Walk(P - To.normalized * 3, P, 6); yield return Wait(.5f); }
        warn.gameObject.SetActive(true);
        warn.position = at + Vector3.up * .05f;
        actor.Stay(at);
        actor.Play("Slash5", .1f, .06f);
        Red = true;
        CombatSound.Play("danger", .7f);
        for (float t = 0; t < 1; t += Time.deltaTime * CombatTime.World / 1.15f) { warn.localScale = Vector3.one * Mathf.Lerp(.35f, 1, t); yield return null; }
        Red = false;
        warn.gameObject.SetActive(false);
        actor.Rate(1.4f);
        CombatSound.Play("burst", 1);
        CombatSound.Play("break", .7f);
        Quake(.3f, at);
        if (Flat(P - at).magnitude < 1.5f && Mathf.Abs(P.y - at.y) < 1) Strike(club, Flat(P - transform.position), true);
        Transform best = null;
        foreach (var t in tiles) if (t.gameObject.activeSelf && (!best || Flat(t.position - at).sqrMagnitude < Flat(best.position - at).sqrMagnitude)) best = t;
        if (best && Holes < most && Flat(best.position - at).magnitude < 2.2f)
        {
            Holes++;
            best.gameObject.SetActive(false);
            CombatFx.Petals(best.position, Vector3.up, 70, 6);
            if (Image is { } m && Mathf.Abs(m.transform.position.x - best.position.x) < 1.25f && Mathf.Abs(m.transform.position.z - best.position.z) < 1.25f) m.Scatter();
        }
        yield return Gap(1.1f, "Reach");
    }

    // ---- 四つの拳 ----
    IEnumerator Boxing()
    {
        while (Health > floor || !Bare)
        {
            yield return Near(2.5f, 5, 2.2f);
            for (int i = 0; i < 3; i++) yield return Jab(i, i == 0 ? .75f : .52f);
            var m = Image;
            if (!m) Cry?.Invoke("k.third");
            Say("四打目");
            yield return Wind("Slash5", 1.15f);
            if (slipped)
            {
                // もとの所を殴り抜けた肩が、つぐみの前に空く
                Sweep("殴り抜く", 2.9f, 40, heavy, 30, .6f, 1.4f);
                Cry?.Invoke("k.so1");
                if (!Bare) { Bare = true; StartCoroutine(Shed()); }
                yield return Gap(2.6f);
            }
            else if (m && m.Alive)
            {
                // 影の方へ、四本目の腕が伸び切る
                actor.Stay(m.transform.position);
                Say("影を殴る");
                CombatSound.Play("swing2", 1);
                CombatFx.Sparks(m.transform.position + Vector3.up * 1.3f, Vector3.up, 30, 1.2f);
                Trails.Slash(m.transform.position + Vector3.up * 1.3f, transform.rotation, 1.5f, .9f, 30, -100, 100, .12f);
                m.Scatter();
                if (!Bare) Cry?.Invoke("k.shoulder");
                yield return Gap(2.1f, "Reach");
            }
            else { Sweep("殴り抜く", 3.1f, 60, heavy, 30, .9f, 1.4f); yield return Gap(.9f, "Guard"); }
        }
        Say("鎧を脱ぐ");
        Over = true;
        actor.Idle();
        while (true) yield return null;
    }

    IEnumerator Shed()
    {
        shoulder.enabled = false;
        CombatSound.Play("break", .8f);
        Quake(.12f, transform.position);
        var t = shoulder.transform;
        var from = t.position;
        var to = transform.position + transform.right * 1.5f; to.y = center.y + .12f;
        for (float k = 0; k < 1; k += Time.deltaTime * 2) { t.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .5f; t.Rotate(420 * Time.deltaTime, 200 * Time.deltaTime, 0); yield return null; }
        t.position = to;
        CombatSound.Play("land", .8f);
    }

    // ---- 一拍 ----
    /// <summary>三打を外し、四打目に合わせて入れ替わる。影のこめかみへ返る裏拳が過ぎるのを、一拍待ってから、もう一度</summary>
    IEnumerator Last()
    {
        bool straight = false;   // しくじって、四打目の直前から始めるか
        while (true)
        {
            if (!straight)
            {
                float idle = 0;
                while (!Image)
                {
                    Say("影を待つ");
                    Cry?.Invoke("k.place");
                    actor.Stay(P);
                    if ((idle += Time.deltaTime) > 6) { idle = 0; yield return Near(2.5f, 4, 1.5f); yield return Jab(0, .9f); actor.Idle(); }
                    yield return null;
                }
                Cry?.Invoke("k.first");
                yield return Near(2.5f, 4.6f, 2.5f);
                for (int i = 0; i < 3; i++) yield return Jab(i, i == 0 ? .8f : .58f);
                if (!Image) continue;
            }
            straight = false;
            actor.Idle(.1f);
            if (To.magnitude > 3) yield return Near(2.5f, 6, 1.5f);
            Cry?.Invoke("k.stance");
            yield return Wait(.35f);
            Say("四つ目");
            yield return Wind("Slash5", 1.3f, false, true);
            if (!slipped)
            {
                Sweep("振り抜く", 3.1f, 60, heavy, 30, .9f, 1.4f);
                yield return Gap(.8f, "Guard");
                continue;
            }
            yield return Pulse();
            if (Done) yield break;
            // 直前の構えへ
            Missed++;
            Rewind = true;
            Cry?.Invoke("k.again");
            while (Rewind) yield return null;
            straight = true;
        }
    }
    /// <summary>進行役から: 構えへ戻した</summary>
    public void Resume() => Rewind = false;

    IEnumerator Pulse()
    {
        Cry?.Invoke("k.river");
        flip.ResetCooldown();   // この攻防の二度目だけは、必ず押せる
        var shade = Image;
        Say("裏拳");
        int used = flip.Uses, n = 0;
        bool knelt = false, passed = false;
        var to = shade ? shade.transform.position : arrived;
        var d = Flat(to - transform.position);
        d = d.sqrMagnitude < .05f ? transform.forward : d.normalized;
        actor.Rate(1);
        Sweep("振り抜く", 0, 0, 0, 30, 0, 1.4f);
        Say("裏拳");
        for (Breath = 0; Breath < late && flip.Uses == used; Breath += Time.deltaTime)
        {
            actor.Walk(new Vector3(to.x, center.y, to.z) - d * 1.5f, to, 2.4f);
            if (n < beats.Length && Breath >= beats[n]) { CombatSound.Play(n is 1 or 2 or 4 ? "step_wood" : "garden_wood", .9f); CombatSound.Play("petal_drop", .35f); n++; }
            if (!knelt && Breath > .8f && shade) { knelt = true; shade.animator.CrossFadeInFixedTime(PlayerAnimation.Sit, .25f, 0, 0); actor.Play("Slash3", .15f, .15f); }
            if (!passed && Breath > 1.22f)
            {   // 裏拳が髪を過ぎて、腕が伸び切る
                passed = true;
                actor.Rate(1.4f);
                CombatSound.Play("swing2", .8f);
                Trails.Slash(transform.position + Vector3.up * 1.15f * actor.tall, Quaternion.LookRotation(d), 1.5f * actor.tall, .9f, 168, -112, 108, Missed >= 2 ? .6f : .16f);
            }
            if (Missed >= 2 && passed && Breath < early + .2f) CombatFx.Mote(actor.Hand);   // 二度しくじったあとは、腕の通った跡を長く残す
            yield return null;
        }
        float when = Breath;
        Breath = -1;
        if (flip.Uses == used) { Say("構え直す"); actor.Idle(.2f); Cry?.Invoke("k.late"); yield break; }
        if (when < early)
        {
            Say("弾く");
            Cry?.Invoke("k.early");
            actor.Play("Parry1", .05f);
            CombatSound.Play("parry", 1);
            CombatFx.Sparks(P + Vector3.up * 1.1f, Flat(P - transform.position), 40, 1.4f);
            player.Motor.Nudge(Flat(P - transform.position).normalized * .6f);
            yield return Wait(.7f);
            yield break;
        }
        // 伸び切った腕の内側。ここだけは、自分の刀で
        Cry?.Invoke("k.strike");
        Say("伸び切った腕");
        actor.Stay(P);
        actor.Play("Reach", .1f);
        Open = true;
        floor = 0;
        Health = Mathf.Min(Health, 1);
        CombatTime.Slow(.5f, .35f);
        for (float t = 0; t < 3.2f && Health > 0; t += Time.deltaTime) yield return null;
        Open = false;
        if (Health <= 0) { Finish(); yield break; }
        floor = maxHealth * .04f;
        Health = maxHealth * .1f;
        actor.Idle(.2f);
        Cry?.Invoke("k.late");
    }
}
