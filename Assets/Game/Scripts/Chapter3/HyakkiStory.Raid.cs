using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第三幕: 玄風の膳(03-08)、紅葉の寝床(03-09)、夜襲(03-10)、出陣の許し(03-11)
public partial class HyakkiStory
{
    void Sit(bool on)
    {
        player.Controls.Rooted = on;
        player.Anim.Play(on ? PlayerAnimation.Sit : PlayerAnimation.Locomotion, on ? .05f : .4f);
    }

    /// <summary>E を押し続ける。離すと、少しずつ戻る</summary>
    IEnumerator Hold(string key, System.Func<Vector3> at, float seconds)
    {
        AskKey = Key(key);
        for (float k = 0; k < 1;)
        {
            AskAt = at();
            k = player.Controls.Holding ? k + Time.deltaTime / seconds : Mathf.Max(0, k - Time.deltaTime);
            hud.PromptFill = k;
            yield return null;
        }
        hud.PromptFill = 0;
        AskAt = null;
    }

    IEnumerator Supper()
    {
        Sit(true);
        atori.Perch(Map.Zashiki + new Vector3(-.8f, .02f, -1.7f), Map.Zashiki);
        yield return Talk("c3_supper");
        // 千鳥は下がり、廊下の障子に、帽子の影だけが戻ってくる
        chidori.Show(false);
        var shade = T("障子の影");
        var home3 = homes["障子の影"].position;
        int step = 0;
        yield return Film(1.8f, t =>
        {
            if (Once(ref step, 1, t > .2f)) { shade.gameObject.SetActive(true); CombatSound.Play("step_wood", .3f); }
            shade.position = home3 + Vector3.left * (1 - Mathf.Clamp01((t - .2f) / 1.1f)) * 1.3f;
            Shoot(Map.Zashiki + new Vector3(.9f, 1.5f, -1.5f), home3 + Vector3.up * .8f, 40);
        });
        yield return Talk("c3_shrine");
        yield return Film(1.3f, t => { var o = T("軍配").position; Shoot(o + new Vector3(.5f - t * .1f, .35f, -1.5f), o, 30); });   // 斜めに割れた軍配
        yield return Talk("c3_yield");
        shade.gameObject.SetActive(false);
        CombatSound.Play("step_wood", .2f);
        yield return Talk("c3_yield2");
        yield return Talk("c3_leek");
        Sit(false);
    }

    IEnumerator Bunk()
    {
        Aim("bunk", T("寝床").position);
        Place("寝床", T("寝床").position);
        yield return Use("寝床");
        var up = Map.Loft + new Vector3(-.5f, 1.66f, .3f);
        yield return Dark(() =>
        {
            Put(up, up + Vector3.right);
            momiji.Place(up + new Vector3(1.25f, 0, .05f), up);
            momiji.Play(PlayerAnimation.Sit, 0);
            Sit(true);
            atori.Perch(up + new Vector3(.1f, .02f, .75f), up);
        }, .45f);
        yield return Talk("c3_bunk");
        // 下の板を外すと、台所の棚に手が届く。干し柿は、もうない
        Aim("plank", null);
        yield return Touch("plank", () => P + new Vector3(.6f, .5f, -.5f));
        CombatSound.Play("garden_wood", .5f);
        momiji.Play(PlayerAnimation.Reach, .2f);
        int step = 0;
        yield return Film(1.9f, t =>
        {
            T("棚板").localPosition = homes["棚板"].position - T("寝間").position + Vector3.right * Mathf.Min(t, 1) * .5f;
            if (Once(ref step, 1, t > 1.1f)) CombatSound.Play("petal_drop", .8f);
            var (at, look, fov) = Shots("棚", t).Value;
            Shoot(at, look, fov);
        });
        yield return Talk("c3_shelf");
        momiji.Play(PlayerAnimation.Sit, .2f);
        yield return Talk("c3_ticklish");
        // 畳の隙間から出た小指に、小指を絡める
        Aim("pinky", null);
        yield return Hold("pinky", () => P + player.transform.forward * .6f + Vector3.up * .45f, 1.2f);
        CombatSound.Play("bell", .3f);
        yield return Film(1.8f, t => Shoot(P + new Vector3(.62f, .62f, -1.0f + t * .06f), P + new Vector3(.62f, .36f, 0), 30), 1);
        // 廊下の足音。障子越しに、澪
        mio.Place(Map.Loft + new Vector3(-2.2f, 0, -1.9f), P);
        step = 0;
        yield return Film(1.2f, t =>
        {
            if (Once(ref step, 1, t > .1f) || Once(ref step, 2, t > .5f) || Once(ref step, 3, t > .9f)) CombatSound.Play("step_wood", .5f);
            var (at, look, fov) = Shots("寝床", t).Value;
            Shoot(at, look, fov);
        });
        yield return Talk("c3_pinky");
        Sit(false);
    }

