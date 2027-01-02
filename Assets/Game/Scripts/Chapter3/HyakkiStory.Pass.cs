using System.Collections;
using UnityEngine;

// 第一幕の前半: 石段の稽古(03-01)と、峠の茶屋(03-02)
public partial class HyakkiStory
{
    IEnumerator Stairs()
    {
        Vector3 top = HyakkiMap.Top, pine = HyakkiMap.Pine;
        Aim("climb", top);
        yield return Pause(.8f);
        CombatHud.Say(CombatHud.Word.Hyakki);
        yield return Until(() => Far(P, top) < 4.5f && P.y > top.y - 2);
        Beat = "上";
        mio.Stay(P);
        yield return Talk("c3_hundred");

        // 上に鏡影を残し、下の松まで行って、入れ替わって戻る
        Aim("anchor", top, "anchor", 30);
        yield return Until(() => Left(top, 6) && P.y > top.y - 2.5f);
        Beat = "鏡影";
        yield return Talk("c3_stay");
        Aim("towel", pine);
        yield return Use("手拭い");
        Beat = "松";
        T("手拭い").gameObject.SetActive(false);
        var bag = T("枝の荷");
        bag.gameObject.SetActive(true);
        var drop = G(pine + new Vector3(-.9f, 0, -.7f));
        int step = 0;
        yield return Film(1.5f, t =>
        {
            float fall = Mathf.Clamp01(t / .55f);
            bag.position = Vector3.Lerp(pine + Vector3.up * 1.5f, drop + Vector3.up * .05f, fall * fall);
            Shoot(drop + new Vector3(1.9f, 1.3f, -1.7f), drop + Vector3.up * .5f, 44);
            if (Once(ref step, 1, t > .5f)) CombatSound.Play("step_soil", .9f);
        }, 4);
        yield return Talk("c3_drop");
        atori.Perch(drop + Vector3.up * .28f, P);   // 大きい包みを、アトリが踏んでいる
        Aim("return", top, Left(top, 8) ? "return" : null, 20);
        // 鏡影を失っても、歩いて上れば進む。鏡転で上に着いたときだけ、着地の演出を出す
        bool flipped = false;
        yield return Until(() =>
        {
            bool up = P.y > top.y - 2.5f && Far(P, top) < 8;
            if (player.Action is FlipAction) flipped = up;
            return up && player.Motor.OnGround && (flipped || Far(P, top) < 4.5f);
        });
        Beat = "戻り";
        bag.gameObject.SetActive(false);
        Vector3 side = player.transform.right;
        if (flipped)
        {
            // 着地のずれたつぐみを、澪が片腕で受ける
            mio.Place(G(P + player.transform.forward * .9f), P);
            var mid = P + player.transform.forward * .45f;
            step = 0;
            yield return Film(1.3f, t =>
            {
                if (Once(ref step, 1, true)) { player.Anim.Play("StepBack", .05f); CombatSound.Play("step_soil", .8f); player.View.Shake(.05f); }
                Shoot(mid + side * 2.4f + Vector3.up * 1.25f, mid + Vector3.up * 1.05f, 42);
            }, 4);
            player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        }
        else mio.Stay(P);
        yield return Talk(flipped ? "c3_back" : "c3_afoot");   // 歩いて戻ったときは、起きていない着地の話をしない

        // 握り飯の小さな指の跡。稜線を、油紙の鯉が横切る
        atori.Follow(true);
        var fish = T("空の鯉");
        Vector3 from = P + new Vector3(-26, 9, 16), to = P + new Vector3(4, 13, 30);
        yield return Talk("c3_fish");
        yield return Film(3.4f, t =>
        {
            float u = t / 3.4f;
            fish.SetPositionAndRotation(Vector3.Lerp(from, to, u) + Vector3.up * Mathf.Sin(t * 2.4f) * .5f, Quaternion.LookRotation(to - from) * Quaternion.Euler(0, Mathf.Sin(t * 4) * 14, Mathf.Sin(t * 3) * 10));
            Shoot(P - Flat(fish.position - P).normalized * 2.6f + Vector3.up * 1.5f + side * .5f, fish.position, 44);
        }, 4);
        CombatSound.Play("bell", .5f);
    }

    /// <summary>茶屋の席。つぐみと六郎が話す所</summary>
    Vector3 Seat => G(HyakkiMap.Tea + new Vector3(-2.6f, 0, 4.4f));

