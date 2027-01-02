using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第六幕 緋竹林の人形芝居: 右手のお稽古(03-19)、お客の注文(03-20)、幕が開く(03-21)、いちばん綺麗なところ(03-22)、夜番(03-23)
public partial class HyakkiStory
{
    bool Got(string n) => Save != null && Save.HasFlag(Flag + "got." + n);
    void Get(string n) => Save?.SetFlag(Flag + "got." + n);

    /// <summary>逆さにする、または戻す。足の裏が上、頭が元の場所に来る</summary>
    void Invert(PuppetActor a, bool on)
    {
        a.body.transform.localRotation = on ? Quaternion.Euler(0, 0, 179) : Quaternion.identity;
        a.body.transform.localPosition = on ? Vector3.up * 1.62f * a.tall : Vector3.zero;
        if (on) upended.Add(a); else upended.Remove(a);
    }
    readonly System.Collections.Generic.HashSet<Actor> upended = new System.Collections.Generic.HashSet<Actor>();

    IEnumerator Bamboo()
    {
        var boy = R("平吉");
        boy.Show(false);
        momiji.Follow();
        Aim("bamboo", Map.Bamboo);
        yield return Pause(1);
        momiji.Place(By(1.4f, .8f), P);
        yield return Talk("c3_yokan");
        // 羊羹を包む。紅葉が二度、結び損ねる
        momiji.Play(PlayerAnimation.Reach, .2f);
        yield return Pause(.8f);
        boy.Place(G(Map.Bamboo + new Vector3(6, 0, 3)), P);
        yield return Talk("c3_yokan2");   // 平吉は、二度とも同じ声、同じ手振り
        momiji.Follow();
        Aim("bamboo", boy.transform.position);
        Side(Waving(boy));
        yield return Reach(boy.transform.position, 7);
        Beat = "平吉";
        boy.Stay(P);
        // 糸に操られて打ちかかる針を、紅葉が石突で受け、平吉ごと持ち上げる
        int step = 0;
        momiji.Armed = true;
        momiji.Place(boy.transform.position + Flat(P - boy.transform.position).normalized * 1.5f, boy.transform.position);
        yield return Film(2, t =>
        {
            if (Once(ref step, 1, t > .2f)) { boy.Play("Slash3", .05f); CombatSound.Play("swing", .7f); }
            if (Once(ref step, 2, t > .5f)) { momiji.Play("Parry1", .05f); CombatSound.Play("parry", .8f); CombatFx.Sparks(momiji.Hand + Vector3.up * .2f, Vector3.up, 16, .8f); }
            if (Once(ref step, 3, t > 1.1f)) { boy.Play("Hurt", .1f, .03f); boy.Grounded = false; }
            if (t > 1.1f) boy.transform.position += Vector3.up * Time.deltaTime * .5f;
            var m = momiji.transform.position;
            Shoot(m + Vector3.Cross(Vector3.up, momiji.Forward) * 3.2f + Vector3.up * 1.4f, m + momiji.Forward * .7f + Vector3.up * 1.2f, 46);
        }, 4);
        yield return Talk("c3_thumb");
        // 右の親指の糸を斬る。手が揺れているあいだも、糸のそばを斬ればよい
        var thread = T("親指の糸");
        thread.gameObject.SetActive(true);
        Side(Tether(thread, boy, "親指"));
        Beat = "親指";
        yield return Slash("thumb", thread.GetChild(0), 1.25f, 0, "thumb");
        Beat = "戻った";
        thread.gameObject.SetActive(false);
        boy.Grounded = true;
        boy.Idle();
        CombatSound.Play("land", .7f);
        momiji.Armed = false;
        momiji.Idle();
        momiji.Stay(boy.transform.position);
        yield return Talk("c3_ouch");
        // 見上げると、赤い糸が空を埋めている
        Show("空の糸");
        T("空の糸").position = P;
        yield return Film(2.8f, t => Shoot(P + Vector3.up * 1.2f - player.transform.forward * .4f, P + Vector3.up * 6 + player.transform.forward * (.6f + t * .3f), 62), 4);
    }
    IEnumerator Waving(PuppetActor a) { while (Now == Maku.Bamboo && Beat == "") { a.Play(PlayerAnimation.Wave, .15f); yield return Pause(1.9f); } }
    /// <summary>手から空へ張った糸を、手に合わせて動かす</summary>
    IEnumerator Tether(Transform thread, PuppetActor who, string beat)
    {
        while (thread.gameObject.activeSelf)
        {
            thread.position = who.Hand + new Vector3(Mathf.Sin(Time.time * 2) * .12f, .12f, 0);
            yield return null;
        }
    }

