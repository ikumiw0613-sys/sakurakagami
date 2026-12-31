using System.Collections;
using UnityEngine;

// 第八幕: 水鏡の迷宮。蓮華の湿地、水没回廊、逆さの社、地下水路、大水門前。仕掛けそのものは前からあるものを使う
public partial class SuikyoStory
{
    static readonly Vector3 Look = new Vector3(79, 6.2f, 11.4f), Aligned = new Vector3(79, 6.2f, 9.9f);     // 見通し台と、鳥居が社に重なる所
    static readonly Vector3 Stairs = new Vector3(8, 3, 12.6f);
    static readonly Vector3 SideAt = new Vector3(17.0f, 5.3f, 81.4f);                                       // 脇の水路の戸
    static readonly Vector3[] Koi = { new Vector3(26, 1.2f, -35), new Vector3(36, 1.2f, -32), new Vector3(47, 1.2f, -28), new Vector3(58, 1.2f, -24), new Vector3(69, 1.2f, -14) };
    const float CrabEast = 6.0f, BoardX = -13.6f;
    /// <summary>地下の広間の、東西に延びる道。x から z を引く</summary>
    static Vector3 Hall(float x) => Actor.Snap(new Vector3(x, -6.2f, x > -6 ? Mathf.Lerp(59, 60, (x + 6) / 20) : Mathf.Lerp(59, 55, (-6 - x) / 19)));

    // ---- 翌朝の作戦 ----
    IEnumerator Maze()
    {
        Goal = null;
        T("絵図").gameObject.SetActive(true); T("父の刀").gameObject.SetActive(false);
        T("絵図").position = Actor.Snap(MillFront + new Vector3(1.2f, 0, -.7f)) + Vector3.up * .03f;
        nagi.Place(MillFront + new Vector3(2.1f, 0, -1.3f), T("絵図").position); shizuku.Place(MillFront + new Vector3(2.9f, 0, -.7f), T("絵図").position); mio.Place(MillFront + new Vector3(1.5f, 0, .9f), T("絵図").position);
        yield return Talk("plan");
        // 澪が布をほどき、父の刀を返す
        bool given = false;
        yield return Film(3.0f, t =>
        {
            mio.Walk(P + Flat(mio.transform.position - P).normalized * 1.15f, P, 2);
            Face(mio.transform.position);
            if (t > 1.5f && !given) { given = true; Wood(false); CombatSound.Play("sheathe", .9f); }
            var m = (P + mio.transform.position) / 2 + Vector3.up; var s = Vector3.Cross(Vector3.up, Flat(mio.transform.position - P).normalized);
            Shoot(Clear(m, m + s * 2.6f, m - s * 2.6f), m, 40);
        }, 1);
        Wood(false);
        mio.Stay(P);
        // 湿地へ
        Goal = "marsh2";
        Side(Fish());
        yield return Reach(chapter.Find("marsh").at, 6);
        Away(mio, nagi, shizuku); T("絵図").gameObject.SetActive(false);
        yield return Talk("legs");
        // 振り返ると、背後の杭に鏡影が立っている
        var back = P - player.transform.forward * 2.6f;
        var turn = player.transform.rotation;
        yield return Film(2.2f, t =>
        {
            if (!Mirror.images[0].Alive) Mirror.images[0].Appear(Actor.Snap(back), turn, null, null, Mirror, Mirror.Solid);
            Face(t < .7f ? P + turn * Vector3.forward : back);
            Shoot(P + turn * new Vector3(1.5f, 1.55f, 2.4f), P + turn * new Vector3(-.2f, 1.1f, -1.2f), 42);
        }, 3);
        atori.Ahead = new Vector3(42, 2.5f, -28);
        Goal = "cloister";
        yield return Reach(chapter.Find("cloister").at, 6);
        atori.Ahead = null;
        Goal = "bridge";
        yield return Until(() => bridge.Moved);
        Goal = "view";
        yield return Reach(Look, 6);
    }
    void Away(params Actor[] who) { foreach (var a in who) a.Show(false); }

