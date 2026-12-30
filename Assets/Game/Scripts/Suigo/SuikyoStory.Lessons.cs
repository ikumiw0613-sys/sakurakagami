using System;
using System.Collections;
using UnityEngine;

// 第七幕: 木刀での六つの稽古と、川辺の夕食。しくじったら、その動作だけをもう一度
public partial class SuikyoStory
{
    static readonly Vector3 Sand = new Vector3(-56.5f, 1.2f, -4.0f);                       // 間合いと弾き
    static readonly Vector3[] Slope = { new Vector3(-71.6f, 1.1f, 2.2f), new Vector3(-74.8f, 1.5f, 7.8f), new Vector3(-79.0f, 2.3f, 13.6f), new Vector3(-84, 3.4f, 16.8f), new Vector3(-91.5f, 4.8f, 18.6f) };   // 丸太の斜面(下から上)
    static readonly Vector3 Stake = new Vector3(8, 1.1f, -33), Mark = new Vector3(17, 1.6f, -33);   // 鏡影を残す杭と、離れる先
    static readonly Vector3 Grove = new Vector3(101, 6.4f, -47);                           // 竹林
    static readonly Vector3 Fire = new Vector3(-61.0f, 1.0f, -7.2f);                       // 川辺の炉

    /// <summary>自動テスト用: 稽古のしくじりと成功の数</summary>
    public int Misses { get; private set; }
    public int Passes { get; private set; }

    void Good(string sound = "perfect") { Passes++; CombatSound.Play(sound, .7f); CombatFx.Petals(P + Vector3.up * 1.3f, Vector3.up, 30, 3); }

    // 稽古の前: 体力を戻し、倒れないようにする
    void Ready(Vector3 mioAt)
    {
        player.Combat.Health.Restore();
        player.Combat.Health.floor = 25;
        if (!mio.Shown || Far(mio.transform.position, mioAt) > 14) mio.Place(mioAt, P); else mio.Walk(mioAt, P, 3);
    }

    // ---- 間合い ----
    IEnumerator Lesson1()
    {
        Goal = "lesson";
        T("線").gameObject.SetActive(true); T("竹").gameObject.SetActive(true); T("父の刀").gameObject.SetActive(true);
        Ready(Sand + new Vector3(1.5f, 0, .9f));
        yield return Talk("pupil");
        story.Note("note_l1", 9);
        var tip = T("竹"); int good = 0; float quiet = 0;
        var part = Bind("竹の先", tip, new Vector3(0, 1.25f, 0), .34f);
        part.Clear();
        part.Cut = d =>
        {
            if (quiet > 0) return false;
            quiet = .7f;
            sway = 1;
            if (Far(P, tip.position) < 1.08f) { Misses++; spar.Poke(); player.Combat.Protect(.3f); story.Note("note_l1_deep", 6); return true; }
            good++; CombatSound.Play("hit2", .7f); CombatFx.Sparks(d.point, d.direction, 14, .7f);
            return true;
        };
        for (float t = 0; good < 2;)
        {
            t += Time.deltaTime; quiet -= Time.deltaTime; sway = Mathf.MoveTowards(sway, 0, Time.deltaTime);
            tip.localRotation = Quaternion.Euler(9 * Mathf.Sin(t * 1.7f) + 26 * sway * Mathf.Sin(t * 22), 0, 11 * Mathf.Sin(t * 1.2f));
            if (t > 24) { t = 0; story.Note("note_l1", 8); }
            yield return null;
        }
        Good();
        yield return Pause(.9f);
    }
    float sway;

    // 斬れる所を、名前ごとに一つだけ作って使い回す
    readonly System.Collections.Generic.Dictionary<string, Part> parts = new System.Collections.Generic.Dictionary<string, Part>();
    Part Bind(string name, Transform on, Vector3 at, float radius)
    {
        if (!parts.TryGetValue(name, out var p)) parts[name] = p = Part.On(on, radius, null);
        p.transform.localPosition = at;
        p.Live = true;
        return p;
    }

