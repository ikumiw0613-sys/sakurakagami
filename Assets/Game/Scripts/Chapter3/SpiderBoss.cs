using System.Collections;
using UnityEngine;

/// <summary>
/// 絡繰蜘蛛。同じ拍で踊る相手: 一、二で鎌が左右から来て、三で手(歯車)を打ち合わせる。
/// 紅葉が三拍目の歯車を止めると、胸の紅い石が出る。拍と拍のあいだには、赤い糸を張る。
/// </summary>
public class SpiderBoss : Boss
{
    [Tooltip("ひと拍の長さ (秒)")] public float beat = .78f;
    public float sickle = 10, thread = 9;
    [Tooltip("歯車を止める仲間")] public PuppetActor partner;
    [Tooltip("床を走る赤い糸")] public Transform[] threads;
    [Tooltip("胸の石。隙のあいだだけ光る")] public Transform gem;

    /// <summary>何度踊ったか</summary>
    public int Dances { get; private set; }
    public int Jams { get; private set; }

    protected override void Clean()
    {
        foreach (var t in threads) t.gameObject.SetActive(false);
        if (gem) gem.gameObject.SetActive(false);
    }

    protected override IEnumerator Fight()
    {
        Dances = Jams = 0;
        while (!Done)
        {
            yield return Dance();
            if (Done) yield break;
            if (Dances % 2 == 0) yield return Web();
        }
    }

    IEnumerator Dance()
    {
        Dances++;
        yield return Near(2.5f, 5.5f, 2.4f);
        Cry?.Invoke(Dances == 1 ? "watch" : Dances == 2 ? "count" : "again");
        CombatSound.Play("step_wood", .6f);
        yield return Swing("Slash2", beat, 2.7f, 80, sickle, false, -100, .8f);
        CombatSound.Play("step_wood", .6f);
        yield return Swing("Slash3", beat, 2.7f, 80, sickle, false, 150, .8f);
        // 三つ目で、歯車が噛み合う
        Say("三拍目");
        actor.Play("Parry1", .08f, .4f);
        CombatSound.Play("bell", .5f);
        if (gem) gem.gameObject.SetActive(true);
        CombatFx.Glint(LockPoint, false);
        yield return Wait(beat * .8f);
        if (Dances == 1)
        {   // まだ、止め方を知らない。両の鎌が閉じる
            CombatSound.Play("guard", .8f);
            CombatFx.Sparks(LockPoint, transform.forward, 20, 1);
            Land(2.1f, 70, sickle, To.normalized);
            if (gem) gem.gameObject.SetActive(false);
            actor.Idle(.2f);
            yield return Wait(.7f);
            yield break;
        }
        // 紅葉の石突が、歯車のあいだへ入る
        partner.transform.position = Actor.Snap(transform.position + transform.right * 1.5f + transform.forward * .5f);
        partner.Stay(transform.position);
        partner.Play("Slash5", .05f, 1.4f);
        CombatSound.Play("parry", .9f);
        CombatFx.Sparks(LockPoint, transform.right, 26, 1.1f);
        player.View.Shake(.06f);
        Jams++;
        if (Health > floor) { yield return Gap(2.7f, "GuardHit"); if (gem) gem.gameObject.SetActive(false); partner.Idle(); if (Health > floor) { yield return Wait(.3f); yield break; } }
        else if (gem) gem.gameObject.SetActive(true);
        yield return Last();
    }

    /// <summary>決着の三拍目。逃したら、また次の三拍を待つ</summary>
    IEnumerator Last()
    {
        Say("石");
        Cry?.Invoke("now");
        if (gem) gem.gameObject.SetActive(true);
        floor = 0;
        Health = Mathf.Min(Health, 1);
        Open = true;
        actor.Play("GuardHit", .05f, .05f);
        for (float t = 0; t < 3.2f && Health > 0; t += Time.deltaTime) yield return null;
        Open = false;
        if (gem) gem.gameObject.SetActive(false);
        if (Health <= 0) { Finish(); yield break; }
        floor = 1;
        partner.Idle();
        actor.Idle();
        yield return Wait(.4f);
    }

    /// <summary>床に赤い糸を張り、ひと拍おいて弾く</summary>
    IEnumerator Web()
    {
        Say("糸");
        actor.Play("Reach", .1f);
        var back = Actor.Snap(transform.position - To.normalized * 3);
        if (Flat(back - P).magnitude < 9) transform.position = back;
        float yaw = Random.value * 180;
        var mid = P;
        for (int i = 0; i < threads.Length; i++)
        {
            threads[i].gameObject.SetActive(true);
            threads[i].SetPositionAndRotation(Actor.Snap(mid) + Vector3.up * .1f, Quaternion.Euler(0, yaw + i * 180f / threads.Length, 0));
            threads[i].localScale = new Vector3(.3f, 1, 1);
        }
        CombatSound.Play("danger", .5f);
        Red = true;
        yield return Wait(beat * 1.5f);
        Red = false;
        foreach (var t in threads) t.localScale = new Vector3(2.4f, 3, 1);
        CombatSound.Play("swing2", .7f);
        bool hit = false;
        foreach (var t in threads) { var q = t.InverseTransformPoint(P); if (Mathf.Abs(q.x * t.localScale.x) < .5f && Mathf.Abs(q.z) < 5) hit = true; }
        if (hit) Strike(thread, P - mid, true); else player.Combat.Graze();
        yield return Wait(.18f);
        foreach (var t in threads) t.gameObject.SetActive(false);
        actor.Idle();
    }
}
