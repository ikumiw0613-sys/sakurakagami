using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 大蛇の戦い方。見た目(LongBody)とは、頭・首・尾の位置だけでつながる。いつ始まり、何を守り、勝ち負けのあと何が起きるかは SuikyoStory が決める。
/// 攻め手は「噛みつき」と「鏡影への尾」の2つ。首の赤い石は、首が下がっているあいだだけ斬れる。
/// </summary>
public class Orochi : Foe
{
    public enum Act { Away, Watch, Rear, Bite, Low, Reel, Sweep, Open }

    public PlayerController player;
    public LongBody body, tail, coil;         // tail は尾の攻撃、coil は柱へ巻きつく胴。どちらも頭の無い体
    public Collider mound;                    // とぐろ。中へは入れない
    public Transform gem, waterGem;           // 首の下の石と、水に映る石
    [Header("噛みつきの傷")] public float bite = 16;
    public float sweep = 24;

    const float Warn = .95f, Strike = .20f, Reach = 1.45f, SweepWarn = 1.0f, SweepLast = .34f;
    /// <summary>尾が通り過ぎてから、首もとが空いている秒数。鏡転の冷却(1.5秒)より長くとる</summary>
    public const float OpenTime = 2.8f;
    /// <summary>次の攻めまでの間。鏡転を使ったあとでも、次の噛みつきまでに冷却が明ける</summary>
    public const float Rest = 1.7f;

    public Act Now { get; private set; } = Act.Away;
    /// <summary>とぐろを据える所(水面の高さ)と、とぐろから続く胴の道(巻きつく柱など。無ければ胴は出さない)。進行役が場面ごとに置く</summary>
    public Vector3 Neck { get; set; }
    public Vector3[] Trail { get; set; } = { };
    /// <summary>噛みつくとき、とぐろごと水の中を滑ってよい距離</summary>
    public float Roam { get; set; } = 4;
    /// <summary>とぐろが重なってはいけない所(柱)</summary>
    public Vector3? Keep { get; set; }
    /// <summary>水の石を、誰かが押さえているか。押さえていないと、割れた石はすぐに戻る</summary>
    public Func<bool> Held { get; set; } = () => false;
    /// <summary>尾で鏡影を狙うか(二度目の戦い)</summary>
    public bool Hunts { get; set; }
    public Part Gem { get; private set; }
    public Part Coil { get; private set; }
    /// <summary>石を斬った</summary>
    public event Action GemCut;
    /// <summary>尾で狙い始めた・尾が通り過ぎた・機が過ぎた</summary>
    public event Action Aimed, Swept, Missed;
    public float NextIn { get; private set; }
    public int Bites { get; private set; }
    public Vector3 Mouth => body.Head.position + body.Head.forward * .9f;

    float time, crack, shine, warnTail;
    bool fighting, stopped;
    Vector3 head, dir = Vector3.forward, aim, want, wantDir, tailAt, tailFrom;
    Coroutine mind;
    Vector3? stare;

    public override bool Fighting => fighting;
    public override bool Lockable => fighting && (Gem.Live || Coil.Live || Now != Act.Away);
    public override bool Broken => false;
    public override bool Danger => Now == Act.Sweep && warnTail > 0;
    public override string Doing => "大蛇" + Now;
    public override float ActTime => time;
    public override Vector3 LockPoint => Coil.Live ? Coil.transform.position : Gem.Live ? gem.position : body.Head.position;
    public override Vector3 Closest(Vector3 from)
    {
        var c = LockPoint;
        c.y = from.y;
        var d = from - c;
        return d.magnitude < .6f ? from : c + d.normalized * .6f;
    }

    void Awake()
    {
        Gem = Part.On(gem, .75f, d => { GemCut?.Invoke(); crack = 1; return true; });
        Coil = Part.On(transform, 1.35f, d => true);
        Gem.Live = Coil.Live = false;
        body.Shown = tail.Shown = coil.Shown = mound.enabled = false;
        gem.gameObject.SetActive(false);
        waterGem.gameObject.SetActive(false);
    }