    // ---- 弾き ----
    IEnumerator Lesson2()
    {
        Goal = "lesson";
        T("竹").gameObject.SetActive(false);
        Ready(Sand);
        yield return Until(() => mio.Arrived);
        story.Note("note_l2", 8);
        spar.On(true);
        spar.Touched = _ => { CombatSound.Play("guard", .6f); return false; };
        player.Combat.Foe = spar;
        player.Combat.Draw();
        player.Combat.LockOn();
        int parried = 0, tries = 0;
        bool sharp = false;
        yield return Pause(1.2f);
        while (true)
        {
            if (Far(P, mio.transform.position) > 2.7f) { mio.Walk(P + Flat(mio.transform.position - P).normalized * 2.1f, P, 3.2f); yield return Until(() => Far(P, mio.transform.position) < 2.8f || mio.Arrived); yield return null; continue; }
            yield return spar.Swing(sharp ? 1.15f : .9f, .9f);
            bool good = spar.Last is HitResult.Parried or HitResult.Perfect;
            if (!sharp)
            {
                if (good) parried++; else Misses++;
                if (parried < 2) continue;
                sharp = true; tries = 0;
                Good("parry");
                player.Combat.Health.Restore();
                story.Note("note_l2_perfect", 8);
                yield return Pause(1);
                continue;
            }
            tries++;
            if (spar.Last == HitResult.Perfect || tries > 6 && good) break;   // 続けてしくじるなら、弾けたところで次へ進める
            Misses++;
            if (tries % 3 == 0) { player.Combat.Health.Restore(); story.Note("note_l2_perfect", 7); }
        }
        spar.On(false);
        Good();
        yield return Pause(1);
        yield return Turn(Maku.Lesson3);
    }

    // ---- 見切り ----
    Vector3 OnSlope(float s, out Vector3 way)
    {
        for (int i = 0; i + 1 < Slope.Length; i++)
        {
            var d = Flat(Slope[i + 1] - Slope[i]);
            if (s <= d.magnitude || i + 2 == Slope.Length) { way = d.normalized; return Actor.Snap(Slope[i] + Vector3.ClampMagnitude(d, Mathf.Max(0, s)) + Vector3.up * .5f); }
            s -= d.magnitude;
        }
        way = Vector3.forward;
        return Slope[0];
    }
    float SlopeLong { get { float l = 0; for (int i = 0; i + 1 < Slope.Length; i++) l += Far(Slope[i], Slope[i + 1]); return l; } }

    IEnumerator Lesson3()
    {
        Goal = "slope";
        float top = SlopeLong;
        Ready(OnSlope(top, out _) + new Vector3(-1.2f, 0, .4f));
        mio.Stay(Slope[0]);
        story.Note("note_l3", 8);
        var logs = new[] { T("丸太1"), T("丸太2") };
        float[] at = { -9, -9 };
        float wait = 1.6f;
        bool told = false;
        while (Far(P, Slope[^1]) > 2.6f)
        {
            float dt = Time.deltaTime * CombatTime.World;
            wait -= dt;
            if (wait <= 0) { wait = 5.4f; at[0] = top - 1.2f; at[1] = top + 4.4f; CombatSound.Play("garden_wood", .8f); }   // 二本目は、一本目の陰から遅れて来る
            for (int i = 0; i < 2; i++)
            {
                bool on = at[i] > .2f;
                if (logs[i].gameObject.activeSelf != on) logs[i].gameObject.SetActive(on);
                if (!on) continue;
                at[i] -= 6.0f * dt;
                var p = OnSlope(Mathf.Min(at[i], top), out var way);
                logs[i].SetPositionAndRotation(p + Vector3.up * .30f, Quaternion.LookRotation(way) * Quaternion.Euler(-at[i] / .30f * Mathf.Rad2Deg, 0, 0));
                var d = P - p;
                float along = Vector3.Dot(Flat(d), way), side = Vector3.Dot(Flat(d), Vector3.Cross(Vector3.up, way));
                if (Mathf.Abs(along) > .55f || Mathf.Abs(side) > 1.75f || d.y > .62f || at[i] > top) continue;
                var r = player.Combat.Receive(new Damage { amount = 8, unblockable = true, point = P + Vector3.up * .5f, direction = -way, source = logs[i].gameObject });
                if (r != HitResult.Hit) continue;
                Misses++;
                player.Motor.Nudge(-way * 2.2f);
                if (!told) { told = true; story.Note("note_l3_next", 6); }
            }
            if (player.Combat.Health.Current < 40) player.Combat.Health.Restore();
            yield return null;
        }
        foreach (var l in logs) l.gameObject.SetActive(false);
        Good();
        yield return Pause(.8f);
        yield return Turn(Maku.Lesson4);
    }