    // 花流しの鯉: 次に渡る石のそばで跳ねる
    IEnumerator Fish()
    {
        koi.Grounded = false;
        koi.Show(true);
        int i = 0;
        float t = 0;
        Vector3 a = Koi[0], b = Koi[0];
        while (Now == Maku.Maze && P.x < 78)
        {
            t += Time.deltaTime;
            if (t > 3.2f || a == b)
            {
                t = 0;
                while (i + 1 < Koi.Length && Koi[i].x < P.x + 4) i++;
                float y = Water.Marsh;
                a = Koi[i] + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-1.5f, 1.5f)); a.y = y; b = a + new Vector3(2.4f, 0, 1.2f);
                if (Far(P, a) < 26) CombatSound.Play("splash", Mathf.Lerp(.7f, .2f, Far(P, a) / 26));
                SakuraWorld.Ripple(a, 1.4f);
            }
            float u = Mathf.Clamp01(t / 1.1f);
            var p = Vector3.Lerp(a, b, u); p.y += Mathf.Sin(u * Mathf.PI) * 1.5f - .5f;
            koi.transform.position = p;
            koi.transform.rotation = Quaternion.LookRotation(b - a + Vector3.up * (Mathf.Cos(u * Mathf.PI) * 3.2f));
            if (t >= 1.1f && t - Time.deltaTime < 1.1f) SakuraWorld.Ripple(b, 1.8f);
            yield return null;
        }
        koi.Show(false);
    }

    // ---- 逆さの社 ----
    IEnumerator Torii()
    {
        Goal = "view";
        koi.Show(false);
        otter.Place(Look + new Vector3(-1.6f, 0, -.9f), new Vector3(-1.3f, 6, 22.7f));
        T("石蓋").gameObject.SetActive(true); T("石蓋").position = lid;
        yield return Reach(Look, 4.2f);
        yield return Talk("otter");
        Goal = "align";
        story.Note("note_align", 9);
        float held = 0, lost = 0;
        while (held < .7f)
        {
            float off = Mathf.Abs(P.z - Aligned.z);
            var sight = Flat(new Vector3(-1.3f, 0, 22.7f) - P).normalized;
            bool on = P.x > 73 && P.x < 85.5f && P.y > 5 && Mathf.Abs(Vector3.SignedAngle(sight, Flat(new Vector3(-22, 0, 26) - P), Vector3.up)) < .42f && Vector3.Dot(Flat(player.View.cam.transform.forward).normalized, sight) > .72f;
            held = on ? held + Time.deltaTime : 0;
            lost += Time.deltaTime;
            otter.Stay(new Vector3(-1.3f, 6, 22.7f));
            if (lost > 16) { lost = 0; story.Note("note_align", 8); atori.Ahead = new Vector3(P.x, 0, Aligned.z); }   // 迷っていれば、アトリが合う所へ飛ぶ
            if (off < .3f) atori.Ahead = null;
            yield return null;
        }
        atori.Ahead = null;
        CombatSound.Play("bell", 1);
        var stone = T("石蓋");
        yield return Film(5.4f, t =>
        {
            if (t < 2.2f) { var eye = P + Vector3.up * 1.5f; var to = (new Vector3(-10, 1, 24) - eye).normalized; Shoot(eye + to * t * .5f, eye + to * 20, 26 - t * 2); }
            else Shoot(new Vector3(12.8f, 6.0f, 8.6f), new Vector3(8, 2.6f, 15.2f), 46);
            float u = Mathf.SmoothStep(0, 1, (t - 2.9f) / 2);
            stone.position = lid + new Vector3(3.9f, -.02f, 0) * u;
            if (t > 2.9f && t - Time.deltaTime <= 2.9f) { CombatSound.Play("garden_door", 1); player.View.Shake(.08f); SakuraWorld.Ripple(new Vector3(-1, 0, 20), 3); }
        });
        Goal = "shrine";
        Away(otter);
        mio.Place(Stairs + new Vector3(2.6f, 0, -1.4f), Stairs);
        yield return Reach(Stairs, 5);
    }

    // ---- 地下水路 ----
    IEnumerator Under()
    {
        Goal = "gate";
        T("石蓋").position = lid + new Vector3(3.9f, -.02f, 0);
        T("点検板").gameObject.SetActive(true); T("点検板").localRotation = shut ??= T("点検板").localRotation; T("点検板").position = Hall(BoardX);
        if (!mio.Shown) mio.Place(Stairs + new Vector3(2.6f, 0, -1.4f), P);
        yield return Reach(Stairs, 5);
        yield return Talk("stairs");
        mio.Stay(null);
        Side(Drift());
        crab.Place(Hall(-6), Hall(8));
        yield return Until(() => P.y < -5 && P.z > 52);
        Away(mio);
        yield return Crab();
        yield return Reach(chapter.Find("gate").at, 6);
        Away(kasa);
        player.Combat.Health.floor = 0;   // 蟹のあとで傘海月に触れると、また下限が付く。決戦まで持ち越さない
    }
    Quaternion? shut;

    // 傘海月: 水路を行き来し、右へ左へ揺れる。触れると痺れる
    static readonly Vector3 KasaA = new Vector3(16.8f, -6.6f, 42.2f), KasaB = new Vector3(25.4f, -6.6f, 49.4f);
    IEnumerator Drift()
    {
        kasa.Grounded = false;
        kasa.Show(true);
        var along = Flat(KasaB - KasaA).normalized; var side = Vector3.Cross(Vector3.up, along);
        float t = 0, sting = 0;
        bool told = false;
        while (Now == Maku.Under)
        {
            t += Time.deltaTime; sting -= Time.deltaTime;
            var p = Vector3.Lerp(KasaA, KasaB, .5f - .5f * Mathf.Cos(t * .42f)) + side * (1.15f * Mathf.Sin(t * .9f));
            p.y = -6.6f + .35f + .14f * Mathf.Sin(t * 1.7f);
            kasa.transform.SetPositionAndRotation(p, Quaternion.LookRotation(along) * Quaternion.Euler(0, 0, 6 * Mathf.Cos(t * .9f)));
            if (P.y < -4 && Far(P, p) < 11 && !told) { told = true; story.Note("note_kasa", 7); }
            if (Mathf.Abs(P.y - p.y) < 2 && Far(P, p) < .72f && sting <= 0)
            {
                sting = 1.6f;
                CombatFx.Flash(p + Vector3.up, 1.2f);
                player.Combat.Health.floor = 20;
                player.Combat.Receive(new Damage { amount = 7, unblockable = true, point = P + Vector3.up * 1.2f, direction = Flat(P - p).sqrMagnitude < .01f ? -player.transform.forward : Flat(P - p).normalized, source = kasa.gameObject });
            }
            yield return null;
        }
        kasa.Show(false);
    }

    // 水門蟹: 板の前で突進を誘う。まっすぐにしか走れない
    public int Charges { get; private set; }
    IEnumerator Crab()
    {
        Beat = "蟹";
        story.Note("note_crab", 9);
        player.Combat.Health.floor = 20;
        float x = -6;
        bool broken = false;
        Charges = 0;
        while (!broken)
        {
            // 狙う: 相手の方へ向き、鋏を上げる
            crab.Place(Hall(x), P);
            for (float t = 0; ; t += Time.deltaTime)
            {
                bool near = P.y < -4 && Mathf.Abs(P.x - x) < 11 && P.x < 14.5f && P.z > 53;
                if (!near) t = 0;
                // 広間に入った相手が遠ければ、歩いて寄る。壊す板より奥へは行かない
                bool far = !near && P.y < -4 && P.z > 53 && P.x > BoardX - 1;
                if (far) { x = Mathf.MoveTowards(x, Mathf.Clamp(P.x + Mathf.Sign(x - P.x) * 9, -6, CrabEast + 4), 3.2f * Time.deltaTime); crab.transform.position = Hall(x); }
                crab.Stay(P);
                if (near && t > .9f && t - Time.deltaTime <= .9f) { CombatFx.Glint(crab.Eye, true); CombatSound.Play("danger", .7f); }
                if (t > 1.35f) break;
                yield return null;
            }
            Charges++;
            float dir = Mathf.Sign(P.x - x), end = dir < 0 ? BoardX + 1.0f : Mathf.Min(CrabEast + 4, P.x + 5);
            CombatSound.Play("dash", .9f);
            bool hit = false;
            while ((end - x) * dir > .05f)
            {
                x = Mathf.MoveTowards(x, end, 11 * Time.deltaTime);
                var p = Hall(x);
                crab.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Flat(Hall(x + dir) - p)));
                if (Time.frameCount % 4 == 0) CombatFx.Step(p, Vector3.right * -dir);
                if (!hit && Far(P, p) < 1.25f && Mathf.Abs(P.y - p.y) < 1.2f)
                {
                    var r = player.Combat.Receive(new Damage { amount = 12, unblockable = true, point = P + Vector3.up, direction = Vector3.right * dir, source = crab.gameObject });
                    if (r == HitResult.Hit) { hit = true; player.Motor.Nudge(Vector3.right * dir * 1.5f); }
                }
                yield return null;
            }
            if (dir < 0)
            {
                broken = true;
                CombatSound.Play("break", 1); CombatSound.Play("crack", 1); player.View.Shake(.25f);
                CombatFx.Slam(Hall(BoardX), Vector3.left);
                T("点検板").gameObject.SetActive(false); T("割れた板").gameObject.SetActive(true); T("割れた板").position = Hall(BoardX - 1.6f);
                crab.Walk(Hall(BoardX - 3.4f), Hall(BoardX - 8), 2);
            }
            else { CombatSound.Play("hit2", .7f); player.View.Shake(.08f); if (Charges % 3 == 0) story.Note("note_crab", 7); }
            yield return Pause(1.3f);
        }
        crab.Stay(null);
        yield return Pause(1);
        // 頭を打った蟹は、穴の縁でのびている
        player.Combat.Health.floor = 0;
        player.Combat.Health.Restore();
    }

    // ---- 大水門前 ----
    bool opened;
    IEnumerator Gate()
    {
        Goal = "gate";
        yield return Reach(chapter.Find("gate").at, 7);
        var light = T("流れる灯");
        yield return Talk("crescent");
        // 閉じた格子の奥を、灯りが一つ流れていく
        light.gameObject.SetActive(true);
        yield return Film(4.6f, t =>
        {
            var pane = T("格子窓");
            light.position = pane.TransformPoint(Mathf.Lerp(-1.5f, 1.5f, Mathf.Clamp01((t - .8f) / 3.2f)), .05f * Mathf.Sin(t * 3) - .25f, .10f);
            light.gameObject.SetActive(t > .8f && t < 4.0f);
            Shoot(pane.position - pane.forward * (6.5f - t * .5f) + new Vector3(-1.2f, .1f, 0), pane.position + Vector3.right * (t * .12f), 34);
        });
        light.gameObject.SetActive(false);
        Goal = "pier";
        yield return Until(() => pier.Moved);
        yield return Until(() => pier.Done);
        Goal = "side";
        yield return Until(() => opened);
        CombatSound.Play("garden_wood", .9f);
        var wet = T("溝の水"); var door = T("脇の戸");
        var shutAt = door.localPosition;
        var way = Flat(SideEnd - SideAt).normalized;
        mio.Place(SideEnd + way * 1.0f, SideAt);
        mio.Rest = true;
        wet.gameObject.SetActive(true);
        var thread = T("水の粒");
        yield return Film(5.2f, t =>
        {
            door.localPosition = shutAt + Vector3.up * (.42f * Mathf.SmoothStep(0, 1, t / .9f));
            wet.localScale = new Vector3(1, 1, Mathf.Clamp01((t - .6f) / 2.4f) + .001f);
            if (t < 3.2f) { var p = Vector3.Lerp(SideAt, SideEnd, Mathf.Clamp01((t - .6f) / 2.4f)); Shoot(p + new Vector3(3.2f, 3.0f, -3.8f), p + way * .8f, 46); }
            else
            {
                var hand = mio.Eye + mio.Forward * .45f - Vector3.up * .28f; float a = t * 7;
                thread.gameObject.SetActive(true); thread.localScale = Vector3.one * .4f;
                thread.position = hand + new Vector3(Mathf.Cos(a) * .10f, .05f * Mathf.Sin(a * .5f), Mathf.Sin(a) * .10f);
                mio.Gaze = hand;
                var (e, l, f) = Frame("澪+", t); Shoot(e, l, f);
            }
            if (t > .6f && t - Time.deltaTime <= .6f) CombatSound.Play("splash", .7f);
        });
        thread.gameObject.SetActive(false);
        door.localPosition = shutAt + Vector3.up * .42f; wet.localScale = Vector3.one;
        player.Motor.Face(mio.transform.position - P, 999, 1);
        yield return Talk("stream");
        Goal = "pool";
        mio.gap = 2.2f;
        mio.Follow();
        yield return Reach(new Vector3(62, 8, 88), 4.5f);
    }
    static readonly Vector3 SideEnd = new Vector3(9.6f, 4.9f, 74.6f);
}
