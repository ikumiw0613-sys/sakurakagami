using System.Collections;
using UnityEngine;

// 第一幕〜第六幕: 参道から、取水口での敗北まで
public partial class SuikyoStory
{
    static readonly Vector3 Mill = new Vector3(-100.4f, 5.55f, 16.2f), Wheel = new Vector3(-93.5f, 5, 7);      // 姉弟のいる水車の陰
    static readonly Vector3 Divide = new Vector3(-62.4f, .95f, -5.2f);                                          // 古い分水路
    static readonly Vector3 Arena = new Vector3(-50, .95f, 9), Pillar = new Vector3(-44.5f, .3f, 5.7f), Post = new Vector3(-55.6f, .5f, 5.9f);
    static readonly Vector3 Boat = new Vector3(-66.6f, .95f, -15.6f);                                           // 手下が荷を漁る、舟の前

    // ---- 第一幕 忘れられた参道 ----
    IEnumerator Road()
    {
        Goal = "sando";
        yield return Reach(T("地蔵").position, 5.5f);
        yield return Talk("lost");
        Goal = "shutter";
        yield return Until(() => shutter.Unbarred || Vector3.Dot(P - shutter.transform.position, shutter.transform.forward) > 1.2f && Far(P, shutter.transform.position) < 12);
        Goal = "hill";
        yield return Reach(chapter.Find("hill").at, 6.5f);
        yield return View();
    }

    // 盆地が開ける。集落、湖に映る社、滝の順に見せて、章の題を出す
    IEnumerator View()
    {
        var hill = chapter.Find("hill").at;
        bool said = false;
        yield return Film(8.5f, t =>
        {
            Face(new Vector3(0, 0, 14));
            if (t < 2.4f) Shoot(hill + new Vector3(-1.4f, 1.9f + t * .1f, -4.2f), new Vector3(-60, -2, 14), 50);
            else if (t < 4.6f) Shoot(hill + new Vector3(-1.4f + (t - 2.4f), 2.4f, -3.2f), new Vector3(-16, -6, 24), 34);
            else Shoot(hill + new Vector3(0, 2.6f + (t - 4.6f) * .12f, -3.6f), new Vector3(30, -3, 60), 56);
            if (t > 4.8f && !said) { said = true; CombatHud.Say(CombatHud.Word.Suikyo); CombatSound.Play("bell", .5f); }
        }, 4);
        yield return Talk("view");
    }

    // ---- 第二幕 渇きの里 ----
    void Siblings(Vector3 at, Vector3 toward)
    {
        // 二人の間合いと向きは「最後の一杯」の動きに合わせてある。柄杓の口が、弟の器の上へ来る
        var q = Quaternion.LookRotation(Flat(toward - at));
        nagi.Place(at + q * new Vector3(.47f, 0, 0), at + q * new Vector3(.47f - .08f, 0, 1));
        shizuku.Place(at + q * new Vector3(-.57f, 0, -.14f), at + q * new Vector3(-.57f + .426f, 0, -.14f + .905f));
        nagi.transform.rotation = q * Quaternion.Euler(0, -4.6f, 0); shizuku.transform.rotation = q * Quaternion.Euler(0, 25.2f, 0);
        nagi.Stay(); shizuku.Stay();
    }
    static readonly Vector3 MillFront = Mill + new Vector3(-3, 0, 1.6f);

    IEnumerator Thirst()
    {
        Goal = "village";
        Siblings(Mill, MillFront);
        nagi.Mood = shizuku.Mood = -1;
        yield return Until(() => Far(P, chapter.Find("village").at) < 14 && P.y < 8);
        Goal = "mill";
        yield return Reach(Mill, 5.2f);
        yield return Cup();
        yield return Talk("thirst");
        // ナギが水車脇の板を外す
        var board = T("板"); var closed = board.localRotation;
        nagi.Walk(new Vector3(-94.4f, 5.2f, 18.0f), new Vector3(-90, 5, 18), 3.4f);
        yield return Film(4.6f, t =>
        {
            var b = board.position;
            Shoot(b + new Vector3(-4.6f, 2.3f, -2.8f), b + new Vector3(0, .5f, 0), 46);
            board.localRotation = closed * Quaternion.Euler(0, 0, -88 * Mathf.SmoothStep(0, 1, (t - 2.6f) / 1.1f));
            if (t > 2.6f && t - Time.deltaTime <= 2.6f) CombatSound.Play("garden_wood", .8f);
        });
        board.gameObject.SetActive(false);
        board.localRotation = closed;
        nagi.Stay(P);
    }

