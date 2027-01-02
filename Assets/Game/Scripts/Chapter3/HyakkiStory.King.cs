using System;
using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第十一幕: 王の食卓(03-41)、欲しいもの(03-42)、四本目の腕(03-43)、ひと足ぶんの空(03-44)、一拍(03-45)。戦い方そのものは RasetsuBoss
// 仲間も、アトリも、ほかの兵も出さない。最後の一撃は、つぐみ本人の刀だけ
public partial class HyakkiStory
{
    PuppetActor Ras => R("羅刹");

    // ---- 03-41 王の食卓 ・ 03-42 欲しいもの ----
    IEnumerator Feast()
    {
        Vector3 up = Vector3.up, seat = Top(0, 3.1f);
        PuppetActor cook = R("猪助");
        // 膳が五つ。箸を動かしているのは、中央の一人だけ
        yield return Film(3.2f, t => Shoot(Top(1.6f - t * .15f, -1.6f) + up * 1.9f, Top(0, 2.6f) + up * .55f, 50 - t * 2), 1);
        Aim("table", Top(0, .4f));
        yield return Reach(Top(0, .4f), 1.9f);
        Ras.Gaze = null;
        yield return Talk("c3_wait");
        // 猪助の礼。羅刹が注いで、待つ
        int step = 0;
        yield return Film(2.8f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { cook.Play(PlayerAnimation.Reach, .2f); }
            if (Once(ref step, 2, t > 1)) { cook.Idle(); cook.Walk(Top(-3.2f, -6.6f), null, 2.6f); Ras.Play(PlayerAnimation.Reach, .2f); CombatSound.Play("garden_drop", .5f); }
            if (t < 1.2f) Shoot(cook.Eye + new Vector3(-.5f, .1f, -1.9f), cook.Eye - up * .2f, 40); else Shoot(Top(.9f, 1.3f) + up * 1.0f, T("湯呑み").position + up * .1f, 38);
        });
        cook.Show(false);
        Ras.Play(PlayerAnimation.Sit, .3f);
        player.Anim.Play(PlayerAnimation.Sit, .4f);
        Carried(T("湯呑み"), out var rest);
        yield return Talk("c3_water");
        // 二杯目で、手の震えが収まる
        var cup = T("湯呑み");
        yield return Film(3, t =>
        {
            float shake = Mathf.Clamp01(1 - (t - .8f) / 1.2f);
            cup.position = P + player.transform.forward * .36f + up * .5f + new Vector3(Mathf.Sin(t * 41), Mathf.Sin(t * 37), 0) * .006f * shake;
            Shoot(cup.position + player.transform.forward * .75f + player.transform.right * .2f + up * .2f, cup.position + up * .06f, 32);
        }, 1);
        var (eyeAt, full) = (T("額の目"), Vector3.one);
        yield return Film(1.6f, t => { eyeAt.localScale = Vector3.Lerp(new Vector3(1, .08f, 1), full, Mathf.SmoothStep(0, 1, (t - .3f) / .6f)); if (Once(ref step, 3, t > .3f)) CombatSound.Play("bell", .3f); Fix("額の目", t); });
        eyeAt.localScale = full;
        yield return Talk("c3_name2");
        // 空いた膳の箸を、一本揃える
        var stick = T("ずれた箸");
        var q0 = stick.localRotation;
        yield return Film(2, t => { stick.localRotation = Quaternion.Slerp(q0, Quaternion.identity, Mathf.SmoothStep(0, 1, (t - .6f) / .5f)); if (Once(ref step, 4, t > 1.1f)) CombatSound.Play("step_wood", .25f); Fix("冷めた膳", t); });
        yield return Talk("c3_cold4");
        // 一歩で、間合いが詰まる
        player.Anim.Play(PlayerAnimation.Locomotion, .25f);
        cup.SetPositionAndRotation(rest.position, rest.rotation);
        Ras.Idle(.1f);
        var from = Ras.transform.position;
        var near = P + Flat(from - P).normalized * 1.45f;
        near.y = Map.Top5.y;
        yield return Film(1.2f, t =>
        {
            float k = Mathf.Clamp01((t - .35f) / .16f);
            Ras.transform.position = Vector3.Lerp(from, near, k);
            if (Once(ref step, 5, t > .35f)) { CombatSound.Play("dash", .8f); CombatSound.Play("land", .8f); player.View.Shake(.12f); }
            Shoot(P - Flat(from - P).normalized * 1.3f + player.transform.right * 1.2f + up * 1.5f, near + up * 1.7f, 48);
        }, 4);
        Ras.Place(near, P);
        yield return Talk("c3_regret");

