using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第十三幕の前半: 借りもの(03-53)、お代(03-54)、金の鶴(03-55)
public partial class HyakkiStory
{
    // ---- 03-53 借りもの ----
    IEnumerator Mats()
    {
        Vector3 up = Vector3.up;
        Sit(true);
        atori.Perch(Loft3(1.1f, .8f, 1.68f), P);
        Hold12("帳面", () => new Pose(momiji.Hand + up * .03f, momiji.transform.rotation));
        momiji.Play(PlayerAnimation.Reach, .2f);
        Aim("peek", null);
        yield return Touch("peek", () => P + player.transform.forward * .6f + up * .3f);
        yield return Film(1.8f, t => Shoot(P + player.transform.forward * .3f + up * .9f, momiji.transform.position + up * .6f, 52), 1);
        yield return Talk("c3_mats");
        // 布団と一緒に転げ落ちて、二人で天井板を見る
        int step = 0;
        yield return Film(1.8f, t =>
        {
            if (Once(ref step, 1, t > .5f))
            {
                CombatSound.Play("down", .6f); player.View.Shake(.14f);
                chapter.Move(G(Loft3(-.4f, -1.55f)), 90);
                player.Anim.Play(PlayerAnimation.Lie, .1f);
                momiji.Place(Loft3(-.4f, -2.35f), Loft3(3, -2.35f));
                momiji.Play(PlayerAnimation.Lie, .1f);
                Drop12("帳面");
                Show("落ちた布団");
                CombatFx.Petals(P + up * .3f, up, 24, 2);
            }
            Shoot(Loft3(2.4f, -2.9f, 2.2f), Loft3(0, -1.7f, t < .5f ? 1.5f : .3f), 54);
        });
        yield return Talk("c3_nice");
        // 「ほしがき」の横の三十五に、「ひわ」と書き添える
        Aim("write", null);
        player.Anim.Play(PlayerAnimation.Sit, .2f);
        momiji.Play(PlayerAnimation.Sit, .2f);
        var note = T("三十五の行");
        note.SetPositionAndRotation(P + player.transform.forward * .7f + up * .5f, player.transform.rotation * Quaternion.Euler(58, 0, 0));
        note.gameObject.SetActive(true);
        yield return Hold("write", () => note.position + up * .2f, 1.4f);
        var cover = note.Find("まだ白い所");
        var c0 = cover.localPosition;
        var s0 = cover.localScale;
        step = 0;
        yield return Film(3.4f, t =>
        {   // 一字ずつ、上から現れる
            float k = Mathf.Clamp01((t - .4f) / 1.8f);
            cover.localScale = new Vector3(s0.x, s0.y * (1 - k), s0.z);
            cover.localPosition = c0 - up * (s0.y * k / 2);
            cover.gameObject.SetActive(k < 1);
            if (Once(ref step, 1, t > .4f) || Once(ref step, 2, t > 1.3f)) CombatSound.Play("step", .25f);
            Shoot(note.position - note.forward * (.62f - t * .015f), note.position, 40);
        }, 1);
        cover.localPosition = c0; cover.localScale = s0; cover.gameObject.SetActive(true);
        note.gameObject.SetActive(false);
        Receive("note35");
        Sit(false);
        momiji.Idle();
    }