    IEnumerator Raid()
    {
        var guard = posts[2].who;
        var at = T("櫓の番").position;
        yield return Talk("c3_tile");
        Side(Burning());
        Side(Quench());
        momiji.Walk(Map.Gate + new Vector3(-8, 0, 5), Map.Gate, 6);
        while (true)
        {   // 次の火矢が届く前に、見張りを引く
            Beat = "見張り";
            guard.Place(at, Map.Gate);
            Aim("sentry", at, "sentry", 6);
            Place("見張り", at);
            want = "見張り";
            float t = 0;
            const float Flight = 9;
            var arrow = T("火矢");
            while (want != null && t < Flight)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01((t - Flight + 2.2f) / 2.2f);
                arrow.gameObject.SetActive(k > 0);
                if (k > 0) { var a = Arc(k, at); var b = Arc(k + .02f, at); arrow.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); CombatFx.Ember(a); }
                else if (Mathf.Repeat(t, .8f) < Time.deltaTime) CombatFx.Ember(at + Vector3.up * 2.4f);
                yield return null;
            }
            bool saved = want == null;
            want = null;
            if (saved) break;
            CombatFx.FireBurst(at);
            CombatSound.Play("burst", .8f);
            yield return Dark(() => { arrow.gameObject.SetActive(false); var (a, b) = Opening(Maku.Raid); Put(a, b); }, .4f);
        }
        Beat = "引いた";
        int step = 0;
        var away = Flat(Map.Plaza - at).normalized;
        var land = G(at + away * 3.2f);
        yield return Film(1.7f, t =>
        {
            if (Once(ref step, 1, true)) { player.Anim.Play("StepBack", .05f); guard.Play("Jump", .05f); }
            player.Motor.Path = Vector3.Lerp(at - away * .2f, land, Mathf.Clamp01(t / .5f)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t / .5f) * Mathf.PI) * .5f;
            guard.transform.position = Vector3.Lerp(at, G(land + Vector3.Cross(Vector3.up, away) * 1.1f), Mathf.Clamp01(t / .5f));
            if (Once(ref step, 2, t > .45f)) { T("火矢").gameObject.SetActive(false); CombatFx.FireBurst(at); CombatSound.Play("burst", 1); player.View.Shake(.16f); guard.Idle(); }
            Shoot(land + away * 3.4f + Vector3.up * 1.5f + Vector3.Cross(Vector3.up, away) * 2, at + Vector3.up * .8f, 46);
        }, 1);
        player.Motor.Path = null;
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        Come(mio, By(1.9f, -.9f), P, 5);
        yield return Pause(.5f);
        yield return Talk("c3_jump");
        guard.Walk(new Vector3(6, 24, -6), null, 3);
        mio.Walk(new Vector3(2, 24, -14), null, 5);
        Come(momiji, By(2.0f, .5f), P, 5);
        yield return Pause(.9f);
        yield return Talk("c3_listen");
    }
    Vector3 Arc(float k, Vector3 at) => Vector3.Lerp(Map.Gate + new Vector3(18, 7, -10), at + Vector3.up, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9;
    /// <summary>夜襲のあいだ、屋根の火から火の粉が上がる</summary>
    IEnumerator Burning()
    {
        var fires = T("火の手");
        for (int i = 0; fires.gameObject.activeSelf; i++)
        {
            var f = fires.GetChild(i % fires.childCount);
            f.localScale = new Vector3(1, 1 + .14f * Mathf.Sin(Time.time * 9 + i), 1);
            if (Far(P, f.position) < 45) CombatFx.Ember(f.position + Vector3.up * 1.2f);
            yield return Pause(.07f);
        }
    }
    /// <summary>澪が井戸の水を巻き上げ、燃え移りを抑える</summary>
    IEnumerator Quench()
    {
        mio.Place(T("井戸").position + new Vector3(1.4f, 0, 1.2f), Map.Gate);
        for (int i = 0; Now == Maku.Raid && Beat != "引いた"; i++)
        {
            var from = T("井戸").position + Vector3.up;
            for (float t = 0; t < 1; t += .12f) { CombatFx.Petals(Vector3.Lerp(from, new Vector3(18, 27, -24), t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 5, Vector3.up, 2, 1); yield return Pause(.05f); }
            CombatSound.Play("splash", .3f);
            yield return Pause(2.5f);
        }
    }

    IEnumerator Roof()
    {
        Side(Burning());
        R("子供").Show(false);
        // 通りを塞ぐ一隊を抜け、紅葉と屋根へ
        Together(momiji);
        yield return Battle("roof", 14, 7, 0, RoofStreet);
        momiji.Follow();
        Ally(momiji).Fight(false);
        Beat = "屋根";
        var road = T("屋根の道");
        Vector3 foot = road.GetChild(0).position, head = road.GetChild(1).position;
        foreach (Transform w in road)
        {
            Aim("roof", w.position, "roof");
            bool first = w.position == foot, lost = false;
            while (Far(P, w.position) > (first ? 1.3f : 2.6f) || P.y < w.position.y - 1.6f)
            {   // 坂を外れて下にいるあいだは、登り口を示す
                var along = Flat(head - foot);
                float u = Mathf.Clamp01(Vector3.Dot(Flat(P - foot), along) / along.sqrMagnitude);
                bool off = !first && P.y < w.position.y - 1.6f && Flat(P - foot - along * u).magnitude > 1.1f;
                if (off != lost) { lost = off; Aim("roof", off ? foot : w.position); }
                yield return null;
            }
        }
        // 塀の上の射手を退ける
        Beat = "庭";
        var yard = T("受ける庭").position;
        Aim("roof", yard);
        yield return Reach(yard, 5);
        momiji.Place(T("低い屋根").position, yard);
        yield return Talk("c3_floor");
        R("子供").Place(T("低い屋根").position, yard);
        yield return Talk("c3_come");
        var kid = R("子供");
        var ring = T("受ける所");
        var eave = T("低い屋根").position;
        float[] side = { 0, -1.8f, 1.9f, -.6f, 2.4f, -2.4f, .8f };
        var across = Vector3.Cross(Vector3.up, Flat(yard - eave).normalized);
        for (int i = 0; i < side.Length; i++)
        {
            Beat = "受ける" + (i + 1);
            var top = eave + across * side[i];
            var spot = G(new Vector3(yard.x, eave.y - 1.5f, yard.z) + across * side[i]);
            kid.Grounded = false;
            kid.Place(top, yard);
            kid.body.transform.localScale = Vector3.one * (kid.tall * (1 - .05f * (i % 3)));
            ring.gameObject.SetActive(true);
            ring.position = spot + Vector3.up * .06f;
            Aim("catch", spot, i == 0 ? "catch" : null);
            yield return Pause(i == 0 ? 2.2f : 1.5f);
            kid.Play("Jump", .05f);
            bool caught3 = false;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.05f)
            {
                kid.transform.position = Vector3.Lerp(top, spot, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.1f);
                if (t > .82f && Far(P, spot) < 1.7f) { caught3 = true; break; }
                yield return null;
            }
            ring.gameObject.SetActive(false);
            if (!caught3)
            {   // 受けそこねても、紅葉が襟首をつかんで引き上げている。同じ子から
                CombatSound.Play("evade", .7f);
                i--;
                yield return Dark(() => { Put(yard, eave); kid.Place(top, yard); }, .35f);
                continue;
            }
            CombatSound.Play("land", .7f);
            CombatFx.Petals(P + Vector3.up, Vector3.up, 16, 2);
            player.Anim.Play(PlayerAnimation.Reach, .05f);
            kid.Grounded = true;
            kid.transform.position = By(.55f, 0);
            kid.Idle();
            yield return Pause(.35f);
            player.Anim.Play(PlayerAnimation.Locomotion, .2f);
            kid.Walk(G(yard + Flat(yard - eave).normalized * 7), null, 4);
            yield return Pause(.5f);
        }
        kid.Place(By(1.1f, .2f), P);
        Beat = "七人";
        yield return Talk("c3_squash");
        // 残る三人は、布団ごと山獄へ
        sangoku.Place(By(3.2f, -1.6f), P);
        momiji.Place(By(1.6f, 1.8f), P);
        sangoku.Play(PlayerAnimation.Reach, 0);
        var futon = T("布団");
        futon.gameObject.SetActive(true);
        futon.rotation = Quaternion.LookRotation(sangoku.Forward);   // 子供の顔を、つぐみの側へ
        int step = 0;
        yield return Film(1.9f, t =>
        {
            futon.position = Vector3.Lerp(eave + Vector3.up * .6f, sangoku.transform.position + sangoku.Forward * .8f + Vector3.up * 1.5f, Mathf.Clamp01(t / 1)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 1.2f;
            if (Once(ref step, 1, t > 1)) { CombatSound.Play("land", .9f); player.View.Shake(.05f); }
            Shoot(P - player.transform.forward * 2.4f + Vector3.up * 1.7f, sangoku.transform.position + Vector3.up * 1.9f, 48);
        }, 1);
        yield return Talk("c3_whole");
        sangoku.Idle();
    }

    IEnumerator Sortie()
    {
        Side(Burning());
        var axis = T("門の軸");
        var way = axis.forward;
        for (int i = 0; i < 3; i++) bandits[i].Place(axis.position + way * 9 + axis.right * (i - 1) * 2.4f, axis.position);
        foreach (var b in bandits) b.Armed = true;
        yield return Film(3.2f, t => Shoot(axis.position - way * (5.5f - t * .5f) + axis.right * (3.6f - t * .3f) + Vector3.up * 1.0f, axis.position + axis.right * .6f + Vector3.up * .8f, 48), 4);   // 門柱の抜けた穴が二つ。その向こうに、百鬼衆
        yield return Talk("c3_holes");
        foreach (var b in bandits) b.Show(false);
        Together(momiji, sangoku);
        var gate = axis.position;
        yield return Battle("sortie", 32, 11, 2, gate, gate + way * 9 + axis.right * 3, gate + way * 11, gate + way * 9 - axis.right * 3);
        // 最後の一隊を崩した勢いで、二人とも絡まって転がる
        int step = 0;
        var mid = P;
        momiji.Place(By(1.2f, 1.2f), P);
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, true)) { player.Anim.Play("Slash5", .05f); momiji.Play("Slash4", .05f); Trails.Slash(mid + Vector3.up * 1.1f, player.transform.rotation, 2.2f, .9f, 12, -170, 170, .2f); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 2, t > .7f)) { player.Anim.Play(PlayerAnimation.Sit, .12f); momiji.Play(PlayerAnimation.Sit, .12f); CombatSound.Play("land", 1); CombatFx.Petals(mid + Vector3.up * .3f, Vector3.up, 40, 3); player.View.Shake(.12f); }
            Shoot(mid + player.transform.forward * 4 + player.transform.right * 2.2f + Vector3.up * 1.3f, mid + Vector3.up * .7f, 44);
        }, 1);
        tengu.Place(By(2.6f, -.6f), P);
        momiji.Stay(tengu.transform.position);
        yield return Talk("c3_newmove");
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        momiji.Idle();
    }

    IEnumerator Pardon()
    {
        // 帳面に書き留める若い天狗。笑いが引いたところへ、玄風が来る
        var elder = R("玄風");
        elder.Walk(By(3.1f, .9f), P, 2.2f);
        Aim("elder", elder.transform.position);
        yield return Film(2.6f, t => Shoot(P - player.transform.forward * 1.4f + player.transform.right * 1.5f + Vector3.up * 1.55f, elder.Eye - Vector3.up * .25f, 42), 2);
        elder.Place(By(3.1f, .9f), P);
        yield return Talk("c3_pardon");
        yield return Talk("c3_pardon2");
        // 朝へ
        yield return Film(2.2f, t => { chapter.Night = Mathf.Lerp(.85f, .25f, t / 2.2f); Shoot(Map.Gate + new Vector3(-5, 2.2f, 7), Map.Gate + new Vector3(10, 4 + t, -4), 50); });
    }
}