    /// <summary>姿を出し入れする。戦いは始めない</summary>
    public void Appear(bool on)
    {
        body.Shown = on; mound.enabled = on;
        gem.gameObject.SetActive(on);
        waterGem.gameObject.SetActive(on);
        if (!on) { tail.Shown = coil.Shown = false; line = null; Halt(); Now = Act.Away; return; }
        Scarred = false; crack = 0;
        Go(Act.Watch);
        head = want = Neck + Vector3.up * 3.2f;
        wantDir = dir = Toward();
        seat = Neck; yaw = Toward(); rise = 1; Serpent.Rehang();
    }
    /// <summary>水の中から、とぐろごと浮かび上がる。Appear のすぐあとに呼ぶ</summary>
    public void Emerge() { rise = 0; }
    SerpentRig Serpent => (SerpentRig)body.rig;
    /// <summary>とぐろの底が、水面からどれだけ沈んでいるか</summary>
    const float Sunk = .60f, Wide = 2.8f;
    /// <summary>いまのとぐろの場所(水面の高さ)</summary>
    public Vector3 Seat => seat;
    Vector3 seat, yaw = Vector3.forward;
    float rise = 1;
    float fold = 9;
    Vector3[] line;                           // いま見えている胴の道
    readonly System.Collections.Generic.List<Vector3> path = new System.Collections.Generic.List<Vector3>();

    public void Begin() { fighting = true; stopped = false; if (mind != null) StopCoroutine(mind); mind = StartCoroutine(Think()); }
    public void Halt() { fighting = false; stopped = true; if (mind != null) StopCoroutine(mind); mind = null; stare = null; Gem.Live = Coil.Live = false; tail.Shown = false; Jaw(0); }
    /// <summary>演出のために、頭の行き先と向きをじかに決める</summary>
    public void Hold(Vector3 at, Vector3 facing, bool now = false) { want = at; wantDir = facing.normalized; if (now) { head = at; dir = wantDir; } }
    public void Stare(Vector3? at) => stare = at;
    public void Jaw(float open) => jaw = open;
    float jaw;
    /// <summary>石のひびと、光</summary>
    public void Heal() { crack = 0; shine = 1; }
    public bool Cracked => crack > .5f;
    /// <summary>ひびが残っているか(光の粒がこぼれ続ける)</summary>
    public bool Scarred { get; set; }
    public void Shatter() { gem.gameObject.SetActive(false); waterGem.gameObject.SetActive(false); }

    public override bool TakeDamage(in Damage d) => Coil.Live ? Coil.TakeDamage(d) : Gem.TakeDamage(d);
    public override void Deflected(bool perfect, Vector3 from) { recoil = perfect ? 2 : 1; }
    int recoil;

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    Vector3 Toward() => Flat(player.transform.position - Neck).normalized;
    void Go(Act a) { Now = a; time = 0; }
    float Dt => Mathf.Min(Time.deltaTime, .05f) * CombatTime.World;

    IEnumerator Wait(float s) { for (float t = 0; t < s; t += Dt) { NextIn = s - t; yield return null; } }

    IEnumerator Think()
    {
        yield return Wait(1.4f);
        while (true)
        {
            var ghost = player.Combat.Mirror.Latest;
            bool lure = Hunts && Held() && ghost && ghost.Anchored && Flat(ghost.transform.position - player.transform.position).magnitude > 4.5f && Flat(ghost.transform.position - Neck).magnitude < 12;
            if (lure) yield return Lash(ghost);
            else yield return Snap();
            Go(Act.Watch);
            Rise();
            yield return Wait(Rest);
        }
    }

    void Rise() { want = Neck + Vector3.up * 3.1f + Toward() * .6f; }

