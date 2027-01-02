using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Map = HyakkiMap;

// 第十二幕の後半: 紅葉祭りの夜(03-48〜03-52)
public partial class HyakkiStory
{
    /// <summary>金魚を、演出のほうで動かしているか</summary>
    bool fishy;

    // ---- 03-48 水の動かし方 ----
    IEnumerator Street()
    {
        Vector3 up = Vector3.up, rest = T("石垣").position + T("石垣").forward * 1.4f;
        Place("団子", Before(Map.DangoShop)); Place("蕎麦", Before(Map.SobaShop)); Place("金魚", Before(Map.Goldfish)); Place("石垣で休む", rest);
        Aim("street", rest);
        // 提灯に、手前から順に灯が入る
        int step = 0;
        yield return Film(3.6f, t =>
        {
            for (int i = 0; i < 3; i++) if (Once(ref step, i + 1, t > .5f + i * .7f)) { Show(new[] { "提灯一", "提灯二", "提灯三" }[i]); CombatSound.Play("garden_lamp", .6f); }
            Shoot(new Vector3(-7 + t * .3f, 29, -1), new Vector3(8, 26, -8), 54);
        });
        Show("提灯一", "提灯二", "提灯三");
        yield return Talk("c3_lit");
        mio.Follow();
        // 団子・蕎麦・金魚は、好きな順に。どれも寄らずに、石垣へ行ってもよい
        var open = new List<string> { "団子", "蕎麦", "金魚", "石垣で休む" };
        while (true)
        {
            Beat = "屋台";
            Aim("street", rest, "street", 14);
            yield return Any(open.ToArray());
            string at = used;
            if (at == "石垣で休む") break;
            open.Remove(at);
            yield return at switch { "団子" => Dango(), "蕎麦" => Soba(), _ => Goldfish() };
            mio.Idle();
            mio.Follow();
        }
    }