    // ---- 鏡転 ----
    IEnumerator Lesson4()
    {
        Goal = "stake";
        T("杭").gameObject.SetActive(true); T("鈴").gameObject.SetActive(true); T("印").gameObject.SetActive(true);
        Ready(Stake + new Vector3(-.4f, 0, 2.3f));
        story.Note("note_l4", 9);
        var bell = Bind("鈴の音", T("鈴"), new Vector3(0, 1.25f, 0), .55f);
        bool rung = false;
        bell.Cut = d => { CombatSound.Play("bell", .9f); CombatFx.Sparks(d.point, Vector3.up, 12, .6f); rung = true; return true; };
        while (true)
        {
            // 杭のそばに鏡影を残し、印まで離れるのを待つ
            for (float t = 0; ; t += Time.deltaTime)
            {
                var g = Mirror.Latest;
                if (g && Far(g.transform.position, Stake) < 3.2f && Far(P, Mark) < 3.4f) break;
                if (t > 14) { t = 0; story.Note("note_l4", 8); }
                yield return null;
            }
            story.Note("note_l4_wait", 6);
            var from = Mirror.Latest.transform.position;
            Side(spar.Swing(1.5f, 1.8f, from));
            float back = -1, clock = 0;
            bool early = false;
            while (clock < 4.4f)
            {
                clock += Time.deltaTime * CombatTime.World;
                if (back < 0 && Far(P, from) < 1.6f) { back = clock; early = spar.Now is MioFighter.Act.Wind or MioFighter.Act.Swing; rung = false; if (early) break; }
                if (back >= 0 && rung) break;
                yield return null;
            }
            if (back >= 0 && !early)
            {
                // 穂先を見送って戻れた。背後の鈴を鳴らせば合格
                for (float t = 0; !rung && t < 12; t += Time.deltaTime) yield return null;
                if (rung) break;
            }
            Misses++;
            yield return Until(() => spar.Now == MioFighter.Act.Idle);
            if (player.Combat.Health.Current < 50) player.Combat.Health.Restore();
            story.Note(early ? "note_l4_early" : "note_l4", 7);
        }
        Good();
        yield return Until(() => spar.Now == MioFighter.Act.Idle);
        yield return Pause(.6f);
        yield return Turn(Maku.Lesson5);
    }

