using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第九幕: 二度目の立ち合い(03-32)、ひとつだけ(03-33)、つぐみ役(03-34)、明日の献立と前夜(03-35)
public partial class HyakkiStory
{
    /// <summary>決まった構図で撮る</summary>
    void Fix(string shot, float t) { var (at, look, fov) = Shots(shot, t).Value; Shoot(at, look, fov); }
    FlipAction Flip => player.GetComponent<FlipAction>();

    // ---- 03-32 二度目の白 ----
    IEnumerator Rematch()
    {
        Vector3 field = G(Map.Field), up = Vector3.up;
        white.Show(false);
        white.Led = true;
        Aim("rematch", field);
        yield return Reach(field, 7);
        yield return Talk("c3_gateback");
        // 逃げ道を見回す。畑へ視線を戻すと、白い袖
        var at = G(P + Flat(field - P).normalized * 7.5f);
        karasu.Walk(G(Map.Gate + new Vector3(-6, 0, 3)), null, 5);
        int step = 0;
        yield return Film(3, t =>
        {
            float k = Mathf.SmoothStep(0, 1, t / 1.3f) * (1 - Mathf.SmoothStep(0, 1, (t - 1.5f) / .7f));
            var d = Quaternion.Euler(0, k * 130, 0) * Flat(at - P).normalized;
            if (Once(ref step, 1, t > 1.2f)) { white.Place(at, P); white.Armed = false; }
            Shoot(P + up * 1.45f + d * .75f, P + d * 9 + up * 1.2f, 46);   // つぐみの目の高さから。髪の外へ出す
        }, 2);
        yield return Talk("c3_again");
        karasu.Show(false);
        white.Armed = true;
        sangoku.Armed = false;

        // 山獄が割り込み、角を支点に蹴り返される
        var d0 = Flat(P - white.transform.position).normalized;
        var side = Vector3.Cross(up, d0);
        sangoku.Place(G(white.transform.position + d0 * 1.9f + side * .6f), white.transform.position);
        step = 0;
        yield return Film(1.5f, t =>
        {
            if (Once(ref step, 1, t > .15f)) { sangoku.Play("Slash5", .08f); CombatSound.Play("swing2", 1); }
            if (Once(ref step, 2, t > .7f)) { white.Play("Parry1", .05f); CombatSound.Play("guard", 1); player.View.Shake(.12f); }
            Shoot(sangoku.transform.position + side * 4.4f + up * 1.6f, white.transform.position + d0 * .8f + up * 1.2f, 44);
        }, 4);
        yield return Talk("c3_horn");
        step = 0;
        white.Grounded = false;
        var from = white.transform.position;
        var over = G(sangoku.transform.position + d0 * 1.5f);
        yield return Film(1.5f, t =>
        {
            float k = Mathf.Clamp01((t - .15f) / .65f);
            if (Once(ref step, 1, true)) { white.Play("Jump", .05f); CombatSound.Play("leap", .9f); }
            white.transform.position = Vector3.Lerp(from, over, k) + up * Mathf.Sin(k * Mathf.PI) * 2.3f;
            if (Once(ref step, 2, t > .5f)) { sangoku.Play("Hurt", .05f, .5f); CombatSound.Play("hit2", 1); player.View.Shake(.16f); CombatFx.Hit(sangoku.Eye, d0, true); }
            if (k >= 1 && Once(ref step, 3, true)) { white.Grounded = true; white.Stay(sangoku.transform.position); white.Idle(.1f); CombatSound.Play("land", .6f); }
            Shoot(sangoku.transform.position + side * 4.8f + up * 1.9f, sangoku.transform.position + up * 1.7f, 48);
        }, 4);
        white.Grounded = true;
        yield return Talk("c3_belly");

        // 追撃を、二人の間で斬り返す
        for (int n = 0; ; n++)
        {
            Beat = "追撃";
            white.Place(G(sangoku.transform.position + d0 * 2.4f), sangoku.transform.position);
            white.Armed = true;
            white.Play("Slash3", .1f, .05f);
            if (Far(P, sangoku.transform.position) < 2.4f) Put(G(sangoku.transform.position + d0 * 4.6f + side * 1.5f), sangoku.transform.position);
            var mark = T("追撃の刃");
            mark.gameObject.SetActive(true);
            mark.position = (white.transform.position + sangoku.transform.position) / 2 + up * 1.15f;
            yield return Slash("cover", mark, 1.1f, 4.2f, n == 0 ? "cover" : null);
            mark.gameObject.SetActive(false);
            white.Rate(1.3f);
            CombatSound.Play("swing2", 1);
            if (sliced) { CombatSound.Play("parry", 1); CombatFx.Sparks(mark.position, up, 40, 1.4f); player.View.Shake(.14f); yield return Pause(.5f); break; }
            sangoku.Play("Hurt", .05f, .4f);
            CombatSound.Play("hit", .9f);
            player.View.Shake(.12f);
            yield return Pause(1.1f);
        }
        white.Idle();
        mio.Armed = true;
        mio.Place(G(P - Flat(white.transform.position - P).normalized * 1.3f + side * 1.3f), P);
        yield return Talk("c3_pass");

        // 三人がかりでも、届かない
        Beat = "立ち合い";
        mio.Walk(G(P + side * 3.4f), white.transform.position, 4);
        player.Combat.Health.Restore();
        player.Combat.PrepareFight();
        firstWinds ??= executioner.winds;
        executioner.winds = new[] { .75f, .65f, .55f };
        executioner.limit = 20;
        Aim("guard", null);
        executioner.On(true);
        player.Combat.Foe = executioner;
        player.Combat.LockOn();
        yield return Until(() => executioner.Done);
        executioner.On(false);
        player.Combat.Health.floor = 0;
        CombatTime.Clear();
        white.Idle();

        // 影を、白い袖の後ろに残して、澪のそばへ戻る。澪は、着けば必ず間合いの外になる所で待つ
        Beat = "影";
        var guard = white.transform.position;
        var apart = Flat(mio.transform.position - guard);
        if (apart.magnitude < .5f) apart = side;
        var post = G(guard + apart.normalized * Mathf.Max(5.2f, apart.magnitude));
        mio.Walk(post, guard, 4);
        white.Stay(post);
        var behind = G(guard - apart.normalized * 2.6f);
        do
        {
            Aim("anchorSleeve", behind, "sleeve", 14);
            yield return Until(() => Left(behind, 2.4f));
            Aim("ready", post);
            yield return Until(() => Far(P, guard) > 3.4f || !Left(guard, 6));
        } while (!Left(guard, 6));   // 影が散ったら、置き直す
        white.Stay(P);

        // 晒が帆になり、三本の指が、一本ずつ閉じる
        var sail = T("晒の帆");
        sail.gameObject.SetActive(true);
        sail.position = mio.transform.position + Flat(guard - mio.transform.position).normalized * .9f;
        sail.rotation = Quaternion.LookRotation(Flat(guard - mio.transform.position));
        keep = null;
        Remember();
        yield return Film(1.6f, t => { sail.localScale = new Vector3(Mathf.Lerp(.1f, 1, t * 1.6f), 1, 1); if (Once(ref step, 9, true)) CombatSound.Play("evade", 1); Shoot(mio.transform.position - Flat(guard - mio.transform.position).normalized * 3.4f + side * 1.5f + up * 1.9f, guard + up * 1.3f, 50); }, 4);
        Beat = "指";
        Aim("flipSleeve", null, "sleeve", 8);
        var hand = T("三本の指");
        hand.gameObject.SetActive(true);
        foreach (Transform f in hand) f.localRotation = Quaternion.identity;
        int before = Flip.Uses;
        bool good = false;
        for (float t = 0; t < 4.2f; t += Time.deltaTime)
        {
            var cam = player.View.cam.transform;
            hand.SetPositionAndRotation(cam.position + cam.forward * 1.5f - cam.right * .52f + cam.up * .22f, cam.rotation);
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Clamp01((t - .7f * (i + 1)) / .18f);
                hand.GetChild(i).localRotation = Quaternion.Euler(-96 * k, 0, 0);
                if (Once(ref step, 10 + i, t > .7f * (i + 1))) CombatSound.Play("guard", .35f + .15f * i);
            }
            Cue = t > 2.2f && t < 3.7f;
            if (Flip.Uses != before) { good = Cue; break; }
            yield return null;
        }
        Cue = false;
        hand.gameObject.SetActive(false);
        sail.gameObject.SetActive(false);
        Save?.SetFlag(Flag + (good ? "sleeve.reached" : "sleeve.caught"));
        Beat = good ? "届いた" : "掛かった";