    IEnumerator Dango()
    {
        Vector3 up = Vector3.up;
        Face(Map.DangoShop);
        Hold12("団子の串", () => new Pose(Palm + up * .05f, player.transform.rotation));
        int step = 0;
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, true)) player.Anim.Play(PlayerAnimation.Reach, .2f);
            if (Once(ref step, 2, t > 1.2f)) CombatSound.Play("petal_drop", .5f);
            Shoot(P + player.transform.forward * 1.5f + player.transform.right * .9f + up * 1.4f, P + up * 1.15f, 40);
        }, 1);
        Drop12("団子の串");
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        player.Combat.Health.Heal(20);
        Save?.SetFlag(Fest + "dango");
    }

    IEnumerator Soba()
    {
        Vector3 up = Vector3.up;
        bool first = !Seen("soba");
        Face(Map.SobaShop);
        mio.Place(By(.1f, 1.15f), Map.SobaShop);
        T("蕎麦の椀").position = P + player.transform.forward * .62f + up * .98f;
        T("空の椀").position = T("蕎麦の椀").position;
        Show("蕎麦の椀");
        // つぐみが息を吸うあいだに、椀が空になる
        int step = 0;
        yield return Film(2.6f, t =>
        {
            var o = T("蕎麦の椀").position;
            if (Once(ref step, 1, t > .5f)) CombatSound.Play("gather", .3f);
            if (Once(ref step, 2, t > 1.5f)) { Hide("蕎麦の椀"); Show("空の椀"); CombatSound.Play("petal_drop", .7f); }
            Shoot(o + player.transform.right * -.5f + player.transform.forward * .75f + up * .62f, o + up * .06f - player.transform.forward * .05f, 42);
        }, 2);
        Hide("蕎麦の椀"); Show("空の椀");
        if (first) yield return Talk("c3_soba");
        Hide("空の椀");
        Save?.SetFlag(Fest + "soba");
    }

    IEnumerator Goldfish()
    {
        Vector3 up = Vector3.up;
        bool first = !Seen("goldfish");
        Face(Map.Goldfish);
        mio.Place(By(.1f, 1.25f), Map.Goldfish);
        Hold12("澪の尾", () => new Pose(mio.transform.position - mio.Forward * .16f + up * .78f, mio.transform.rotation));
        fishy = true;
        int step = 0;
        // 必死に前へ泳ぎながら、後ろへ下がっていく
        yield return Film(3.4f, t =>
        {
            School(Mathf.SmoothStep(0, 1, t / 3.2f));
            if (Once(ref step, 1, t > .6f) || Once(ref step, 2, t > 1.9f)) CombatSound.Play("splash", .25f);
            var o = T("金魚").position;
            Shoot(o - player.transform.forward * 1.1f + player.transform.right * -.55f + up * 1.05f, o, 44);
        }, 2);
        if (first) yield return Talk("c3_goldfish");
        Drop12("澪の尾");
        if (first)
        {
            Show("お断りの札");
            CombatSound.Play("garden_wood", .5f);
            yield return Film(2, t => { var s = T("お断りの札"); Shoot(s.position - s.forward * (1.7f - t * .05f) + up * .05f, s.position, 34); });
            yield return Talk("c3_nodragon");
        }
        fishy = false;
        Save?.SetFlag(Fest + "goldfish");
    }

    /// <summary>桶の金魚。k が大きいほど、澪の側へ押し流される</summary>
    void School(float k)
    {
        var tub = T("金魚");
        for (int i = 0; i < tub.childCount; i++)
        {
            var f = tub.GetChild(i);
            float a = i * 1.1f, swim = Mathf.Sin(Time.time * (k > 0 ? 17 : 3) + i * 2) * (k > 0 ? 22 : 10);
            var round = new Vector3(Mathf.Cos(a + Time.time * .25f * (1 - k)) * .42f, 0, Mathf.Sin(a + Time.time * .25f * (1 - k)) * .2f);
            f.localPosition = Vector3.Lerp(round, new Vector3(-.34f - i % 3 * .08f, 0, (i - 3) * .07f), k);   // 店から見て左、澪のいる側
            f.localRotation = Quaternion.Euler(0, k > 0 ? 90 + swim : -a * Mathf.Rad2Deg + swim, 0);
        }
    }

    // ---- 03-49 情報屋の晩ご飯(紅葉と烏丸の幕間) ----
    IEnumerator Wall()
    {
        var w = T("石垣");
        Vector3 up = Vector3.up, f = w.forward, r = w.right, seat = w.position + up * 1.02f;
        player.Controls.Rooted = true;
        atori.Perch(P + new Vector3(.8f, .05f, 0), P);
        Goal = null;
        yield return Film(2.4f, t => Shoot(w.position + f * (6.4f - t * .5f) + r * 1.8f + up * 2.2f, seat + up * .4f, 44));
        yield return Talk("c3_wall");
        // 団子を渡す。二人の下駄の先だけが、同じ踊りを刻む
        var dango = T("団子の串");
        dango.gameObject.SetActive(true);
        int step = 0;
        yield return Film(5, t =>
        {
            dango.position = Vector3.Lerp(seat - r * .3f, seat + r * .34f, Mathf.SmoothStep(0, 1, t / 1.2f)) + f * .34f + up * .55f;
            float beat = Mathf.Sin(Time.time * 6.04f);
            momiji.Swing = karasu.Swing = new Vector2(Mathf.Max(0, beat), Mathf.Max(0, -beat)) * 24;
            if (Once(ref step, 1, t > .2f)) karasu.Play(PlayerAnimation.Reach, .2f);
            if (Once(ref step, 2, t > 1.3f)) karasu.Idle(.3f);
            var toes = seat + f * .35f - up * .36f;
            if (t < 1.8f) Shoot(seat + f * 2.3f + up * .7f, seat + up * .5f, 38); else Shoot(toes + f * 1.9f + r * .5f + up * .15f, toes, 38);
        });
        momiji.Swing = karasu.Swing = Vector2.zero;
        dango.gameObject.SetActive(false);
        yield return Talk("c3_askprice");
        // 遠くで、子供が親のところへ走っていく
        Vector3 far = G(w.position + f * 11);
        R("小太郎の母").Place(far + r * 3, far);
        R("女の子").Place(far - r * 3, far);
        R("女の子").Walk(far + r * 2.2f, R("小太郎の母").transform.position, 3.2f);
        yield return Film(3, t => Shoot(seat - f * 1.5f + r * 1.3f + up * .95f, far + up * .6f, 42));
        yield return Talk("c3_supperprice");
        Show("弁当箱", "卵焼き");
        yield return Film(2.2f, t => Fix("弁当箱", t));
        yield return Talk("c3_boxes");
        // ふっくらしたほうを、烏丸の箱へ。泣き出した頬を、左右に引く
        var egg = T("卵焼き");
        var egg0 = egg.position;
        yield return Film(2, t => { egg.position = egg0 - r * (.56f * Mathf.SmoothStep(0, 1, t / 1.4f)) + up * (.14f * Mathf.Sin(Mathf.Clamp01(t / 1.4f) * Mathf.PI)); Fix("弁当箱", t); });
        momiji.Stay(momiji.transform.position - r + f * .9f);   // 腰かけたまま、上体だけを向け合う
        karasu.Stay(karasu.transform.position + r + f * .9f);
        yield return Film(3, t =>
        {
            momiji.Gaze = karasu.Eye; karasu.Gaze = momiji.Eye;
            if (t > .7f && momiji.State != PlayerAnimation.Reach) { momiji.Play(PlayerAnimation.Reach, .2f); CombatSound.Play("petal_drop", .4f); }
            Shoot(seat + f * 2.1f + up * .65f, seat + up * .7f, 36);
        });
        player.Controls.Rooted = false;
    }

    // ---- 03-50 小さな買い物 ----
    IEnumerator Hairpin()
    {
        Vector3 up = Vector3.up, shop = Before(Map.PinShop, 1.9f);
        Transform tray = T("髪飾り"), big = tray.GetChild(0), small = tray.GetChild(1);
        Aim("pin", shop);
        Place("髪飾りを見る", shop);
        yield return Use("髪飾りを見る");
        Face(Map.PinShop);
        player.Controls.Rooted = true;
        atori.Perch(tray.position + tray.right * .55f, P);
        yield return Talk("c3_pin");
        // 小さいほうの留め金を、確かめる
        Aim("clasp", null);
        yield return Hold("clasp", () => small.position + up * .2f, .9f);
        CombatSound.Play("glint", .5f);
        yield return Film(1.4f, t => { small.localRotation = Quaternion.Euler(-30, 0, 20 * Mathf.Sin(t * 9) * Mathf.Exp(-t * 3)); Shoot(small.position + up * .34f - Flat(Map.PinShop - P).normalized * .4f, small.position, 30); }, 1);
        small.localRotation = Quaternion.identity;
        Aim("tryon", null);
        yield return Touch("tryon", () => T("髪飾りの鏡").position + up * .3f);
        small.gameObject.SetActive(false);
        Hold12("つけた髪飾り", () => new Pose(Crown.position + player.transform.right * .105f + up * .13f + player.transform.forward * .03f, player.transform.rotation));
        CombatSound.Play("glint", .4f);
        yield return Film(1.5f, t => Fix("鏡前", t), 1);
        yield return Talk("c3_try");
        // 薄紙に包んで、稲穂のお守りと一緒に
        Aim("wrap", null);
        yield return Touch("wrap", () => P + player.transform.forward * .5f + up * 1.1f);
        Drop12("つけた髪飾り");
        Hold12("薄紙の包み", () => new Pose(Palm + up * .04f, player.transform.rotation));
        Hold12("稲穂のお守り", () => new Pose(Palm + player.transform.right * -.12f - up * .02f, player.transform.rotation));
        Receive("pin");
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2.4f, t => { var o = Palm; Shoot(o + player.transform.forward * .8f + player.transform.right * .35f + up * .3f, o, 34); }, 1);
        Drop12("薄紙の包み");
        Drop12("稲穂のお守り");
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        player.Controls.Rooted = false;
        // 鼻の赤い紅葉が駆けてくる。耳打ちの中身は、聞こえない
        var to = By(-.2f, 1.1f);
        momiji.Place(G(to + Flat(-Map.PinShop).normalized * 7), P);
        momiji.Walk(to, P, 5.5f);
        yield return Film(1.3f, t => Shoot(P + player.transform.forward * 2 + up * 1.6f - player.transform.right * .8f, Vector3.Lerp(P, momiji.transform.position, .6f) + up * 1.1f, 48), 2);
        yield return Talk("c3_rednose");
        Face(momiji.transform.position);
        momiji.Place(G(P + player.transform.forward * .5f), P);
        Vector3 pair = (P + momiji.transform.position) / 2, side = player.transform.right;
        int step = 0;
        yield return Film(4.6f, t =>
        {
            if (Once(ref step, 1, t > 2.3f)) { player.Anim.Play(PlayerAnimation.Wave, .15f); CombatSound.Play("bell", .7f); CombatFx.Petals(P + up * 1.5f, up, 30, 3); mio.Stay(P); }
            if (t < 2.9f) Shoot(pair + side * 3.4f + up * 1.5f, pair + up * 1.15f, 40);
            else { mio.Gaze = P + up * 1.3f; var d = Flat(P - mio.transform.position).normalized; Shoot(mio.Eye + d * 2.2f + Vector3.Cross(up, d) * .7f, mio.Eye - up * .15f, 38); }
        }, 2);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
    }

    // ---- 03-51 帰り太鼓 ----
    const float Step12 = .52f, Rest12 = 1.1f, Ring12 = 3.9f;
    static readonly float[] Taps = { 0, 1, 1.5f, 2, 3 };
    bool dancing;
    float turn12;

    IEnumerator Dance()
    {
        Vector3 up = Vector3.up, tower = T("祭りの櫓").position, seat = T("座布団").position;
        mio.Follow();
        Aim("seat", seat);
        yield return Talk("c3_seek");
        Place("座布団に座る", seat);
        yield return Use("座布団に座る");
        mio.Place(G(seat + new Vector3(-.3f, 0, -1.5f)), tower);
        atori.Perch(seat + new Vector3(-.35f, .05f, .9f), tower);
        yield return Film(2.4f, t => Fix("座布団", t));
        Put(seat, tower);
        Sit(true);
        yield return Film(2, t => Shoot(seat + up * 1.1f - Flat(tower - seat).normalized * .5f, Vector3.Lerp(tower + up * 1.2f, tower + up * 4.6f, Mathf.SmoothStep(0, 1, t / 1.7f)), 58), 1);
        yield return Talk("c3_seat");
        kotaro.Play(PlayerAnimation.Wave, .2f);
        kotaro.Gaze = P + up;
        yield return Talk("c3_kotaro");

        // 輪に入る。太鼓で歩き、静かな間に右足を踏む
        var crowd = new List<Actor> { mio, momiji, karasu, chidori };
        foreach (var n in new[] { "おかみさん三", "笛の老人", "女の子", "小太郎の母", "伊助", "影役", "おかみさん四", "弥助", "平吉", "弥一", "藁の鳥の子", "猪助" }) crowd.Add(R(n));
        float from = 250;
        yield return Dark(() =>
        {
            Sit(false);
            Hide("座布団");
            Put(On12(tower, from), On12(tower, from - 12));
            turn12 = from;
            for (int i = 0; i < crowd.Count; i++) { float a = Slot12(i, crowd.Count); crowd[i].Place(G(On12(tower, a)), On12(tower, a - 12)); }
            kotaro.Play(PlayerAnimation.Sit, 0);
            atori.Perch(tower + new Vector3(-1.5f, .06f, -2.2f), P);
        });
        Beat = "輪";
        Aim("dance", null, "dance", 12);
        AskKey = Key("stomp");
        float measure = 3 * Step12 + Rest12;
        int tap = 0, stomps = 0;
        bool stamped = false;
        for (float t = -.4f, last = 0; t < measure * 6; t += Time.deltaTime)
        {
            int bar = Mathf.Max(0, (int)(t / measure));
            float now = t - bar * measure;
            if (bar != (int)last) { last = bar; tap = 0; stamped = false; }
            while (tap < Taps.Length && now >= Taps[tap] * Step12) { bool loud = tap is 0 or 4; CombatSound.Play(loud ? "garden_wood" : "step_wood", loud ? .9f : .6f); tap++; }
            bool still = now > 3 * Step12 + .18f;   // 休符。足もとに、足跡の影が出る
            var mark = T("足跡");
            if (still)
            {
                player.Controls.Rooted = true;
                if (!mark.gameObject.activeSelf) { mark.SetPositionAndRotation(G(P + player.transform.right * .18f + player.transform.forward * .28f) + up * .03f, player.transform.rotation); mark.gameObject.SetActive(true); }
                Cue = !stamped;
                AskAt = stamped ? null : mark.position + up * .3f;
                if (!stamped && player.Controls.Touched) { stamped = true; stomps++; player.Anim.Play(PlayerAnimation.Land, .05f); CombatSound.Play("step_soil", 1); CombatFx.Petals(mark.position, up, 14, 2); SakuraWorld.Ripple(mark.position, .8f); }
                foreach (var a in crowd) { a.Stay(); if (a is PuppetActor q && q.State == PlayerAnimation.Locomotion) q.Play(PlayerAnimation.Wave, .15f); }
            }
            else
            {
                if (mark.gameObject.activeSelf)
                {   // ずれても、踏まなくても、輪はそのまま受け止めて進む。足音は、回るほど増える
                    mark.gameObject.SetActive(false); AskAt = null; Cue = false; player.Controls.Rooted = false;
                    player.Anim.Play(PlayerAnimation.Locomotion, .15f);
                    for (int i = 0; i <= bar / 2; i++) CombatSound.Play(i % 2 == 0 ? "step_soil" : "step_wood", .5f + .08f * bar);
                }
                var q0 = Flat(P - tower);
                turn12 = Mathf.Atan2(q0.x, q0.z) * Mathf.Rad2Deg;
                player.Controls.Mute(1);
                player.Controls.March(Flat(On12(tower, turn12 - 16) - P).normalized);
                March12(tower, crowd);
            }
            yield return null;
        }
        Beat = "輪の終わり";
        T("足跡").gameObject.SetActive(false);
        AskAt = null; Cue = false; player.Controls.Rooted = false;
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        if (stomps > 0) Save?.SetFlag(Fest + "dance");
        // アトリのぺたんに、何百人の足音が重なる。輪は通りから門を越える
        Vector3 a0 = new Vector3(6, 24, -4), b0 = Map.Gate, c0 = Map.Below;
        for (int i = 0; i < crowd.Count; i++) { float u = i / (float)crowd.Count; var p = G(u < .7f ? Vector3.Lerp(a0, b0, u / .7f) : Vector3.Lerp(b0, c0, (u - .7f) / .6f)); crowd[i].Place(p, c0); crowd[i].Walk(G(p + Flat(c0 - a0).normalized * 9), null, 1.7f); }
        int step = 0;
        yield return Film(6, t =>
        {
            if (Once(ref step, 1, t > .5f)) { CombatSound.Play("step_soil", .5f); atori.Ring(.4f); }
            for (int i = 0; i < 7; i++) if (Once(ref step, i + 2, t > 1.3f + i * .6f)) { CombatSound.Play("step_soil", .5f + i * .07f); CombatSound.Play("step_wood", .3f + i * .07f); CombatSound.Play(i % 2 == 0 ? "garden_wood" : "land", .3f + i * .06f); }
            if (t < 1.2f) Shoot(atori.Eye + Flat(P - atori.Eye).normalized * 1.3f + up * .2f, atori.Eye - up * .1f, 36);
            else Shoot(Vector3.Lerp(new Vector3(8, 33, -18), new Vector3(34, 35, -34), (t - 1.2f) / 4.8f), Vector3.Lerp(new Vector3(18, 24, -11), b0 + new Vector3(8, 0, -5), (t - 1.2f) / 4.8f), 52);
        }, 2);
        for (int i = 0; i < crowd.Count; i++) { float a = Slot12(i, crowd.Count); crowd[i].Place(G(On12(tower, a)), On12(tower, a - 12)); }
        dancing = true;
        Side(Round(tower, crowd));
        yield return Talk("c3_scroll");
        dancing = false;
        yield return Film(3, t => Shoot(tower + new Vector3(-8, 4 + t * .6f, -8), tower + up * 1.5f, 52), 2);
    }

    static Vector3 On12(Vector3 tower, float angle) => tower + Quaternion.Euler(0, angle, 0) * Vector3.forward * Ring12;
    float Slot12(int i, int all) => turn12 + 360f / (all + 1) * (i + 1);
    /// <summary>輪の人たちを、つぐみの位置に合わせて進ませる</summary>
    void March12(Vector3 tower, List<Actor> crowd)
    {
        for (int i = 0; i < crowd.Count; i++)
        {
            if (crowd[i] is PuppetActor q && q.State == PlayerAnimation.Wave) q.Idle(.15f);
            crowd[i].Walk(G(On12(tower, Slot12(i, crowd.Count) - 10)), null, 2.6f);
        }
    }
    /// <summary>話しているあいだも、輪は回る。澪だけは、つぐみのそばに残る</summary>
    IEnumerator Round(Vector3 tower, List<Actor> crowd)
    {
        crowd.Remove(mio);
        mio.Stay(P);
        while (dancing) { turn12 -= 18 * Time.deltaTime; March12(tower, crowd); yield return null; }
        foreach (var c in crowd) if (c.Shown) c.Stay();
    }

    // ---- 03-52 帰りの魚 ----
    IEnumerator Hill()
    {
        Transform hill = T("丘"), koi = T("大鯉");
        Vector3 up = Vector3.up, pond = hill.position, rim = G(pond - hill.forward * 2.9f), away = G(pond - hill.forward * 7.6f), fish = koi.position;
        Aim("anchorPond", rim);
        // 尾の継ぎ目、赤い紐の空の手紙筒、それから小さな鯉たち。説明の台詞は入れない
        yield return Film(7, t =>
        {
            Transform seam = koi.Find("継ぎ目"), tube = koi.Find("手紙筒");
            if (t < 2.2f) Shoot(seam.position + koi.right * (1.9f - t * .1f) + up * .2f, seam.position, 34);
            else if (t < 4.2f) Shoot(tube.position + koi.right * 1.3f + koi.forward * .3f, tube.position, 30);
            else Shoot(pond - hill.forward * 11 + hill.right * 3 + up * (1.4f + (t - 4.2f) * .3f), fish - up * 1.6f, 52);
        });
        // 池の縁に影を残し、離れて、入れ替わる。どこでしくじっても、縁へ戻ってやり直せる
        int before = Flip.Uses;
        while (Flip.Uses == before)
        {
            Aim("anchorPond", rim, "pond", 30);
            yield return Until(() => Left(rim, 3.2f) || Flip.Uses > before);
            if (Flip.Uses > before) { if (!Left(rim, 3.2f) && Far(P, rim) > 3.2f) before = Flip.Uses; continue; }   // 池と関わりのない鏡転は、数えない
            Aim("apart", away, "apart2", 20);
            yield return Until(() => Far(P, rim) > 4.2f || !Left(rim, 3.2f));
            if (Flip.Uses > before || !Left(rim, 3.2f)) continue;
            Aim("flipPond", null, "apart2", 20);
            yield return Until(() => Flip.Uses > before || !Left(rim, 3.2f));
        }
        yield return Until(() => !(player.Action is FlipAction));
        // 次の花火まで、動けない影が、穏やかに笑いつづける
        Goal = null;
        var shade = Mirror.Latest;
        Vector3 there = shade ? shade.transform.position : away;
        Face(there);
        int step = 0;
        yield return Film(6, t =>
        {
            Sky12(t, ref step);
            var d = Flat(P - there).normalized;
            var side = Vector3.Cross(up, d);
            if (t < 2.2f) { var f = shade ? shade.transform.forward : d; Shoot(there + f * 2.1f + Vector3.Cross(up, f) * .5f + up * 1.45f, there + up * 1.25f, 36); return; }
            if (player.Anim.State != PlayerAnimation.Wave) player.Anim.Play(PlayerAnimation.Wave, .2f);
            if (t < 3.9f) { Shoot(P - d * 2 + side * .5f + up * 1.45f, P + up * 1.22f, 38); return; }
            // 手を振るつぐみの肩ごしに、向こうの影まで。離れた距離によらず、二人とも画面に入る
            var from = P + d * 2.3f + side * 1.1f;
            from.y = Mathf.Max(P.y, G(from).y) + 1.75f;
            Shoot(from, Vector3.Lerp(P, there, .5f) + up * 1.1f, 46);
        }, 2);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        mio.Place(By(.2f, 1.3f), pond);
        atori.Perch(G(By(.9f, -.7f)) + up * .05f, P);
        yield return Talk("c3_hill");
        // 味噌餅の大きいほうを、嘴へ
        Hold12("味噌餅", () => new Pose(Palm + up * .03f, player.transform.rotation));
        Aim("mochi", null);
        yield return Touch("mochi", () => atori.Eye + up * .25f);
        var big = T("味噌餅").GetChild(0);
        var home = big.localPosition;
        step = 0;
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, true)) player.Anim.Play(PlayerAnimation.Reach, .2f);
            big.position = Vector3.Lerp(Palm, atori.Eye + Flat(atori.transform.forward).normalized * .14f, Mathf.SmoothStep(0, 1, t / 1.3f));
            if (Once(ref step, 2, t > 1.4f)) CombatSound.Play("petal_drop", .5f);
            Shoot(Vector3.Lerp(P + up, atori.Eye, .6f) + player.transform.right * 1.9f + up * .3f, Vector3.Lerp(P + up, atori.Eye, .6f), 38);
        }, 1);
        big.localPosition = home;
        Drop12("味噌餅");
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        step = 0;
        yield return Film(4.4f, t => { Sky12(t, ref step); Shoot(pond - hill.forward * 10 + up * 1.3f, pond + up * (7 + t * .8f), 60); });   // 花火の明るさのまま、朝へ
        foreach (var n in new[] { "花火一", "花火二", "花火三" }) Burst12(n, 1);
    }
}