    // ---- 03-54 お代 ----
    IEnumerator Fee()
    {
        Vector3 up = Vector3.up;
        Aim("mio", mio.transform.position);
        yield return Reach(mio.transform.position, 2.4f);
        mio.Stay(P);
        Face(mio.transform.position);
        Show("澪の味噌餅");
        T("澪の味噌餅").position = mio.transform.position + mio.Forward * .34f + up * 1.02f;
        yield return Talk("c3_gifts");
        Hide("澪の味噌餅");
        // 旅の草履がない。仕事足袋から、新しい梁へ
        yield return Film(3.6f, t =>
        {
            var o = mio.transform.position;
            if (t < 1.7f) Shoot(o + mio.Forward * 1.3f + mio.transform.right * .5f + up * .4f, o + up * .1f, 32);
            else { var b = T("新しい梁").position; var d = Flat(b - o).normalized; Shoot(o - d * .6f + up * 1.9f + Vector3.Cross(up, d) * 1.2f, b + up * 1.6f, 42 - (t - 1.7f) * 2); }
        });
        yield return Talk("c3_stayleave");
        // 手を合わせる。薙刀のまめと、刀のまめが重なる
        Aim("palms", null);
        mio.Place(G(P + player.transform.forward * .92f), P);
        yield return Hold("palms", () => P + player.transform.forward * .46f + up * 1.25f, 1.3f);
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        mio.Play(PlayerAnimation.Reach, .2f);
        int step = 0;
        yield return Film(2.8f, t => { var o = P + player.transform.forward * .46f + up * 1.12f; if (Once(ref step, 1, t > .6f)) CombatSound.Play("bell", .3f); Shoot(o + player.transform.right * (1.15f - t * .04f) + up * .12f, o, 34); }, 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        mio.Idle();
        mio.Place(By(1.15f, .1f), P);
        yield return Talk("c3_errand");
        // 一呼吸。髪の編み目を、澪の手が直す
        mio.Place(G(P + player.transform.forward * .68f), P);
        mio.Play(PlayerAnimation.Reach, .3f);
        yield return Film(3, t => { mio.Gaze = P + up * 1.35f; Shoot(P + player.transform.right * 1.5f + player.transform.forward * .5f + up * 1.45f, P + player.transform.forward * .2f + up * 1.3f, 36); }, 1);
        mio.Idle();
        yield return Talk("c3_didwell");
        // 胸に顔を埋める。背中の包みが、つぶれる
        Embrace12(true);
        var pack = T("土産");
        step = 0;
        yield return Film(2.4f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, t / .8f);
            pack.localScale = new Vector3(1 + .14f * k, 1 - .12f * k, 1 - .42f * k);
            if (Once(ref step, 1, t > .35f)) CombatSound.Play("petal_drop", .5f);
            Fix("抱きつく", t);
        }, 2);
        yield return Talk("c3_proud");
        pack.localScale = Vector3.one;
        Embrace12(false);
        mio.Place(By(1.2f, .2f), P);
        Receive("souvenir");
        mio.Play(PlayerAnimation.Wave, .2f);
        yield return Pause(1);
        mio.Idle();
    }

    // ---- 03-55 金の鶴 ----
    IEnumerator Crane()
    {
        Vector3 up = Vector3.up, pole = T("物干し竿").position;
        yield return Along("pole", 3.5f, new Vector3(-7, 29.6f, 28), pole);
        Place("竿の手拭いを取る", pole);
        yield return Use("竿の手拭いを取る");
        Hide("竿の手拭い");
        CombatSound.Play("sheathe", .3f);
        karasu.Stay(P);
        yield return Talk("c3_pole");
        // 地図を裏返す。帰り道から見た、茶屋の暖簾と岩
        var map = T("帰りの地図");
        map.gameObject.SetActive(true);
        void Spread(float turn) => map.SetPositionAndRotation(P + player.transform.forward * .62f + up * 1.02f, player.transform.rotation * Quaternion.Euler(52, 0, 0) * Quaternion.Euler(0, turn, 0));
        Spread(180);
        Aim("turnmap", null);
        yield return Touch("turnmap", () => map.position + up * .25f);
        int step = 0;
        yield return Film(2.4f, t => { Spread(180 * (1 - Mathf.SmoothStep(0, 1, t / .9f))); if (Once(ref step, 1, t > .2f)) CombatSound.Play("sheathe", .4f); Fix("帰りの地図", t); }, 1);
        yield return Talk("c3_backmap");
        map.gameObject.SetActive(false);
        Receive("map");
        Come(momiji, G(karasu.transform.position + new Vector3(1.1f, 0, .5f)), karasu.transform.position, 4.5f);
        yield return Talk("c3_mineown");
        // 三人で、門の前の花の瓦を踏む
        momiji.Follow(); karasu.Follow();
        momiji.gap = 1.9f; karasu.gap = 2.5f;
        Vector3 tile = T("花の瓦").position;
        yield return Along("tile3", 4.5f, new Vector3(-7, 29.6f, 28), new Vector3(-4, 24.5f, 14), new Vector3(4, 24, -1), new Vector3(28, 24.2f, -18));
        Aim("tile3", tile);
        yield return Reach(G(tile), 1.3f);
        momiji.Place(G(tile + new Vector3(.75f, 0, .35f)), tile); karasu.Place(G(tile + new Vector3(-.5f, 0, .8f)), tile);
        step = 0;
        yield return Film(3.2f, t =>
        {
            if (Once(ref step, 1, t > .5f)) { CombatSound.Play("step_wood", .8f); player.Anim.Play(PlayerAnimation.Land, .05f); }
            if (Once(ref step, 2, t > 1.2f)) { CombatSound.Play("step_wood", .8f); momiji.Play(PlayerAnimation.Land, .05f); }
            if (Once(ref step, 3, t > 1.9f)) { CombatSound.Play("garden_wood", .7f); karasu.Play(PlayerAnimation.Land, .05f); }
            Shoot(tile + new Vector3(1.5f, 1.1f, -1.7f), tile + up * .15f, 42);
        }, 2);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f); momiji.Idle(); karasu.Idle();
        momiji.Follow(); karasu.Follow();
        // 門の下で、千鳥の鞄から、金の折り鶴が外される
        Aim("crane", chidori.transform.position);
        yield return Reach(chidori.transform.position, 2.2f);
        chidori.Stay(P);
        Face(chidori.transform.position);
        var crane = T("金の鶴");
        crane.gameObject.SetActive(true);
        chidori.Play(PlayerAnimation.Reach, .3f);
        step = 0;
        yield return Film(2.8f, t =>
        {
            var bag = chidori.transform.position - chidori.transform.right * .24f + up * .78f;
            crane.SetPositionAndRotation(Vector3.Lerp(bag, (P + chidori.transform.position) / 2 + up * 1.05f, Mathf.SmoothStep(0, 1, (t - .6f) / 1.4f)), chidori.transform.rotation * Quaternion.Euler(0, 40 * t, 0));
            if (Once(ref step, 1, t > .6f)) CombatSound.Play("glint", .6f);
            Shoot(crane.position + player.transform.right * .95f + up * .25f, crane.position, 34);
        }, 1);
        yield return Talk("c3_crane");
        chidori.Idle();
        Receive("crane");
        Hang12();
        CombatSound.Play("bell", .4f);
        foreach (var k in new[] { chidori, momiji, karasu }) { k.Stay(P); k.Play(PlayerAnimation.Wave, .2f); }
        yield return Pause(1.6f);
    }
}
