using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第十二幕の前半: お帰り(03-46)と、はじめての非番(03-47)
public partial class HyakkiStory
{
    // ---- 03-46 お帰り ----
    IEnumerator Home()
    {
        Vector3 up = Vector3.up, pot = T("大鍋").position;
        var wives = new PuppetActor[4];
        for (int i = 0; i < 4; i++) wives[i] = R(Wives4[i]);
        Aim("home", null);
        // 隠れていた四人が、一人ずつ出てきて、鍋を洗い始める
        int step = 0;
        var wash = new[] { pot + new Vector3(-1, 0, .4f), pot + new Vector3(1, 0, .5f), pot + new Vector3(.9f, 0, -.9f), pot + new Vector3(-.8f, 0, -1) };
        yield return Film(6.4f, t =>
        {
            for (int i = 0; i < 4; i++)
                if (Once(ref step, i + 1, t > .5f + i * 1.25f)) { wives[i].Idle(.3f); wives[i].Walk(wash[i], pot, 2.2f); CombatSound.Play("step_wood", .45f); }
            int k = Mathf.Clamp((int)(t / 1.3f), 0, 4);
            if (k < 4) Shoot(Hidden[k] + new Vector3(k is 1 or 2 ? -3 : 1.6f, 1.5f, 2.9f), Hidden[k] + up * .9f, 44);
            else Shoot(pot + new Vector3(2.9f, 2, 3), pot + up * .7f, 48);
        });
        for (int i = 0; i < 4; i++) { wives[i].Place(wash[i], pot); wives[i].Play(PlayerAnimation.Reach, .3f); }
        yield return Talk("c3_wash");
        // 四人目で、玄風の声が止まる
        var elder = R("玄風");
        elder.Stay(wives[3].transform.position);
        yield return Film(1.6f, t => { elder.Gaze = wives[3].Eye; var f = Front(elder, 1.6f); Shoot(elder.Eye + f * 1.7f + up * .1f, elder.Eye - up * .1f, 34); });
        yield return Talk("c3_fourth");
        elder.Led = true;
        step = 0;
        yield return Film(4.2f, t =>
        {   // 立ったまま泣く
            elder.Gaze = elder.Eye + elder.Forward - up * .9f;
            if (Once(ref step, 1, t > 1) || Once(ref step, 2, t > 2.3f)) CombatSound.Play("petal_drop", .4f);
            Shoot(elder.Eye + elder.Forward * (2.3f - t * .08f) + Vector3.Cross(up, elder.Forward) * .5f - up * .1f, elder.Eye - up * .25f, 38);
        });
        // 猪助の濡れた手に、束子を握らせる
        var cook = R("猪助");
        wives[0].Place(G(cook.transform.position + Flat(pot - cook.transform.position).normalized * .95f), cook.transform.position);
        cook.Stay(wives[0].transform.position);
        Hold12("束子", () => new Pose(cook.Hand, cook.transform.rotation));
        cook.Play(PlayerAnimation.Reach, .3f);
        wives[0].Play(PlayerAnimation.Reach, .3f);
        step = 0;
        yield return Film(1.8f, t =>
        {
            if (Once(ref step, 1, t > .7f)) CombatSound.Play("splash", .2f);
            Shoot(cook.Hand + cook.transform.right * 1.1f + cook.Forward * .5f + up * .3f, cook.Hand, 36);
        });
        wife = null;
        yield return Talk("c3_scrub");
        elder.Led = false;
        // 湯気と手桶。紅葉が、つぐみの翼を探して、手を止める
        momiji.Place(By(-.75f, .1f), P);
        momiji.Play(PlayerAnimation.Reach, .3f);
        yield return Film(1.6f, t => Shoot(P - player.transform.forward * 1.3f + player.transform.right * 1.6f + up * 1.5f, P - player.transform.forward * .3f + up * 1.15f, 36));
        momiji.Idle(.5f);
        yield return Talk("c3_nowings");

        // 里の門まで、歩いて帰る。ここからは、顔を上げた高さの視点に戻る
        Vector3 gate = Map.Gate;
        yield return Dark(() =>
        {
            foreach (var a in Everyone()) a.Show(false);
            Hide("城の間", "釜", "厨の夜", "手桶", "大鍋");
            Drop12("束子");
            chapter.Indoor = 0;
            Put(new Vector3(66, 26.8f, -41.4f), gate);
            player.View.pitch = 2;
            Set(mio, -.5f, 1.5f); Set(momiji, -.8f, -1.5f); mio.Follow(); momiji.Follow();
            Stand(kotaro, gate + new Vector3(-7, 0, 4.4f), gate); Stand(R("小太郎の母"), gate + new Vector3(-5, 0, 1.2f), gate); Stand(chidori, gate + new Vector3(-3.4f, 0, 3.6f), gate); Stand(R("平吉"), gate + new Vector3(-2, 0, -2.4f), Map.Below); Stand(R("子供"), gate + new Vector3(-5.6f, 0, 2.8f), gate);
            atori.Follow(true);
        });
        Aim("home", gate);
        yield return Reach(G(gate), 9);
        kotaro.Walk(G(gate + Flat(P - gate).normalized * 3), P, 5.5f);
        R("子供").Play(PlayerAnimation.Wave, .2f);
        yield return Talk("c3_home");
        // 両手を広げて受け、足が頭より高くなるまで、抱き上げる
        Face(kotaro.transform.position);
        var feet = P + player.transform.forward * .42f;
        kotaro.Walk(G(feet), P, 6.5f);
        step = 0;
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, true)) player.Anim.Play(PlayerAnimation.Reach, .2f);
            if (Once(ref step, 2, t > .9f)) { kotaro.Place(feet, P); kotaro.Grounded = false; kotaro.Play(PlayerAnimation.Wave, .2f); CombatSound.Play("leap", .5f); }
            if (t > .9f) kotaro.transform.position = feet + up * (Mathf.SmoothStep(0, 1, (t - .9f) / .9f) * 1.62f);
            Fix("抱き上げ", t);
        }, 1);
        yield return Talk("c3_imhome");
        yield return Film(1, t => { kotaro.transform.position = Vector3.Lerp(feet + up * 1.62f, G(feet), t); Fix("抱き上げ", t); }, 1);
        kotaro.Grounded = true;
        kotaro.Idle();
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        CombatSound.Play("bell", .4f);
        yield return Pause(1);
    }

    // ---- 03-47 はじめての非番 ----
    IEnumerator Offday()
    {
        Vector3 up = Vector3.up;
        player.Controls.Rooted = true;
        player.Anim.Play(PlayerAnimation.Lie, 0);
        atori.Perch(Loft3(-.4f, 1.05f, 1.68f), P);
        momiji.Grounded = false;
        momiji.Place(Loft3(-.1f, -.86f, .7f), P);
        momiji.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2.4f, t => { var o = T("赤飯の椀").position; Shoot(Vector3.Lerp(o + new Vector3(.5f, .5f, -.9f), Loft3(1.2f, -2.1f, 2.5f), Mathf.SmoothStep(0, 1, t / 2.4f)), Vector3.Lerp(o, P + up * .2f, Mathf.SmoothStep(0, 1, t / 2.4f)), 44); });
        yield return Talk("c3_sleepy");
        // おでこが、ぶつかる
        int step = 0;
        yield return Film(1.1f, t =>
        {
            if (Once(ref step, 1, t > .45f)) { CombatSound.Play("garden_wood", .5f); player.View.Shake(.08f); CombatFx.Petals(P + up * .4f, up, 8, 1.5f); }
            Fix("寝ぼけ", t);
        });
        yield return Dark(() =>
        {
            player.Controls.Rooted = false;
            player.Anim.Play(PlayerAnimation.Locomotion, 0);
            Put(Loft3(.3f, -2), Loft3(-.9f, -1.5f));
            momiji.Grounded = true;
            momiji.Place(Loft3(-1.3f, -1.3f), P);
            atori.Perch(Loft3(1.5f, -2.7f, .24f), P);
            Show("浴衣山吹", "浴衣紺", "裁縫箱");
            Hide("踏み台");
        });
        yield return Talk("c3_yukata");
        var gold = T("浴衣山吹");
        Aim("yukata", null);
        yield return Touch("yukata", () => gold.position + up * .45f);
        step = 0;
        yield return Film(2, t =>
        {
            if (Once(ref step, 1, true)) { player.Anim.Play(PlayerAnimation.Reach, .2f); CombatSound.Play("sheathe", .3f); }
            gold.SetPositionAndRotation(P + player.transform.forward * .26f + up * 1.0f, player.transform.rotation * Quaternion.Euler(-82, 0, 0));
            Shoot(P + player.transform.forward * 2.1f + player.transform.right * .6f + up * 1.3f, P + up * 1.05f, 42);
        }, 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        Save?.SetFlag(Fest + "yukata");
        // 紺の浴衣に着替えた紅葉。千鳥が駆けこむ
        yield return Dark(() => { Dress(true); momiji.curious = true; momiji.Place(Loft3(-1.3f, -1.2f), P); Hide("浴衣山吹", "浴衣紺"); chidori.Place(Loft3(-2.1f, -2.4f), P); });
        CombatSound.Play("garden_door", .4f);
        yield return Talk("c3_duty");
        // 裁縫箱の細い赤紐を、アトリの首に
        Aim("cord", null);
        Face(atori.transform.position);
        yield return Hold("cord", () => atori.Eye + up * .2f, 1.2f);
        cord.SetActive(true);
        CombatSound.Play("bell", .5f);
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2, t => { var d = Flat(atori.transform.forward).normalized; Shoot(atori.Eye + d * (.9f - t * .04f) + up * .1f, atori.Eye - up * .05f, 32); }, 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
    }
}