    // 噛みつき: 持ち上げて狙い、目が光ってから、狙った所へまっすぐ落とす
    IEnumerator Snap()
    {
        Go(Act.Rear);
        CombatSound.Play("growl", .7f);
        bool glint = false;
        for (float t = 0; t < Warn; t += Dt)
        {
            var to = Toward();
            want = Neck + Vector3.up * (3.7f + .3f * t) - to * .9f;
            wantDir = (player.transform.position + Vector3.up - head).normalized;
            jaw = Mathf.Clamp01(t * 1.6f);
            if (t < Warn - .26f) aim = player.transform.position;
            if (!glint && t > Warn - .42f) { glint = true; CombatFx.Glint(Mouth, false); CombatSound.Play("glint", .7f); }
            yield return null;
        }
        var reach = Flat(aim - Neck);
        aim = new Vector3(Neck.x, aim.y, Neck.z) + Vector3.ClampMagnitude(reach, 9.5f);
        Go(Act.Bite);
        Bites++;
        var from = head;
        var end = aim + Vector3.up * .95f - reach.normalized * .9f;
        recoil = 0;
        var result = HitResult.None;
        CombatSound.Play("swing2", .9f);
        for (float t = 0; t < Strike; t += Dt)
        {
            head = want = Vector3.Lerp(from, end, Mathf.Pow(t / Strike, 1.6f));
            dir = wantDir = Vector3.Slerp(dir, (end - from + Vector3.down * .3f).normalized, .5f);
            if (result == HitResult.None && Flat(player.transform.position - (head + dir * .7f)).magnitude < Reach && Mathf.Abs(player.transform.position.y + 1 - head.y) < 2)
                result = player.Combat.Receive(new Damage { amount = bite, point = Mouth, direction = Flat(end - from).normalized, source = body.Head.gameObject });
            yield return null;
        }
        head = want = end;
        jaw = 0;
        if (result == HitResult.None && Flat(player.transform.position - (head + dir * .7f)).magnitude < 3.2f && player.Combat.Graze()) result = HitResult.Dodged;
        CombatFx.Slam(aim, dir);
        CombatSound.Play("splash", .8f);
        SakuraWorld.Ripple(aim, 2);
        player.View.Shake(.10f);
        bool good = result is HitResult.Dodged or HitResult.Parried or HitResult.Perfect;
        if (good) { Go(Act.Reel); CombatSound.Play("growl", .8f); }
        else Go(Act.Low);
        // 首が下がって、石に刃が届く。かわしたり弾いたりすれば、その分だけ長い
        Gem.Live = !Coil.Live && !Hunts;   // 二度目は、噛みつきのあとすぐに首を引く。空くのは、尾を振り切ったあとだけ
        want = end + Vector3.up * .15f;
        wantDir = (Flat(dir).normalized + Vector3.down * .10f).normalized;
        for (float t = 0, last = Hunts ? .5f : good ? 2.4f : 1.2f; t < last && !Cracked; t += Dt) yield return null;
        Gem.Live = false;
        if (Cracked) yield return Wait(.5f);
    }

    // 残した鏡影へ、尾が来る。尾が通り過ぎたあと、首もとが空く
    IEnumerator Lash(MirrorImage ghost)
    {
        Go(Act.Sweep);
        var spot = ghost.transform.position;
        stare = spot;
        Aimed?.Invoke();
        var side = Vector3.Cross(Vector3.up, Flat(spot - Neck).normalized);
        tail.Shown = true;
        CombatSound.Play("growl", 1);
        bool glint = false;
        want = Neck + Vector3.up * 3.0f + Flat(spot - Neck).normalized * 1.2f;
        for (float t = 0; t < SweepWarn; t += Dt)
        {
            warnTail = 1;
            tailAt = spot + side * Mathf.Lerp(9, 5.2f, t / SweepWarn) + Vector3.up * Mathf.Lerp(0, 3.4f, Mathf.Min(1, t * 2));
            if (!glint && t > SweepWarn - .4f) { glint = true; CombatFx.Glint(tailAt, true); CombatSound.Play("danger", .8f); }
            yield return null;
        }
        warnTail = 0;
        bool hit = false;
        CombatSound.Play("swing2", 1);
        for (float t = 0; t < SweepLast; t += Dt)
        {
            float u = t / SweepLast;
            tailAt = spot + side * Mathf.Lerp(5.2f, -6.5f, u) + Vector3.up * Mathf.Lerp(1.6f, .7f, Mathf.Sin(u * Mathf.PI));
            if (!hit && Flat(player.transform.position - tailAt).magnitude < 2.0f) { hit = true; player.Combat.Receive(new Damage { amount = sweep, unblockable = true, point = player.transform.position + Vector3.up, direction = -side, source = tail.gameObject }); }
            yield return null;
        }
        CombatFx.Slam(spot, -side);
        SakuraWorld.Ripple(spot, 2.4f);
        player.View.Shake(.12f);
        // 尾を振り切った。頭は鏡影の脇へ倒れ込む。鏡影を岸ぎわに置いても、首もとの石に刃が届く
        Go(Act.Open);
        stare = null;
        var way = Flat(spot - Neck).normalized;
        want = spot + way * .5f - side * 1.1f + Vector3.up * 1.25f;
        wantDir = (way + Vector3.down * .25f).normalized;
        Gem.Live = true;
        Swept?.Invoke();
        for (float t = 0; t < OpenTime && !Cracked; t += Dt) { tailAt = Vector3.Lerp(tailAt, spot - side * 9 - Vector3.up * 2, 2 * Dt); yield return null; }
        Gem.Live = false;
        tail.Shown = false;
        if (!Cracked) Missed?.Invoke();
        else yield return Wait(.6f);
    }

