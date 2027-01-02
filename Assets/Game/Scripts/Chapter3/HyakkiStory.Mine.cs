using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第七幕 山が二つ: 一番乗り(03-24)、千本の槍(03-25)、王様の力持ち(03-26)、初めての返事(03-27)
public partial class HyakkiStory
{
    IEnumerator Iron()
    {
        Invert(sangoku, true);   // 逆立ちで待っている
        T("鉄扉").Find("覗く目").gameObject.SetActive(false);   // 途中で倒れて、やり直したとき
        yield return Along("mine", 5, Map.Mine + new Vector3(0, 0, -3));
        Beat = "逆立ち";
        yield return Talk("c3_handstand");
        // 枝いっぱいの兜。足の裏の岩をどかすと、焼き栗
        yield return Film(2.0f, t => { var o = T("兜の枝").position; Shoot(o + new Vector3(1.9f, .9f, -3.4f + t * .2f), o + Vector3.up * 1.7f, 46); });
        int step = 0;
        yield return Film(1.4f, t => { if (Once(ref step, 1, t > .2f)) { Invert(sangoku, false); sangoku.Idle(0); CombatSound.Play("land", 1); player.View.Shake(.12f); } Shoot(P + player.transform.right * 2 + Vector3.up * 1.6f, sangoku.transform.position + Vector3.up * 1.3f, 50); }, 1);
        yield return Talk("c3_chestnut");
        var hole = T("小穴").position;
        sangoku.Walk(G(hole + new Vector3(-1.8f, 0, -1.9f)), hole, 3);
        Aim("peep", hole);
        Place("小穴", G(hole + new Vector3(0, 0, -1.0f)));
        yield return Use("小穴");
        Beat = "小穴";
        sangoku.Place(G(hole + new Vector3(-2.9f, 0, -2.3f)), hole);   // 壁にめり込まず、穴の前もふさがない
        var door = T("鉄扉");
        var eyes = door.Find("覗く目").gameObject;   // 扉の向こうの男は、穴からのぞく目だけが見える
        eyes.SetActive(true);
        yield return Talk("c3_peep");
        // 山獄が持ち上げた隙間へ、楔を差す。二度目からは短い
        var low = door.position;
        player.Controls.Rooted = true;
        for (int i = 0; i < 3; i++)
        {
            Beat = "楔" + (i + 1);
            Aim("lift", null, i == 0 ? "lift" : null);
            sangoku.Play(PlayerAnimation.Reach, .15f);
            float from = i * .16f, up = from + .24f;
            CombatSound.Play("garden_door", .8f);
            for (float t = 0; t < 1; t += Time.deltaTime / (i == 0 ? 1.1f : .6f)) { door.position = low + Vector3.up * Mathf.Lerp(from, up, t); yield return null; }
            player.View.Shake(.06f);
            yield return Touch("wedge3", () => G(hole + new Vector3(.9f, 0, -.9f)) + Vector3.up * .5f);
            CombatSound.Play("garden_wood", .9f);
            T("差した楔").gameObject.SetActive(true);
            door.position = low + Vector3.up * (from + .16f);
            sangoku.Idle();
            yield return Talk("c3_lift" + (i + 1));
        }
        player.Controls.Rooted = false;
        eyes.SetActive(false);
        // 鉄扉が、向こうの敵の列へ倒れる
        step = 0;
        sangoku.Play("Slash5", .1f);
        yield return Film(2.8f, t =>
        {
            float k = Mathf.Clamp01((t - .5f) / .8f);
            door.SetPositionAndRotation(low + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.6f + (1 - k) * .5f + .25f) + Vector3.forward * (k * 2.5f), homes["鉄扉"].rotation * Quaternion.Euler(k * 72, 0, 0));   // 坂に沿って寝る
            if (Once(ref step, 1, t > .4f)) CombatSound.Play("roar", .8f);
            if (Once(ref step, 2, t > 1.3f)) { CombatSound.Play("burst", 1); CombatSound.Play("garden_door", 1); player.View.Shake(.35f); CombatFx.Petals(door.position + Vector3.up, Vector3.up, 60, 6); sangoku.Idle(); }
            Shoot(hole + new Vector3(3.6f, 2.4f, -6.4f), hole + new Vector3(0, 1.4f, 1), 50);
        }, 4);
        R("伊助").Place(G(hole + new Vector3(.8f, 0, 1.4f)), P);
        yield return Talk("c3_teach");
    }

    IEnumerator Furnace()
    {
        var tags = T("札");
        int step = 0;
        R("伊助").Place(By(3.0f, -.7f), P);
        sangoku.Place(By(1.3f, 2.4f), R("伊助").transform.position);
        yield return Film(2.4f, t => { var (at, look, fov) = Shots("札", t).Value; Shoot(at, look, fov); CombatSoundTick(t, .8f, "guard"); });   // 九百九十八、九百九十九
        yield return Talk("c3_thousand");
        // 鉱車で、札の列を破る
        var cart = T("押す鉱車");
        Aim("cart", cart.position);
        Place("鉱車", G(cart.position - cart.forward * 1.5f));
        yield return Use("鉱車");
        var from = cart.position;
        var to = tags.position;
        yield return Film(2, t =>
        {
            float k = Mathf.Clamp01(t / 1.1f);
            cart.position = G(Vector3.Lerp(from, to, k * k));
            if (Once(ref step, 1, t > .05f)) { player.Anim.Play(PlayerAnimation.Reach, .05f); CombatSound.Play("garden_door", .7f); }
            if (Once(ref step, 2, t > 1.05f)) { tags.gameObject.SetActive(false); CombatSound.Play("break", 1); CombatSound.Play("burst", .6f); player.View.Shake(.25f); CombatFx.Petals(to + Vector3.up, Vector3.up, 90, 6); }
            Shoot(from - cart.forward * 3 + cart.right * 2.4f + Vector3.up * 2, to + Vector3.up, 52);
        }, 4);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        R("伊助").Show(false);
        // 後ろは山獄、前はつぐみ。坂の上と下から来る
        Together(sangoku);
        var hill = new Vector3(31, 63.6f, 195);
        yield return Battle("smith", 22, 9, 0, null, hill, Map.Mine + new Vector3(2, 0, 4));
        sangoku.Follow();
        // 梁の下で、山獄の掌に乗って上へ
        var beam = T("梁").position;
        Aim("beam", beam);
        yield return Reach(beam, 3.5f);
        Beat = "梁";
        Ally(sangoku).Fight(false);
        sangoku.Place(By(1.6f, 0), P);
        var foot = P;
        var deck = T("梁の上").position;
        Side(Calls(.3f, "c3_up", "c3_up2", "c3_up3"));
        step = 0;
        yield return Film(4.2f, t =>
        {
            if (Once(ref step, 1, t > .2f)) { sangoku.Play(PlayerAnimation.Reach, .1f); CombatSound.Play("dash", .7f); }
            if (Once(ref step, 2, t > 1.5f)) { player.Anim.Play("Jump", .05f); CombatSound.Play("leap", 1); sangoku.Play("Slash5", .05f); player.View.Shake(.1f); }
            if (Once(ref step, 3, t > 3.7f)) { player.Anim.Play(PlayerAnimation.Locomotion, .15f); CombatSound.Play("land", .9f); }
            float k = Mathf.Clamp01((t - 1.5f) / 2.2f);
            player.Motor.Path = Vector3.Lerp(foot, deck, Mathf.SmoothStep(0, 1, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 4.5f;
            hud.Hidden = false;   // 掛け声の字幕を出す
            Shoot(foot + new Vector3(-7, 2.2f, -6), Vector3.Lerp(foot, player.transform.position, .7f) + Vector3.up, 58);
        }, 4);
        player.Motor.Path = null;
        sangoku.Idle();
        // 上から橋の綱を切り、追手の道を落とす
        player.Combat.Draw(true);
        yield return Slash("bridge3", T("橋の綱"), 1.3f, 0, "bridge3");
        var bridge = T("炉の橋");
        step = 0;
        yield return Film(1.9f, t =>
        {
            bridge.rotation = homes["炉の橋"].rotation * Quaternion.Euler(0, 0, Mathf.Min(1, t * 1.4f) * Mathf.Min(1, t * 1.4f) * 62);
            if (Once(ref step, 1, t > .7f)) { CombatSound.Play("garden_wood", 1); CombatSound.Play("burst", .5f); player.View.Shake(.2f); }
            Shoot(deck + new Vector3(-4, 3, -5), bridge.position, 54);
        }, 4);
        Put(G(hill + new Vector3(-1, 0, -3)), Map.Crater);
        sangoku.Place(By(.4f, 2.4f), Map.Crater);
        Together(sangoku);
        yield return Battle("overseer", 8, 7, 1, hill, hill + new Vector3(1, 0, 6), hill + new Vector3(3, 0, 2));
        // 鍵は職人が拾う
        var smith = R("職人の婆さん");
        smith.Place(G(hill + new Vector3(-2.2f, 0, .4f)), P);
        Aim("shackle", smith.transform.position);
        Place("足枷", smith.transform.position);
        yield return Use("足枷");
        CombatSound.Play("bell", .6f);
        T("足枷の鍵").gameObject.SetActive(false);
        yield return Talk("c3_fire");
    }

    IEnumerator Ox()
    {
        var bull = R("獄門");
        Together(sangoku);
        Ally(sangoku).Fight(false);
        sangoku.Armed = false;
        sangoku.Place(bull.transform.position + new Vector3(-2.6f, 0, -.6f), bull.transform.position);
        bull.Stay(sangoku.transform.position);
        // 大鎚に見えた拳と、山獄の拳がぶつかる
        int step = 0;
        var mid = (bull.transform.position + sangoku.transform.position) / 2;
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, t > .3f)) { bull.Play("Slash5", .1f); sangoku.Play("Slash5", .1f); }
            if (Once(ref step, 2, t > .7f)) { CombatSound.Play("burst", 1); CombatSound.Play("guard", 1); CombatFx.Sparks(mid + Vector3.up * 2, Vector3.up, 60, 1.6f); CombatFx.Flash(mid + Vector3.up * 2, 3); player.View.Shake(.35f); }
            if (Once(ref step, 3, t > 2)) { bull.Idle(); sangoku.Idle(); }
            Shoot(mid + new Vector3(0, 1.5f, -6.2f + t * .2f), mid + Vector3.up * 1.7f, 50);
        }, 4);
        yield return Talk("c3_ox");
        yield return Duel(ox, "ox", "ox");
        bull.Armed = false;   // 大鎚を取り落とす
        yield return Talk("c3_stand");
        // 角が火の粉に消え、開いたままの山獄の手だけが残る
        var at3 = bull.transform.position;
        step = 0;
        sangoku.Play(PlayerAnimation.Reach, .4f, .6f);
        yield return Film(3.4f, t =>
        {
            if (t < 2.2f && Mathf.Repeat(t, .06f) < Time.deltaTime) CombatFx.Ember(at3 + Vector3.up * (1 + t) + new Vector3(Random.Range(-.6f, .6f), 0, Random.Range(-.5f, .5f)));
            if (Once(ref step, 1, t > 1.6f)) bull.Show(false);
            Shoot(sangoku.transform.position + sangoku.Forward * 2.6f + Vector3.Cross(Vector3.up, sangoku.Forward) * 2.4f + Vector3.up * 2.1f, sangoku.transform.position + sangoku.Forward * .7f + Vector3.up * 1.9f, 42);
        });
        sangoku.Idle();
    }

    // 獄門が片膝をつくところ。回想をはさんで、立ち上がる
    IEnumerator Halfway()
    {
        var bull = R("獄門");
        var ruler = R("羅刹");
        yield return Pause(.5f);
        sangoku.Idle();
        yield return Talk("c3_chief");
        var (a, b) = (bull.transform.position, sangoku.transform.position);
        yield return Dark(() =>
        {   // 荒れた村の道。羅刹は酒を飲みながら、片手で角を止めている
            Show("回想", "荒れ村");
            chapter.Indoor = 1;
            bull.Place(Map.Memory + new Vector3(1.0f, 0, .6f), Map.Memory + new Vector3(-1, 0, .6f));
            ruler.Place(Map.Memory + new Vector3(-.8f, 0, .6f), Map.Memory + new Vector3(1, 0, .6f));
            ruler.Armed = false;
            ruler.Play(PlayerAnimation.Reach, 0);
            bull.Play("Guard", 0);
        }, .5f);
        yield return Film(1.8f, t => Shoot(Map.Memory + new Vector3(-.2f, 1.4f, -4.2f + t * .15f), Map.Memory + new Vector3(0, 1.5f, .6f), 46));
        yield return Talk("c3_recruit");
        yield return Dark(() => { Hide("回想", "荒れ村"); ruler.Show(false); chapter.Indoor = 0; bull.Place(a, P); bull.Play("Hurt", 0, .05f); sangoku.Place(b, a); }, .5f);
        yield return Talk("c3_knee");
        // 炉が浮く。山獄が、つぐみを抱えて庇う
        int step = 0;
        bull.Play("Slash5", .3f, .5f);
        sangoku.Place(By(1.1f, 0), P);
        yield return Film(2.6f, t =>
        {
            if (Once(ref step, 1, t > .5f)) { CombatSound.Play("roar", 1); player.View.Shake(.2f); }
            if (Once(ref step, 2, t > 1.3f)) { CombatFx.FireBurst(G(P + player.transform.forward * 2.6f)); CombatSound.Play("burst", 1); player.View.Shake(.4f); sangoku.Play("Guard", .05f); }
            Shoot(P - player.transform.forward * 3.8f + player.transform.right * 2.6f + Vector3.up * 1.9f, P + player.transform.forward * 2 + Vector3.up * 1.6f, 52);
        }, 4);
        sangoku.Idle();
        yield return Talk("c3_lock");
        Aim("lock", null, "lock", 12);
        ox.Held = false;
    }

    IEnumerator Reply()
    {
        PuppetActor man = R("伊助"), old = R("職人の婆さん");
        sangoku.Follow();
        foreach (var w in new[] { man, old }) w.Walk(G(new Vector3(w == man ? 21.4f : 24, 55.4f, 156.5f)), new Vector3(14, 29, 54), 2.4f);
        // 全員が外へ出てから、預かった手形を渡す
        var outside = new Vector3(21, 55.4f, 158.5f);
        Aim("outside", outside);
        yield return Reach(outside, 3.5f);
        man.Place(G(new Vector3(21.4f, 55.4f, 156.5f)), P);
        Aim("isuke", man.transform.position);
        Place("伊助", man.transform.position);
        yield return Use("伊助");
        Beat = "手形";
        T("手形").gameObject.SetActive(true);
        yield return Talk("c3_isuke");
        yield return Talk("c3_reply");
        T("手形").gameObject.SetActive(false);
        // 一足先に里へ。千鳥が、掌の押された板を開く
        var (me, girl) = (P, Map.Gate + new Vector3(-7, 0, 5));
        var board = T("掌の板");
        yield return Dark(() =>
        {
            chidori.Place(girl, girl + new Vector3(3, 0, -2));
            board.gameObject.SetActive(true);
            board.SetPositionAndRotation(chidori.transform.position + chidori.Forward * .42f + Vector3.up * .95f, Quaternion.LookRotation(chidori.Forward) * Quaternion.Euler(-40, 0, 0));
        }, .5f);
        yield return Film(2, t => Shoot(chidori.transform.position - chidori.Forward * .5f + Vector3.up * 1.75f + Vector3.Cross(Vector3.up, chidori.Forward) * .5f, board.position, 40));
        yield return Talk("c3_soon");
        yield return Dark(() => { board.gameObject.SetActive(false); chidori.Show(false); sangoku.Place(By(2.4f, 1.2f), P); }, .5f);
        yield return Talk("c3_pair");
    }
}