        // 西窓。王が金棒を取る
        Beat = "西窓";
        Vector3 window = Top(-6.1f, .6f), beside = Top(-4.9f, 2.1f);
        yield return Film(1.8f, t =>
        {
            if (Once(ref step, 6, true)) { Ras.Walk(beside, window, 3.4f); player.Motor.Warp(Top(-4.7f, -.4f) + up * .05f); Face(beside); }
            if (Once(ref step, 7, t > 1.1f)) { Ras.Armed = true; CombatSound.Play("land", 1); }
            Shoot(Top(-.6f, -3.2f) + up * 2.1f, beside + up * 1.1f, 48);
        });
        Ras.Place(beside, P);
        yield return Talk("c3_want");
        // 王の指から、山の白い道を追う。遠い海の音だけ、一瞬
        Ras.Stay(window);
        Ras.Armed = false;
        Ras.Play(PlayerAnimation.Reach, .25f);
        yield return Film(3.4f, t => { if (Once(ref step, 8, t > 1.7f)) CombatSound.Play("sea", .8f); Fix(t < 1 ? "王の手" : "白い道", t < 1 ? t : t - 1); }, 1);
        Ras.Armed = true;
        Ras.Idle();
        Ras.Stay(P);
        var lurk = bandits[2];
        lurk.Place(Top(5.4f, -5.2f), Top(0, 0));
        lurk.Armed = false;
        yield return Talk("c3_road");
        // 川の岸に立っていた大蛇を、一度だけ
        var serpent = R("白蛇");
        serpent.Place(G(Map.Camellia), Map.Camellia + new Vector3(6, 0, 3));
        serpent.Led = true;
        yield return Film(1.5f, t => Shoot(serpent.transform.position + new Vector3(3.4f, 1.3f, 3.0f), serpent.transform.position + up * 1.1f, 38));
        serpent.Led = false;
        serpent.Show(false);
        lurk.Walk(Top(3.2f, -6.8f), null, 2.4f);
        yield return Talk("c3_anyone");
        lurk.Show(false);
        // 二人が笑う。つぐみが、広場の櫓を見つける
        Ras.Mood = 1;
        yield return Film(1.8f, t => Shoot((P + Ras.transform.position) / 2 + new Vector3(2.9f, 1.5f, .2f), (P + Ras.transform.position) / 2 + up * 1.3f, 44), 1);
        Ras.Mood = 0;
        yield return Film(2, t => Fix("櫓の見える窓", t));
        yield return Talk("c3_festival");
        // 湯呑みを、膳から離して置く
        Beat = "湯呑み";
        Aim("cup", cup.position);
        yield return Until(() => Far(P, cup.position) < 2.4f);
        yield return Touch("cup", () => cup.position + up * .3f);
        var safe = Top(-5.9f, 5.8f);
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        yield return Film(1.8f, t => { cup.position = Vector3.Lerp(rest.position, safe + up * .05f, Mathf.SmoothStep(0, 1, (t - .3f) / .7f)) + up * Mathf.Sin(Mathf.Clamp01((t - .3f) / .7f) * Mathf.PI) * .3f; if (Once(ref step, 9, t > 1)) CombatSound.Play("petal_drop", .9f); Shoot(Vector3.Lerp(rest.position, safe, Mathf.Clamp01(t)) + new Vector3(1.5f, 1.1f, -1.4f), cup.position, 40); }, 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        var (mine, his) = (Top(0, -1.8f), Top(0, 1.8f));
        yield return Film(1.1f, t => { if (Once(ref step, 10, true)) { player.Motor.Warp(mine + up * .05f); Face(his); Ras.Place(his, mine); Ras.Armed = true; T("王の膳").position = Map.Top5 + new Vector3(0, 0, 4.4f); } Shoot(Top(4.6f, -2.2f) + up * 1.6f, Top(0, 0) + up * 1.2f, 46); });
        yield return Talk("c3_yes");
    }
    /// <summary>湯呑みを手もとへ。もとの置き場所を返す</summary>
    void Carried(Transform cup, out (Vector3 position, Quaternion rotation) rest) { rest = (cup.position, cup.rotation); cup.position = P + player.transform.forward * .36f + Vector3.up * .5f; }