    /// <summary>演出のために、尾を from から at へ動かしておく</summary>
    public void Tail(Vector3? at) { tail.Shown = at.HasValue; if (at.HasValue) tailAt = at.Value; }

    void Update()
    {
        float dt = Dt;
        time += dt;
        if (!body.Shown) return;
        if (Now is Act.Watch or Act.Away && !stopped) { wantDir = ((stare ?? player.transform.position + Vector3.up) - head).normalized; }
        else if (stare.HasValue && Now == Act.Sweep) wantDir = (stare.Value - head).normalized;
        if (Now != Act.Bite) { head = Vector3.Lerp(head, want + Vector3.up * (.10f * Mathf.Sin(Time.time * 1.7f)), 1 - Mathf.Exp(-(Now == Act.Open ? 9 : 5) * dt)); dir = Vector3.Slerp(dir, wantDir, 1 - Mathf.Exp(-7 * dt)); }
        if (dir.sqrMagnitude < .01f) dir = Vector3.forward;
        // とぐろ: ふだんは据えた所。遠くを噛むときは水の中を滑って追い、頭が沈めばいっしょに沈む
        var reach = Flat(head - Neck);
        var spot = Neck + Vector3.ClampMagnitude(reach.normalized * Mathf.Max(0, reach.magnitude - 4), Roam);
        if (Keep.HasValue) { var d = Flat(spot - Keep.Value); if (d.magnitude < 4.2f) spot += d.normalized * (4.2f - d.magnitude); }
        seat = Vector3.Lerp(seat, spot, 1 - Mathf.Exp(-(Now == Act.Bite ? 14 : 3) * dt));
        var look = Flat(head - seat).magnitude > 1 ? Flat(head - seat).normalized : Flat(dir).sqrMagnitude > .01f ? Flat(dir).normalized : yaw;
        yaw = Vector3.Slerp(yaw, look, 1 - Mathf.Exp(-(Now == Act.Bite ? 12 : 3.5f) * dt)).normalized;
        rise = Mathf.MoveTowards(rise, 1, dt / 1.7f);
        float under = Mathf.Max(Mathf.Clamp(Neck.y + .4f - head.y, 0, 6) * 1.3f, 6.5f * (1 - Mathf.SmoothStep(0, 1, rise)));
        if (under > 0 && Time.frameCount % 14 == 0 && under < 5.5f) SakuraWorld.Ripple(seat + yaw * 2.6f, 2.4f);
        var rig = Serpent;
        rig.Base = seat + Vector3.down * (Sunk + under); rig.Toward = yaw; rig.Floor = Neck.y + .12f - under;
        mound.transform.position = rig.Base; mound.enabled = under < 1.5f;
        // 首: とぐろの生え際から立ち上がり、反って、頭へ
        var crown = head + Vector3.down * (6.5f * (1 - Mathf.SmoothStep(0, 1, rise)));
        var foot = rig.Base + rig.Foot; var nape = crown - dir * rig.ahead;
        float bow = (nape - foot).magnitude;
        Vector3 m0 = -dir * bow * 1.5f, m1 = (Vector3.down - yaw * .45f) * bow * 1.5f;
        path.Clear(); path.Add(crown); path.Add(nape);
        for (int i = 1; i < 6; i++)
        {
            float t = i / 6f, u = 1 - t;
            path.Add((1 + 2 * t) * u * u * nape + t * u * u * m0 + t * t * (3 - 2 * t) * foot - t * t * u * m1);
        }
        path.Add(foot); path.Add(foot + Vector3.down * 1.2f);
        Clip(rig);
        body.Jaw = Mathf.Lerp(body.Jaw, jaw, 1 - Mathf.Exp(-14 * dt));
        body.Lay(path, dir);                  // 首の長さは、ひとつ前のコマの道のりでよい
        rig.NeckLong = body.Far(7);
        Drag(dt);
        if (tail.Shown)
        {
            var root = seat + Vector3.down * 3;
            var mid = Vector3.Lerp(root, tailAt, .55f) + Vector3.up * 3.2f;
            // 尾の先の細い所が、狙った所を通るように、余りは水の中へ畳んでおく
            for (int i = 0; i < 3; i++)
            {
                path.Clear(); path.Add(root + Vector3.down * fold); path.Add(root); path.Add(mid); path.Add(tailAt); path.Add(tailAt + (tailAt - mid).normalized * 4 + Vector3.down * .5f);
                tail.Lay(path, Vector3.down);
                float off = 21 - tail.Far(3);     // 長さ 24 m のうち、先の 3 m が狙った所の向こうへ出る
                if (Mathf.Abs(off) < .15f || off < 0 && fold <= .5f) break;
                fold = Mathf.Max(.5f, fold + off);
            }
        }
        gem.position = body.Belly(1.9f, .44f);
        gem.localScale = Vector3.one * (1.5f + .10f * Mathf.Sin(Time.time * 5));
        // 水に映る石は、とぐろに隠れないよう、いつも手前の水面に見える
        var glass = Flat(gem.position - seat); if (glass.magnitude < Wide + .5f) glass = Toward() * (Wide + .5f);
        waterGem.position = new Vector3(seat.x + glass.x, Mathf.Min(gem.position.y, Neck.y) - .02f, seat.z + glass.z);
        waterGem.localScale = new Vector3(1.8f, .05f, 1.8f) * (1 + .15f * Mathf.Sin(Time.time * 4) + shine * 1.6f);
        shine = Mathf.MoveTowards(shine, 0, dt * .8f);
        if ((crack > 0 || Scarred && gem.gameObject.activeSelf) && Time.frameCount % 6 == 0) CombatFx.Mote(gem.position);
    }

