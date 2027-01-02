using System.Collections;
using UnityEngine;

// 第二幕の後半: 情報屋(03-05)、鬼のいる門(03-06)、太鼓の家(03-07)
public partial class HyakkiStory
{
    IEnumerator Broker()
    {
        Aim("broker", karasu.transform.position);
        T("散った荷").gameObject.SetActive(true);
        // 烏丸が、千鳥の両頬をつまむ
        Come(karasu, By(2.0f, .5f), P, 2.4f);
        Come(chidori, By(1.9f, -.35f), P, 2.4f);
        Come(mio, By(-.1f, 1.7f), P);
        yield return Pause(1.2f);
        karasu.Stay(chidori.transform.position);
        chidori.Stay(karasu.transform.position);
        karasu.Play(PlayerAnimation.Reach, .2f);
        yield return Talk("c3_pinch");
        karasu.Idle();
        karasu.Stay(P);
        chidori.Stay(P);
        var card = T("名札");
        card.gameObject.SetActive(true);
        card.localScale = Vector3.one;
        int step = 0;
        card.SetPositionAndRotation(P + player.transform.forward * .58f + Vector3.up * 1.14f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(28, 0, 0));
        yield return Film(1.3f, t =>
        {
            if (Once(ref step, 1, true)) { karasu.Play(PlayerAnimation.Reach, .15f); CombatSound.Play("step_soil", .4f); }
            Shoot(P + player.transform.right * 1.7f + player.transform.forward * .5f + Vector3.up * 1.4f, card.position, 36);
        });
        karasu.Idle();
        yield return Talk("c3_card");
        card.gameObject.SetActive(false);

        // 散った荷物を拾う。片袖の裏に、赤い手形と白い縁取り
        var heap = T("散った荷");
        Beat = "荷";
        for (int i = 0; i < heap.childCount; i++)
        {
            var it = heap.GetChild(i);
            it.position = G(it.position) + Vector3.up * .03f;
            Place("荷", it.position);
            Aim("parcels", it.position);
            chidori.Walk(G(it.position + Flat(it.position - P).normalized * 1.1f), it.position, 3);   // 千鳥が先に駆け寄り、次の荷を教える
            yield return Use("荷");
            CombatSound.Play("step_soil", .6f);
            it.gameObject.SetActive(false);
        }
        Come(chidori, By(1.1f, .35f), P);
        // 拾った布に、つぐみの目が留まる。何を見たかは、次の構図で見せる
        Bow(0, 26);
        yield return Film(1.1f, t => Shoot(P + player.transform.forward * 1.25f - player.transform.right * .5f + Vector3.up * 1.3f, P + Vector3.up * 1.26f, 34));
        Unbow();
        var print = T("手形");
        print.gameObject.SetActive(true);
        print.SetPositionAndRotation(P + player.transform.forward * .5f + Vector3.up * .96f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(35, 0, 0));
        yield return Talk("c3_hand");
        print.gameObject.SetActive(false);

        // 傷口の手当て
        Beat = "手当て";
        yield return Dark(() =>
        {
            var at = G(HyakkiMap.Below + new Vector3(-3, 0, 2));
            Put(at, at + new Vector3(0, 0, 3));
            chidori.Place(By(.85f, 0), P);
            karasu.Place(By(1.6f, -1.5f), P);
            mio.Place(By(1.4f, 1.6f), P);
            player.Anim.Play(PlayerAnimation.Sit, .05f);
            chidori.Play(PlayerAnimation.Sit, .05f);
            player.Controls.Rooted = true;
        }, .5f);
        yield return Talk("c3_hurt");
        // つぐみが顔をしかめるほど、強く握る
        Aim("hand", null);
        AskKey = keySqueeze;
        float grip = 0;
        while (grip < 1)
        {
            AskAt = chidori.transform.position + Vector3.up * .8f;
            grip = player.Controls.Holding ? grip + Time.deltaTime / 1.8f : Mathf.Max(0, grip - Time.deltaTime);
            hud.PromptFill = grip;
            if (grip > .35f) player.View.Shake(.012f * grip);
            yield return null;
        }
        hud.PromptFill = 0;
        AskAt = null;
        CombatSound.Play("bell", .3f);
        yield return Film(1.6f, t => Shoot(P + player.transform.right * 1.5f + player.transform.forward * .5f + Vector3.up * .95f, P + player.transform.forward * .35f + Vector3.up * .72f, 38), 2);
        yield return Talk("c3_brave");
        player.Controls.Rooted = false;
        player.Anim.Play(PlayerAnimation.Locomotion, .4f);
        chidori.Idle();
    }