    // ---- 03-43 四本目の腕 ----
    /// <summary>割れた床へ落ちたら、梁の上へ引き上げる</summary>
    (Vector3, float)? Beam(Vector3 p)
    {
        if (p.y > Map.Top5.y - 1.1f || p.y < Map.Top5.y - 20) return null;
        float X(float v, float c) { float o = v - c, best = 1.5f; foreach (float b in new[] { -4.5f, -1.5f, 1.5f, 4.5f }) if (Mathf.Abs(b - o) < Mathf.Abs(best - o)) best = b; return c + best; }
        var at = new Vector3(X(p.x, Map.Top5.x), Map.Top5.y, Mathf.Clamp(p.z, Map.Top5.z - 6, Map.Top5.z + 6));
        var d = Flat(king.transform.position - at);
        return (at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
    }

    IEnumerator Bout(RasetsuBoss.Form form, string goal, string tip)
    {
        Beat = "一騎打ち";
        chapter.Fell = Beam;
        king.Shape = form;
        Aim(goal, null, tip, 14);
        king.On(true);
        hud.Face(king, king.title, () => king.Health / king.maxHealth);
        yield return Until(() => king.Over && !chapter.Rescuing && player.Motor.OnGround);
    }

    bool sky3;   // 割れた屋根の眺めを、もう見たか。拳の戦いで倒れたあとは、戦いから始める
    IEnumerator Club()
    {
        sky3 = false;
        yield return Bout(RasetsuBoss.Form.Club, "club", "inside");
        // 刺さった金棒を駆け上がり、肩を狙う
        Beat = "金棒";
        Aim("runup", king.transform.position);
        yield return Until(() => Far(P, king.transform.position) < 4.6f);
        yield return Touch("runup", () => king.transform.position + king.transform.forward * 1.5f + Vector3.up * 1.3f);
        king.On(false);
        Ras.Armed = true;
        hud.Face(null, null, null);
        Vector3 up = Vector3.up, o = Ras.transform.position, f = Ras.Forward, r = Vector3.Cross(up, f);
        Vector3 head = o + f * 2.5f + up * .1f, shoulder = o + f * .35f + r * .35f + up * 1.95f;
        int step = 0;
        Ras.Play("Reach", .1f);
        yield return Film(1.5f, t =>
        {
            float k = Mathf.Clamp01(t / .9f);
            if (Once(ref step, 1, true)) { player.Combat.Draw(false); player.Anim.Play("Jump", .05f); CombatSound.Play("leap", 1); }
            player.Motor.Path = Vector3.Lerp(head, shoulder, k) + up * Mathf.Sin(k * Mathf.PI) * .35f;
            Face(o);
            if (Once(ref step, 2, t > .85f)) { player.Anim.Play("Slash2", .04f); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 3, t > 1.1f)) { CombatSound.Play("hit2", 1); CombatFx.Hit(shoulder, -f, true); CombatTime.Slow(.3f, .3f); }
            Shoot(o + r * 4.4f + f * 2.4f + up * 1.5f, o + f * 1.1f + up * 1.6f, 48);
        }, 2);
        // 四本目の腕が、襟を掴む
        step = 0;
        Ras.Play(PlayerAnimation.Reach, .06f);
        player.Anim.Play("Hurt", .05f, .2f);
        yield return Film(1, t => { player.Motor.Path = o + f * .95f + up * .55f; if (Once(ref step, 1, true)) { CombatSound.Play("guard", 1); player.View.Shake(.14f); } Fix("襟の手", t); }, 3);
        yield return Talk("c3_close");
        var badge = T("金の板");
        var chest = o + f * .42f + up * 1.45f;
        step = 0;
        yield return Film(3, t =>
        {
            if (Once(ref step, 1, t > .1f)) { player.Motor.Path = null; player.Motor.Warp(o + f * 3.2f + up * .05f); Face(o); player.Anim.Play("StepBack", .05f); badge.gameObject.SetActive(true); }
            float k = Mathf.Clamp01((t - .25f) / .45f);
            badge.SetPositionAndRotation(t < 1.4f ? Vector3.Lerp(chest, o + f * .75f + up * .03f, k * k) : Ras.Hand + f * .1f, Quaternion.LookRotation(t < 1.4f ? Vector3.Lerp(f, up, k) : f) * Quaternion.Euler(0, 0, t < .7f ? t * 300 : 0));
            if (k >= 1 && Once(ref step, 2, true)) CombatSound.Play("bell", .7f);
            if (Once(ref step, 3, t > 1.3f)) Ras.Play(PlayerAnimation.Reach, .2f);
            Shoot(t < 1.4f ? o + f * 2 + r * .9f + up * .7f : Ras.Hand + f * .8f + r * .35f + up * .25f, t < 1.4f ? o + f * .7f + up * .2f : Ras.Hand, t < 1.4f ? 40 : 34);
        }, 2);
        yield return Talk("c3_idle");
        badge.gameObject.SetActive(false);
        // 金棒を投げ捨て、四つの拳が床へ落ちる。暗転しない
        step = 0;
        var cast3 = T("捨てた金棒");
        yield return Film(1.7f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { Ras.Play("Slash4", .08f); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 2, t > .35f)) { Ras.Armed = false; cast3.gameObject.SetActive(true); }
            if (Once(ref step, 3, t > .75f)) { CombatSound.Play("burst", .8f); player.View.Shake(.14f); }
            if (Once(ref step, 4, t > 1.1f)) { Ras.Play("Slash5", .08f); }
            if (Once(ref step, 5, t > 1.4f)) { CombatSound.Play("land", 1); CombatSound.Play("burst", 1); CombatFx.Slam(o + f * .9f, up); player.View.Shake(.3f); }
            Shoot(o + f * 4 - r * 1.6f + up * 1.1f, o + up * 1.1f, 46);
        }, 3);
        CombatSound.Play("swing2", 1);
        Ras.Idle(.1f);
    }

    // ---- 03-44 ひと足ぶんの空 ----
    IEnumerator Fists()
    {
        // 屋根が割れ、国が見える。西、東、北、南の順に一巡
        Vector3 up = Vector3.up, o = Ras.transform.position, f = Ras.Forward, r = Vector3.Cross(up, f), eye = Map.Top5 + up * 6.5f;
        int step = 0;
        if (!sky3)
        {
        T("屋根の割れ目").gameObject.SetActive(true);
        var bits = new System.Collections.Generic.List<(Transform at, Vector3 home)>();   // やり直しても同じ形から割れるように、もとの場所を控える
        foreach (Transform c in T("屋根の割れ目")) bits.Add((c, c.localPosition));
        foreach (Transform c in T("峡の鳥")) bits.Add((c, c.localPosition));
        yield return Film(8.4f, t =>
        {
            if (Once(ref step, 1, true)) { CombatSound.Play("break", 1); CombatSound.Play("burst", .9f); player.View.Shake(.26f); CombatFx.Petals(Map.Top5 + up * 4, up, 120, 9); }
            if (t < 1.2f) { foreach (Transform c in T("屋根の割れ目")) c.localPosition += (c.localPosition.sqrMagnitude < .01f ? up : c.localPosition.normalized + up * .5f) * Time.deltaTime * 9; Shoot(Map.Top5 + new Vector3(2, 1.3f, -5.5f), Map.Top5 + up * 4.5f, 56); return; }
            T("屋根の割れ目").gameObject.SetActive(false);
            float k = (t - 1.2f) / 1.8f;
            int i = Mathf.Min(3, (int)k);
            var (at, look, fov) = new[]
            {
                (eye + new Vector3(-9, 2, -6), T("轍").position, 15f), (Vector3.Lerp(eye, T("竹の丸い穴").position, .68f) + up * 42, T("竹の丸い穴").position, 38f),
                (eye + new Vector3(4, 3, 6), Map.Mine + up * 8, 18f), (Vector3.Lerp(eye, T("峡の鳥").position, .8f) + up * 16, T("峡の鳥").position, 34f),
            }[i];
            T("峡の鳥").gameObject.SetActive(true);
            foreach (Transform b in T("峡の鳥")) b.localPosition += b.localRotation * Vector3.forward * Time.deltaTime * 5;
            Shoot(at, look + Vector3.right * (k - i) * 1.5f, fov);
        }, 1);
        T("峡の鳥").gameObject.SetActive(false);
        foreach (var (at, home) in bits) at.localPosition = home;
        Ras.Stay(P);
        yield return Talk("c3_still");
        sky3 = true;
        }
        Ras.Stay(P);
        yield return Bout(RasetsuBoss.Form.Fists, "fists", "third");
        king.On(false);
        hud.Face(null, null, null);
        Ras.Armed = false;

        // 投げた鎧をかわした先で、喉を掴まれる。影と替わり、王の手に残った顔を、初めて正面から見る
        Beat = "喉";
        keep = null;
        Mirror.Clear(true);
        player.CancelAction();
        o = Ras.transform.position;
        if (Far(o, Map.Top5) > 4) { o = Map.Top5 + Flat(o - Map.Top5).normalized * 4; Ras.Place(o, P); }
        var d = Flat(Map.Top5 - o);
        f = d.magnitude < .5f ? Vector3.back : d.normalized;
        r = Vector3.Cross(up, f);
        Ras.Place(o, o + f * 4);
        player.Motor.Warp(o + f * 3.2f + up * .05f);
        Face(o);
        var plate = T("投げた鎧");
        step = 0;
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { Ras.Play("Slash4", .08f); CombatSound.Play("swing2", 1); plate.gameObject.SetActive(true); }
            float k = Mathf.Clamp01((t - .25f) / .7f);
            plate.SetPositionAndRotation(Vector3.Lerp(o + f * .6f + up * 1.5f, o + f * 6 + up * .2f, k) + up * Mathf.Sin(k * Mathf.PI) * .6f, Quaternion.Euler(t * 500, t * 200, 0));
            if (Once(ref step, 2, t > .5f)) { player.Anim.Play("Step", .05f); CombatSound.Play("evade", .8f); }
            if (t > .5f && t < 1.1f) player.Motor.Path = Vector3.Lerp(o + f * 3.2f, o + f * 1.5f + r * 1.1f, (t - .5f) / .5f);
            if (Once(ref step, 3, t > 1.25f)) { Ras.Play(PlayerAnimation.Reach, .05f); CombatSound.Play("guard", 1); player.View.Shake(.16f); player.Anim.Play("Hurt", .05f, .1f); }
            if (t > 1.25f) { player.Motor.Path = o + f * .95f + up * .4f; Face(o); }
            if (t < 1.25f) Shoot(o + f * 3.4f - r * 3.2f + up * 1.9f, o + f * 1.3f + up * 1.2f, 50); else Fix("喉の手", t - 1.25f);
        }, 3);
        var away = Clearing(o, f);
        Mirror.images[0].Appear(away, Quaternion.LookRotation(Flat(o - away)), null, null, Mirror, Mirror.Solid);
        yield return Talk("c3_caught3");
        // 影と替わる
        player.Motor.Path = null;
        player.Motor.Warp(away + up * .05f);
        Face(o);
        player.Anim.Play(PlayerAnimation.Locomotion, .05f);
        var held = Mirror.images[0];
        held.Appear(o + f * .95f, Quaternion.LookRotation(f), null, null, Mirror, Mirror.Solid);
        king.Carrying = held;
        CombatSound.Play("flip", 1);
        CombatFx.Petals(away + up, up, 60, 5);
        Ras.Play(PlayerAnimation.Reach, .05f);
        keep = null;
        step = 0;
        yield return Film(2.6f, t => { if (Once(ref step, 1, t > .5f)) held.animator.CrossFadeInFixedTime("Hurt", .1f, 0, .1f); var face = held.transform.position + up * 1.36f; Shoot(Vector3.Lerp(away + up * 1.5f + Flat(face - away).normalized * .8f, face + held.transform.right * .5f - held.transform.forward * -1.15f, Mathf.SmoothStep(0, 1, t / 1.4f)), face, 40 - t * 2); }, 3);
        Remember();
        yield return Talk("c3_hurts9");

        // 自分で戻り、拳に刃を立てる
        Beat = "戻る";
        player.Combat.Foe = null;
        Aim("flipFist", null, null);
        Ras.Play("Slash5", .6f, .04f);
        int used3 = Flip.Uses;
        for (float t = 0; Flip.Uses == used3; t += Time.deltaTime)
        {
            if (!held.Alive) { held.Appear(o + f * .95f, Quaternion.LookRotation(f), null, null, Mirror, Mirror.Solid); king.Carrying = held; }
            Cue = true;
            player.Combat.Protect(.3f);
            if (t > 2.5f) { t = 0; CombatSound.Play("glint", .5f); CombatFx.Glint(Ras.Hand + up * .2f, true); }
            yield return null;
        }
        Cue = false;
        king.Carrying = null;
        step = 0;
        yield return Film(1.7f, t =>
        {
            if (Once(ref step, 1, true)) { Face(o); player.Combat.Draw(false); player.Anim.Play("Slash3", .04f); Ras.Rate(1); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 2, t > .22f)) { CombatSound.Play("hit2", 1); CombatFx.Hit(Ras.Hand, f, true); CombatTime.Slow(.5f, .25f); player.View.Shake(.16f); Ras.Play("Hurt", .06f, .5f); }
            if (Once(ref step, 3, t > .9f)) { Ras.Idle(.2f); }
            Shoot(o + f * 2.2f + r * 2.4f + up * 1.5f, o + f * .8f + up * 1.25f, 44);
        }, 4);
        CombatTime.Slow(0, 1);
        // 鏡転をもう一度使えるまで、王は待つ
        Beat = "間";
        Ras.Stay(P);
        yield return Pause(1.6f);
    }

    /// <summary>王の前から離れた、床の残っている所</summary>
    Vector3 Clearing(Vector3 o, Vector3 f)
    {
        foreach (float far in new[] { 5f, 4.2f, 3.4f }) foreach (float turn in new[] { 0f, 30, -30, 60, -60, 90, -90 })
        {
            var at = o + Quaternion.Euler(0, turn, 0) * f * far;
            if (Inner(at) && Physics.Raycast(at + Vector3.up * .5f, Vector3.down, .8f, 1, QueryTriggerInteraction.Ignore)) { at.y = Map.Top5.y; return at; }
        }
        return Top(0, -1.5f);
    }

    // ---- 03-45 一拍 ----
    (Vector3 mine, Quaternion turn, Vector3 shade, Quaternion other, Vector3 his) stance;

    IEnumerator OneBeat()
    {
        Beat = "一騎打ち";
        chapter.Fell = Beam;
        king.Shape = RasetsuBoss.Form.Beat;
        yield return Duel(king, "onebeat", "place");   // 記録に残るのは、ここでの決着だけ
        will.enabled = true;

        // 風が一度抜け、片膝が落ちる
        Vector3 up = Vector3.up, o = Ras.transform.position, f = Flat(P - o).sqrMagnitude < .04f ? Ras.Forward : Flat(P - o).normalized, r = Vector3.Cross(up, f);
        player.CancelAction();
        Mirror.Clear(false);
        int step = 0;
        yield return Film(3.2f, t =>
        {
            if (Once(ref step, 1, true)) { player.Motor.Warp(o + f * 1.9f + up * .05f); Face(o); Ras.Play("Hurt", .1f, .04f); CombatSound.Play("evade", .5f); }
            if (t < 1.3f) CombatFx.Petals(o + up * 1.5f - r * 2, r, 2, 7);
            if (Once(ref step, 2, t > 1.5f)) { Ras.Play(PlayerAnimation.Sit, .35f); }
            if (Once(ref step, 3, t > 1.8f)) CombatSound.Play("land", 1);
            Shoot(o + f * 1.2f + r * (4 - t * .15f) + up * 1.5f, o + f * .9f + up * 1.05f, 46);
        }, 3);
        player.Combat.Sheathe(true);
        Ras.Stay(P);
        yield return Talk("c3_ask");
        // 足を揃え、顎を引く
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        yield return Film(2, t => { var eye = P + up * 1.36f; Shoot(eye + player.transform.forward * 1.9f + player.transform.right * .5f - up * (.7f - t * .35f), eye - up * (.75f - t * .33f), 38); }, 2);
        yield return Talk("c3_chin");
        // 王が動かなくなる。階下から、名を呼ぶ声が聞こえ始める
        Ras.Rate(0);
        Ras.Led = true;
        step = 0;
        yield return Film(3.6f, t =>
        {
            if (Once(ref step, 1, t > 1.9f) || Once(ref step, 2, t > 2.7f)) { CombatSound.Play("step_wood", .35f); CombatSound.Play("bell", .25f); }
            Shoot(o + f * 4.4f + r * (1.4f - t * .1f) + up * (1.7f + t * .12f), o + up * 1.1f, 46);
        }, 2);
        yield return Talk("c3_father");
        // アトリが戻り、頭にぶつかる
        atori.gameObject.SetActive(true);
        Vector3 from = P - player.transform.forward * 5 + up * 2.6f + player.transform.right * 2;
        atori.Perch(from, P);
        step = 0;
        yield return Film(1.7f, t =>
        {
            var hit = P + up * 1.62f;
            atori.Perch(Vector3.Lerp(from, hit, Mathf.Clamp01(t / .7f)), hit + player.transform.forward);
            if (Once(ref step, 1, t > .7f)) { CombatSound.Play("land", .6f); atori.Ring(1); player.Anim.Play("GuardHit", .05f); player.View.Shake(.06f); CombatFx.Petals(hit, up, 20, 3); }
            Shoot(P + player.transform.forward * 2.3f + player.transform.right * 1.1f + up * 1.5f, P + up * 1.35f, 42);
        }, 4);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        atori.Follow(true);
        yield return Talk("c3_boiling");
        Ras.Led = false;
        chapter.Fell = null;
    }

    /// <summary>戦いの中の、王の言葉と節目</summary>
    void King(string what)
    {
        switch (what)
        {
            case "so1": story.Note("c3_so1", 2); break;
            case "so2": story.Note("c3_so2", 3); Hint("other"); break;
            case "third": case "shoulder": case "place": case "first": case "strike": Hint(what); break;
            case "stance":
                if (Mirror.Latest && Mirror.Latest.Anchored) stance = (P, player.transform.rotation, Mirror.Latest.transform.position, Mirror.Latest.transform.rotation, king.transform.position);
                break;
            case "river": will.enabled = false; CombatSound.Play("river", .7f); Hint("second"); break;
            case "early": will.enabled = true; story.Forget("c3_early"); story.Note("c3_early", 2.4f); break;
            case "late": will.enabled = true; break;
            case "again": will.enabled = true; Side(Restance()); break;
        }
    }
    void Hint(string tip) { if (Tip != tip) { Tip = tip; TipFor = 10; } }

    /// <summary>しくじったら、四打目の直前の構えへ戻す</summary>
    IEnumerator Restance()
    {
        yield return Until(() => !chapter.Rescuing && !player.Combat.Health.Dead);
        yield return Pause(.5f);
        yield return Dark(() =>
        {
            player.CancelAction();
            chapter.Move(stance.mine, stance.turn.eulerAngles.y);
            player.Combat.Health.Heal(20);
            Mirror.Clear(true);
            Mirror.images[0].Appear(stance.shade, stance.other, null, null, Mirror, Mirror.Solid);
            king.actor.Place(stance.his, stance.mine);
            Flip.ResetCooldown();
            player.Combat.LockOn();
        }, .28f);
        king.Resume();
    }

    /// <summary>
    /// いま作ってある所の終わり。王を討った日の夕方の里を、自由に歩ける。
    /// 次の段階は、ここで目的を出し、Maku の Edge の前に続きの幕を足してつなぐ。
    /// </summary>
    IEnumerator Edge()
    {
        Aim("free", null);
        mio.Follow();
        while (true) yield return null;
    }
}
