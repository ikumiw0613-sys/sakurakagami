using System.Collections;
using UnityEngine;

// 第二幕の前半: 伝令を運び戻し、崩れ道で千鳥を助け、斜面を下る(03-04)
public partial class HyakkiStory
{
    IEnumerator Letters()
    {
        var beast = T("並木の獣");
        beast.gameObject.SetActive(true);
        var lay = beast.position;
        rokuro.Place(Seat + new Vector3(1.3f, 0, 0), HyakkiMap.View);
        mio.Follow();
        Place("獣", lay);
        Aim("beast", lay);
        yield return Use("獣");
        Beat = "運ぶ";
        var held = Side(Follow(beast, .92f));
        Aim("beast", HyakkiMap.Tea);
        Place("六郎", rokuro.transform.position);
        yield return Use("六郎");
        StopCoroutine(held);
        Beat = "茶屋";
        beast.SetPositionAndRotation(G(Seat + new Vector3(.5f, 0, 1.2f)) + Vector3.up * .1f, Quaternion.Euler(0, 40, 0));
        // 帳面の、数人の名に丸がつく。手紙筒は空
        rokuro.Stay(P);
        yield return Talk("c3_tube");
        beast.gameObject.SetActive(false);
        beast.position = lay;
    }

    /// <summary>逆さに吊られた千鳥の、頭の高さ</summary>
    Vector3 Hang => T("吊り枝").position;
    const float HungUp = 1.15f;   // そこから足先までの高さ

    IEnumerator Cliff()
    {
        Vector3 top = HyakkiMap.CliffTop, ledge = HyakkiMap.Ledge;
        Hung(true);
        bandits[0].Place(G(ledge + new Vector3(-1.9f, 0, -1.2f)), ledge);
        bandits[1].Place(G(ledge + new Vector3(-2.2f, 0, .7f)), ledge);
        bandits[0].Armed = bandits[1].Armed = true;
        mio.Follow();
        Aim("atori", HyakkiMap.Dosojin);
        atori.Ahead = HyakkiMap.Dosojin;
        yield return Until(() => Far(P, HyakkiMap.Dosojin) < 7);
        Aim("atori", top);
        atori.Ahead = top;
        yield return Until(() => Far(P, top) < 5);
        Beat = "崖";
        atori.Ahead = null;
        Face(ledge);
        mio.Place(By(-.6f, 1.6f), ledge);
        yield return Talk("c3_tilt");
        yield return Film(2.6f, t => { var (at, look, fov) = Overlook(t); Shoot(at, look, fov); }, 4);
        yield return Talk("c3_hang");

        // 崖の上に鏡影を残してから、狭い足場へ下りる
        Side(Kicking());
        while (true)
        {
            Aim("cliff", top, "cliff", 12);
            yield return Until(() => Left(top, 7));
            Aim("ledge", ledge);
            yield return Until(() => Far(P, ledge) < 3.6f && Mathf.Abs(P.y - ledge.y) < 4 || !Left(top, 7));
            if (!Left(top, 7)) continue;
            if (Beat != "足場") { Beat = "足場"; yield return Talk("c3_cord"); foreach (var b in new[] { bandits[0], bandits[1] }) b.Walk(G(ledge + new Vector3(-4.2f, 0, -3)), P, 2.5f); }
            Place("千鳥", G(Hang) + Vector3.up * .05f);
            Aim("ledge", ledge);
            want = "千鳥";
            yield return Until(() => want == null || !Left(top, 7));
            if (want != null) { want = null; continue; }   // 鏡影を置き直したら、やり直し

            // 掴んだとたんに、枝が折れはじめる。鏡転で、千鳥ごと崖の上へ
            CombatSound.Play("crack", .9f);
            player.View.Shake(.08f);
            Aim("flip", top, "return", 6);
            var from = P;
            float left = 5;
            bool saved = false;
            while (left > 0)
            {
                left -= Time.deltaTime;
                if (Far(P, top) < 7 && P.y > top.y - 3) { saved = true; break; }
                chidori.transform.position = Hang + Vector3.down * ((5 - left) * .05f) + Vector3.right * Mathf.Sin(left * 30) * .03f;
                if (Mathf.Repeat(left, 1.2f) < Time.deltaTime) CombatSound.Play("crack", .5f);
                yield return null;
            }
            if (saved) break;
            CombatSound.Play("crack", 1);
            yield return Dark(() => { Hung(true); Mirror.Clear(true); Put(top, ledge); mio.Place(By(-.6f, 1.6f), ledge); });
        }
        Beat = "助けた";
        Mirror.Clear(false);   // 足場に残った鏡影は、枝と一緒に落ちる
        Hung(false);
        chidori.Place(By(.5f, .8f), P);
        bandits[0].Show(false);
        bandits[1].Show(false);
        player.View.Shake(.1f);
        CombatSound.Play("crack", 1);
        Side(Rush());
        yield return Talk("c3_phew");
    }