    IEnumerator Wagon()
    {
        var wagon = T("荷車");
        yield return Talk("c3_wagon");
        R("平吉").Play(PlayerAnimation.Wave, .2f);
        momiji.Follow();
        var pit = T("窪み").position;
        Aim("pit", pit, "pit");
        yield return Reach(pit, 7);
        momiji.Place(By(1.4f, 1), P);
        yield return Talk("c3_hollow");
        Place("窪み", pit);
        yield return Use("窪み");
        Beat = "窪み";
        // 車が来る。下から、せーので竹を倒す
        var goal3 = homes["荷車"];
        var way = goal3.rotation * Vector3.forward;
        var start = goal3.position - way * 11;
        bandits[0].Place(start + way * 2.4f, pit);
        bandits[0].Walk(goal3.position + way * 2.2f, null, 1.2f);
        player.Controls.Rooted = true;
        Face(goal3.position);
        momiji.Place(By(.3f, 1.2f), goal3.position);
        Side(Roll(wagon, start, goal3.position, 8));
        Aim("heave", null, "heave");
        yield return Pause(1.4f);
        yield return Hold("heave", () => P + player.transform.forward * .8f + Vector3.up * 1.1f, 1.5f);
        yield return Talk("c3_heave");
        player.Controls.Rooted = false;
        var fallen = T("倒れ竹");
        int step = 0;
        Beat = "止めた";
        yield return Film(2.3f, t =>
        {
            fallen.gameObject.SetActive(true);
            fallen.rotation = homes["倒れ竹"].rotation * Quaternion.Euler(0, 0, Mathf.Lerp(78, 0, Mathf.Clamp01(t / .9f) * Mathf.Clamp01(t / .9f)));
            if (Once(ref step, 1, t > .9f)) { CombatSound.Play("garden_wood", 1); player.View.Shake(.2f); wagon.SetPositionAndRotation(goal3.position, goal3.rotation); CombatFx.Petals(fallen.position + Vector3.up, Vector3.up, 60, 4); }
            Shoot(goal3.position + way * 7.5f + Vector3.Cross(Vector3.up, way) * 2.6f + Vector3.up * 2.1f, goal3.position + way * 2 + Vector3.up * 1.2f, 50);
        }, 4);
        bandits[0].Place(G(goal3.position + way * 2.4f + Vector3.Cross(Vector3.up, way) * 1.2f), P);
        yield return Talk("c3_excuse");
        bandits[0].Show(false);
        // 鍵番と伏兵を退けながら、五人の糸を切る。切った分は、倒れてもそのまま
        Together(momiji);
        horde.Call(16, 6, 1, goal3.position + way * 9, goal3.position - way * 9);
        yield return Pause(.6f);
        yield return Talk("c3_order");
        var threads = T("隊士の糸");
        threads.gameObject.SetActive(true);
        for (int i = 0; i < 5; i++) threads.GetChild(i).gameObject.SetActive(!Got("troop" + i));
        int freed = 0;
        for (int i = 0; i < 5; i++)
        {
            var thread = threads.GetChild(i);
            var who = Troops[i];
            thread.position = who.Hand + Vector3.up * .25f;
            if (!Got("troop" + i))
            {
                Beat = "糸" + (i + 1);
                who.Play("Guard", .1f, .1f);
                yield return Slash("threads", thread, 1.2f, 0, i == 0 ? "threads" : null);
                Get("troop" + i);
                thread.gameObject.SetActive(false);
            }
            who.Idle();
            who.Play(PlayerAnimation.Wave, .2f);
            if (++freed == 1) story.Note("c3_ear", 2); else if (freed == 2) story.Note("c3_nose", 2);
        }
        Beat = "鍵番";
        Aim("keeper", goal3.position);
        yield return Until(() => horde.Done);
        horde.Settle();
        player.Combat.Mirror.LeaveCombat();
        player.Combat.Sheathe(true);
        // 鍵は、アトリが運んでくる
        var door = T("車の戸").position;
        atori.Ring(.6f);
        Aim("wagon", door);
        Place("車の戸", G(goal3.position - way * 2.2f));
        yield return Use("車の戸");
        CombatSound.Play("garden_door", .9f);
        T("車の戸").gameObject.SetActive(false);
        Muster();
        // 緋色の幕が、上から落ちてくる
        Show("緋の幕", "舞台");
        yield return Talk("c3_rear");
        var cloth = T("緋の幕");
        yield return Film(1.8f, t => { cloth.position = homes["緋の幕"].position + Vector3.up * (1 - Mathf.Clamp01(t / .8f)) * 7; Shoot(P - player.transform.forward * 2 + Vector3.up * 1.4f, cloth.position + Vector3.up * 2, 54); }, 4);
    }
    /// <summary>
    /// 解放のあとの会話の立ち位置。つぐみがどこで戸を開けても、車の後ろの空いた道に集める。
    /// つぐみを基準に並べると、車の中や柱の陰に人とカメラが入ってしまう。テストからも呼ぶ
    /// </summary>
    public void Muster()
    {
        var cart = homes["荷車"];
        Vector3 way = Flat(cart.rotation * Vector3.forward).normalized, right = Vector3.Cross(Vector3.up, way);
        Vector3 At(float behind, float aside) => G(cart.position - way * behind + right * aside);
        var me = At(6.2f, -.9f);
        player.CancelAction();
        player.Motor.Warp(me + Vector3.up * .05f);
        Troops[0].Place(At(3.4f, -.3f), me);
        player.transform.rotation = Quaternion.LookRotation(Flat(Troops[0].transform.position - me));
        player.View.Snap();
        momiji.Place(At(5.9f, 1.0f), Troops[0].transform.position);
        Troops[1].Place(At(3.0f, -1.9f), me);
        R("笛の老人").Place(At(3.1f, 1.5f), me);
        Troops[3].Place(At(4.0f, 2.7f), me);      // 車を囲んでいた残りも、顔とカメラの間に残さない
        Troops[4].Place(At(1.6f, -2.6f), me);
    }
    IEnumerator Roll(Transform t, Vector3 from, Vector3 to, float s)
    {
        for (float k = 0; k < 1 && Beat == "窪み"; k += Time.deltaTime / s) { t.position = G(Vector3.Lerp(from, to, k)); if (Mathf.Repeat(k * s, 1.1f) < Time.deltaTime) CombatSound.Play("step_wood", .3f); yield return null; }
        t.position = G(to);
    }