    // 作り込まれた動きを、いまの攻め手の時間に合わせて重ねる。噛みつきは、いちばん伸びる瞬間を当たる瞬間にそろえる
    void Clip(SerpentRig rig)
    {
        const float Coil = .50f, Peak = .70f;                                    // 元の「噛みつき」で、縮んだ所と伸び切る所
        switch (Now)
        {
            case Act.Rear: rig.Play(SerpentRig.Clip.Threat, time / Warn * 1.13f); break;
            case Act.Sweep: rig.Play(SerpentRig.Clip.Threat, 1.13f + Mathf.PingPong(time * .8f, .8f)); break;
            case Act.Bite: rig.Play(SerpentRig.Clip.Strike, Mathf.Lerp(Coil, Peak, time / Strike)); break;
            case Act.Low or Act.Reel when time < 1.1f: rig.Play(SerpentRig.Clip.Strike, Peak + time * .8f); break;
            default: rig.Play(SerpentRig.Clip.Idle, Time.time); break;
        }
    }

    // とぐろから続く胴。道が変わったら、跳ばずに滑らせる
    void Drag(float dt)
    {
        coil.Shown = Trail.Length > 1 && rise > .7f;
        if (Trail.Length < 2) { line = null; return; }
        bool first = line == null;
        line ??= new Vector3[26];
        float all = 0; var from = seat + Vector3.down * .5f;
        Vector3 Node(int i) => i == 0 ? from : Trail[i - 1];
        for (int i = 0; i < Trail.Length; i++) all += (Node(i + 1) - Node(i)).magnitude;
        int k = 0; float past = 0, leg = (Node(1) - Node(0)).magnitude;
        for (int i = 0; i < line.Length; i++)
        {
            float s = all * i / (line.Length - 1);
            while (k < Trail.Length - 1 && s > past + leg) { past += leg; k++; leg = (Node(k + 1) - Node(k)).magnitude; }
            var to = Vector3.Lerp(Node(k), Node(k + 1), leg > 0 ? (s - past) / leg : 0);
            line[i] = first ? to : Vector3.Lerp(line[i], to, 1 - Mathf.Exp(-4.5f * dt));
        }
        coil.Lay(line, line[0] - line[1]);
    }
}
