using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Map = HyakkiMap;

// 第十幕の前半: 伝令(03-36)、先陣争い(03-37)、お弁当、五つ(03-38)、龍の背を渡る(03-39)
public partial class HyakkiStory
{
    // ---- 03-36 伝令 ----
    IEnumerator Courier()
    {
        Vector3 up = Vector3.up;
        var map = T("橋の図");
        for (int i = 1; i < map.childCount; i++) map.GetChild(i).gameObject.SetActive(false);   // 点は、あとから打つ
        yield return Talk("c3_five5");
        // 襟巻きを結び直す。紙の上に、五つの点
        karasu.Place(G(chidori.transform.position + chidori.Forward * .8f), chidori.transform.position);
        int step = 0;
        yield return Film(3.4f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { karasu.Play(PlayerAnimation.Reach, .2f); CombatSound.Play("evade", .3f); }
            if (Once(ref step, 2, t > 1.5f)) { karasu.Idle(); karasu.Stay(map.position); }
            for (int i = 1; i < map.childCount; i++) if (Once(ref step, 2 + i, t > 1.6f + i * .26f)) { map.GetChild(i).gameObject.SetActive(true); CombatSound.Play("step_wood", .35f); }
            if (t < 1.5f) Shoot(chidori.Eye + Vector3.Cross(up, chidori.Forward) * 1.5f + up * .1f, chidori.Eye - up * .18f, 36);
            else Fix("橋の図", t - 1.5f);
        });
        karasu.Stay(chidori.transform.position);
        yield return Talk("c3_usual");
        // 蔵の戸が開き、泥だらけの橋番が、空の弁当箱を振る
        var door = T("蔵の戸");
        var shut = door.position;
        var front = T("蔵の前");
        var guard = R("橋番");
        step = 0;
        guard.Place(G(front.position - front.forward * .2f), front.position + front.forward * 5);
        var box = T("空の弁当箱");
        box.gameObject.SetActive(true);
        karasu.Place(G(front.position + front.forward * 2.2f - front.right * 2.1f), front.position);   // 戸の前を空ける
        yield return Film(3.4f, t =>
        {
            if (Once(ref step, 1, true)) CombatSound.Play("garden_door", .9f);
            door.position = shut + front.right * Mathf.SmoothStep(0, 1, t / .9f) * 1.35f;
            if (Once(ref step, 2, t > .7f)) guard.Walk(G(front.position + front.forward * .9f), front.position + front.forward * 5, 2);
            if (Once(ref step, 3, t > 1.6f)) guard.Play(PlayerAnimation.Wave, .2f);
            if (Once(ref step, 4, t > 1.9f) || Once(ref step, 5, t > 2.4f)) CombatSound.Play("petal_drop", .9f);
            box.SetPositionAndRotation(guard.Hand + up * (.06f + Mathf.Sin(t * 14) * .03f), guard.transform.rotation);
            Shoot(front.position + front.forward * 3.1f + front.right * 2.2f + up * 1.6f, front.position + front.forward * .5f + up * 1.1f, 46);
        });
        box.gameObject.SetActive(false);
        chidori.Walk(G(front.position + front.forward * 12 + front.right * 5), null, 5);
        yield return Film(1.4f, t => Shoot(karasu.Eye - karasu.Forward * 2 + up * .4f, chidori.transform.position + up, 46), 2);
    }

    // ---- 03-37 先陣争い ----
    IEnumerator Vanguard()
    {
        Vector3 up = Vector3.up;
        yield return Talk("c3_four");
        // 軍配が下りる
        int step = 0;
        var g3 = R("玄風");
        var view3 = Front(g3, 1.9f);
        yield return Film(1.3f, t =>
        {
            if (Once(ref step, 1, true)) g3.Play("Slash5", .15f, .8f);
            if (Once(ref step, 2, t > .5f)) { CombatSound.Play("garden_wood", 1); CombatSound.Play("growl", .5f); }
            Shoot(g3.Eye + view3 * 1.9f - up * .15f, g3.Eye - up * .15f, 44);
        }, 4);
        g3.Idle();
        yield return Talk("c3_race");

        // 盾の列
        Together(momiji);
        Side(Tally());
        horde.Only = k => k is Grunt.Kind.Shield or Grunt.Kind.Blade;
        Vector3 east = T("東詰").position;
        yield return Battle2("shields", "shields", 20, 8, 0, east, east, east + new Vector3(1.5f, 0, 5), east + new Vector3(2.5f, 0, -5));

        // 坂から屋根へ。弓は、持ち場を動かない
        Beat = "屋根";
        Vector3 a = T("屋根一").position, b = T("屋根二").position;
        horde.Only = k => k == Grunt.Kind.Bow;
        horde.Still = true;
        yield return Battle2("roofbows", "roofbows", 8, 4, 0, a, a + new Vector3(1, 0, 1), b + new Vector3(-1, 0, 0), b + new Vector3(1, 0, -1), a + new Vector3(-1, 0, -1));
        foreach (var ally in allies) ally.Fight(false);

        // 手を取って、二本の刃で円を描く
        Beat = "双輪";
        Come(momiji, G(P + player.transform.forward * 1.2f), P, 5);
        Aim("twin", null);
        yield return Hold("twin", () => (P + momiji.transform.position) / 2 + up * 1.1f, .7f);
        momiji.Armed = true;
        player.Combat.Draw(false);
        var o = P;
        step = 0;
        yield return Film(1.9f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, t / 1.5f) * 720;
            var d = Quaternion.Euler(0, k, 0) * Vector3.forward * .62f;
            player.Motor.Path = o + d;
            player.transform.rotation = Quaternion.LookRotation(d);
            momiji.transform.SetPositionAndRotation(o - d, Quaternion.LookRotation(-d));
            if (Once(ref step, 1, true)) { player.Anim.Play("Slash4", .08f); momiji.Play("Slash4", .08f); }
            for (int i = 0; i < 5; i++) if (Once(ref step, 2 + i, t > .2f + i * .26f)) { Trails.Slash(o + up * 1.05f, Quaternion.Euler(0, k, 0), 2.6f, 1, 4, -170, 170, .22f); CombatSound.Play("swing2", .9f); CombatFx.Petals(o + up, d, 30, 6); }
            Shoot(o + new Vector3(4.2f, 2.6f, -3.6f), o + up * .9f, 50);
        }, 4);
        player.Motor.Path = null;
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        momiji.Place(G(o + player.transform.forward * 1.3f + player.transform.right * .5f), P);
        R("平吉").Place(G(o + player.transform.forward * 1.6f - player.transform.right * 1.1f), P);
        yield return Talk("c3_noon");

        // 笛ひとつにつき、白布が一枚。四つで止まる
        for (int i = 0; i < 4; i++)
        {
            var cloth = T("白布" + "一二三四"[i]);
            int n = i;
            CombatSound.Play("whistle", .9f);
            yield return Film(n == 3 ? 2 : .9f, t => { cloth.gameObject.SetActive(t > .2f); cloth.localScale = new Vector3(1, Mathf.Clamp01((t - .2f) / .4f), 1); Shoot(T("東詰").position + new Vector3(3, 5.5f, -6), Vector3.Lerp(T("白布一").position, T("白布五").position, n * .22f) - up * .5f, 44 - n * 4); }, 2);
        }
    }

    /// <summary>目的の案内(tip)を出す戦い。あとは Battle と同じ</summary>
    IEnumerator Battle2(string goal, string tip, int total, int atOnce, int captains, Vector3? at, params Vector3[] gates)
    {
        var fight = Battle(goal, total, atOnce, captains, at, gates);
        bool first = true;
        while (fight.MoveNext()) { if (first) { first = false; Aim(goal, at, tip, 12); } yield return fight.Current; }
    }

    /// <summary>数え合う声。討った数そのものは、どこにも出さない</summary>
    IEnumerator Tally()
    {
        yield return Until(() => horde.Felled >= 1);
        story.Note("c3_n1", 1.8f);
        yield return Pause(2.4f);
        yield return Until(() => horde.Felled >= 4);
        story.Note("c3_n2", 1.8f);
        yield return Pause(2.1f);
        story.Note("c3_n3", 2.2f);
        yield return Pause(2.5f);
        story.Note("c3_n4", 2);
        yield return Until(() => Beat == "屋根" || horde.Felled >= 13);
        yield return Pause(1);
        story.Note("c3_n5", 2.4f);
    }

    // ---- 03-38 お弁当、五つ ----
    IEnumerator Lunch()
    {
        Vector3 up = Vector3.up, front = Map.Hut5 + new Vector3(4.4f, 0, 0), right = Map.Ledge5;
        var rival = bandits[1];
        PuppetActor one = R("橋番"), two = R("橋番二");
        Vector3 edge = Map.Hut5 + new Vector3(2.5f, 0, 0);
        player.Combat.Draw(false);
        CombatSound.Play("whine", .5f);
        yield return Film(2.2f, t => Shoot(P + new Vector3(2.1f, 1.9f, 1.1f), Map.Hut5 + up * (1.2f - t * .1f), 46 - t * 5), 4);
        int tries = 0;
        while (true)
        {
            tries++;
            Beat = "影";
            chidori.Grounded = one.Grounded = false;
            T("羽の軌跡").gameObject.SetActive(tries > 1);   // 二度目からは、千鳥の落ちる所に羽が舞う
            Aim("anchorLunch", right, tries > 1 ? "lunch2" : "lunch", 16);
            yield return Until(() => Mirror.Latest && Mirror.Latest.Anchored && Mathf.Abs(Mirror.Latest.transform.position.y - front.y) < 2);
            Aim("send", front);
            yield return Until(() => Far(P, front) < 1.5f && Mathf.Abs(P.y - front.y) < 1);
            yield return Touch("send", () => rival.Eye);
            Beat = "送る";
            bool ready = Left(right, 1.7f);
            Face(edge);
            yield return Talk("c3_lunch1");

            // 鉈が逸れ、床が傾く。橋番は正面へ、千鳥は右へ落ちかかる
            int step = 0;
            Vector3 o1 = one.transform.position, oc = chidori.transform.position;
            Vector3 hang = front + new Vector3(-1.15f, -1.1f, 0), fall = right + new Vector3(-.5f, -.15f, 0);
            atori.FlyTo(rival.Eye + up * .2f, P);
            bool caught = false;
            AskKey = Key("grab");
            player.Controls.Rooted = true;
            for (float t = 0; t < 2.5f && !caught; t += Time.deltaTime * CombatTime.World)
            {
                float k = Mathf.Clamp01((t - .7f) / 1.1f);
                if (Once(ref step, 1, t > .45f)) { rival.Play("Hurt", .08f, .5f); CombatSound.Play("evade", .9f); CombatFx.Petals(rival.Eye, Vector3.right, 26, 3); }
                if (Once(ref step, 2, t > .7f)) { CombatSound.Play("crack", 1); player.View.Shake(.16f); one.Play("Jump", .1f, .4f); CombatTime.Slow(1.6f, .55f); }
                one.transform.position = Vector3.Lerp(o1, hang, k * k) + up * Mathf.Sin(k * Mathf.PI) * .5f;
                AskAt = t > .9f ? one.transform.position + up * 1.1f : (Vector3?)null;
                Cue = t > .9f && t < 2.5f;
                caught = Cue && player.Controls.Touched;
                yield return null;
            }
            Cue = false;
            AskAt = null;
            player.Controls.Rooted = false;
            CombatTime.Slow(0, 1);
            if (caught) { player.Anim.Play(PlayerAnimation.Reach, .05f); CombatSound.Play("guard", .8f); yield return Talk("c3_lunch2"); }
            // 右へ落ちた千鳥を、影が抱き留める。影がいなければ、二人とも網に掛かり、手前からやり直す
            bool held = caught && ready;
            step = 0;
            chidori.Play("Jump", .1f, .5f);
            Vector3 net = fall + new Vector3(0, -2.6f, .6f);
            yield return Film(caught ? 1.7f : 1.4f, t =>
            {
                float k = Mathf.Clamp01(t / .8f);
                chidori.transform.position = Vector3.Lerp(oc, held ? fall + up * .25f : net, k * k) + up * Mathf.Sin(k * Mathf.PI) * .7f;
                if (!caught) one.transform.position = Vector3.Lerp(hang, hang + new Vector3(.2f, -1.7f, 0), k);
                else one.transform.position = hang;
                if (held && Mirror.Latest && Once(ref step, 1, t > .7f)) { Mirror.Latest.transform.rotation = Quaternion.LookRotation(Flat(fall - Mirror.Latest.transform.position)); Mirror.Latest.animator.CrossFadeInFixedTime(PlayerAnimation.Reach, .08f, 0, 0); CombatSound.Play("mirror", .9f); }
                if (!held && Once(ref step, 2, t > .75f)) { CombatSound.Play("land", .8f); T("橋の網").gameObject.SetActive(true); }
                Shoot(right + new Vector3(1.4f, 2.0f, 3.9f), fall + up * (held ? .8f : -.4f), 50);
            }, 2);
            if (held) break;
            player.Anim.Play(PlayerAnimation.Locomotion, .2f);
            yield return Dark(() => { Retries++; World(Maku.Lunch); player.Combat.Draw(false); }, .5f);
        }
        T("羽の軌跡").gameObject.SetActive(false);
        Beat = "引く";
        chidori.Play(PlayerAnimation.Reach, .1f);
        keep = null;
        Remember();
        var scarf = T("長い襟巻き");
        scarf.gameObject.SetActive(true);
        yield return Talk("c3_lunch3");
        // 四人がかりで引き上げる
        Aim("pullup", null);
        var low = one.transform.position;
        Vector3 deck = G(front + new Vector3(-.2f, .3f, 1.1f));
        var haul = Side(Haul(one, low));
        yield return Hold("pullup", () => P + Vector3.left * .9f + up * .9f, 1.8f);
        StopCoroutine(haul);
        int s = 0;
        Vector3 ca = chidori.transform.position;
        yield return Film(1.5f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, t / .8f);
            one.transform.position = Vector3.Lerp(low + up * .5f, deck, k) + up * Mathf.Sin(k * Mathf.PI) * .5f;
            chidori.transform.position = Vector3.Lerp(ca, G(right + up * .4f), k);
            if (Once(ref s, 1, t > .75f)) { one.Play("Down", .1f); CombatSound.Play("land", .9f); player.Anim.Play(PlayerAnimation.Sit, .2f); }
            Shoot(front + new Vector3(3.2f, 2.1f, 2.6f), front + new Vector3(-.5f, .5f, .6f), 50);
        }, 1);
        scarf.gameObject.SetActive(false);
        rival.Armed = false;
        rival.Play(PlayerAnimation.Sit, .2f);
        // 五つ目の笛とともに、橋が下りる
        CombatSound.Play("whistle", 1);
        var flap = T("大橋の跳ね板");
        flap.gameObject.SetActive(true);
        s = 0;
        var level = flap.rotation;
        yield return Film(3.2f, t =>
        {
            var c5 = T("白布五");
            c5.gameObject.SetActive(t > .1f);
            c5.localScale = new Vector3(1, Mathf.Clamp01((t - .1f) / .4f), 1);
            float k = Mathf.Clamp01((t - .8f) / 1.4f);
            flap.rotation = level * Quaternion.Euler(-72 * (1 - k * k), 0, 0);
            if (Once(ref s, 1, t > .8f)) CombatSound.Play("growl", .7f);
            if (k >= 1 && Once(ref s, 2, true)) { CombatSound.Play("burst", .9f); player.View.Shake(.2f); CombatFx.Slam(flap.position, up); }
            Shoot(Map.Hut5 + new Vector3(12, 3, -9), t < .8f ? T("白布五").position : flap.position + new Vector3(0, .5f, 0), 50);
        }, 1);
        // 千鳥が、握り飯を渡す
        var rice = T("袖の握り飯");
        rice.gameObject.SetActive(true);
        for (int i = 0; i < rice.childCount; i++) rice.GetChild(i).gameObject.SetActive(i == 0);
        Put(front + new Vector3(.8f, 0, 0), right);
        chidori.Place(P + new Vector3(-.7f, 0, 1.0f), P);
        Face(chidori.transform.position);
        chidori.Play(PlayerAnimation.Reach, .15f);
        player.Anim.Play(PlayerAnimation.Reach, .25f);
        rice.position = (P + chidori.transform.position) / 2 + up * 1.02f + Vector3.right * .2f;
        yield return Film(2, t => Shoot(rice.position + new Vector3(1.1f, .35f, -.7f), rice.position, 34), 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
    }
    IEnumerator Haul(PuppetActor who, Vector3 low) { while (true) { who.transform.position = low + Vector3.up * hud.PromptFill * .5f; yield return null; } }

    // ---- 03-39 龍の背を渡る ----
    IEnumerator Ride()
    {
        Vector3 up = Vector3.up;
        momiji.Follow();
        R("平吉").Follow();
        foreach (var t in new[] { 0, 1, 2, 3 }) Troops[t].Follow();
        Aim("cross", OnBridge(-124));
        yield return Until(() => P.x < -119 && P.y > 15);
        // 城門が内側から開き、前と後ろから槍が迫る
        Transform left = T("城門の扉").GetChild(0), rightLeaf = T("城門の扉").GetChild(1);
        int step = 0;
        yield return Film(2.2f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, (t - .3f) / 1.1f);
            left.localRotation = Quaternion.Euler(0, -88 * k, 0);
            rightLeaf.localRotation = Quaternion.Euler(0, 88 * k, 0);
            if (Once(ref step, 1, t > .3f)) { CombatSound.Play("garden_door", 1); CombatSound.Play("growl", .6f); }
            Shoot(OnBridge(-136, .8f) + up * 1.9f, Map.CastleGate + up * 2.6f, 48 - t * 3);
        }, 4);
        Together(momiji);
        horde.Only = k => k is Grunt.Kind.Spear or Grunt.Kind.Blade;
        horde.Pen = new Bounds(OnBridge(-121), new Vector3(44, 30, 5));
        yield return Battle("pincer", 16, 8, 0, null, OnBridge(-137), OnBridge(-105));
        foreach (var ally in allies) ally.Fight(false);
        momiji.Place(G(P + new Vector3(-1.2f, .4f, .8f)), P);
        yield return Talk("c3_eight");

        // 水が橋桁を打ち、龍が、つぐみと目の高さをそろえる
        Beat = "龍";
        Side(Coil());
        step = 0;
        yield return Film(2.8f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { CombatSound.Play("river", .9f); player.View.Shake(.2f); }
            if (Once(ref step, 2, t > .5f)) CombatSound.Play("splash", 1);
            if (Once(ref step, 3, t > 1.2f)) CombatSound.Play("roar", .5f);
            if (t < 1.3f) Shoot(P + new Vector3(3.4f, 2.4f, -3.2f), P + new Vector3(0, .6f, 4), 54); else Fix("龍", t - 1.3f);
        }, 4);
        Face(P + Vector3.forward);
        yield return Talk("c3_ryu");
        Aim("ride", null);
        yield return Touch("ride", () => P + new Vector3(0, 1.2f, .9f));
        Beat = "空";
        momiji.Show(false);
        R("平吉").Show(false);
        foreach (var t in new[] { 0, 1, 2, 3 }) Troops[t].Show(false);   // 背に乗るのは、つぐみだけ
        yield return Fly();
        yield return Talk("c3_leave");
        Beat = "着いた";
        player.Motor.Path = null;
    }

    /// <summary>橋の脇で待つ龍。頭の高さは、つぐみの目に合わせる</summary>
    IEnumerator Coil()
    {
        dragon.gameObject.SetActive(true);
        dragon.Shown = true;
        var line = new List<Vector3>();
        for (float t = 0; Beat == "龍"; t += Time.deltaTime)
        {
            float rise = Mathf.SmoothStep(0, 1, t / 1.3f);
            var head = P + new Vector3(.2f + Mathf.Sin(t * .7f) * .15f, Mathf.Lerp(-11, 1.35f, rise) + Mathf.Sin(t * 1.3f) * .1f, 5.2f);
            line.Clear();
            for (int i = 0; i < 12; i++) line.Add(head + new Vector3(Mathf.Sin(i * .8f + t * .9f) * .5f * i * .5f + i * 1.3f, -i * (1.05f + .1f * i) * .9f, 1.2f * i + Mathf.Sin(i * .7f) * .8f));
            dragon.Lay(line, P + Vector3.up * 1.3f - head);
            yield return null;
        }
    }

    // 川の上から城をひと回りし、白壁の前へ出る道
    static readonly Vector3[] Sky =
    {
        new Vector3(-118, 19, 138), new Vector3(-126, 23, 146), new Vector3(-140, 32, 146), new Vector3(-156, 43, 134), new Vector3(-174, 54, 128), new Vector3(-198, 62, 130),
        new Vector3(-220, 64, 146), new Vector3(-226, 65, 168), new Vector3(-214, 64, 190), new Vector3(-190, 61, 198), new Vector3(-166, 57, 188), new Vector3(-157, 53, 168), new Vector3(-164, 49, 150), new Vector3(-178, 47, 143), new Vector3(-196, 48, 144),
    };
    static Vector3 Curve(Vector3[] p, float u)
    {
        int i = Mathf.Clamp((int)u, 0, p.Length - 2);
        float t = Mathf.Clamp01(u - i);
        Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
        return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    }

    /// <summary>背に乗って飛ぶ。操作はいらず、カメラは城の白壁へ寄っていく。三つの影が一枚に揃うまで、字幕は出さない</summary>
    IEnumerator Fly()
    {
        // 1 m おきに並べ直した道。体は、頭の通った跡をたどる
        var path = new List<Vector3>();
        var last = Curve(Sky, 0);
        path.Add(last);
        for (float u = 0; u < Sky.Length - 1; u += .004f) { var p = Curve(Sky, u); if ((p - last).magnitude >= 1) { path.Add(p); last = p; } }
        Vector3 At(float s) { s = Mathf.Clamp(s, 0, path.Count - 1.001f); int i = (int)s; return Vector3.Lerp(path[i], path[i + 1], s - i); }
        float far = path.Count - 2;
        const float Body = 15, Long = 15.5f;
        var line = new List<Vector3>();
        var shade = T("白壁の影");
        var home3 = new Vector3[shade.childCount];
        for (int i = 0; i < home3.Length; i++) home3[i] = shade.GetChild(i).localPosition;
        player.Anim.Play(PlayerAnimation.Sit, .1f);
        CombatSound.Play("dash", .8f);
        int step = 0;
        float s0 = 0;
        yield return Film(Long, t =>
        {
            float k = Mathf.Clamp01(t / (Long - 2.6f));
            s0 = Mathf.Lerp(Body * .55f, far, Mathf.SmoothStep(0, 1, k) * .45f + k * .55f);
            line.Clear();
            for (int i = 0; i < 16; i++)
            {
                float s = s0 - i;
                line.Add(s < 0 ? path[0] + new Vector3(-s * .7f, s * .8f, -s * .3f) : At(s) + Vector3.up * Mathf.Sin(t * 2.6f - i * .6f) * .22f * Mathf.Min(1, i * .2f));
            }
            var ahead = At(s0 + 1.5f) - At(s0 - .5f);
            dragon.Lay(line, ahead.sqrMagnitude < .01f ? Vector3.left : ahead);
            var seat = dragon.Along(3.2f) + Vector3.up * .28f;
            var way = Flat(dragon.Along(2.2f) - dragon.Along(4.2f));
            player.Motor.Path = seat;
            player.transform.rotation = Quaternion.LookRotation(way.sqrMagnitude < .01f ? Vector3.left : way);
            atori.Perch(seat + player.transform.right * .22f + Vector3.up * .95f, seat + way * 4);
            for (int i = 0; i < 4; i++) if (Once(ref step, 1 + i, t > 1 + i * 3)) CombatSound.Play("evade", .5f);
            // 白壁に、刀と翼と龍の影が寄り、一枚に揃う
            float meet = Mathf.SmoothStep(0, 1, (t - (Long - 4.2f)) / 3);
            shade.gameObject.SetActive(t > Long - 4.4f);
            for (int i = 0; i < home3.Length; i++) shade.GetChild(i).localPosition = Vector3.Lerp(home3[i], new Vector3(0, 0, home3[i].z), meet);
            if (Once(ref step, 9, meet >= 1)) CombatSound.Play("bell", .5f);
            var side = Vector3.Cross(Vector3.up, way.sqrMagnitude < .01f ? Vector3.left : way.normalized);
            Vector3 chase = seat - (way.sqrMagnitude < .01f ? Vector3.left : way.normalized) * 6.2f + side * 2.4f + Vector3.up * 2.6f, see = seat + way.normalized * 4;
            float turn = Mathf.SmoothStep(0, 1, (t - (Long - 5.6f)) / 1.6f);   // ここから、視線は白壁へ
            Vector3 wall = shade.position, stand = wall - shade.forward * 15 + Vector3.up * 1.5f;
            Shoot(Vector3.Lerp(chase, stand, turn), Vector3.Lerp(see, wall, turn), Mathf.Lerp(58, 42, turn));
        }, 1);
        Side(Hover(s0, path));
        yield return null;
    }

    /// <summary>降ろしたあとも、別れの言葉のあいだは、そばで漂う</summary>
    IEnumerator Hover(float s0, List<Vector3> path)
    {
        var line = new List<Vector3>();
        int n = path.Count - 2;
        for (float t = 0; Beat != "着いた"; t += Time.deltaTime)
        {
            line.Clear();
            for (int i = 0; i < 16; i++) line.Add(path[Mathf.Clamp(Mathf.RoundToInt(s0) - i, 0, n)] + Vector3.up * Mathf.Sin(t * 1.6f - i * .5f) * .2f);
            dragon.Lay(line, Vector3.left + Vector3.forward * .4f);
            player.Motor.Path = dragon.Along(3.2f) + Vector3.up * .28f;
            yield return null;
        }
    }
}