    // ---- 複数の方向から ----
    IEnumerator Lesson5()
    {
        Goal = "bamboo";
        Ready(Grove + new Vector3(-3.4f, 0, 2.8f));
        story.Note("note_l5", 9);
        var turn = new[] { 25f, 145f, 265f };
        var left = new[] { true, true, true };
        var push = new float[3];
        int down = 0;
        for (int i = 0; i < 3; i++)
        {
            int me = i;
            var pole = T("竿" + (i + 1)); pole.gameObject.SetActive(true);
            var cloth = T("布" + (i + 1)); cloth.gameObject.SetActive(true);
            cloth.localPosition = Vector3.zero; cloth.localRotation = Quaternion.identity;
            var spot = Grove + Quaternion.Euler(0, turn[i], 0) * Vector3.forward * 3.5f;
            folk[i].who.Place(spot, Grove);
            Bind("布の当たり" + i, pole, new Vector3(0, -.15f, 2.42f), .48f).Cut = d => { if (!left[me]) return false; left[me] = false; down++; CombatSound.Play("petal_drop", .8f); CombatSound.Play("hit2", .6f); CombatFx.Petals(d.point, d.direction, 12, 3); return true; };
        }
        yield return Until(() => Far(P, Grove) < 3.4f);
        int who = 0; float time = -.6f; bool struck = false;
        while (down < 3)
        {
            float dt = Time.deltaTime * CombatTime.World;
            time += dt;
            if (time > 2.3f || !left[who]) { time = 0; struck = false; do who = (who + 1) % 3; while (!left[who]); }
            for (int i = 0; i < 3; i++)
            {
                var pole = T("竿" + (i + 1)); var k = folk[i].who;
                // 突き出す: 構えて(光る) → 伸ばして、しばらくそのまま → 引く
                float want = i == who && left[i] ? time < .7f ? -.35f : time < 1.7f ? 1.15f : 0 : 0;
                push[i] = Mathf.MoveTowards(push[i], want, dt * (want > 1 ? 8 : 3));
                var hand = k.transform.position + Vector3.up * .72f; var to = Flat(P - k.transform.position).normalized;
                if (time < .7f || i != who) aim5[i] = Vector3.Slerp(aim5[i].sqrMagnitude < .1f ? k.Forward : aim5[i], to, 1 - Mathf.Exp(-6 * dt)).normalized;
                k.Stay(k.transform.position + aim5[i]);
                pole.SetPositionAndRotation(hand + aim5[i] * push[i], Quaternion.LookRotation(aim5[i] + Vector3.up * .12f));
                if (!left[i]) { var c = T("布" + (i + 1)); c.position += Vector3.down * Mathf.Min(1.2f * dt, Mathf.Max(0, c.position.y - Grove.y - .1f)); }
                if (i != who || !left[i]) continue;
                var tip = pole.position + pole.forward * 2.42f;
                if (time >= .45f && time - dt < .45f) { CombatFx.Glint(tip, false); CombatSound.Play("glint", .4f); }
                if (time > .7f && time < 1.0f && !struck && Far(P, tip) < .62f)
                {
                    struck = true;
                    if (player.Combat.Receive(new Damage { amount = 4, point = tip, direction = aim5[i], source = k.gameObject }) == HitResult.Hit) Misses++;
                }
            }
            if (player.Combat.Health.Current < 45) player.Combat.Health.Restore();
            yield return null;
        }
        // 小枝をくわえたアトリが、後ろからつつく
        Vector3 f = player.transform.forward, me_ = P;
        var twig = T("小枝"); twig.gameObject.SetActive(true);
        bool hit = false;
        yield return Film(2.0f, t =>
        {
            var a = me_ - f * Mathf.Lerp(4.5f, .42f, Mathf.Clamp01(t / 1.1f)) + Vector3.up * Mathf.Lerp(2.6f, 1.5f, Mathf.Clamp01(t / 1.1f));
            atori.Perch(a, me_ + Vector3.up * 1.5f);
            twig.SetPositionAndRotation(a + Vector3.up * .2f + f * .1f, Quaternion.LookRotation(f));
            if (t > 1.1f && !hit) { hit = true; CombatSound.Play("bell", 1); CombatSound.Play("guard", .4f); player.View.Shake(.05f); }
            Shoot(me_ + f * 2.4f + Vector3.Cross(Vector3.up, f) * 1.1f + Vector3.up * 1.5f, me_ + Vector3.up * 1.3f - f * .6f, 42);
        }, 3);
        twig.gameObject.SetActive(false);
        atori.Follow();
        mio.Walk(P + f * 2.2f, P, 4);
        yield return Pause(.8f);
        Good();
        yield return Talk("bamboo");
        for (int i = 0; i < 3; i++) { T("竿" + (i + 1)).gameObject.SetActive(false); T("布" + (i + 1)).gameObject.SetActive(false); }
    }
    readonly Vector3[] aim5 = new Vector3[3];