    IEnumerator Gate()
    {
        var axis = T("門の軸");
        chidori.Follow();
        mio.Follow();
        karasu.Walk(HyakkiMap.Gate + new Vector3(6, 0, -5), HyakkiMap.Gate, 2.6f);
        var spot = HyakkiMap.Gate + Flat(HyakkiMap.Below - HyakkiMap.Gate).normalized * 9;
        Aim("gate", spot);
        sangoku.Play(PlayerAnimation.Reach, .1f);
        Side(Sway());
        yield return Until(() => Far(P, spot) < 6);
        Beat = "門";
        Come(chidori, By(1.6f, -1), sangoku.transform.position);
        yield return Film(3.6f, t => { var d = Flat(HyakkiMap.Below - axis.position).normalized; Shoot(axis.position + d * (12 - t * .4f) + Vector3.Cross(Vector3.up, d) * 4.5f + Vector3.up * (1.3f + t * .5f), axis.position + Vector3.up * (4.2f - t * .3f), 48); }, 4);
        yield return Talk("c3_gate");

        // 空いた穴へ楔を入れると、紅葉と烏丸が門を据える
        Aim("wedge", T("楔").position);
        Place("楔", T("楔").position);
        yield return Use("楔");
        Beat = "楔";
        CombatSound.Play("garden_wood", 1);
        T("楔").gameObject.SetActive(true);
        momiji.Walk(axis.position + axis.right * 2.9f + axis.forward * .8f, axis.position, 4);
        karasu.Walk(axis.position - axis.right * 2.9f + axis.forward * .8f, axis.position, 4);
        int step = 0;
        yield return Film(3.4f, t =>
        {
            if (t > 1) Gateway(Mathf.Clamp01((t - 1) / .9f));
            if (Once(ref step, 1, t > 1.9f)) { CombatSound.Play("garden_door", 1); player.View.Shake(.2f); sangoku.Idle(); }
            var d = axis.forward;
            Shoot(axis.position + d * 9.5f + axis.right * 3 + Vector3.up * 1.8f, axis.position + Vector3.up * 2.6f, 48);
        }, 1);
        Gateway(true);
        sangoku.Idle();
        sangoku.Walk(G(axis.position + axis.forward * 3.2f - axis.right * 1.2f), P, 3);
        momiji.Walk(G(axis.position + axis.forward * 3.4f + axis.right * 1.4f), P, 4);
        yield return Pause(1);
        Come(mio, By(-.2f, 1.6f), P);
        Come(chidori, By(.9f, -1.1f), P);
        yield return Pause(.5f);
        yield return Talk("c3_gate2");
        // 「また引っこ抜いたの？」に、山獄が据わった門を振り返り、向き直る。紅葉の話から山獄の話へ移る間
        momiji.Gaze = sangoku.Eye;
        step = 0;
        yield return Film(1.2f, t =>
        {
            if (Once(ref step, 1, true)) sangoku.Stay(axis.position);
            if (Once(ref step, 2, t > .75f)) sangoku.Stay(P);
            Shoot(axis.position + axis.forward * 8.6f - axis.right * 2.6f + Vector3.up * 1.7f, axis.position - axis.right * .4f + Vector3.up * 2.5f, 46);
        });
        yield return Talk("c3_gate3");

        // 山獄の手が伸びたとたん、つぐみの鞘がその手首を撥ねる
        sangoku.Place(By(1.7f, 0), P);
        step = 0;
        yield return Film(2.1f, t =>
        {
            if (Once(ref step, 1, true)) sangoku.Play(PlayerAnimation.Reach, .15f);
            if (Once(ref step, 2, t > .7f)) { player.Anim.Play("Parry1", .05f); CombatSound.Play("parry", .8f); CombatFx.Sparks(P + player.transform.forward * .8f + Vector3.up * 1.3f, Vector3.up, 14, .7f); player.View.Shake(.08f); sangoku.Play("GuardHit", .05f); }
            if (Once(ref step, 3, t > 1.6f)) { player.Anim.Play(PlayerAnimation.Locomotion, .25f); sangoku.Idle(); }
            Shoot(P + player.transform.right * 3.0f + player.transform.forward * .8f + Vector3.up * 1.5f, P + player.transform.forward * .8f + Vector3.up * 1.35f, 42);
        }, 4);
        yield return Talk("c3_gate4");
    }