    // 「最後の一杯」: 姉が最後の水を弟に譲る。体の動きは作り込まれた6秒の演技をそのまま使い、台詞に合わせて止めたり進めたりする
    IEnumerator Cup()
    {
        var q = Quaternion.LookRotation(Flat(MillFront - Mill));
        // 演技の原点から見た構図 (右, 高さ, 前), 写す高さ, 左右の角度, 見下ろす角度
        (Vector3 look, float span, float turn, float rise)[] cuts =
        {
            (new Vector3(.25f, .83f, .22f), 1.37f, -.268f, .10f), (new Vector3(-.03f, .66f, .11f), 2.15f, -.055f, .15f),
            (new Vector3(-.26f, .51f, .28f), 1.16f, .125f, .34f), (new Vector3(-.48f, .59f, .2f), 1.30f, .085f, .08f), (new Vector3(-.02f, .61f, .09f), 2.2f, -.014f, .14f),
        };
        void Angle(int i, float push)
        {
            var c = cuts[i]; var look = nagiRoot + q * c.look;
            float d = c.span * (1 - push) / (2 * Mathf.Tan(15 * Mathf.Deg2Rad));
            Shoot(look + q * (Quaternion.Euler(-c.rise * Mathf.Rad2Deg, c.turn * Mathf.Rad2Deg, 0) * Vector3.forward) * d, look, 30);
        }
        nagiRoot = nagi.transform.position - q * new Vector3(.47f, 0, 0);
        player.Combat.Sheathe(false);
        yield return Film(1.5f, t => { Face(Mill); Perform(t); Angle(0, t * .06f); });
        nagi.Performing = shizuku.Performing = 1.3f;
        yield return Film(3.4f, t => { float u = 1.5f + t; Perform(u); Angle(u < 2.58f ? 1 : u < 3.71f ? 2 : u < 4.91f ? 3 : 4, 0); });
        nagi.Performing = shizuku.Performing = -1; pour.enabled = false;
        nagi.Mood = .6f; shizuku.Mood = -.4f;
        yield return Talk("cup_a");
        // 弟が差し出した器を、姉が押し戻す
        yield return Film(2.6f, t =>
        {
            float k = Mathf.Sin(Mathf.Clamp01(t / 2.4f) * Mathf.PI);
            shizuku.transform.position = Vector3.Lerp(Actor.Snap(nagiRoot + q * new Vector3(-.57f, 0, -.14f)), Actor.Snap(nagiRoot + q * new Vector3(-.40f, 0, -.06f)), k);
            shizuku.Gaze = nagi.Eye; nagi.Gaze = shizuku.Eye;
            shizuku.Drink = Mathf.SmoothStep(0, 1, (t - 1.5f) / .8f);
            Angle(t < 1.3f ? 4 : 3, .05f);
        });
        // つぐみが、桜の下でおにぎりを分けた手を思い出す
        var card = memoryCard ??= hud.Paint(memory);
        yield return Film(2.3f, t =>
        {
            card.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(t * 2.4f, (2.3f - t) * 2.4f)));
            Fit(card, 1.06f + t * .015f);
            var (at, look, fov) = Frame("つぐみ", t);
            Shoot(at, look, fov);
        }, 2);
        card.color = Color.clear;
        shizuku.Drink = 0;
    }
    Vector3 nagiRoot;
    UnityEngine.UI.RawImage memoryCard;
    static void Fit(UnityEngine.UI.RawImage i, float s)
    {
        var r = ((RectTransform)i.transform.parent).rect;
        float k = Mathf.Max(r.width / i.texture.width, r.height / i.texture.height) * s;
        i.rectTransform.sizeDelta = new Vector2(i.texture.width, i.texture.height) * k;
    }

    // 演技の時刻 t の姿。水は柄杓の口から器の水面へ、放物線で落ちる
    void Perform(float t)
    {
        nagi.Performing = shizuku.Performing = Mathf.Min(t, 6);
        bool on = t > 2.49f && t < 3.74f;
        pour.enabled = on;
        if (!on) return;
        Vector3 a = nagi.Point("cup"), b = shizuku.Point("pool");
        a += Flat(b - a).normalized * .07f;
        float head = Mathf.Clamp01((t - 2.49f) / .20f), foot = Mathf.Clamp01((t - 3.54f) / .20f);
        for (int i = 0; i < pour.positionCount; i++)
        {
            float u = Mathf.Lerp(foot, head, i / (pour.positionCount - 1f));
            var p = Vector3.Lerp(a, b, 1 - (1 - u) * (1 - u));
            p.y = Mathf.Lerp(a.y, b.y, u * u);
            pour.SetPosition(i, p + new Vector3(Mathf.Sin(u * 14 - t * 20), 0, Mathf.Cos(u * 12 - t * 17)) * .004f);
        }
        if (head >= 1 && Time.frameCount % 5 == 0) SakuraWorld.Ripple(b, .15f);
        if (t - Time.deltaTime <= 2.7f && t > 2.7f) CombatSound.Play("petal_drop", .6f);
    }

    // ---- 第三幕 龍の女 ----
    IEnumerator Thieves()
    {
        Goal = "bed";
        nagi.Place(new Vector3(-97.4f, 5.4f, 21.2f), new Vector3(-93, 5, 18));
        T("荷").gameObject.SetActive(true);
        shizuku.Place(new Vector3(-73.4f, 2.6f, -13.4f), Boat);
        thieves.arena = Boat; thieves.arenaRadius = 8;
        var front = thieves.members[0]; var hidden = thieves.members[1];
        front.Loiter();
        yield return Reach(Boat, 11);
        Goal = "thieves";
        yield return Talk("theft");
        // 正面のひとりと戦う。もうひとりは舟の陰に隠れている
        player.Combat.Foe = front;
        player.Combat.Health.floor = 20;
        player.Combat.PrepareFight();
        front.Appear(front.transform.position, 0);
        player.Combat.LockOn();
        float next = 2, long_ = 0; int parried = 0;
        void Saw(HitResult r) { if (r is HitResult.Parried or HitResult.Perfect or HitResult.Dodged) parried++; }
        player.Combat.Received += Saw;
        front.Floor = front.maxHealth * .12f;
        while (true)
        {
            long_ += Time.deltaTime; next -= Time.deltaTime;
            if (next <= 0 && front.Now == Koyo.Act.Stalk) { front.Attack(false, 0); next = 3; }
            if (front.Health <= front.maxHealth * .45f || parried > 0 && long_ > 3 && front.Health < front.maxHealth * .8f) break;
            yield return null;
        }
        player.Combat.Received -= Saw;
        yield return Until(() => !(front.Attacking) && player.Motor.OnGround);
        yield return Rescue(front, hidden);
        yield return Talk("mio");
        yield return DropOfWater();
    }

    // 背後の舟の陰から、もうひとり。澪の石突が、舟底へ叩きつける
    IEnumerator Rescue(Koyo front, Koyo hidden)
    {
        Vector3 me = P, f = Flat(front.transform.position - me).normalized, back = me - f * 1.7f, s = Vector3.Cross(Vector3.up, f);
        hidden.Clash(back - f * 1.0f);
        mio.Place(back + s * 3.4f - f * .5f, back);
        mio.Rest = false;
        bool hit = false;
        yield return Film(3.0f, t =>
        {
            Face(me + f * 5);
            if (t < .9f) { hidden.transform.position = Vector3.Lerp(back - f * 2.0f, back, t / .9f); Shoot(me + f * 2.2f + s * .5f + Vector3.up * 1.5f, me - f * 1.2f + Vector3.up * 1.1f, 44); if (t > .3f && t - Time.deltaTime <= .3f) CombatSound.Play("step_soil", 1); }
            else Shoot(me - f * 1.4f - s * 3.8f + Vector3.up * 1.35f, back + Vector3.up * .95f + s * .5f, 46);
            if (t > .75f && !hit) { hit = true; mio.Play("Slash5", .05f, 1.2f); mio.Walk(back + s * 1.5f, back, 9); }
            if (t > 1.08f && hidden.Now != Koyo.Act.Gone && hidden.Now != Koyo.Act.Hidden) { hidden.Execute(-s); player.View.Shake(.16f); CombatSound.Play("hit2", 1); CombatFx.Slam(back, -s); }
            if (t > 1.7f && front.Now != Koyo.Act.Gone && front.Now != Koyo.Act.Hidden) { front.Floor = 0; front.Execute(f); }
        }, 4);
        hidden.Hide(); front.Hide();
        player.Combat.Health.floor = 0;
        player.Combat.Health.Restore();
        player.Combat.Sheathe(true);
        mio.Idle(); mio.Rest = true;
        mio.Stay(P); Face(mio.transform.position);
        shizuku.Place(mio.transform.position + Flat(shizuku.transform.position - mio.transform.position).normalized * 3.2f, mio.transform.position);
        shizuku.Walk(mio.transform.position + Flat(shizuku.transform.position - mio.transform.position).normalized * .75f, mio.transform.position, 4);
        shizuku.Mood = 1;
    }

    // 澪が指先を回すと、泥の間から豆粒ほどの水が浮き、シズクの皿に落ちる
    IEnumerator DropOfWater()
    {
        var drop = T("水の粒"); drop.gameObject.SetActive(true);
        var from = Actor.Snap(mio.transform.position + mio.Forward * .8f);
        yield return Film(3.0f, t =>
        {
            float u = Mathf.Clamp01(t / 1.5f), v = Mathf.Clamp01((t - 1.6f) / .7f);
            var top = Vector3.Lerp(from, mio.Eye + mio.Forward * .5f - Vector3.up * .15f, Mathf.SmoothStep(0, 1, u));
            drop.position = Vector3.Lerp(top, shizuku.Eye + Vector3.up * .30f, v * v) + new Vector3(Mathf.Cos(t * 6), 0, Mathf.Sin(t * 6)) * (.10f * (1 - v));
            drop.localScale = Vector3.one * (.34f + .03f * Mathf.Sin(t * 9));
            shizuku.Gaze = drop.position; mio.Gaze = drop.position;
            var c = (mio.Eye + shizuku.Eye) / 2; var s = Vector3.Cross(Vector3.up, Flat(shizuku.transform.position - mio.transform.position).normalized);
            Shoot(Clear(c, c + s * 2.1f, c - s * 2.1f), c - Vector3.up * .05f, 38);
            if (v >= 1 && drop.gameObject.activeSelf) { drop.gameObject.SetActive(false); CombatSound.Play("petal_drop", .8f); }
        });
        drop.gameObject.SetActive(false);
    }

    // ---- 第四幕 水を奪う者 ----
    IEnumerator River()
    {
        Goal = "river";
        T("鱗").gameObject.SetActive(true); T("切り口").gameObject.SetActive(true); T("荷").gameObject.SetActive(true);
        if (!mio.Shown) mio.Place(P + new Vector3(-1.5f, 0, -1), Divide);
        if (!shizuku.Shown) shizuku.Place(Boat, Divide);
        mio.Walk(Divide + new Vector3(1.0f, 0, 1.5f), Divide + new Vector3(.4f, 0, .2f), 3.4f);
        yield return Reach(Divide, 3.4f);
        yield return Until(() => mio.Arrived);
        nagi.Place(Divide + new Vector3(-9, 0, 5.5f), Divide);
        Side(Come());
        yield return Talk("scale");
        nagi.Stay(shizuku.transform.position);
        yield return Dark(() => { mio.Show(false); nagi.Show(false); shizuku.Show(false); });
    }
    // 八行目で、ナギが駆けてくる
    IEnumerator Come()
    {
        while (!(story.Talking && story.Scene == "scale" && story.Index >= 6)) { if (Now != Maku.River || !story.Talking && !story.Pending("scale")) yield break; yield return null; }
        CombatSound.Play("break", .5f);
        nagi.Walk(Divide + new Vector3(-1.7f, 0, 1.4f), mio.transform.position, 5);
    }

    // ---- 第五幕 過信 / 第六幕 敗北 ----
    IEnumerator Intake()
    {
        Goal = "intake2";
        orochi.Hunts = false;
        orochi.Neck = new Vector3(-45.0f, .3f, 11.6f);
        orochi.Trail = Wrapped(); orochi.Keep = Pillar; orochi.Roam = 4;
        CombatSound.Play("bell", .9f);
        mio.Place(new Vector3(-57.6f, .95f, 1.6f), Arena);
        nagi.Place(new Vector3(-60.4f, .95f, 1.2f), Arena); shizuku.Place(new Vector3(-61.2f, .95f, .2f), Arena);
        for (int i = 0; i < 2; i++) { folk[i].who.Place(new Vector3(-56.4f + i * 1.6f, .95f, -.6f + i * .9f), Arena); folk[i].who.Walk(new Vector3(-64 - i * 1.4f, .95f, -4.5f - i), null, 1.6f); }
        yield return Reach(Arena, 11.5f);
        var f = Flat(Arena - P).normalized; var r = Vector3.Cross(Vector3.up, f); var me = P;   // 並ぶ者が、つぐみと重ならないように
        mio.Place(me + r * 1.7f + f * .5f, orochi.Neck); nagi.Place(me - r * 1.9f - f * 1.5f, orochi.Neck); shizuku.Place(me - r * 1.0f - f * 2.4f, orochi.Neck);
        orochi.Appear(true); orochi.Emerge();
        yield return Film(3.4f, t => { Face(orochi.body.Head.position); orochi.Hold(orochi.Neck + new Vector3(-1.5f, 3.8f, -1), P - orochi.Neck); Shoot(Arena + new Vector3(-9.5f + t * .3f, 3.2f, -7.5f), Arena + new Vector3(4.2f, 2.4f, 1.6f), 44); if (t > .4f && t - Time.deltaTime <= .4f) { CombatSound.Play("growl", 1); player.View.Shake(.12f); } }, 4);
        yield return Talk("pride");
        yield return Talk("orochi");
        story.Note("note_tail", 8);
        yield return Guard();
        Beat = "敗北";
        yield return Defeat();
        yield return Talk("lost_sword");
        yield return Turn(Maku.Lesson1);
    }

    // 尾の先を柱へ巻きつけた、胴の道。頭の側から順に
    static Vector3[] Wrapped()
    {
        var L = new System.Collections.Generic.List<Vector3> { new Vector3(-42.0f, .5f, 13.6f), new Vector3(-39.2f, .4f, 11.6f), new Vector3(-39.6f, .5f, 8.4f), new Vector3(-41.8f, .7f, 7.2f) };
        for (int i = 0; i < 22; i++) { float a = .6f + i * .62f; L.Add(Pillar + new Vector3(Mathf.Cos(a) * 1.02f, .8f + i * .13f, Mathf.Sin(a) * 1.02f)); }
        return L.ToArray();
    }
    static Vector3[] Loose() => new[] { new Vector3(-42.0f, .5f, 13.6f), new Vector3(-38.6f, .3f, 13.4f), new Vector3(-35.6f, .1f, 16.4f), new Vector3(-33, 0, 13), new Vector3(-29.6f, -.4f, 15.6f), new Vector3(-25, -1.6f, 14), new Vector3(-20, -3, 16) };

    // 柱を守る。巻きついた尾をほどき、赤い石を割り、もう一度ほどくまで。柱が倒れたら、この幕の初めから
    const float Hold = 46;
    public float Strain { get; private set; }
    IEnumerator Guard()
    {
        Beat = "柱";
        Strain = 0;
        int coil = 0, gems = 0;
        bool wrapped = true, warned = false;
        void Crack() { gems++; }
        orochi.GemCut += Crack;
        unhook = () => orochi.GemCut -= Crack;
        orochi.Coil.transform.position = Pillar + Vector3.up * 1.5f;
        orochi.Coil.Cut = d => { coil++; CombatFx.Hit(d.point, d.direction, false); CombatSound.Play("hit", .8f); return true; };
        orochi.Coil.Live = true;
        player.Combat.Foe = orochi;
        player.Combat.PrepareFight();
        orochi.Begin();
        player.Combat.LockOn();
        Goal = "tail";
        float free = 0, healed = 0;
        bool read = false;
        while (true)
        {
            float dt = Time.deltaTime;
            if (wrapped)
            {
                Strain += dt / Hold;
                if (Mathf.Repeat(Strain * Hold, 5) < dt) { CombatSound.Play("garden_wood", .7f); player.View.Shake(.03f); }
                if (coil >= 5)
                {
                    wrapped = false; coil = 0; free = 0;
                    orochi.Coil.Live = false;
                    orochi.Trail = Loose();
                    CombatSound.Play("growl", 1); CombatFx.Slam(Pillar, Vector3.left);
                    if (gems > 0) break;      // 二度ほどけば、柱は守りきった
                    Goal = "gem"; story.Note("note_gem", 7);
                }
                if (Strain >= 1) { yield return Topple(); break; }
            }
            else
            {
                free += dt;
                if (gems > 0 && healed == 0) healed = .01f;
                if (healed > 0)
                {
                    float was = healed; healed += dt;
                    if (was < .7f && healed >= .7f) { orochi.Heal(); CombatSound.Play("mirror", .9f); SakuraWorld.Ripple(orochi.gem.position, 2.4f); CombatFx.Flash(orochi.gem.position, 2.2f); }   // 水に映った石が光り、ひびが塞がる
                    if (was < 1.4f && healed >= 1.4f && !read) { read = true; if (Mirror.Latest) orochi.Stare(Mirror.Latest.transform.position); story.Note("note_read", 4); }
                    if (healed > 2.6f) { orochi.Stare(null); Wrap(); }
                }
                else if (free > 26 && !warned) { warned = true; story.Note("note_gem", 7); }
            }
            T("柱の傾き").localRotation = Quaternion.Euler(7 * Strain, 0, 5 * Strain);
            yield return null;
        }
        Unhook();
        void Wrap() { wrapped = true; orochi.Trail = Wrapped(); orochi.Coil.Live = true; Goal = "tail"; CombatSound.Play("growl", .9f); player.View.Shake(.08f); }
    }

    // 演出の中の鏡転。操作を止めているあいだは、ふだんの鏡転は使えない
    void Exchange(MirrorImage with)
    {
        Vector3 mine = P, there = with.transform.position;
        foreach (var at in new[] { mine, there }) { CombatFx.Petals(at + Vector3.up, Vector3.up, 80, 6); CombatFx.Flash(at + Vector3.up * 1.1f, 1.6f); SakuraWorld.Ripple(at, 1.4f); }
        with.Move(mine, player.transform.rotation);
        player.Motor.Warp(there + Vector3.up * .03f);
    }

    IEnumerator Topple()
    {
        // 柱が倒れた: 物語の敗北ではなく、やり直し
        orochi.Halt();
        CombatSound.Play("break", 1);
        yield return Film(1.6f, t => { T("柱の傾き").localRotation = Quaternion.Euler(7 + 70 * t * t / 2.6f, 0, 5); Shoot(Pillar + new Vector3(-6, 3, -5), Pillar + Vector3.up, 50); });
        for (float t = 0; t < 1; t += Time.deltaTime * 2) { player.Controls.Mute(-1); hud.Fade = t; yield return null; }
        Retry();
        hud.Fade = 0;
        yield return null;
    }

    // 決められた敗北。ふつうに倒れたとき(やり直し)とは別の流れで、体力も減らさない
    IEnumerator Defeat()
    {
        orochi.Halt();
        orochi.Trail = Loose();
        Filming = true;
        player.CancelAction();
        var trap = Actor.Snap(Arena + new Vector3(-2.2f, 0, -1.6f)); var stand = Actor.Snap(Arena + new Vector3(-6.2f, 0, .4f));
        Mirror.Clear(true);
        chapter.Move(stand, 60);
        player.Combat.Draw(false);
        Mirror.images[0].Appear(trap, Quaternion.Euler(0, 60, 0), null, null, Mirror, Mirror.Solid);
        var side = Vector3.Cross(Vector3.up, Flat(trap - orochi.Neck).normalized);
        bool gone = false, held = false, slapped = false;
        var blade = T("飛ぶ刀");
        var guard = trap + Flat(orochi.Neck - trap).normalized * 1.25f;
        Vector3 bladeFrom = trap + Vector3.up * 1.3f, bladeTo = Actor.Snap(Post + new Vector3(1.0f, 0, -1.0f));
        // 鏡転した先に、もう尾が待っている。父の刀が光って牙を止め、横からの尾が腕を打つ
        yield return Film(5.2f, t =>
        {
            orochi.Tail(trap + side * Mathf.Lerp(6, t < 2.6f ? 2.4f : -1.8f, t < 2.6f ? Mathf.SmoothStep(0, 1, t / 1.2f) : Mathf.Clamp01((t - 2.6f) / .22f)) + Vector3.up * (t < 2.6f ? 1.9f : 1.0f));
            if (t < .8f) { Face(orochi.Neck); orochi.Hold(orochi.Neck + new Vector3(-1.4f, 3.4f, 0), trap - orochi.Neck); orochi.Stare(trap); Shoot(stand + new Vector3(-2.2f, 1.9f, -1.8f), trap + new Vector3(1.5f, 1.5f, 1), 50); }
            if (t >= .8f && !gone) { gone = true; Exchange(Mirror.images[0]); CombatSound.Play("flip", .9f); player.View.Cut(); }
            if (t >= .8f && t < 2.6f)
            {
                Face(orochi.Neck);
                float u = Mathf.Clamp01((t - 1.15f) / .22f);
                orochi.Jaw(1);
                orochi.Hold(Vector3.Lerp(orochi.Neck + new Vector3(-1.4f, 3.4f, 0), guard + Vector3.up * 1.15f + Flat(orochi.Neck - trap).normalized * .5f, u * u), Flat(trap - orochi.Neck) + Vector3.down * .4f, u > 0);
                if (u >= 1 && !held) { held = true; player.Anim.Play("Guard", .03f); CombatFx.Flash(guard + Vector3.up * 1.2f, 3); CombatFx.Sparks(guard + Vector3.up * 1.2f, -side, 60, 1.5f); CombatSound.Play("perfect", 1); player.View.Shake(.2f); }
                Shoot(trap + side * -2.6f + Flat(trap - orochi.Neck).normalized * .9f + Vector3.up * 1.5f, trap + Flat(orochi.Neck - trap).normalized * .7f + Vector3.up * 1.2f, 44);
            }
            if (t >= 2.78f && !slapped) { slapped = true; CombatSound.Play("hurt", 1); CombatSound.Play("swing2", 1); player.View.Shake(.3f); player.Anim.Play("Down", .05f); player.Combat.HasSword = false; blade.gameObject.SetActive(true); Mirror.Clear(false); player.View.Cut(); }
            if (slapped)
            {
                float u = Mathf.Clamp01((t - 2.78f) / 1.15f);
                blade.SetPositionAndRotation(Vector3.Lerp(bladeFrom, bladeTo, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 2.4f + .12f), Quaternion.Euler(u * 900, 60, 0));
                if (u >= 1 && t - Time.deltaTime < 3.93f) CombatSound.Play("splash", .8f);
                orochi.Jaw(1);
                orochi.Hold(trap + Flat(orochi.Neck - trap).normalized * Mathf.Lerp(3.4f, 1.9f, (t - 3.6f) / 1.4f) + Vector3.up * 1.7f, Flat(trap - orochi.Neck) + Vector3.down * .7f);
                if (t < 3.9f) Shoot(trap + new Vector3(-3.4f, 2.2f, -3.2f), Vector3.Lerp(bladeFrom, blade.position, .5f), 52); else Shoot(trap + new Vector3(-2.2f, .7f, -1.4f), orochi.body.Head.position, 46);
            }
        }, 4);
        orochi.Tail(null);
        // 閉じる顎の間へ、澪が柄をねじ込む
        var jaws = trap + Flat(orochi.Neck - trap).normalized * 1.5f;
        Actor.Snap(jaws);
        mio.Place(jaws - Flat(orochi.Neck - trap).normalized * .6f + side * .5f, orochi.Neck);
        mio.Rest = false; mio.Play("Guard", .02f);
        orochi.Hold(jaws + Flat(orochi.Neck - trap).normalized * .7f + Vector3.up * 1.4f, Flat(trap - orochi.Neck) + Vector3.down * .5f, true);
        CombatSound.Play("guard", 1); CombatFx.Sparks(jaws + Vector3.up * 1.3f, Vector3.up, 40, 1.2f); player.View.Shake(.2f);
        yield return Film(1.0f, t => { orochi.Jaw(.8f); Shoot(jaws - side * 3.0f + Vector3.up * 1.5f, jaws + Vector3.up * 1.25f, 44); });
        yield return Talk("eye");
        bool struck = false;
        yield return Film(3.6f, t =>
        {
            var eye = orochi.body.Head.position + orochi.body.Head.right * .5f + Vector3.up * .2f;
            if (t < .1f) atori.FlyTo(eye, trap);
            if (t > .55f && !struck) { struck = true; atori.Perch(eye, trap); CombatFx.Flash(eye, 1.6f); CombatSound.Play("hit", 1); CombatSound.Play("growl", 1); atori.Follow(); }
            if (t > .6f) { orochi.Jaw(t < 1.6f ? 1 : 0); orochi.Hold(orochi.Neck + new Vector3(4 + t, 4.4f - t * 1.2f, 3), new Vector3(1, .3f - t * .1f, 1)); }
            Shoot(jaws - side * 3.4f + new Vector3(0, 2.0f, 0) - Flat(orochi.Neck - trap).normalized * 1.4f, jaws + Flat(orochi.Neck - trap).normalized * 2 + Vector3.up * 2, 54);
        });
        // 岸へ。柱は軋んだまま持ちこたえ、アトリが刀の下げ緒を引いてくる
        var bank = new Vector3(-58.8f, .95f, 1.4f);
        yield return Dark(() =>
        {
            orochi.Appear(false);
            chapter.Move(Actor.Snap(bank), 60);
            player.Anim.Play(PlayerAnimation.Sit, 0);
            mio.Place(bank + new Vector3(1.0f, 0, 1.15f), bank); mio.Armed = true;
            T("柱の傾き").localRotation = Quaternion.Euler(7, 0, 5);
            atori.Perch(Actor.Snap(bladeTo) + Vector3.up * .02f, bank);
            nagi.Show(false); shizuku.Show(false);
            CombatSound.Play("garden_wood", .8f);
        });
        var drag = atori.transform.position;
        yield return Film(3.2f, t =>
        {
            var to = Actor.Snap(bank + new Vector3(.75f, 0, .1f));
            var at = Actor.Snap(Vector3.Lerp(drag, to, t / 2.9f));
            atori.Perch(at, to);
            blade.SetPositionAndRotation(Actor.Snap(at + Flat(drag - to).normalized * .42f) + Vector3.up * .07f, Quaternion.LookRotation(Flat(drag - to)));
            Shoot(t < 1.2f ? Pillar + new Vector3(-5, 1.6f, -4) : at + new Vector3(-.9f, .55f, -1.3f), t < 1.2f ? Pillar + Vector3.up * 1.6f : at + Vector3.up * .12f, t < 1.2f ? 46 : 40);
        }, 2);
        player.Combat.HasSword = true;
        Wood(false);
        player.Combat.Sheathe(false);
        blade.gameObject.SetActive(false);
        atori.Follow();
        Defeats++;
    }
    /// <summary>決められた敗北を見せた回数(ふつうの敗北では増えない)</summary>
    public int Defeats { get; private set; }
}