    // ---- 最後の一本 ----
    IEnumerator Lesson6()
    {
        Goal = "bout";
        for (int i = 0; i < 3; i++) if (!folk[i].who.Shown) folk[i].who.Place(Grove + Quaternion.Euler(0, 25 + 120 * i, 0) * Vector3.forward * 5.2f, Grove); else folk[i].who.Walk(Grove + Quaternion.Euler(0, 25 + 120 * i, 0) * Vector3.forward * 5.2f, Grove, 2);
        Ready(Grove + new Vector3(0, 0, 1.6f));
        story.Note("note_l6", 10);
        spar.On(true);
        player.Combat.Foe = spar;
        player.Combat.Draw();
        player.Combat.LockOn();
        bool won = false;
        float flipped = 9;
        var was = P;
        spar.Touched = d =>
        {
            if (spar.Now == MioFighter.Act.Recover && flipped < 3.2f) { won = true; return true; }
            CombatSound.Play("guard", .8f); CombatFx.Sparks(d.point, -d.direction, 16, .8f);   // 柄で受ける
            if (missNote <= 0) { Misses++; missNote = 6; story.Note("note_l6_miss", 6); }
            return false;
        };
        Coroutine swing = null;
        float rest = 1.4f, idle = 0;
        while (!won)
        {
            float dt = Time.deltaTime * CombatTime.World;
            missNote -= dt; flipped += dt; rest -= dt; idle += dt;
            if (Far(P, was) > 2.4f) flipped = 0;   // 一瞬で移った = 鏡転
            was = P;
            var ghost = Mirror.Latest;
            bool lured = ghost && Far(ghost.transform.position, P) > 3.2f;
            if (spar.Now == MioFighter.Act.Idle && swing == null)
            {
                var goal = lured ? ghost.transform.position : P;
                if (Far(goal, mio.transform.position) > 2.5f) mio.Walk(goal + Flat(mio.transform.position - goal).normalized * 2.0f, goal, 3.6f);
                else if (rest <= 0) { mio.Stay(goal); swing = Side(One(lured, goal)); }
            }
            if (idle > 24) { idle = 0; story.Note("note_l6", 8); }
            if (player.Combat.Health.Current < 45) player.Combat.Health.Restore();
            yield return null;
        }
        IEnumerator One(bool lured, Vector3 goal)
        {
            if (lured) yield return spar.Swing(1.0f, 2.3f, goal); else yield return spar.Swing(.95f, 1.0f);
            rest = lured ? .7f : 1.6f;
            swing = null;
        }
        missNote = 0;
        if (swing != null) StopCoroutine(swing);
        spar.On(false);
        CombatTime.Slow(.5f, .3f);
        CombatFx.Flash(mio.transform.position + Vector3.up * 1.2f, 1.6f);
        Good();
        // 喜んだ喉もとに、石突が止まっている
        var f = Flat(mio.transform.position - P).sqrMagnitude > .1f ? Flat(mio.transform.position - P).normalized : player.transform.forward;
        mio.Place(P + f * 1.55f, P);
        mio.Rest = false;
        mio.Thrust = P + Vector3.up * 1.17f + f * .13f;
        Face(P + f);
        yield return Talk("touch");
        mio.Thrust = null; mio.Rest = true;
        yield return Turn(Maku.Supper);
    }
    float missNote;

    // ---- 川辺の夕食 ----
    IEnumerator Supper()
    {
        Goal = null;
        T("炉").gameObject.SetActive(true); T("炉").position = Actor.Snap(Fire);
        Vector3 my = Actor.Snap(Fire + new Vector3(-1.15f, 0, .55f)), hers = Actor.Snap(Fire + new Vector3(1.15f, 0, .55f)), eyes = Fire + new Vector3(0, 0, -1.2f);
        chapter.Move(my, 0);
        Face(eyes);
        player.Combat.Sheathe(false);
        player.Anim.Play(PlayerAnimation.Sit, 0);
        mio.Place(hers, eyes);
        mio.Armed = false;
        mio.Play(PlayerAnimation.Sit, 0);
        mio.eye = tallEye - SitDown;
        atori.Perch(Actor.Snap(Fire + new Vector3(-.05f, 0, .62f)) + Vector3.up * .02f, eyes);
        nagi.Show(false); shizuku.Show(false);
        yield return Talk("supper");
        // 焼けた皮を前に、首を傾ける。顔を見合わせて吹き出す
        yield return Film(2.4f, t => { player.Controls.Mute(1); mio.Gaze = P + Vector3.up * .8f; Shoot(Fire + new Vector3(-.2f - t * .05f, 1.0f, -2.9f), Fire + new Vector3(0, .62f, .4f), 42); if (t > .7f && t - Time.deltaTime <= .7f) atori.Ring(.6f); }, 1);
        yield return Turn(Maku.Maze);
    }
    const float SitDown = PlayerAnimation.SitDrop * 1.05f;
}