        // 袖が裂けて、左の柄に手が届く。遅ければ、袖は山獄の角に掛かって裂ける。どちらも、三人まとめて敗れる
        player.CancelAction();
        if (good) { player.Motor.Warp(G(guard - white.Forward * .9f) + up * .05f); Face(guard); }
        else { sangoku.Place(G(guard + white.Forward * 1.5f + side * .3f), guard); player.Motor.Warp(G(guard + white.Forward * 2.9f - side) + up * .05f); Face(guard); }
        step = 0;
        var torn = T("裂けた袖");
        yield return Film(2.2f, t =>
        {
            if (Once(ref step, 1, t > .1f)) { if (good) player.Anim.Play(PlayerAnimation.Reach, .06f); else sangoku.Play("Slash4", .08f); white.Play("Parry1", .08f); }
            if (Once(ref step, 2, t > .55f)) { CombatSound.Play("evade", 1); CombatSound.Play("crack", .6f); torn.gameObject.SetActive(true); CombatFx.Petals(guard + up * 1.2f, up, 24, 3); }
            torn.position = guard + (good ? -white.Forward * .55f : white.Forward * 1.1f) + side * .35f + up * Mathf.Max(.05f, 1.25f - Mathf.Max(0, t - 1.1f) * 1.4f);
            var look = good ? guard + up * .95f - white.Forward * .3f : sangoku.Eye;
            Shoot(look + side * 3.1f + up * .45f + (good ? -white.Forward : white.Forward) * 1.0f, look, 38);
        }, good ? 1 : 4);
        step = 0;
        player.Combat.Sheathe(false);
        keep = null;
        Mirror.Clear(true);
        mio.Place(G(guard + white.Forward * 1.6f - side * 1.3f), guard);
        sangoku.Place(G(guard + white.Forward * 1.9f + side * 1.4f), guard);
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, t > .15f)) { white.Play("Slash4", .05f); CombatSound.Play("swing2", 1); Trails.Slash(guard + up * 1.05f, Quaternion.LookRotation(white.Forward), 2.3f, 1, 4, -178, 178, .2f); }
            if (Once(ref step, 2, t > .4f)) { CombatSound.Play("hit2", 1); player.View.Shake(.2f); mio.Armed = false; mio.Play("Down", .08f); sangoku.Play("Down", .08f); player.Anim.Play("Hurt", .05f); CombatTime.Slow(.4f, .4f); }
            if (Once(ref step, 3, t > .9f)) { player.Anim.Play(PlayerAnimation.Lie, .35f); CombatSound.Play("land", 1); }
            Shoot(guard + white.Forward * 6.2f + up * 3.3f, guard + white.Forward * .6f + up * .6f, 46);   // 山獄の背に隠れない高さから、四人を入れる
        }, 2);
        white.Stay(mio.transform.position);
        white.Idle();
        mio.Play(PlayerAnimation.Lie, .2f);
        yield return Talk("c3_sarashi");
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
    }

    // ---- 03-33 ひとつだけ ----
    IEnumerator Mud()
    {
        white.Led = true;
        white.Gaze = P + Vector3.up;
        // 鞘を拾い、柄をこちらへ向けて返す
        white.Play(PlayerAnimation.Reach, .2f);
        yield return Film(1.5f, t => Shoot(white.Hand + white.Forward * .9f + Vector3.Cross(Vector3.up, white.Forward) * .5f + Vector3.up * .15f, white.Hand, 38));
        white.Idle();
        yield return Talk("c3_thumb2");
        // 鞘の欠けと、そこを避ける左の親指
        yield return Film(2.4f, t => { var (at, look, fov) = Fixed("鞘", t); Shoot(at, look, fov - t * 1.5f); }, 1);
        yield return Talk("c3_mudball");
        // 白い袖を結び、西の川へ顔を向ける
        Vector3 west = white.transform.position + new Vector3(-20, 0, -4);
        int step = 0;
        yield return Film(2.4f, t =>
        {
            if (Once(ref step, 1, true)) { white.Play("Parry1", .2f, .35f); CombatSound.Play("evade", .35f); }
            if (Once(ref step, 2, t > 1.1f)) { white.Idle(.3f); white.Stay(west); white.Gaze = west + Vector3.up; }
            Shoot(white.Eye + white.Forward * 1.5f + Vector3.Cross(Vector3.up, white.Forward) * .8f - Vector3.up * .2f, white.Eye - Vector3.up * .18f, 38);
        });
        yield return Talk("c3_where");
        white.Gaze = null;
        white.Armed = false;
        white.Walk(G(white.transform.position + new Vector3(-9, 0, -14)), null, 2.3f);
        yield return Film(2.8f, t => Shoot(P + Vector3.up * 1.7f - Flat(white.transform.position - P).normalized * 1.6f + player.transform.right * .7f, white.transform.position + Vector3.up * 1.1f, 44), 2);
        white.Show(false);
        white.Led = false;
        Face(sangoku.transform.position);
        yield return Talk("c3_strong");
        // 三人で考え込む。答えの前に、鳥が首を傾げる
        atori.Perch(G((P + sangoku.transform.position) / 2 + player.transform.right * .8f), P);
        mio.Gaze = sangoku.Gaze = atori.Eye;
        yield return Film(2.6f, t =>
        {
            if (t > 1.1f) atori.transform.rotation = Quaternion.LookRotation(Flat(P - atori.transform.position)) * Quaternion.Euler(0, 0, 24 * Mathf.Clamp01((t - 1.1f) * 4));
            if (t > 1.1f) Shoot(atori.Eye + Flat(P - atori.transform.position).normalized * 1.1f + Vector3.up * .1f, atori.Eye, 34);
            else Shoot((P + sangoku.transform.position) / 2 + new Vector3(2.6f, 1.6f, -3.4f), (P + sangoku.transform.position) / 2 + Vector3.up * .8f, 46);
        });
        atori.Follow();
        yield return Talk("c3_muscle");
        // 折れた杭を、素手で打ち直していく
        var post = T("折れた杭");
        sangoku.Idle(0);
        sangoku.Place(G(post.position + Flat(P - post.position).normalized * 1.25f), post.position);
        step = 0;
        var fell = post.rotation;
        yield return Film(2.6f, t =>
        {
            if (Once(ref step, 1, t > .2f)) sangoku.Play("Slash5", .2f, .7f);
            post.rotation = Quaternion.Slerp(fell, Quaternion.identity, Mathf.SmoothStep(0, 1, t / .9f));
            if (Once(ref step, 2, t > 1.0f)) { CombatSound.Play("garden_wood", 1); player.View.Shake(.1f); CombatFx.Slam(post.position, Vector3.up); }
            if (Once(ref step, 3, t > 1.7f)) { sangoku.Idle(); sangoku.Walk(G(post.position + new Vector3(13, 0, 15)), null, 5); }
            Shoot(post.position + Flat(P - post.position).normalized * 3.8f + Vector3.Cross(Vector3.up, Flat(P - post.position).normalized) * 1.8f + Vector3.up * 1.7f, post.position + Vector3.up * 1.1f, 46);
        }, 4);
        sangoku.Stay(P);
        yield return Talk("c3_throw");
        sangoku.Walk(G(sangoku.transform.position + new Vector3(8, 0, 12)), null, 6);
        yield return Film(1.6f, t => Shoot(P + Vector3.up * 1.7f - Flat(sangoku.transform.position - P).normalized * 1.8f, sangoku.transform.position + Vector3.up * 1.6f, 44), 1);
        sangoku.Show(false);
    }

    // ---- 03-34 つぐみ役 ----
    IEnumerator Pretend()
    {
        // 澪と肩を貸し合って、門をくぐる
        mio.Follow();
        var spot = G(Map.Gate + Out);
        Aim("pretend", spot);
        yield return Reach(spot + Flat(Map.Gate - spot).normalized * 3.2f, 2.6f);
        mio.Place(By(0, .72f), spot);
        yield return Talk("c3_halt");
        // 子供たちが、みな桶を指す
        Vector3 tub = T("つぐみ役の桶").position;
        foreach (var k in new[] { kotaro, R("女の子"), R("藁の鳥の子"), R("子供") }) { k.Led = true; k.Stay(tub); k.Play(PlayerAnimation.Reach, .2f); }
        yield return Film(4, t =>
        {
            if (t < 1.5f) Shoot(tub + Flat(P - tub).normalized * 3.6f + Vector3.up * 1.7f, tub + Vector3.up * .5f, 46);
            else if (t < 2.7f) { var k = R("藁の鳥の子"); Shoot(k.Eye + k.Forward * 1.5f + Vector3.up * .25f, k.Eye + Vector3.up * .08f, 36); }
            else Fix("影役", t - 2.7f);
        });
        foreach (var k in new[] { kotaro, R("女の子"), R("藁の鳥の子"), R("子供") }) { k.Led = false; k.Idle(); k.Stay(P); }
        R("女の子").Walk(By(1.15f, .9f), P, 2);
        yield return Talk("c3_ribs");
        // 空いた手を、つぐみの方から握る
        player.Anim.Play(PlayerAnimation.Reach, .25f);
        Vector3 mid = (P + mio.transform.position) / 2 + Vector3.up * .85f, out3 = player.transform.forward;
        yield return Film(2.2f, t => Shoot(mid + out3 * 1.35f - player.transform.right * .6f + Vector3.up * .22f, mid, 36 - t), 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        yield return Talk("c3_notyet");
    }

    // ---- 03-35 明日の献立 ----
    IEnumerator Hearth()
    {
        Vector3 up = Vector3.up;
        Sit(true);
        atori.Perch(Map.Irori + new Vector3(-.85f, .05f, -1.15f), Map.Irori);
        Transform one = T("魚一"), two = T("魚二"), plate = T("アトリの皿");
        for (int i = 0; i < plate.childCount; i++) plate.GetChild(i).gameObject.SetActive(i == 0);
        Aim("fish", null);
        yield return Touch("fish1", () => one.position + up * .35f);
        CombatSound.Play("fire", .25f);
        yield return Roll(one, Quaternion.Euler(0, 180, 0));
        yield return Touch("fish2", () => two.position + up * .35f);
        CombatSound.Play("fire", .25f);
        yield return Roll(two, Quaternion.Euler(0, 180, 24));
        Beat = "皿";
        yield return Touch("flake", () => one.position + up * .35f);
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        yield return Film(1.5f, t => { for (int i = 1; i < plate.childCount; i++) plate.GetChild(i).gameObject.SetActive(t > .3f + i * .25f); Shoot(plate.position + new Vector3(.55f, .6f, -.8f), plate.position + up * .05f, 36); }, 1);
        player.Anim.Play(PlayerAnimation.Sit, .2f);
        yield return Talk("c3_burnt");
        // 父のもとへ走る、姉妹の足。抱き上げられた足が、地面から浮く
        var feet = T("姉妹の足");
        feet.gameObject.SetActive(true);
        Transform small = feet.GetChild(0), mine = feet.GetChild(1);
        Vector3 s0 = small.localPosition, m0 = mine.localPosition;
        int step = 0;
        float dark = hud.Fade;
        yield return Film(3.6f, t =>
        {
            float run3 = Mathf.Clamp01(t / 1.9f), lift = Mathf.SmoothStep(0, 1, (t - 2.1f) / .7f);
            small.localPosition = s0 + Vector3.forward * run3 * 2.2f + up * Mathf.Abs(Mathf.Sin(t * 11)) * .07f * (1 - lift);
            mine.localPosition = m0 + Vector3.forward * run3 * 2.3f + up * (Mathf.Abs(Mathf.Sin(t * 10 + 1)) * .07f * (1 - lift) + lift * .62f);
            if (run3 < 1 && Once(ref step, 1 + (int)(t / .24f), true)) CombatSound.Play("step_soil", .5f);
            hud.Fade = Mathf.Clamp01(1 - t * 3) + Mathf.Clamp01((t - 3.3f) * 3);
            Shoot(feet.position + new Vector3(1.9f, .55f, 1.2f), feet.position + new Vector3(0, .42f + lift * .2f, 2.2f), 40);
        });
        small.localPosition = s0;
        mine.localPosition = m0;
        hud.Fade = dark;
        feet.gameObject.SetActive(false);
        yield return Talk("c3_tell");
        // 小指に、小さな足
        Aim("fish", null);
        atori.Perch(P + player.transform.forward * .55f + player.transform.right * -.1f + up * .03f, P);
        yield return Hold("birdpinky", () => P + player.transform.forward * .5f + up * .5f, 1.1f);
        CombatSound.Play("bell", .4f);
        atori.Ring(.4f);
        yield return Film(1.8f, t => Shoot(atori.Eye + player.transform.right * .75f + up * .18f, atori.Eye - up * .1f, 28), 1);
        // 台所から、玄風が顔を出す
        CombatSound.Play("garden_door", .6f);
        R("玄風").Place(Map.Irori + new Vector3(2.6f, 0, .8f), P);
        yield return Talk("c3_menu");
        Sit(false);
    }
    IEnumerator Roll(Transform t, Quaternion by)
    {
        var (p, q) = (t.position, t.rotation);
        player.Anim.Play(PlayerAnimation.Reach, .15f);
        for (float k = 0; k < 1; k += Time.deltaTime * 2.2f) { t.SetPositionAndRotation(p + Vector3.up * Mathf.Sin(k * Mathf.PI) * .12f, Quaternion.Slerp(q, q * by, k)); yield return null; }
        t.SetPositionAndRotation(p, q * by);
        player.Anim.Play(PlayerAnimation.Sit, .2f);
    }

    /// <summary>城へ向かう前の夜。里を歩け、屋敷の戸で夜明けを待つと、別の枠に保存してから進む</summary>
    IEnumerator Eve()
    {
        Vector3 up = Vector3.up;
        Beat = "寝床";
        var bed = momiji.transform.position;
        Aim("wake", bed);
        yield return Until(() => Far(P, bed) < 2.6f);
        yield return Touch("wake", () => bed + up * .5f);
        CombatSound.Play("garden_wood", .5f);
        momiji.Play(PlayerAnimation.Sit, .25f);
        momiji.Stay(P);
        yield return Pause(.9f);
        // 庭に出て、二人で栗を剥く
        var yard = G(Map.Hall + new Vector3(4.5f, 0, -9.5f));
        yield return Dark(() =>
        {
            chapter.Indoor = 0;
            Hide("寝間");
            Put(yard, yard + new Vector3(1, 0, 0));
            momiji.Place(G(yard + new Vector3(1.5f, 0, .2f)), yard);
            momiji.Play(PlayerAnimation.Sit, 0);
            Sit(true);
            var nuts = T("栗の笊");
            nuts.gameObject.SetActive(true);
            nuts.position = G(yard + new Vector3(.75f, 0, .1f)) + up * .02f;
            atori.Follow(true);
        }, .5f);
        Beat = "栗";
        var pile = T("栗の笊");
        Aim("peel", null);
        for (int i = 0; i < 3; i++)
        {
            yield return Hold("peel", () => pile.position + up * .45f, .8f);
            CombatSound.Play("petal_drop", .8f);
            if (i < pile.childCount - 1) pile.GetChild(i + 1).gameObject.SetActive(true);
        }
        momiji.Play(PlayerAnimation.Wave, .2f);
        Sit(false);
        // ここからは自由に歩ける。戸の前で待つと、夜が明ける
        Beat = "前夜";
        var door = T("屋敷の戸").position;
        Aim("eve", door, "castle", 14);
        momiji.Play(PlayerAnimation.Sit, .3f);
        for (float k = 0; k < 1;)
        {
            bool near = Far(P, door) < 2.8f && !horde.Active;
            AskKey = Key("dawn");
            AskAt = near ? door + up * 1.2f : (Vector3?)null;
            k = near && player.Controls.Holding ? k + Time.deltaTime / 1.6f : Mathf.Max(0, k - Time.deltaTime * 2);
            hud.PromptFill = near ? k : 0;
            yield return null;
        }
        hud.PromptFill = 0;
        AskAt = null;
        KeepEve();
        CombatSound.Play("bell", .5f);
    }

    /// <summary>明け方。三本に、空の扇を重ねる</summary>
    IEnumerator Fan()
    {
        var at = T("地図").position;
        var fan = T("空の扇");
        fan.gameObject.SetActive(true);
        fan.position = at + new Vector3(0, .06f, -.35f);
        void Spread(bool open) { foreach (Transform c in fan) c.gameObject.SetActive(c.name == "閉" ? !open : open); }
        Spread(false);
        Aim("fans", at);
        player.Controls.Rooted = true;
        yield return Touch("fan", () => fan.position + Vector3.up * .5f);
        player.Controls.Rooted = false;
        Spread(true);
        CombatSound.Play("evade", .6f);
        yield return Film(2.4f, t => { var o = fan.position; Shoot(o + new Vector3(.35f - t * .03f, .62f - t * .1f, -.5f), o + new Vector3(0, 0, .05f), 34 - t * 3); }, 1);   // 潰れた米粒が、一つ
        yield return Talk("c3_grain");
        karasu.Mood = 1;
        yield return Film(1.6f, t => Shoot(karasu.Eye + karasu.Forward * 1.0f + Vector3.Cross(Vector3.up, karasu.Forward) * .35f, karasu.Eye - Vector3.up * .03f, 34));
        karasu.Mood = 0;
    }
}
