using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第四幕: 客が四人(03-12)、半日分の買い物(03-13)、姉の勘定(03-14)
public partial class HyakkiStory
{
    // 紅葉城・夜明けの幕間。つぐみは壁の外に控えていて、画面には出ない
    IEnumerator Castle()
    {
        Filming = true;
        var steam = T("釜").position + Vector3.up * 1.1f;
        yield return Film(2.4f, t => { if (Mathf.Repeat(t, .12f) < Time.deltaTime) CombatFx.Petals(steam, Vector3.up, 1, 1.2f); Shoot(steam + new Vector3(1.6f - t * .2f, .5f, -2.0f), steam - Vector3.up * .3f, 40); });
        R("羅刹").Play(PlayerAnimation.Reach, .2f);
        yield return Talk("c3_pot");
        var burnt = T("焦げ飯");
        burnt.gameObject.SetActive(true);
        CombatSound.Play("step_wood", .5f);
        yield return Film(1.8f, t => Shoot(burnt.position + new Vector3(.9f, .8f, -1.3f + t * .1f), burnt.position, 36));   // 五つの膳の一つに、焦げ飯を置く
        R("羅刹").Idle();
        yield return Talk("c3_pot2");
        // 白い尾を追って、軍議の間へ。味噌べらは、羅刹の手にある
        yield return Dark(() =>
        {
            var c = Map.Council;
            Hide("釜", "膳五つ", "焦げ飯");
            Show("軍議の図", "味噌べら");
            R("猪助").Show(false);
            Stand(R("羅刹"), c + new Vector3(0, 0, 2.6f), c);
            Stand(R("絡繰蜘蛛"), c + new Vector3(2.5f, 0, .9f), c);
            Stand(R("獄門"), c + new Vector3(3.1f, 0, -1.1f), c);
            Stand(R("夜叉鴉"), c + new Vector3(-2.6f, 0, 1.1f), c);
            Stand(R("白蛇"), c + new Vector3(-2.4f, 0, -1.3f), c);
            var boss = R("羅刹").transform;
            T("味噌べら").position = boss.position + boss.forward * .55f + boss.right * .3f + Vector3.up * 1.25f;
        }, .6f);
        yield return Talk("c3_council");
        yield return Talk("c3_state");
        // 味噌べらが、図の上の里を覆う。白蛇の指から、青い蛾が飛び立つ
        var map = T("軍議の図").position;
        var spoon = T("味噌べら");
        var from = spoon.position;
        yield return Film(2, t => { spoon.position = Vector3.Lerp(from, map + new Vector3(.5f, .14f, .1f), Mathf.SmoothStep(0, 1, t / 1.2f)); Shoot(map + new Vector3(-.5f, 1.7f, -1.3f), map + new Vector3(.3f, 0, 0), 36); });
        var moth = T("青い蛾");
        var hand = R("白蛇");
        hand.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2.4f, t =>
        {
            moth.gameObject.SetActive(t < 2.3f);
            var o = hand.Hand + Vector3.up * .15f;
            moth.SetPositionAndRotation(o + new Vector3(Mathf.Sin(t * 3) * .25f, t * .55f, -t * .4f), Quaternion.Euler(0, t * 90, Mathf.Sin(t * 22) * 50));
            Shoot(o + new Vector3(.6f, .3f, -1.7f), o + Vector3.up * (t * .3f), 38);
        });
        moth.gameObject.SetActive(false);
        hand.Idle();
        yield return Talk("c3_moth");
        Filming = false;
    }

    IEnumerator Market()
    {
        Aim("map", T("地図").position);
        Place("地図", T("地図").position);
        yield return Use("地図");
        yield return Talk("c3_map");
        // 橇の裏に描いた地図のまわりで、扇子を一本ずつ開く: 白い鱗、金の針、折れ釘、空の扇
        foreach (var (n, scene) in new[] { ("西", "c3_west"), ("東", "c3_east"), ("北", "c3_north"), ("南", "c3_south") })
        {
            var fan = T("扇" + n);
            fan.gameObject.SetActive(true);
            foreach (Transform c in fan) c.gameObject.SetActive(c.name == "閉");
            Aim("fans", T("地図").position, n == "西" ? "fans" : null);
            player.Controls.Rooted = true;
            yield return Touch("fan", () => fan.position + Vector3.up * .5f);
            player.Controls.Rooted = false;
            foreach (Transform c in fan) c.gameObject.SetActive(c.name != "閉");
            CombatSound.Play("evade", .6f);
            yield return Film(1, t => Shoot(fan.position + new Vector3(.5f, .8f - t * .1f, -.7f), fan.position, 34), 1);
            yield return Talk(scene);
        }
        // 紅葉が、目を逸らす
        momiji.Stay(momiji.transform.position + (momiji.transform.position - karasu.transform.position));
        yield return Film(1.5f, t => Shoot(momiji.Eye + Vector3.Cross(Vector3.up, momiji.Forward) * 1.5f + momiji.Forward * .8f, momiji.Eye, 36));
        yield return Talk("c3_south2");
        momiji.Stay(P);
        yield return Talk("c3_price");
        Come(R("小太郎の母"), By(1.9f, -1.5f), P, 3);
        Come(mio, By(1.2f, 1.9f), P, 3);
        yield return Pause(.9f);
        yield return Talk("c3_price2");
    }

    IEnumerator Chores()
    {
        karasu.curious = true;
        bool bath = false, pulley = false;
        Vector3 tub = T("湯桶").position, well = T("井戸").position, door = T("角の家の戸").position;
        while (!bath || !pulley)
        {   // 湯と滑車は、どちらからでもよい
            Aim("chores", !bath ? tub : well, "chores");
            Place("湯桶", tub);
            Place("滑車", well + Flat(P - well).normalized * .1f);
            if (bath) yield return Any("滑車"); else if (pulley) yield return Any("湯桶"); else yield return Any("湯桶", "滑車");
            if (used == "湯桶")
            {
                Beat = "湯";
                var held = Side(Lug(T("湯桶")));
                Aim("bath", door, "bath");
                Place("角の家", door);
                yield return Use("角の家");
                StopCoroutine(held);
                T("湯桶").position = G(door + new Vector3(.5f, 0, -.6f));
                CombatSound.Play("splash", .5f);
                CombatSound.Play("garden_door", .5f);
                bath = true;
            }
            else
            {
                Beat = "滑車";
                yield return Pulley(well);
                pulley = true;
            }
        }
        // 落ちた瓦を集め、裏の点の数どおりに家へ返す。花の印だけは、紅葉のところへ
        Beat = "瓦";
        var heap = T("落ち瓦");
        for (int i = 0; i < heap.childCount; i++)
        {
            var it = heap.GetChild(i);
            Aim("tiles", it.position);
            Place("瓦", it.position);
            yield return Use("瓦");
            CombatSound.Play("guard", .25f);
            it.gameObject.SetActive(false);
        }
        var stack = T("積み瓦");
        Aim("stack", stack.position);
        Place("瓦を返す", stack.position);
        yield return Use("瓦を返す");
        stack.gameObject.SetActive(true);
        for (int i = 0; i < 3; i++) { CombatSound.Play("guard", .3f); yield return Pause(.22f); }
        momiji.Place(G(stack.position + new Vector3(2.4f, 0, -1.4f)), P);
        Aim("flower", momiji.transform.position);
        Place("紅葉", momiji.transform.position);
        yield return Use("紅葉");
        var tile = T("花の瓦");
        tile.gameObject.SetActive(true);
        tile.SetPositionAndRotation(P + player.transform.forward * .5f + Vector3.up * 1.0f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(-60, 0, 180));   // 印のある裏を、手前へ
        Come(karasu, By(1.8f, -1.3f), P, 3);
        yield return Talk("c3_spare");
        tile.gameObject.SetActive(false);

        // 地図の前へ。千鳥が、西の白紐を取る
        var board = T("地図").position;
        karasu.Place(G(board + new Vector3(0, 0, 1.5f)), board);
        chidori.Place(G(board + new Vector3(-1.5f, 0, .5f)), board);
        Aim("report", board);
        yield return Reach(board, 3.2f);
        Beat = "千鳥";
        chidori.Play(PlayerAnimation.Reach, .2f);
        yield return Pause(.5f);
        chidori.Idle();
        yield return Talk("c3_gowest");
        Show("握り飯");
        T("握り飯").position = G(karasu.transform.position + karasu.Forward * .7f) + Vector3.up * .02f;
        yield return Film(1.5f, t => { var o = T("握り飯").position; Shoot(o + new Vector3(.5f, .6f, -1.0f + t * .1f), o + Vector3.up * .1f, 34); });   // すでに二袋。片方に、赤い布
        yield return Talk("c3_rice2");
        // 掌に道を描く千鳥を見届けて、休む
        yield return Film(2.2f, t => Shoot(chidori.Eye + chidori.Forward * 1.5f + Vector3.up * .25f, chidori.Eye - Vector3.up * .22f, 34));
    }

    /// <summary>抱えたまま歩く。湯がこぼれるので、走れない分だけ揺れる</summary>
    IEnumerator Lug(Transform t) { for (;;) { Carry(t, .82f + Mathf.Sin(Time.time * 7) * .012f * player.Speed); yield return null; } }

    // 澪が支える滑車へ、縄を通す。揺れがまん中に来たときに E
    IEnumerator Pulley(Vector3 well)
    {
        Come(mio, G(well + new Vector3(-1.5f, 0, .5f)), well, 3);
        Come(momiji, G(well + new Vector3(1.6f, 0, .9f)), well, 3);
        Face(well);
        player.Controls.Rooted = true;
        player.Combat.Draw(true);
        yield return Talk("c3_nail");
        player.Combat.Sheathe(true);
        Aim("rope", null, "rope", 99);
        var rope = T("井戸の縄");
        rope.gameObject.SetActive(true);
        var top = T("滑車").position;
        AskKey = Key("rope");
        for (int n = 0; n < 3;)
        {
            float swing = Mathf.Sin(Time.time * 2.3f) * .5f;
            rope.position = top + new Vector3(swing, .45f - n * .12f, 0);
            Cue = Mathf.Abs(swing) < .15f;
            AskAt = top + Vector3.up * .4f;
            hud.PromptFill = Cue ? 1 : 0;
            if (player.Controls.Touched) { if (Cue) { n++; CombatSound.Play("bell", .4f); CombatFx.Glint(rope.position, false); yield return Pause(.5f); } else CombatSound.Play("step_wood", .4f); }
            yield return null;
        }
        Cue = false;
        hud.PromptFill = 0;
        AskAt = null;
        rope.position = top;
        CombatSound.Play("splash", .5f);
        player.Controls.Rooted = false;
        Tip = null;
    }
}
