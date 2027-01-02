using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第八幕 天風峡: 売れ残り(03-28)、六枚羽(03-29)、三度目の稽古(03-30)、あと一枚(03-31)。そのあとの Camp が、次の段階への接続点
public partial class HyakkiStory
{
    IEnumerator Leftover()
    {
        yield return Talk("c3_fans");
        momiji.Walk(Map.Hall + new Vector3(6, 0, -6), null, 3);
        // 窓の外に、先に影を置いておく
        var yard = G(Garden);
        karasu.Stay(P);
        Aim("anchorGarden", yard, "garden");
        yield return Until(() => Left(yard, 5));
        Beat = "見張り";
        var inside = G(Map.Hall + new Vector3(4, 0, -8));
        Aim("porch", inside);
        yield return Reach(inside, 2.6f);
        momiji.Show(false);
        // 目を離した隙に、烏丸が庭を抜ける
        karasu.Place(G(Map.Hall + new Vector3(1, 0, -8.5f)), yard);
        Beat = "逃げた";
        CombatSound.Play("dash", .8f);
        karasu.Walk(yard, null, 3.1f);
        Aim("catchKarasu", yard, "return", 6);
        yield return Until(() => Far(P, karasu.transform.position) < 2.6f);
        karasu.Stay(P);
        player.Combat.Mirror.Clear(false);
        Beat = "捕まえた";
        CombatSound.Play("land", .5f);
        yield return Pause(.4f);
        karasu.Place(By(1.7f, 0), P);
        yield return Talk("c3_caught");
        // 白砂に、輪と道を描く
        var sand = T("白砂");
        sand.gameObject.SetActive(true);
        sand.position = G(P + player.transform.forward * .9f + player.transform.right * 1.0f) + Vector3.up * .03f;
        karasu.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2, t => { CombatSoundTick(t, .5f, "step_soil"); for (int i = 0; i < sand.childCount; i++) sand.GetChild(i).gameObject.SetActive(t > i * .5f); var (at, look, fov) = Shots("白砂", t).Value; Shoot(at, look, fov); });
        karasu.Idle();
        yield return Talk("c3_sand");
        yield return Talk("c3_unsold");
        // 襖の音。紅葉の声が、後ろから入る
        CombatSound.Play("garden_door", .8f);
        momiji.Place(By(-1.5f, 1.4f), P);
        yield return Pause(.3f);
        yield return Talk("c3_late");
        // 朝の台所。親指のくぼみのある握り飯が、十六
        yield return Dark(() => { Hide("白砂"); Show("十六の握り飯"); }, .5f);
        yield return Film(2.6f, t => { var o = T("十六の握り飯").position; Shoot(o + new Vector3(.7f - t * .1f, .8f, -1.1f), o, 36); });
    }

    IEnumerator Wings()
    {
        var crow3 = R("夜叉鴉");
        crow3.Armed = true;
        var carts = T("荷車の列").position;
        yield return Along("gorge", 6, new Vector3(-8, 27, -110), carts);
        Beat = "的";
        var ledge = G(Map.Gorge + new Vector3(0, 0, 9));
        crow3.Place(ledge, P);
        yield return Talk("c3_mark");
        // 小袖が舞う。烏丸の団扇が、弓の狙いを外す
        int step = 0;
        karasu.Place(By(1.4f, 1.6f), crow3.transform.position);
        momiji.Place(By(1.2f, -1.5f), crow3.transform.position);
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, t > .3f)) { karasu.Play("Slash2", .08f); CombatSound.Play("swing2", .8f); CombatFx.Petals(P + Vector3.up * 2 + player.transform.forward * 2, player.transform.forward, 60, 5); }
            if (Once(ref step, 2, t > .9f)) CombatSound.Play("guard", .7f);
            Shoot(karasu.Eye - karasu.Forward * 2.6f + Vector3.up * .5f + Vector3.Cross(Vector3.up, karasu.Forward) * .9f, karasu.Eye + karasu.Forward * 5, 52);
        }, 4);
        yield return Talk("c3_five");
        // 互いの頬の米粒を指して、一瞬笑う。烏丸が、岩に叩き込まれる
        step = 0;
        karasu.Place(crow3.transform.position + Flat(P - crow3.transform.position).normalized * 1.7f, crow3.transform.position);
        yield return Film(2.8f, t =>
        {
            if (Once(ref step, 1, t > .2f)) { karasu.Play(PlayerAnimation.Reach, .1f); crow3.Play(PlayerAnimation.Reach, .1f); karasu.Mood = crow3.Mood = 1; }
            if (Once(ref step, 2, t > 1.7f)) { crow3.Play("Slash4", .05f); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 3, t > 1.95f)) { karasu.Play("Hurt", .05f, .4f); CombatSound.Play("burst", .9f); player.View.Shake(.25f); karasu.Walk(G(crow3.transform.position + new Vector3(4.5f, 0, 2)), null, 12); }
            var mid = (karasu.Eye + crow3.Eye) / 2;
            Shoot(mid + Vector3.Cross(Vector3.up, crow3.Forward) * 2.9f, mid - Vector3.up * .1f, 42);
        }, 4);
        karasu.Show(false);
        crow3.Mood = 0;
        crow3.Show(false);
        // 子供の手を取り、岩陰まで走る。羽の雨は、先に影が落ちる
        var kid = R("子供");
        var rock = G(T("岩陰").position);
        Side(Feathers(rock));
        for (int i = 0; i < 2; i++)
        {
            Beat = "子供" + (i + 1);
            kid.Place(G(carts + new Vector3(1.6f - i * 2.6f, 0, -1.4f)), P);
            kid.body.transform.localScale = Vector3.one * (kid.tall * (i == 0 ? 1 : .92f));
            Aim("kid", kid.transform.position, i == 0 ? "kid" : null);
            Place("子供", kid.transform.position);
            yield return Use("子供");
            if (i == 0) yield return Talk("c3_child");
            kid.gap = 1;
            kid.Follow();
            Aim("shelter", rock);
            yield return Reach(rock, 2.6f);
            kid.Walk(rock, P, 4);
            CombatSound.Play("bell", .4f);
            yield return Pause(.5f);
            if (i == 0) { kid.Show(false); }
        }
        Beat = "岩陰";
        kid.Place(By(1.1f, .2f), P);
        yield return Talk("c3_child2");
        kid.Walk(rock, null, 3);
        // 紅葉が弓を封じるあいだに、残りを退ける
        Together(momiji);
        yield return Battle("archers", 20, 9, 1, carts, carts + new Vector3(-1, 0, -7), carts + new Vector3(3, 0, 6));
    }

    /// <summary>空から落ちる羽。鏡影を置いてあれば、そばに落ちる羽を、影が受ける</summary>
    IEnumerator Feathers(Vector3 rock)
    {
        var mark = T("羽の影");
        while (Now == Maku.Wings && Beat.StartsWith("子供"))
        {
            yield return Pause(2.3f);
            if (story.Talking || Filming || Far(P, rock) < 3 || !Beat.StartsWith("子供")) continue;
            var at = G(P + Flat(player.transform.forward) * (player.Speed * .5f));
            mark.gameObject.SetActive(true);
            mark.position = at + Vector3.up * .07f;
            CombatSound.Play("danger", .4f);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.05f) { mark.localScale = new Vector3(1, 1, 1) * Mathf.Lerp(.4f, 1, t); yield return null; }
            mark.gameObject.SetActive(false);
            CombatSound.Play("swing2", .8f);
            CombatFx.Petals(at + Vector3.up * 1.5f, Vector3.down, 30, 6);
            if (story.Talking || Far(P, at) > 1.5f) continue;
            if (Left(P, 6)) { var m = Mirror.Latest; CombatFx.Sparks(m.transform.position + Vector3.up * 1.4f, Vector3.up, 30, 1.2f); CombatSound.Play("parry", .8f); continue; }
            player.Combat.Receive(new Damage { amount = 8, point = P + Vector3.up, direction = Vector3.down, source = gameObject, unblockable = true });
        }
        mark.gameObject.SetActive(false);
    }

    IEnumerator Crow()
    {
        var teacher = R("夜叉鴉");
        teacher.Armed = true;
        momiji.Place(G(teacher.transform.position + Flat(P - teacher.transform.position).normalized * 2.6f + player.transform.right * -.9f), teacher.transform.position);
        yield return Talk("c3_learned");
        yield return Talk("c3_learned2");
        momiji.Armed = true;
        story.Note("c3_bend1", 2);
        // 一本目。紅葉の後ろへ回ると、風が途中で曲がり、崖の外へさらわれる
        int step = 0;
        var from = P;
        var right = player.transform.right;
        var fwd = player.transform.forward;
        yield return Film(2.6f, t =>
        {
            hud.Hidden = false;
            if (Once(ref step, 1, t > .2f)) { teacher.Play("Slash4", .1f); CombatSound.Play("swing2", 1); }
            if (t > .5f && t < 1.5f) { float k = t - .5f; CombatFx.Petals(teacher.transform.position + Vector3.up + Vector3.Lerp(Vector3.zero, from - teacher.transform.position, k) + right * Mathf.Sin(k * Mathf.PI) * 2.6f, -fwd, 3, 4); }
            if (Once(ref step, 2, t > 1.4f)) { player.Anim.Play("Hurt", .05f); CombatSound.Play("burst", .7f); player.View.Shake(.2f); }
            if (t > 1.4f) player.Motor.Path = from - fwd * (t - 1.4f) * 3.5f + Vector3.up * (1.2f * (t - 1.4f) - 1.8f * (t - 1.4f) * (t - 1.4f));
            Shoot(from + right * 4.6f + Vector3.up * 2.2f, from + fwd * 1.5f + Vector3.up, 56);
        }, 4);
        // 烏丸が、鞘で受け止める
        var sky = G(Map.Gorge) + new Vector3(13, 5, -9);
        karasu.Grounded = false;
        Side(Afloat(sky));
        yield return null;
        yield return Talk("c3_fall");
        Beat = "着いた";
        yield return Dark(() => { player.Motor.Path = null; karasu.Grounded = true; karasu.Idle(0); Put(from, teacher.transform.position); karasu.Place(By(.2f, 2), teacher.transform.position); player.Anim.Play(PlayerAnimation.Locomotion, .05f); }, .35f);
        // 上の翼で風を起こし、中段で絞り、下段で曲げている
        var front = Front(teacher, 3.4f);
        yield return Film(2, t => Shoot(teacher.Eye + front * 3.4f + Vector3.up * (.5f - t * .6f), teacher.Eye - Vector3.up * (.1f + t * .35f), 38));
        yield return Talk("c3_count");
        yield return Duel(crow, "crow", "crow");
        // 斬り結んだまま重なっているので、間を空け、左右に立たせる。長い得物は、顔の前を横切るので下ろす
        var gap = Flat(teacher.transform.position - P);
        gap = gap.sqrMagnitude < .01f ? player.transform.forward : gap.normalized;
        if (Far(teacher.transform.position, P) < 2.3f) teacher.Place(G(P + gap * 2.3f), P);
        var wing = Vector3.Cross(Vector3.up, gap);
        teacher.Armed = momiji.Armed = false;
        karasu.Place(G(teacher.transform.position + wing * 1.5f - gap * .3f), teacher.transform.position);
        momiji.Place(G(teacher.transform.position - wing * 1.6f - gap * .4f), teacher.transform.position);
        teacher.Play(PlayerAnimation.Sit, .4f);
        yield return Talk("c3_whose");
        // 最後の言葉は、烏丸の耳にだけ届く
        karasu.Play(PlayerAnimation.Sit, .3f);
        yield return Film(2.4f, t => Shoot(karasu.transform.position + new Vector3(1.9f, 1.3f, 1.8f - t * .1f), (karasu.transform.position + teacher.transform.position) / 2 + Vector3.up * .75f, 40));
        yield return Talk("c3_ear2");
        karasu.Idle();
    }
    IEnumerator Afloat(Vector3 sky)
    {
        for (float t = 0; Beat != "着いた"; t += Time.deltaTime)
        {
            player.Motor.Path = sky + Vector3.down * Mathf.Min(t * .18f, 3);
            player.transform.rotation = Quaternion.Euler(0, 20, 0);
            karasu.transform.SetPositionAndRotation(player.Motor.Path.Value + new Vector3(0, .35f, .55f), Quaternion.Euler(0, 200, 0));
            if (karasu.State != PlayerAnimation.Reach) karasu.Play(PlayerAnimation.Reach, .1f);
            yield return null;
        }
    }

    IEnumerator Tiles()
    {
        var tile = T("花の瓦");
        Aim("lastTile", tile.position);
        Place("花の瓦", tile.position);
        yield return Use("花の瓦");
        Beat = "瓦";
        // 竹の皮を押さえていた瓦を返す。裏に、花の印
        int step = 0;
        var q = tile.rotation;
        var p = tile.position;
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2, t => { float k = Mathf.Clamp01((t - .3f) / .6f); tile.SetPositionAndRotation(p + Vector3.up * Mathf.Sin(k * Mathf.PI) * .25f, q * Quaternion.Euler(0, 0, k * 180)); if (Once(ref step, 1, t > .9f)) CombatSound.Play("guard", .35f); var (at, look, fov) = Shots("花の瓦", t).Value; Shoot(at, look, fov); });
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        karasu.Place(By(1.5f, .8f), P);
        momiji.Place(By(1.3f, -.9f), P);
        yield return Talk("c3_flew");
        // 紅葉が握り飯を渡す。烏丸の袖から、一つ、もう一つ
        var rice = T("袖の握り飯");
        rice.gameObject.SetActive(true);
        rice.position = G((karasu.transform.position + momiji.transform.position) / 2) + Vector3.up * .05f;
        karasu.Play(PlayerAnimation.Reach, .2f);
        momiji.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2.8f, t => { for (int i = 0; i < rice.childCount; i++) rice.GetChild(i).gameObject.SetActive(t > i * .8f); Shoot(rice.position + player.transform.right * .8f - player.transform.forward * .9f + Vector3.up * 1.0f, rice.position + Vector3.up * .2f, 42); });
        karasu.Idle();
        momiji.Idle();
        yield return Talk("c3_spare2");
        // 谷の風だけ。竹の皮を閉じる
        yield return Film(3.4f, t => Shoot(P - player.transform.forward * (3 + t * .3f) + Vector3.up * 2.2f, P + player.transform.forward * 9 + Vector3.up * (1.6f + t * .2f), 52), 1);
    }

    /// <summary>
    /// いま作ってある所の終わり。四人の将を退けた里で、里と周りの道、寄り道の拠点を、自由に歩ける。
    /// 次の段階は、ここで目的を出し、Maku に続きの幕を足してつなぐ。
    /// </summary>
    IEnumerator Camp()
    {
        Aim("free", null);
        mio.Follow();
        while (true) yield return null;   // すぐに終えると進行が無い扱いになり、続きから始めたときに寄り道の拠点が動かない
    }
}