    // 担いだ門が、重みで揺れる
    IEnumerator Sway()
    {
        while (Now == Maku.Gate && Beat != "楔") { T("門").localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 2.2f, 0, Mathf.Sin(Time.time * .9f) * 3.2f); yield return null; }
    }

    void Gateway(bool stands) => Gateway(stands ? 1f : 0f);
    /// <summary>里の門が、担がれている(0)か、据わっている(1)か</summary>
    void Gateway(float down)
    {
        var gate = T("門");
        gate.position = homes["門"].position + Vector3.up * (1 - down) * 2.05f;
        if (down >= 1) gate.localRotation = Quaternion.identity;
    }

    IEnumerator Drum()
    {
        mio.Follow();
        chidori.Walk(HyakkiMap.Plaza + new Vector3(14, 0, -10), HyakkiMap.Plaza, 2.6f);
        // 二人は門の仕事へ戻る。先では、小太郎の打つ音が、もう聞こえている
        sangoku.Walk(G(HyakkiMap.Gate + new Vector3(-9.5f, 0, -1)), HyakkiMap.Gate, 2);
        momiji.Walk(G(HyakkiMap.Gate + new Vector3(-7, 0, -3)), HyakkiMap.Gate, 2);
        Side(Tapping());
        Aim("drum", TubSpot);
        Place("桶", TubSpot + new Vector3(0, 0, -.5f));
        yield return Use("桶");
        Beat = "桶";
        yield return Dark(() =>
        {
            Put(TubSpot + new Vector3(0, 0, -.95f), TubSpot + Vector3.forward);
            kotaro.Stay(P);
            mio.Place(TubSpot + new Vector3(2.4f, 0, -1.4f), TubSpot);
            player.Anim.Play(PlayerAnimation.Sit, .05f);
        }, .45f);
        atori.Perch(TubSpot + new Vector3(-.85f, .02f, .1f), P);
        yield return Talk("c3_tub");

        Playing = true;
        hud.Hidden = false;
        Aim("beat", null, "drum", 99);
        yield return Round(() => drum.Demo());
        yield return Round(() => drum.Play(false));
        yield return Talk("c3_beat");
        if (drum.Now != DrumBeat.Step.Good)
        {
            Aim("beat", null, "right", 99);
            yield return Round(() => drum.Play(true));
            Beat = drum.Now == DrumBeat.Step.Good ? "右手" : "実演";
        }
        else { yield return Round(() => drum.Play(false)); Beat = drum.Now == DrumBeat.Step.Good ? "合奏" : "実演"; }
        if (Beat == "実演") yield return Round(() => drum.Demo());   // アトリが踊って見せ、手は小太郎に合わせて動く
        Tip = null;
        // ぺたん。アトリの右足だけが鳴る
        var toe = TubSpot + new Vector3(-.85f, .02f, .1f);
        int step = 0;
        yield return Film(1.5f, t =>
        {
            atori.transform.position = toe + Vector3.up * Mathf.Max(0, Mathf.Sin(Mathf.Clamp01((t - .3f) / .4f) * Mathf.PI)) * .16f;
            if (Once(ref step, 1, t > .7f)) CombatSound.Play("step_soil", 1);
            Shoot(toe + new Vector3(-.9f, .45f, -.9f), toe + Vector3.up * .12f, 36);
        }, 1);
        Playing = false;
        drum.Hide();
        yield return Talk("c3_done");
        yield return Talk("c3_song");

        // 屋根のない家
        var house = T("屋根のない家").position;
        kotaro.Mood = -1;
        yield return Film(2.8f, t => Shoot(TubSpot + new Vector3(-2.2f, 2.0f, -2.6f), house + Vector3.up * (1.2f + t * .5f), 42 - t * 2), 2);
        yield return Talk("c3_roof");
        // 座る場所に丸を描き、小太郎が隣に三角を足す
        T("丸").gameObject.SetActive(true);
        CombatSound.Play("step_soil", .5f);
        yield return Talk("c3_tri");
        player.Anim.Play(PlayerAnimation.Locomotion, .4f);
        atori.Follow();
    }

    // 小太郎のひとり稽古。片方の手だけが早い。近いほど大きく聞こえ、桶に手をかけるとやむ
    IEnumerator Tapping()
    {
        while (true)
            foreach (float rest in new[] { .55f, .55f, .3f, 1.5f })
            {
                if (Now != Maku.Drum || Beat != "") yield break;
                CombatSound.Play("step_wood", Mathf.Lerp(.5f, 0, Far(P, TubSpot) / 45));
                yield return Pause(rest);
            }
    }

    IEnumerator Round(System.Action start)
    {
        start();
        while (drum.Now is DrumBeat.Step.Show or DrumBeat.Step.Play)
        {
            player.View.Stage(TubSpot + new Vector3(1.1f, 1.7f, -2.5f), TubSpot + Vector3.up * .35f, 44, 99);
            player.Combat.Protect(.6f);
            yield return null;
        }
        yield return Pause(.35f);
    }

    // 夕餉まで、里と周りを自由に歩ける。屋敷の戸を開けると、第三幕へ
    IEnumerator Free()
    {
        mio.Walk(HyakkiMap.Plaza + new Vector3(7, 0, -7), HyakkiMap.Plaza, 2.4f);
        kotaro.Play(PlayerAnimation.Sit, .2f);
        Aim("supper", Door);
        Place("屋敷の戸", Door);
        yield return Use("屋敷の戸");
        CombatSound.Play("garden_door", .6f);
    }
    static Vector3 Door => G(new Vector3(-8, 30, 33.6f));
}