    /// <summary>千鳥を枝に逆さに吊るす、または下ろす</summary>
    void Hung(bool on)
    {
        T("吊り枝").gameObject.SetActive(on);
        if (!on) { chidori.Grounded = true; chidori.body.transform.localRotation = Quaternion.identity; chidori.body.transform.localPosition = Vector3.zero; chidori.Idle(0); return; }
        chidori.Show(true);
        chidori.Grounded = false;
        chidori.Place(Hang, HyakkiMap.CliffTop);
        chidori.body.transform.localPosition = Vector3.up * HungUp;
        chidori.body.transform.localRotation = Quaternion.Euler(0, 0, 178);
    }

    IEnumerator Kicking() { while (Now == Maku.Cliff && Beat != "助けた") { chidori.Play("Hurt", .1f, .7f); yield return Pause(1.3f); } }

    // 澪は、崖下の相手へ先に下りていく
    IEnumerator Rush() { yield return Pause(1.5f); mio.Walk(HyakkiMap.SledTop + new Vector3(-10, -4, 7), null, 5); yield return Pause(3.5f); mio.Show(false); }

    IEnumerator Slide()
    {
        var plank = T("橇の板");
        chidori.Grounded = true;
        chidori.Show(true);
        if (Far(chidori.transform.position, P) > 6) chidori.Place(By(1, 1), plank.position);
        chidori.Follow();
        mio.Show(false);
        Aim("board", plank.position);
        Place("橇の板", plank.position);
        yield return Use("橇の板");
        chidori.Place(G(plank.position + new Vector3(1.1f, 0, .4f)), P);
        yield return Talk("c3_board");
        while (true)
        {
            plank.gameObject.SetActive(false);
            Playing = true;
            Beat = "滑走";
            player.Controls.Rooted = true;
            chidori.Grounded = false;
            chidori.Stay();
            sled.Ride(chidori.transform);
            player.View.Snap();
            Aim("sled", null, "sled", 99);
            CombatSound.Play("garden_wood", .9f);
            var chatter = Side(Shouts());
            while (sled.Now == SledRun.Step.Ride)
            {
                AskAt = sled.Near ? sled.Drum : (Vector3?)null;
                AskKey = keyCut;
                if (sled.Near) { hud.PromptKey = keyCut; hud.PromptAt = sled.Drum; } else hud.PromptAt = null;
                if (sled.Near && player.Controls.Touched) sled.Strike();
                Steady();
                yield return null;
            }
            AskAt = null;
            hud.PromptAt = null;
            while (sled.Now == SledRun.Step.Cut) { Steady(); yield return null; }
            StopCoroutine(chatter);
            if (sled.Won) break;
            story.Hush();
            yield return Dark(() => { player.Motor.Path = null; sled.Hide(); Put(HyakkiMap.SledTop, HyakkiMap.SledEnd); }, .5f);
        }
        // 止まりきれずに、坂の下へ放り出される
        var end = HyakkiMap.SledEnd + new Vector3(-3, 0, 3);
        yield return Dark(() =>
        {
            player.Motor.Path = null;
            sled.Hide();
            player.Controls.Rooted = false;
            player.Anim.Play(PlayerAnimation.Locomotion, .1f);
            chidori.Grounded = true;
            Put(end, HyakkiMap.Below);
            chidori.Place(By(-1.5f, 1.2f), P);
        }, .35f);
        Playing = false;
        Tip = null;
    }

    void Steady()
    {
        var f = player.transform.forward;
        player.View.yaw = Mathf.LerpAngle(player.View.yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-4 * Time.deltaTime));
    }

    // 下りながらの掛け合い
    IEnumerator Shouts()
    {
        yield return Pause(.7f);
        foreach (var (line, rest) in new[] { ("c3_sled1", 1.7f), ("c3_sled2", 2.3f), ("c3_sled3", 1.3f), ("c3_sled4", 4f) }) { story.Note(line, rest); yield return Pause(rest); }
    }

    IEnumerator Brawl()
    {
        // 橇から投げ出された残りと戦う
        chidori.Walk(G(HyakkiMap.Below + new Vector3(8, 0, 6)), HyakkiMap.Below, 4);
        mio.Place(G(HyakkiMap.Below + new Vector3(6, 0, 3)), HyakkiMap.Below);
        Aim("brawl", HyakkiMap.Below);
        player.Combat.PrepareFight();
        band.Rouse(1.8f);
        bool clear = false;
        void Won() => clear = true;
        band.Cleared += Won;
        yield return Pause(1.3f);
        player.Combat.LockOn();
        while (!clear && !band.Done) yield return null;
        band.Cleared -= Won;
        Beat = "勝ち";
        player.Combat.Health.Restore();
        Mirror.LeaveCombat();
        yield return Pause(1.1f);
        player.Combat.Sheathe(true);
        Come(chidori, By(1.4f, .2f), P);
        Come(mio, By(.2f, 2.2f), P);
        karasu.Place(G(P + player.transform.forward * 7 + player.transform.right * 1.5f), P);
        karasu.Walk(By(3, .8f), P, 2.4f);
        int step = 0;
        yield return Film(1.5f, t =>
        {
            if (Once(ref step, 1, t > .5f)) chidori.Play("Jump", .1f);
            if (Once(ref step, 2, t > 1.3f)) chidori.Idle();
            var c = chidori.transform.position;
            Shoot(c + chidori.Forward * 2.8f + Vector3.up * 1.1f, c + Vector3.up, 42);
        }, 1);
        yield return Talk("c3_wow");
    }
}