    // ---- 舞台 ----
    Vector3 Rope3 => Map.Theater + new Vector3(0, 6.2f, .5f);
    float swing3;
    bool hanging;

    IEnumerator Stage()
    {
        var doll = R("絡繰蜘蛛");
        var old = R("笛の老人");
        yield return Along("stage", 7, Map.Theater + new Vector3(0, 0, -2));
        Beat = "幕";
        doll.Place(G(Map.Theater + new Vector3(0, 0, 4.2f)), P);
        momiji.Place(By(.6f, 1.5f), doll.transform.position);
        old.Place(By(1.4f, -2.2f), P);
        yield return Talk("c3_stage");
        // 黒漆の脚。紅葉が楽師たちを逃がし、二人が糸に吊られる
        int step = 0;
        old.Walk(G(Map.Theater + new Vector3(-8, 0, -6)), null, 4);
        var front = Front(doll, 4.4f);
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, t > .3f)) { doll.Play("Slash4", .1f); CombatSound.Play("swing2", .9f); CombatFx.Claw(P + Vector3.up * 2 + player.transform.right, P + Vector3.up * .4f - player.transform.right); }
            if (Once(ref step, 2, t > .9f)) { player.Anim.Play("Hurt", .05f); momiji.Play("Hurt", .05f); CombatSound.Play("guard", .9f); player.View.Shake(.14f); }
            Shoot(doll.Eye + front * 4.4f + Vector3.up * .5f, doll.Eye - Vector3.up * .3f, 46);
        }, 4);
        yield return Dark(() => { swing3 = 0; hanging = true; Side(Hanging()); }, .3f);
        Beat = "逆さ";
        yield return Talk("c3_upside");
        // 揺れを大きくして、振れきった所で糸巻きを断つ
        Aim("swing", null, "swing", 99);
        Playing = true;
        float wide = 0;
        var reel = T("糸巻き");
        reel.gameObject.SetActive(true);
        AskKey = Key("reel");
        for (int cut = 0; cut < 2;)
        {
            wide = Mathf.Min(1, wide + Time.deltaTime * .28f);
            float phase = Time.time * 2.1f;
            swing3 = Mathf.Sin(phase) * wide * 44;
            Cue = wide > .8f && Mathf.Sin(phase) > .86f;
            hud.PromptKey = AskKey;
            hud.PromptAt = reel.position;
            hud.PromptFill = Cue ? 1 : 0;
            if (player.Controls.Touched)
            {
                player.Anim.Play("Slash3", .03f);
                if (Cue) { cut++; wide = .5f; CombatSound.Play("crack", 1); CombatFx.Hit(reel.position, Vector3.up, true); player.View.Shake(.1f); } else CombatSound.Play("swing", .6f);
            }
            var (at, look, fov) = Shots("逆さ", 0).Value;
            player.View.Stage(at, look, fov + 8, 99);
            player.Combat.Protect(.6f);
            yield return null;
        }
        Cue = false;
        hud.PromptAt = null;
        hud.PromptFill = 0;
        reel.gameObject.SetActive(false);
        // 二人とも落ち、枝の束をたどって降りる
        yield return Dark(() => { Down3(); Put(Map.Theater + new Vector3(-1, 0, -3.5f), Map.Theater); momiji.Place(By(.2f, 1.5f), Map.Theater); }, .25f);
        Playing = false;
        CombatSound.Play("land", 1);
        old.Place(G(Map.Theater + new Vector3(-5, 0, -2.5f)), P);
        yield return Talk("c3_notes");
        // 笛、鼓、鉦。鉦の鳴る拍に合わせて、大糸車を斬る。逃しても、次の小節がある
        Beat = "囃子";
        var wheel = T("大糸車");
        old.Play(PlayerAnimation.Reach, .2f);
        foreach (var q in wheel.GetComponentsInChildren<Part>()) Destroy(q.gameObject);   // やり直しの前に付けた分
        knot3 = 0;
        hits3 = 0;
        var part = Part.On(wheel, 1.7f, _ => { if (!Cue) { CombatSound.Play("guard", .5f); CombatFx.Sparks(wheel.position, Vector3.up, 10, .7f); return true; } if (hits3 == knot3) return true; hits3 = knot3; Slashed3(); return true; });
        Aim("wheel", wheel.position, "wheel", 99);
        int cuts3 = 0;
        Slashed3 = () => { cuts3++; CombatSound.Play("crack", 1); CombatFx.Hit(wheel.position, Vector3.up, true); CombatFx.Petals(wheel.position, Vector3.up, 30, 4); player.View.Shake(.1f); };
        const float Beat3 = .55f;
        float clock = 0;
        int last3 = -1;
        while (cuts3 < 3)
        {
            clock += Time.deltaTime;
            int b = (int)(clock / Beat3) % 4;
            if (b != last3)
            {
                last3 = b;
                if (b == 0) knot3++;
                CombatSound.Play(b == 3 ? "bell" : b == 1 ? "step_wood" : "petal_drop", b == 3 ? .8f : .5f);
                if (b == 3) CombatFx.Glint(wheel.position + Vector3.up * 1.6f, false);
            }
            float into = clock / Beat3 % 4;
            Cue = into > 2.8f && into < 4 || into < .35f && knot3 > 1;
            wheel.Rotate(0, 0, (Cue ? 20 : 150) * Time.deltaTime, Space.Self);
            yield return null;
        }
        Cue = false;
        Destroy(part.gameObject);
        player.Combat.Sheathe(false);
        // 黒地の袖が裂ける。笛が止まる
        step = 0;
        old.Idle();
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, t > .5f)) { CombatSound.Play("break", .9f); doll.Play("Hurt", .05f, .2f); Show("落ちた袖"); CombatFx.Petals(doll.Eye - Vector3.up * .3f, Vector3.up, 40, 3); }
            Shoot(doll.Eye + doll.Forward * (3 - t * .15f) + Vector3.Cross(Vector3.up, doll.Forward) * .9f, doll.Eye - Vector3.up * .5f, 42);
        }, 4);
    }
    int knot3, hits3;
    System.Action Slashed3;

    IEnumerator Hanging()
    {
        momiji.Grounded = false;
        Invert(momiji, true);
        player.Anim.Play("Hurt", .1f);
        while (hanging)
        {
            var q = Quaternion.AngleAxis(swing3, Vector3.forward);
            var foot = Rope3 + q * Vector3.down * 1.6f;
            player.Motor.Path = foot;
            player.transform.SetPositionAndRotation(foot, q * Quaternion.Euler(0, 180, 180));
            momiji.transform.SetPositionAndRotation(Rope3 + new Vector3(-1.5f, -1.6f - 1.62f * momiji.tall, .2f), Quaternion.Euler(0, 180 + Mathf.Sin(Time.time) * 12, 0));
            yield return null;
        }
    }
    /// <summary>吊られた姿を戻す。途中で止めたときにも呼ぶ</summary>
    void Down3()
    {
        if (!hanging) return;
        hanging = false;
        player.Motor.Path = null;
        player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, 0);
        player.Anim.Play(PlayerAnimation.Locomotion, .1f);
        Invert(momiji, false);
        momiji.Grounded = true;
    }

    IEnumerator Spider()
    {
        var doll = R("絡繰蜘蛛");
        doll.Armed = false;
        var sleeve = T("落ちた袖");
        sleeve.gameObject.SetActive(true);
        Aim("sleeve", sleeve.position);
        yield return Reach(sleeve.position, 2.6f);
        Beat = "袖";
        yield return Talk("c3_sleeve");
        // 袖の中で、歯車が回る。見世物の箱へ
        yield return Film(1.6f, t => { var (at, look, fov) = Shots("袖", t).Value; Shoot(at, look, fov); CombatSoundTick(t, .4f, "step_wood"); });
        var ruler = R("羅刹");
        yield return Dark(() => { Show("回想", "箱"); Lid(0); ruler.Place(Map.Memory + new Vector3(0, 0, 1.9f), Map.Memory); ruler.Armed = false; ruler.Show(false); chapter.Indoor = 1; }, .5f);
        yield return Talk("c3_box");
        int step = 0;
        yield return Film(2.4f, t =>
        {   // 拍子木は一度だけ。二度目の代わりに、蓋が外れる
            if (Once(ref step, 1, t > .3f)) CombatSound.Play("step_wood", 1);
            if (Once(ref step, 2, t > 1.3f)) { CombatSound.Play("garden_wood", .8f); ruler.Show(true); ruler.Stay(Map.Memory); }
            Lid(Mathf.Clamp01((t - 1.3f) / .5f));
            var (at, look, fov) = Shots("箱", t).Value;
            Shoot(at, look, fov);
        });
        yield return Talk("c3_box2");
        yield return Dark(() => { Hide("回想", "箱"); ruler.Show(false); chapter.Indoor = 0; doll.Place(G(sleeve.position + new Vector3(1.4f, 0, 2)), P); momiji.Place(By(.3f, 1.7f), doll.transform.position); }, .5f);
        yield return Talk("c3_true");
        // 紅い石と大鎌。生まれ持った姿を、みずから見せる
        step = 0;
        var front = Front(doll, 3.6f);
        yield return Film(2.6f, t =>
        {
            if (Once(ref step, 1, t > .5f)) { doll.Armed = true; doll.Play("Slash4", .2f, .5f); CombatSound.Play("crack", .8f); spider.gem.gameObject.SetActive(true); CombatFx.Flash(doll.Eye, 2); }
            Shoot(doll.Eye + front * 3.6f - Vector3.up * .5f, doll.Eye - Vector3.up * .2f, 46);
        }, 4);
        yield return Duel(spider, "spider", "spider");
        yield return Talk("c3_look");
        // 城へ伸びる手。最後の金の輪が倒れるまで、音はない
        var ring = T("金の輪");
        ring.gameObject.SetActive(true);
        var rest = G(doll.transform.position + doll.Forward * .9f) + Vector3.up * .12f;
        step = 0;
        doll.Play(PlayerAnimation.Reach, .4f, .5f);
        yield return Film(3.6f, t =>
        {
            ring.SetPositionAndRotation(rest + doll.Forward * Mathf.Min(t, 2.4f) * .3f, Quaternion.LookRotation(Vector3.Cross(Vector3.up, doll.Forward)) * Quaternion.Euler(t > 2.4f ? Mathf.Min(1, (t - 2.4f) * 2) * 86 : 0, 0, t * 200));
            if (Once(ref step, 1, t > 2.9f)) CombatSound.Play("bell", .35f);
            Shoot(rest + new Vector3(1.1f, .5f, -1.5f), rest + doll.Forward * .5f, 36);
        });
        ring.gameObject.SetActive(false);
        doll.Show(false);
    }
    void Lid(float open) => T("箱の蓋").localRotation = Quaternion.Euler(-105 * open, 0, 0);
    void CombatSoundTick(float t, float every, string n) { if (Mathf.Repeat(t, every) < Time.deltaTime) CombatSound.Play(n, .3f); }

    IEnumerator Watch()
    {
        var boy = R("平吉");
        boy.Place(By(1.7f, -.6f), P);
        momiji.Place(By(1.6f, .9f), P);
        yield return Talk("c3_sweet");
        // 平吉の見張りを代わる
        var ladder = T("梯子").position;
        Aim("watch", ladder);
        Place("梯子", ladder);
        yield return Use("梯子");
        var top = T("櫓の上").position;
        yield return Dark(() =>
        {
            chapter.Night = 1;
            Put(top + new Vector3(-.5f, 0, .3f), top + new Vector3(-.5f, 0, 9));
            momiji.Place(top + new Vector3(.55f, 0, .3f), top + new Vector3(.55f, 0, 9));
            momiji.Play(PlayerAnimation.Sit, 0);
            Sit(true);
            boy.Show(false);
            atori.Perch(top + new Vector3(-1.1f, .05f, .8f), P);
        }, .6f);
        Beat = "夜番";
        yield return Film(2.6f, t => { var (at, look, fov) = Shots("門の上", t).Value; Shoot(at, look, fov); });
        yield return Talk("c3_crush");
        karasu.Place(top + new Vector3(.9f, 0, -1.2f), momiji.transform.position);
        yield return Talk("c3_shift");
        // 跳ね起きた膝が顎に当たり、烏丸がはしごを三段落ちる
        int step = 0;
        var at3 = karasu.transform.position;
        karasu.Grounded = false;
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, true)) { momiji.Play("Jump", .05f); CombatSound.Play("hit2", .9f); player.View.Shake(.08f); karasu.Play("Hurt", .05f); }
            for (int i = 0; i < 3; i++) if (Once(ref step, 2 + i, t > .5f + i * .3f)) CombatSound.Play("step_wood", 1);
            karasu.transform.position = at3 + Vector3.down * Mathf.Clamp01((t - .4f) / .9f) * 1.3f;
            Shoot(top + new Vector3(3.2f, 1.9f, -2.6f), top + new Vector3(.4f, .7f, -.7f), 46);
        });
        karasu.Show(false);
        karasu.Grounded = true;
        momiji.Play(PlayerAnimation.Sit, .2f);
        momiji.Stay(P);
        yield return Talk("c3_hmm");
        // 階段の下で、冷やした手拭いに、烏丸の手が重なる
        momiji.Place(G(ladder + new Vector3(.5f, 0, .5f)), ladder);
        karasu.Place(G(ladder + new Vector3(-.6f, 0, .6f)), momiji.transform.position);
        momiji.Play(PlayerAnimation.Reach, .1f);
        karasu.Play(PlayerAnimation.Reach, .1f);
        yield return Film(2.8f, t => Shoot(momiji.Eye + new Vector3(-.4f, .1f, 2.3f - t * .1f), (momiji.Eye + karasu.Eye) / 2 - Vector3.up * .15f, 38));
        karasu.Idle();
        momiji.Idle();
        Sit(false);
    }
}