    IEnumerator Tea()
    {
        // 鈴の音を追う。澪は少し先を行く
        var fish = T("枝");
        Aim("koi", HyakkiMap.Branch);
        mio.Walk(HyakkiMap.Branch + new Vector3(2.2f, 0, -1.4f), HyakkiMap.Branch, 3.2f);
        Side(Chime(() => fish.position, () => Now == Maku.Tea && Beat == ""));
        yield return Until(() => Far(P, HyakkiMap.Branch) < 7);
        Aim("branch", HyakkiMap.Branch);
        yield return Use("枝の鯉");
        Beat = "鯉";
        // 澪が石突で紐を外す
        mio.Place(G(HyakkiMap.Branch + new Vector3(1.1f, 0, -1.3f)), fish.position);
        mio.Rest = false;
        Vector3 hang = fish.position;
        int step = 0;
        yield return Film(2.2f, t =>
        {
            mio.Thrust = t < 1.1f ? hang + Vector3.up * .25f : (Vector3?)null;
            float fall = Mathf.Clamp01((t - 1) / .7f);
            fish.position = Vector3.Lerp(hang, P + player.transform.forward * .4f + Vector3.up * 1.0f, fall * fall);
            Shoot(hang + new Vector3(-2.6f, -.4f, -2.4f), hang - Vector3.up * .5f, 46);
            if (Once(ref step, 1, t > 1)) CombatSound.Play("bell", .8f);
        });
        mio.Rest = true;
        fish.gameObject.SetActive(false);
        Carry(T("六郎の鯉"), 1.05f);
        T("六郎の鯉").gameObject.SetActive(true);
        rokuro.Place(G(HyakkiMap.Tea + new Vector3(6.5f, 0, -4)), P);
        mio.Stay(P);
        yield return Talk("c3_kite");

        // 鯉を抱えて茶屋へ。店先で六郎に渡す
        Aim("rokuro", HyakkiMap.Tea);
        rokuro.Walk(Seat + new Vector3(1.3f, 0, 0), HyakkiMap.View, 2.2f);
        mio.Follow();
        Place("六郎", Seat + new Vector3(1.3f, 0, 0));
        var held = Side(Follow(T("六郎の鯉"), .98f));
        yield return Use("六郎");
        StopCoroutine(held);
        Beat = "茶屋";
        yield return Dark(() =>
        {
            Put(Seat, Seat + Vector3.right * 4);
            rokuro.Place(Seat + new Vector3(1.35f, 0, .1f), P);
            mio.Place(Seat + new Vector3(.2f, 0, -1.7f), P);
            T("六郎の鯉").SetPositionAndRotation(Seat + new Vector3(.68f, .92f, .15f), Quaternion.Euler(0, 65, 0));
        }, .45f);
        yield return Talk("c3_tea");
        yield return Talk("c3_tea2");

        // 味噌の垂れる串の向こうに、紅葉ヶ原と城と大橋
        player.Motor.Warp(G(HyakkiMap.View + new Vector3(1.6f, 0, -1.2f)) + Vector3.up * .05f);
        Face(HyakkiMap.Castle);
        mio.Place(By(-.3f, 1.5f), HyakkiMap.Castle);
        rokuro.Place(By(.1f, -1.6f), P);
        yield return Film(5, t => Shoot(HyakkiMap.View + new Vector3(3 - t * .2f, 3.4f, -2), HyakkiMap.Castle + Vector3.up * (26 - t), Mathf.Lerp(52, 32, Mathf.SmoothStep(0, 1, t / 4.5f))), 4);
        yield return Talk("c3_castle");

        // 竹串が折れる。替えの串を渡すまで、音は周りの物だけ
        CombatSound.Play("crack", .7f);
        rokuro.Gaze = rokuro.transform.position + rokuro.Forward + Vector3.up * .6f;
        Place("六郎", rokuro.transform.position);
        yield return Pause(.9f);
        Aim("skewer", rokuro.transform.position);
        yield return Use("六郎");
        CombatSound.Play("step_wood", .5f);
        yield return Talk("c3_promise");
        yield return Talk("c3_ahead");
        mio.Walk(HyakkiMap.View + new Vector3(-16, -3, 10), null, 5);
        yield return Pause(.5f);
    }

    // 鈴の音。近いほど大きい
    IEnumerator Chime(System.Func<Vector3> at, System.Func<bool> on)
    {
        while (on()) { CombatSound.Play("bell", Mathf.Lerp(.7f, .12f, Far(P, at()) / 45)); yield return Pause(2.1f); }
    }

    // 抱えて運ぶ物
    IEnumerator Follow(Transform t, float up) { while (true) { Carry(t, up); yield return null; } }
}
