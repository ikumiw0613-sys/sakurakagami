using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第十三幕の後半: 右の坂(03-56)と、章を終えたあと
public partial class HyakkiStory
{
    static readonly Vector3[] Stairs12 = { Map.UpFoot, Map.UpA, Map.UpB, Map.UpTop };

    IEnumerator Upper()
    {
        Vector3 up = Vector3.up;
        var mirror = T("上の宮の鏡");
        yield return Along("steps", 2.6f, Stairs12);
        Vector3 front = G(mirror.position + mirror.forward * 1.9f);
        yield return Along("moon", 1.6f, Map.UpTorii, front);
        player.Controls.Rooted = true;
        Face(mirror.position);
        // 白い布で、三日月の縁を拭く
        Aim("wipe", null);
        var cloth = T("拭き布");
        cloth.gameObject.SetActive(true);
        var dull = T("縁の曇り");
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        AskKey = Key("wipe");
        for (float k = 0; k < 1;)
        {
            AskAt = mirror.position + up * 1.9f;
            k = player.Controls.Holding ? k + Time.deltaTime / 2.2f : Mathf.Max(0, k - Time.deltaTime * .5f);
            hud.PromptFill = k;
            float a = Mathf.Lerp(150, 390, k) * Mathf.Deg2Rad;
            cloth.position = mirror.position + up * 1.3f + mirror.forward * .12f + (mirror.right * Mathf.Cos(a) + up * Mathf.Sin(a)) * .82f;
            for (int i = 0; i < dull.childCount; i++) dull.GetChild(i).gameObject.SetActive(i >= k * dull.childCount);
            yield return null;
        }
        hud.PromptFill = 0;
        AskAt = null;
        cloth.gameObject.SetActive(false);
        dull.gameObject.SetActive(false);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        CombatSound.Play("glint", .6f);
        yield return Film(3, t => Fix("池と鏡", t), 1);
        yield return Talk("c3_thirdmoon");
        // 三つ目の鏡を鎮める。光が、掌に溶ける
        Aim("quell3", null);
        player.Anim.Play(PlayerAnimation.Reach, .3f);
        CombatSound.Play("gather", .6f);
        yield return Hold("quell3", () => mirror.position + up * 1.9f, 3);
        CombatSound.Play("crack", .5f); CombatSound.Play("mirror", .8f);
        var light = T("鏡の灯");
        var from = light.position;
        int step = 0;
        yield return Film(3.6f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, (t - .4f) / 2);
            light.position = Vector3.Lerp(from, Palm, k);
            light.localScale = Vector3.one * (1 - k);
            if (Once(ref step, 1, t > .2f)) CombatFx.Flash(from, 2);
            if (Once(ref step, 2, t > 2.3f)) { CombatFx.Petals(Palm, up, 50, 2.5f); CombatFx.Flash(Palm, .8f); }
            Shoot(P + player.transform.right * 2.3f - player.transform.forward * .4f + up * 1.5f, P + player.transform.forward * .8f + up * 1.2f, 46);
        }, 1);
        light.gameObject.SetActive(false);
        light.localScale = Vector3.one;
        Save?.SetFlag("ch3.mirror");
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        player.Controls.Rooted = false;
        // 地続きの池の縁から、鳥居へ
        yield return Along("torii", 2.2f, Map.UpPond + new Vector3(3.2f, 0, -.4f), Map.UpTorii);
        var map = T("帰りの地図");
        Face(Map.UpPine);
        map.SetPositionAndRotation(P + player.transform.forward * .62f + up * 1.02f, player.transform.rotation * Quaternion.Euler(52, 0, 0));
        map.gameObject.SetActive(true);
        Goal = null;
        yield return Touch("readmap", () => map.position + up * .25f);
        yield return Film(3, t => Fix("帰りの地図", t), 1);
        map.gameObject.SetActive(false);
        // 木戸のほうを、振り返る
        Face(Map.UpFoot);
        yield return Film(2, t => { var d = Flat(Map.UpFoot - P).normalized; Shoot(P - d * 2.2f + Vector3.Cross(up, d) * 1.1f + up * 1.9f, P + d * 9 - up * 1.5f, 46); }, 2);
        yield return Talk("c3_forgot");
    }

    IEnumerator Steps()
    {
        Vector3 up = Vector3.up, pine = G(Map.UpPine), spot = G(pine + new Vector3(1.4f, 0, .5f));
        Face(Map.UpTop);
        yield return Talk("c3_shout");
        atori.Perch(pine + new Vector3(-.5f, 1.72f, -.3f), P);
        Aim("tie", pine);
        Place("上の松", pine);
        yield return Use("上の松");
        Show("松の手拭い");
        CombatSound.Play("sheathe", .4f);
        Aim("anchorTop", spot, "anchor", 30);
        yield return Until(() => Left(pine, 4.5f));
        var image = Mirror.Latest.transform;
        (Vector3 at, Quaternion to) kept = (image.position, image.rotation);
        // 第一幕の石段と同じように、影を上に残して下りる。この道のあいだだけは、置き直しても、消えても、影は松へ戻る
        void Keep3() { if (!Left(pine, 4.5f) && !(player.Action is FlipAction)) { Mirror.Clear(true); Mirror.images[0].Appear(kept.at, kept.to, null, null, Mirror, Mirror.Solid); } }
        for (int i = 3; i >= 0; i--)
        {
            Vector3 at = i == 0 ? mio.transform.position : Stairs12[i];
            float near = i == 0 ? 2 : 2.8f;
            Aim("down", at, "down", 12);
            while (!(Far(P, at) < near && Mathf.Abs(P.y - G(at).y) < 3 && player.Motor.OnGround && !chapter.Rescuing)) { Keep3(); yield return null; }
        }
        // 石段の下で、抱きとめられる
        Face(mio.transform.position);
        Embrace12(true);
        CombatSound.Play("step_soil", .7f);
        yield return Film(2.2f, t => Fix("抱きつく", t), 2);
        Embrace12(false);
        mio.Place(G(P + player.transform.forward * 1.15f), P);
        Keep3();
        yield return Talk("c3_teacher");
        int before = Flip.Uses;
        Aim("flipTop", null, "flipTop", 30);
        while (Flip.Uses == before || Far(P, pine) > 6)
        {
            if (Flip.Uses > before && !(player.Action is FlipAction)) before = Flip.Uses;
            Keep3();
            yield return null;
        }
        // 今度は、一歩も踏み外さない
        Goal = null;
        yield return Until(() => !(player.Action is FlipAction) && player.Motor.OnGround);
        CombatSound.Play("land", .4f);
        yield return Film(1.6f, t => Shoot(P + player.transform.forward * 2.3f + player.transform.right * .7f + up * 1.2f, P + up * .9f, 42), 1);
        hung["上の松"].key = Key("untie");
        Aim("untie", pine);
        yield return Use("上の松");
        Hide("松の手拭い");
        // 手拭いを振る。石段の下に、紅葉と千鳥が並ぶ
        momiji.Place(Map.UpFoot + new Vector3(2.6f, 0, -6), Map.UpA); chidori.Place(Map.UpFoot + new Vector3(-2.6f, 0, -6.4f), Map.UpA);
        momiji.Walk(G(Map.UpFoot + new Vector3(.9f, 0, -.9f)), Map.UpA, 5); chidori.Walk(G(Map.UpFoot + new Vector3(-2, 0, -.8f)), Map.UpA, 5);
        Hold12("振る手拭い", () => new Pose(Palm + up * .1f, player.transform.rotation * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 7) * 30)));
        Face(Map.UpFoot);
        int step = 0;
        yield return Film(5, t =>
        {
            if (Once(ref step, 1, true)) player.Anim.Play(PlayerAnimation.Wave, .2f);
            if (Once(ref step, 2, t > 2.5f)) { mio.Play(PlayerAnimation.Wave, .2f); momiji.Play(PlayerAnimation.Wave, .2f); chidori.Play(PlayerAnimation.Wave, .2f); CombatSound.Play("bell", .3f); }
            if (t < 2.4f) Shoot(P + player.transform.forward * 2.5f + player.transform.right * .9f + up * 1.5f, P + up * 1.2f, 42); else Fix("下の澪", t - 2.4f);
        }, 2);
        Drop12("振る手拭い");
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        Face(Map.UpSlope);
        atori.Follow(true);
        yield return Talk("c3_steps");
        // 右の坂へ、踏み出す
        Aim("slope", G(Map.UpSlope));
        yield return Reach(G(Map.UpSlope), 1.5f);
        var crane = T("金の鶴");
        var way = Flat(Map.UpSlopeEnd - Map.UpSlope).normalized;
        held12.Remove(crane);
        var perch = crane.position;
        Transform left = crane.Find("左の翼"), right = crane.Find("右の翼");
        step = 0;
        yield return Film(4.6f, t =>
        {
            player.Controls.March(t < 3.4f ? way : Vector3.zero);
            float open = Mathf.SmoothStep(0, 1, (t - 1) / 1.1f);
            left.localRotation = Quaternion.Euler(0, 0, -62 * (1 - open)); right.localRotation = Quaternion.Euler(0, 0, 62 * (1 - open));
            crane.SetPositionAndRotation(Vector3.Lerp(perch, P + way * .9f + up * 1.35f, open), Quaternion.LookRotation(way));
            if (Once(ref step, 1, t > 1)) { CombatSound.Play("bell", .6f); atori.Ring(.4f); }
            Shoot(P - way * 2.6f + Vector3.Cross(up, way) * .9f + up * 1.9f, P + way * 3 + up * 1.1f, 48);
        }, 1);
        Hang12();
        // 章の終わり。ここで保存する
        Save?.SetFlag(Done);
        Save?.Save();
        CombatHud.Say(CombatHud.Word.HyakkiFin);
        CombatSound.Play("bell", .6f);
        yield return Pause(5);
    }

    /// <summary>次の章のシーン。まだないので空。できたら名前を入れ、組み込みのシーン一覧に足せば、章の終わりからそのまま続く</summary>
    static string NextChapter => "";
    /// <summary>次の章へ移れるか</summary>
    public static bool HasNext => NextChapter != "" && Application.CanStreamedLevelBeLoaded(NextChapter);

    // ---- 章を終えたあと ----
    IEnumerator After()
    {
        Save?.SetFlag(Done);
        Aim("free", null);
        if (HasNext && (!player.Controls.scripted || Linked))
        {
            yield return Pause(1);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.2f) { hud.Fade = t; player.Controls.Mute(-1); yield return null; }
            hud.Fade = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(NextChapter);
        }
        while (true) yield return null;
    }
}
