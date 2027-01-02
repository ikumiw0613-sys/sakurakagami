using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第十幕の後半: 天守の三つの階(03-39 の終わりと 03-40)。弓隊、畳の砦、鎧武者。階ごとに、やり直しの場所がある
public partial class HyakkiStory
{
    /// <summary>階段の上り口</summary>
    static Vector3 Steps3(int n) => Floor(n, 4.4f, 5.4f);
    static Bounds Inside3(int n) => new Bounds(Map.Keep[n], new Vector3(13, 8, 15.4f));

    IEnumerator Archers()
    {
        var guard = bandits[0];
        guard.Armed = true;
        yield return Talk("c3_hello");
        // 兵は、階段を指してしまう
        int step = 0;
        yield return Film(1.5f, t =>
        {
            if (Once(ref step, 1, true)) { guard.Stay(Steps3(0)); guard.Play(PlayerAnimation.Reach, .2f); }
            Shoot(guard.Eye - Flat(Steps3(0) - guard.transform.position).normalized * 2.2f + Vector3.up * .5f, Steps3(0) + Vector3.up * .9f, 50);
        });
        guard.Idle();
        guard.Walk(Floor(0, -5.4f, -7), null, 5);
        Together(momiji);
        horde.Only = k => k is Grunt.Kind.Bow or Grunt.Kind.Blade;
        horde.Pen = Inside3(0);
        yield return Battle("keepbows", 14, 7, 0, null, Floor(0, -4.6f, 5), Floor(0, 1.5f, 5.6f), Floor(0, 4.6f, 3));
        guard.Show(false);
        yield return Climb(0);
    }

    IEnumerator Fort()
    {
        Together(momiji);
        horde.Only = k => k is Grunt.Kind.Spear or Grunt.Kind.Blade or Grunt.Kind.Bow;
        horde.Pen = Inside3(1);
        yield return Battle("tatami", 18, 8, 1, null, Floor(1, -4.4f, 5), Floor(1, 0, 6), Floor(1, 4.4f, 4.4f));
        yield return Climb(1);
    }

    IEnumerator Climb(int n)
    {
        foreach (var a in allies) a.Fight(false);
        player.Combat.Health.Heal(45);
        Beat = "階段";
        Aim("stairs3", Steps3(n));
        yield return Reach(Steps3(n), 1.7f);
    }

    IEnumerator Armor()
    {
        // 壁ぎわの飾り鎧が、動き出す
        var suits = T("飾り鎧");
        Beat = "飾り鎧";
        Aim("stairs3", Steps3(2));
        yield return Until(() => P.z > Map.Keep[2].z - 3.6f);
        int step = 0;
        Vector3 first = suits.GetChild(0).position;
        yield return Film(2.2f, t =>
        {
            for (int i = 0; i < suits.childCount; i++) suits.GetChild(i).localRotation *= Quaternion.Euler(0, 0, Mathf.Sin(t * 30 + i) * (t > .5f && t < 1.5f ? .6f : 0));
            if (Once(ref step, 1, t > .5f) || Once(ref step, 2, t > 1)) CombatSound.Play("guard", .7f);
            if (Once(ref step, 3, t > 1.5f)) CombatSound.Play("growl", .8f);
            Shoot(first + Flat(P - first).normalized * 3.1f + Vector3.up * 1.7f, first + Vector3.up * (1.0f + t * .25f), 40);
        }, 4);
        yield return Talk("c3_handle");
        var gates = new Vector3[suits.childCount];
        for (int i = 0; i < gates.Length; i++) gates[i] = suits.GetChild(i).position + Flat(Map.Keep[2] - suits.GetChild(i).position).normalized * 1.8f;
        Hide("飾り鎧");
        Together(momiji);
        horde.Only = _ => false;
        horde.Pen = Inside3(2);
        yield return Battle("armor", gates.Length, 2, gates.Length, null, gates);
        foreach (var a in allies) a.Fight(false);

        // 下から増援。紅葉の柄が、背後を塞ぐ
        Beat = "増援";
        Vector3 door = Floor(2, 0, -7.2f);
        momiji.Place(door + new Vector3(0, 0, 1.1f), door);
        momiji.Armed = true;
        for (int i = 0; i < 2; i++) { var b = bandits[i]; b.Place(door + new Vector3(i * 1.1f - .55f, 0, -.35f), Map.Keep[2]); b.Armed = true; b.curious = false; }
        step = 0;
        yield return Film(2.4f, t =>
        {
            for (int i = 0; i < 4; i++) if (Once(ref step, 1 + i, t > i * .18f)) CombatSound.Play("step_wood", .8f);
            if (Once(ref step, 5, t > .9f)) { momiji.Play("Guard", .08f); CombatSound.Play("guard", 1); player.View.Shake(.1f); foreach (var b in new[] { bandits[0], bandits[1] }) b.Play("Hurt", .08f, .5f); }
            Shoot(door + new Vector3(2.9f, 1.7f, 3.4f), door + new Vector3(0, 1.0f, .5f), 46);
        }, 4);
        foreach (var b in new[] { bandits[0], bandits[1] }) b.Show(false);
        momiji.Idle();
        var near = Flat(P - momiji.transform.position);
        if (near.magnitude > 4.5f || near.magnitude < 1.4f) Put(momiji.transform.position + new Vector3(1.3f, 0, 2.2f), momiji.transform.position);
        momiji.Stay(P);
        atori.Follow(true);
        yield return Talk("c3_stay9");

        // 一段目に、もう一人のつぐみ。アトリが、そちらを見る
        var foot = Steps3(2);
        var stand = T("三の一段目").position;
        Mirror.images[0].Appear(stand, Quaternion.LookRotation(Flat(P - stand)), null, null, Mirror, Mirror.Solid);
        CombatSound.Play("mirror", .5f);
        atori.Perch(momiji.transform.position + Vector3.Cross(Vector3.up, momiji.Forward) * .24f + Vector3.up * 1.5f, stand);   // 紅葉の肩
        yield return Film(2.2f, t => { if (t < 1) Shoot(atori.Eye + Flat(stand - atori.Eye).normalized * .9f + Vector3.up * .05f, atori.Eye, 36); else Fix("一段目", t - 1); }, 1);
        Remember();
        yield return Talk("c3_later");

        // ここからは、ひとり。仲間はついて来ない
        momiji.Stay(door);
        Beat = "ひとり";
        Aim("stairs3", foot);
        yield return Reach(foot, 1.7f);
        Mirror.Clear(false);
        yield return Film(1.6f, t => Shoot(P + new Vector3(1.8f, 1.4f, -2.8f), P + new Vector3(0, 1.5f + t * .25f, .8f), 46), 1);
    }
}
