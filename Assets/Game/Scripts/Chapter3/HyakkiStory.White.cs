using System.Collections;
using UnityEngine;

// 第一幕の後半: 楓の並木と、白衣の女(03-03)
public partial class HyakkiStory
{
    IEnumerator Avenue()
    {
        Vector3 at = HyakkiMap.White, beast = T("並木の獣").position;
        var up = Flat(HyakkiMap.Tea - at).normalized;      // 坂の上
        var aside = Vector3.Cross(Vector3.up, up);
        mio.Place(G(beast + up * 1.0f), beast);
        Aim("chase", at);
        yield return Until(() => Far(P, beast) < 4.5f);
        Beat = "獣";
        white.Place(G(at - up * 9), P);
        white.Armed = false;
        white.Led = true;
        yield return Film(2.4f, t => Shoot(beast + up * 2.2f + aside * 1.4f + Vector3.up * (1.5f - t * .1f), beast + Vector3.up * .25f, 42), 2);
        yield return Talk("c3_cold");

        // 大男は斬られ、武器を捨てた一人は通される
        Actor big = bandits[2], small = bandits[1];
        big.Place(G(at - up * 7.4f + aside * .3f), white.transform.position);
        small.Place(G(at - up * 8.6f - aside * 2), white.transform.position);
        (big as PuppetActor).Armed = true;
        (small as PuppetActor).Armed = false;
        white.Armed = true;
        int step = 0;
        yield return Film(3.6f, t =>
        {
            var mid = at - up * 8;
            Shoot(mid + aside * 5.2f + up * 2.6f + Vector3.up * 1.7f, mid + Vector3.up * 1.0f, 44);
            if (Once(ref step, 1, t > .25f)) { white.Stay(big.transform.position); white.Play("Slash2", .08f); CombatSound.Play("swing2", .9f); }
            if (Once(ref step, 2, t > .55f)) { Trails.Slash(white.transform.position + Vector3.up * 1.05f, Quaternion.LookRotation(Flat(big.transform.position - white.transform.position)), 1.9f, .8f, 20, -108, 104, .14f); CombatSound.Play("hit", .9f); CombatFx.Petals(big.transform.position + Vector3.up, aside, 40, 4); (big as PuppetActor).Armed = false; (big as PuppetActor).Play("Down", .1f); }
            if (Once(ref step, 3, t > 1.9f)) { white.Idle(); small.Walk(G(at - up * 24 - aside * 3), null, 5); }
        }, 4);
        small.Show(false);
        white.Stay(P);
        yield return Talk("c3_white");

        // 勝てない立ち合い。倒れた扱いにはならない
        Beat = "立ち合い";
        player.Combat.Health.Restore();
        player.Combat.PrepareFight();
        mio.Walk(G(at + up * 3 + aside * 4), white.transform.position, 4);
        story.Note("c3_retreat", 3.5f);
        Aim("guard", null, "duel", 12);
        executioner.On(true);
        player.Combat.Foe = executioner;
        player.Combat.LockOn();
        yield return Until(() => executioner.Done);
        bool touched = executioner.Touched;
        executioner.On(false);
        player.Combat.Health.floor = 0;
        CombatTime.Clear();
        Beat = touched ? "届いた" : "しのいだ";

        // 肘を押さえられ、二刀が川を断つ
        var cut = T("川の切れ目").position;
        var hold = G(at - up * 1.2f);
        player.CancelAction();
        player.Combat.Sheathe(false);
        player.Motor.Warp(hold + Vector3.up * .05f);
        Face(at - up * 8);
        white.Place(G(hold - up * .95f), hold);
        mio.Place(G(at + up * 2.4f + aside * 1.8f), white.transform.position);
        mio.Armed = true;
        step = 0;
        yield return Film(1.1f, t =>
        {
            if (Once(ref step, 1, true)) { white.Play("Parry1", .05f); player.Anim.Play("GuardHit", .05f); CombatSound.Play("guard", .9f); }
            Shoot(hold + aside * 2.5f + up * .3f + Vector3.up * 1.3f, hold - up * .45f + Vector3.up * 1.1f, 40);
        }, 4);
        yield return Talk("c3_slow");
        yield return Film(3.8f, t =>
        {
            if (Once(ref step, 2, true)) { white.Stay(cut); white.Play("Slash3", .05f); CombatSound.Play("swing2", 1); }
            float open = Mathf.Clamp01((t - .6f) / .35f) * Mathf.Clamp01((3.6f - t) / .8f);
            Water(open);
            if (Once(ref step, 3, t > .6f)) { CombatSound.Play("splash", 1); player.View.Shake(.18f); CombatFx.Flash(cut + Vector3.up, 3); CombatFx.Petals(cut + Vector3.up * .5f, Vector3.up, 90, 7); }
            if (Once(ref step, 4, t > 1.2f)) { mio.Armed = false; T("刺さった薙刀").gameObject.SetActive(true); CombatSound.Play("crack", .8f); }   // 弾かれた薙刀は、木に刺さる
            Shoot(cut + new Vector3(4.6f, 2.8f, -4.4f), cut + Vector3.up * .3f, 50);
        }, 4);
        Water(0);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        white.Idle(0);
        white.Stay(P);
        yield return Talk("c3_river");

        // 鞘を置くまで、待つ
        yield return Film(3.2f, t =>
        {
            if (Once(ref step, 5, true)) { player.Anim.Play(PlayerAnimation.Sit, .5f); white.Stay(P); }
            Shoot(P + player.transform.right * 2.3f + player.transform.forward * .7f + Vector3.up * .9f, P + player.transform.forward * .5f + Vector3.up * .7f, 42);
        }, 2);
        yield return Talk("c3_sheath");
        player.Anim.Play(PlayerAnimation.Locomotion, .4f);
        white.Armed = false;
        white.Walk(G(at - up * 30), null, 2.2f);
        yield return Film(3.4f, t => Shoot(P + up * 2.2f + aside * .9f + Vector3.up * 1.7f, at - up * 20 + Vector3.up * 1.2f, 44), 2);
        white.Show(false);
        mio.Place(By(.2f, 1.5f), P);
        Face(mio.transform.position);
        yield return Talk("c3_exec");
        // つぐみの目が、父の刀へ落ちる。カメラも同じ所へ下り、そこへアトリが飛び移る
        var hilt = P + player.transform.forward * .1f - player.transform.right * .22f + Vector3.up * .86f;
        Bow(-14, 24);
        step = 0;
        yield return Film(1.9f, t =>
        {
            Vector3 f = player.transform.forward, r = player.transform.right;
            if (Once(ref step, 1, t > .85f)) atori.FlyTo(hilt, P + f * 3);
            float k = Mathf.SmoothStep(0, 1, (t - .45f) / .8f);
            Shoot(P + f * 1.05f - r * .75f + Vector3.up * Mathf.Lerp(1.3f, 1.0f, k), P - r * .14f + Vector3.up * Mathf.Lerp(1.3f, .84f, k), Mathf.Lerp(34, 32, k));
        }, 2);
        Unbow();
        atori.Perch(hilt, P + player.transform.forward * 3);
        yield return Talk("c3_perch");
        atori.Follow();
        T("刺さった薙刀").gameObject.SetActive(false);
        mio.Armed = true;
        big.Show(false);
        white.Led = false;
    }

    /// <summary>並木の脇の流れが、断たれて開いている度合い</summary>
    void Water(float open)
    {
        T("川上").localScale = new Vector3(1, 1, 1 - .10f * open);
        T("川下").localScale = new Vector3(1, 1, 1 - .10f * open);
    }
}
