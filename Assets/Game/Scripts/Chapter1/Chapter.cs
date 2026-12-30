using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 第一章「桜の社」の進行。目覚め → 咲かない桜 → 出会い → 三つのお願い → 逃走と父の刀 → 初めての戦い → 八回目のお願い、までは Lead が、
/// 妖狐戦の途中で刀を弾かれる場面は Disarm が、花がひらいたあとの鏡鎮めと旅立ちは After が受け持つ。どれも Duel が毎フレーム呼ぶ。
/// 刀・鏡影・G の鏡影は、物語の進みに合わせてここで使えるようにする。構図は Chapter.Film.cs。
/// </summary>
public partial class Chapter : MonoBehaviour
{
    public enum Step { None, Walk, Meet, Errand, Edge, Chase, Blade, Lesson, First, Back, Path, Calm, Rise, Hold, Break, Glance, Wait, Leave, Done }

    [Header("つながり")] public PlayerController player;
    public Duel duel;
    public Story story;
    public CombatHud hud;
    public Folk folk;
    public Atori atori;
    public Seal seal;
    public FoxBoss fox;
    public KoyoPack stray;            // 境内の外れにいる、一体だけの小妖
    [Header("場所")] public Vector3 begin;
    public float beginYaw;
    public Vector3 bareTree, bareAt;  // 咲かない桜と、その前に立つ所
    public Vector3 bladeAt;           // 朽ちた祠の石段の前。祠は西にある
    public Vector3 quay;              // 大鏡の前に立つ所
    [Header("お願い")] public Transform[] herbs;
    public Transform toy;
    public Transform[] lanterns;
    public Renderer[] lampLooks;
    public Material lampLit, lampOut;
    [Header("場面の小物")] public Transform fallen;   // 地面や水面にある、父の刀
    public GameObject cup;            // 左手の椀
    public Transform great;           // 水底の大鏡。原点は面の中心
    public Renderer greatFace;
    public Transform[] shards;
    public GameObject[] reflected;    // 鏡を鎮めると、水面からだけ消える大桜
    public Texture2D branch;          // 手水鉢に映っていた、花のない枝
    public Texture2D keyHerb, keyLight, keyPick, keyGive, keyQuell;

    const float Near = 1.9f, Greet = 4.2f, Quell = 1.9f, RiseTake = 3.4f, GreatHigh = 2.05f, GreatDeep = -2.9f, BreakTime = 3.6f, GlanceTime = 4.4f, LeaveTime = 9.5f, KneelFar = .72f, LostWait = 12, LastWait = 5, ToyShown = 1.15f;

    public Step Now { get; private set; }
    /// <summary>狐火の道が、まだ灯っていないか</summary>
    public bool Before => Now != Step.None && Now < Step.Path;
    /// <summary>章の終わりの暗転を、こちらで動かしているか</summary>
    public bool Fading => Now == Step.Leave;
    public int Herbs { get; private set; }
    public int Lamps { get; private set; }
    public bool HasToy { get; private set; }
    public int Lesson { get; private set; }
    /// <summary>鏡を鎮めている割合(0〜1)</summary>
    public float Calmed { get; private set; }

    static readonly int OutId = Shader.PropertyToID("_SkOut"), EmitId = Shader.PropertyToID("_Emit");
    readonly Vector4[] dark = new Vector4[3];
    float time, nag, mote, risen, spin, overlay, lessonTime, strikeWait, shownSwing;
    int hits;
    bool lampsOut, kneeling, dropped, swordBack, lent, watching;
    Vector3 flyFrom, flyTo;
    Vector3[] shardFrom;
    MaterialPropertyBlock face;
    UnityEngine.UI.RawImage veil;
    Koyo Scout => stray.members[0];
    MirrorSelf Mirror => player.Combat.Mirror;

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    /// <summary>自動テスト用: いま行けば話が進む所</summary>
    public Vector3 Goal
    {
        get
        {
            switch (Now)
            {
                case Step.Walk: return bareAt;
                case Step.Errand:
                    foreach (var h in herbs) if (h.gameObject.activeSelf) return h.position;
                    if (!HasToy) return toy.position;
                    for (int i = 0; i < lanterns.Length; i++) if (dark[i].w > 0) return lanterns[i].position;
                    return story.Pending("herb") ? folk.uro.transform.position : folk.mino.transform.position;
                case Step.Edge: return Scout.Home;
                case Step.Chase: return bladeAt;
                case Step.Path: return new Vector3(6, 0, 8);
                case Step.Calm: case Step.Hold: return quay;
                default: return folk.stand;
            }
        }
    }

    static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude;
    Vector3 P => player.transform.position;

    void Awake()
    {
        face = new MaterialPropertyBlock();
        shardFrom = new Vector3[shards.Length];
        foreach (var s in shards) s.gameObject.SetActive(false);
        foreach (var h in herbs) h.gameObject.SetActive(false);
        foreach (var o in new[] { toy, fallen, great }) o.gameObject.SetActive(false);
        cup.SetActive(false);
        Shader.SetGlobalVectorArray(OutId, dark);
    }

    void Start()
    {
        story.LineShown += Line;
        story.SceneFinished += Ended;
        player.Combat.Received += Learned;
        player.Combat.Evaded += Evaded;
    }

    void OnDestroy() { Array.Clear(dark, 0, 3); Shader.SetGlobalVectorArray(OutId, dark); }

    void Go(Step s, string note = null)
    {
        Now = s;
        time = nag = 0;
        hud.PromptAt = null;
        hud.PromptKey = null;
        if (note != null) story.Note(note);
    }

    // しばらく進まないとき、行き先をもう一度知らせる
    void Remind(string note, float every = 22)
    {
        nag += Time.deltaTime;
        if (nag < every) return;
        nag = 0;
        story.Note(note);
        atori.Ring(.6f);
    }

    void Stand(Vector3 at, Vector3 toward)
    {
        player.CancelAction();
        player.Motor.Warp(new Vector3(at.x, .03f, at.z));
        var d = Flat(toward - at);
        if (d.sqrMagnitude > .001f) player.transform.rotation = Quaternion.LookRotation(d);
        player.View.Behind();
        player.View.pitch = 9;
    }

    // ---- 目覚めから、八回目のお願いまで ----
    /// <summary>静かなあいだ、毎フレーム呼ぶ。こちらが進めているあいだは true</summary>
    public bool Lead()
    {
        if (Now == Step.None)
        {
            if (!story.Pending("wake")) { Now = Step.Done; return false; }   // 物語なしの試合では、はじめから何でも使える
            Begin();
            return true;
        }
        if (Now >= Step.Path) return false;
        time += Time.deltaTime;
        switch (Now)
        {
            case Step.Walk:
                if (Far(P, bareAt) < 3.2f || Far(P, folk.mino.transform.position) < Greet) { Bare(); break; }
                Remind("note_walk");
                break;
            case Step.Meet:
                folk.Seek(Far(P, duel.pack.arena) < 8, () => Go(Step.Errand, "note_errand"));
                break;
            case Step.Errand: Errands(); break;
            case Step.Edge:
                if (Far(P, Scout.Home) < 6.5f)
                {
                    player.transform.rotation = Quaternion.LookRotation(Flat(Scout.transform.position - P));
                    story.Tell("scout", () => { Scout.Chase(); atori.Follow(); atori.Ahead = bladeAt; Go(Step.Chase, "note_run"); });
                    break;
                }
                Remind("note_edge");
                break;
            case Step.Chase:
                Remind("note_run", 9);
                if (Far(P, bladeAt) < 2.6f) Stumble();
                break;
            case Step.First:
                if (time > 1.9f)
                {
                    // 祠のすぐ前にいると屋根がカメラにかぶるので、少し離れて、祠に向き直る
                    var clear = bladeAt + Vector3.right * 2.4f;
                    Stand(Far(P, bladeAt) < 5 ? clear : P, bladeAt + Vector3.left * 4);
                    story.Tell("first", () => Go(Step.Back, "note_back"));
                }
                break;
            case Step.Back:
                if (Far(P, folk.mino.transform.position) < Greet) { folk.Gather(); story.Tell("eighth", () => Go(Step.Path, "note_fox")); break; }
                Remind("note_back");
                break;
        }
        return true;
    }

    void Begin()
    {
        player.Combat.HasSword = false;
        player.Controls.Peaceful = true;
        Mirror.ReplayUnlocked = Mirror.AnchorUnlocked = false;
        lampsOut = true;
        for (int i = 0; i < lanterns.Length; i++) Lamp(i, false);
        foreach (var h in herbs) h.gameObject.SetActive(true);
        toy.gameObject.SetActive(true);
        var turn = Quaternion.Euler(0, beginYaw, 0);
        Stand(begin, begin + turn * Vector3.forward);
        player.Anim.Play(PlayerAnimation.Lie, 0);
        atori.Perch(begin + turn * new Vector3(.62f, 0, .35f), begin);
        story.Tell("wake", () =>
        {
            CombatHud.Say(CombatHud.Word.Chapter);
            var d = Flat(bareAt - bareTree).normalized;
            atori.FlyTo(bareTree + Quaternion.Euler(0, 50, 0) * d * 2.1f, begin);
            Go(Step.Walk, "note_walk");
        });
        Now = Step.Walk;
    }

    void Bare()
    {
        bool there = Far(P, bareAt) < 6;
        var tree = there ? bareTree : folk.tree;
        Stand(there ? bareAt : P, tree);
        bareNow = tree;
        atori.Follow(true);
        story.Tell("bare", () => Go(Step.Meet, "note_voice"));
    }
    Vector3 bareNow;

    // ---- 三つのお願い。どれからでもよい ----
    void Errands()
    {
        hud.PromptAt = null;
        hud.PromptKey = null;
        nag += Time.deltaTime;
        Vector3? next = null;   // まだ済んでいない、いちばん近いもの
        string about = null;
        int left = 0;
        void Want(Vector3 at, string note) { left++; if (!next.HasValue || Far(P, at) < Far(P, next.Value)) { next = at; about = note; } }
        bool Ask(Vector3 at, float high, Texture2D key, float reach = Near)
        {
            if (Far(P, at) > reach || hud.PromptAt.HasValue) return false;
            hud.PromptAt = new Vector3(at.x, high, at.z);
            hud.PromptKey = key;
            if (!player.Controls.Touched) return false;
            hud.PromptAt = null;
            nag = 0;
            atori.Ahead = null;
            return true;
        }
        if (Herbs == herbs.Length && story.Pending("herb") && Ask(folk.uro.transform.position, 1.5f, keyGive)) { Stand(folk.stand, folk.uro.transform.position); story.Tell("herb"); return; }
        if (HasToy && story.Pending("toy") && Ask(folk.mino.transform.position, 1.3f, keyGive)) { Stand(folk.stand, folk.mino.transform.position); story.Tell("toy"); return; }
        foreach (var h in herbs)
        {
            if (!h.gameObject.activeSelf) continue;
            Want(h.position, "note_seek_herb");
            if (!Ask(h.position, .75f, keyHerb)) continue;
            h.gameObject.SetActive(false);
            CombatFx.Petals(h.position + Vector3.up * .3f, Vector3.up, 10, 1.4f);
            CombatSound.Play("petal_drop", .8f);
            story.Note("note_herb" + ++Herbs);
        }
        if (!HasToy)
        {
            Want(toy.position, "note_seek_toy");
            if (Ask(toy.position, .6f, keyPick)) { HasToy = true; toy.gameObject.SetActive(false); CombatSound.Play("garden_wood", .6f); story.Note("note_toy"); }
        }
        for (int i = 0; i < lanterns.Length; i++)
        {
            if (dark[i].w <= 0) continue;
            Want(lanterns[i].position, "note_seek_lamp");
            if (!Ask(lanterns[i].position, 1.9f, keyLight, 2.3f)) continue;
            Lamp(i, true);
            CombatFx.Flash(lanterns[i].position + Vector3.up * 1.9f, 2.2f);
            CombatSound.Play("garden_lamp", .8f);
            story.Note("note_lamp" + ++Lamps);
        }
        if (Herbs == herbs.Length && story.Pending("herb")) Want(folk.uro.transform.position, "note_herb3");
        if (HasToy && story.Pending("toy")) Want(folk.mino.transform.position, "note_toy");
        if (!next.HasValue)
        {
            Scout.Loiter();
            atori.Follow();
            Go(Step.Edge, "note_edge");
            return;
        }
        // 迷っていたら、アトリが先に飛んで教える。最後の一つなら、すぐに向かう。着いたら、済むまでその上を飛んでいる
        if (nag > (left == 1 ? LastWait : LostWait)) { nag = -LostWait; atori.Ahead = next; story.Note(about); atori.Ring(.7f); }
    }

    void Face(Vector3 at) => player.transform.rotation = Quaternion.LookRotation(Flat(at - P));

    void Lamp(int i, bool on)
    {
        var at = lanterns[i].position;
        dark[i] = on ? Vector4.zero : new Vector4(at.x, at.z, 0, 1);
        var m = lampLooks[i].sharedMaterials;
        for (int k = 0; k < m.Length; k++) if (m[k] == (on ? lampOut : lampLit)) m[k] = on ? lampLit : lampOut;
        lampLooks[i].sharedMaterials = m;
        Shader.SetGlobalVectorArray(OutId, dark);
        if (on) player.Effects.Unlit.Remove(lanterns[i]); else player.Effects.Unlit.Add(lanterns[i]);
    }

    // ---- 父の刀 ----
    // 石段につまずいて転ぶ。目の前に、刀が落ちている
    void Stumble()
    {
        atori.Ahead = null;
        atori.Follow(true);
        player.Combat.Health.Restore();
        Stand(bladeAt, bladeAt + Vector3.left);
        fallen.gameObject.SetActive(true);
        fallen.SetPositionAndRotation(bladeAt + new Vector3(-.92f, .085f, .10f), Quaternion.Euler(0, 24, 90));
        Scout.Wait(bladeAt + new Vector3(4.6f, 0, .3f));
        CombatSound.Play("down", .7f);
        CombatSound.Play("land", .6f);
        player.View.Shake(.14f);
        SakuraWorld.Ripple(P, 1.4f);
        Go(Step.Blade);
        story.Tell("blade", Spar);
        player.Anim.Play("Down", .05f);
    }

    void Catch()
    {
        if (player.Combat.HasSword) return;
        fallen.gameObject.SetActive(false);
        player.Combat.HasSword = true;
        story.Face(Vector3.right);
        player.transform.rotation = Quaternion.LookRotation(Vector3.right);
        player.Combat.Draw(false);
        player.Anim.Play("Guard", .03f);
        Scout.Clash(P + new Vector3(1.25f, 0, .05f));
        var at = P + new Vector3(.55f, 1.25f, 0);
        CombatFx.Sparks(at, Vector3.right, 60, 1.5f);
        CombatFx.Flash(at, 3);
        CombatSound.Play("perfect", 1);
        player.View.Shake(.2f);
    }

    void Spar()
    {
        Catch();
        player.Combat.Draw(false);
        player.Anim.Play(PlayerAnimation.Locomotion, .15f);
        player.Controls.Peaceful = false;
        player.Combat.Health.Restore();
        Scout.Floor = Scout.maxHealth * .4f;
        Scout.Deflected(true, P);
        stray.Passive = true;
        Lesson = hits = 0;
        Go(Step.Lesson);
        duel.Spar();
        player.Combat.LockOn();
        Teach(1);
    }

    void Teach(int n)
    {
        Lesson = n;
        lessonTime = 0;
        strikeWait = 1.4f;
        if (n <= 4) { story.Note("lesson" + n, 999); return; }
        story.Hush();
        Scout.Floor = 0;
        stray.Passive = false;
    }

    /// <summary>初めての戦い。斬る・防ぐ・弾く・かわすを、1つずつ。できるか、しばらく経つと次へ進む。Duel が戦いのあいだ毎フレーム呼ぶ</summary>
    public void Train()
    {
        if (Lesson < 1 || Lesson > 4) return;
        float dt = Time.deltaTime;
        lessonTime += dt;
        if (player.Combat.Health.Current < 45) player.Combat.Health.Heal(45 - player.Combat.Health.Current);
        if (Lesson == 1)
        {
            if (Scout.Now == Koyo.Act.Flinch && Scout.ActTime < shownSwing) hits++;
            shownSwing = Scout.Now == Koyo.Act.Flinch ? Scout.ActTime : 99;
            if (hits >= 2 || lessonTime > 14) Teach(2);
            return;
        }
        if (Scout.Now == Koyo.Act.Stalk) strikeWait -= dt;
        if (strikeWait < 0) { strikeWait = 1.5f; Scout.Attack(false, 0); }
        if (lessonTime > 17) Teach(Lesson + 1);
    }

    /// <summary>自動テスト用: 手ほどきを終わらせる</summary>
    public void SkipLesson() => Teach(5);

    void Learned(HitResult r)
    {
        if (Now != Step.Lesson || Lesson < 2 || Lesson > 4) return;
        bool parried = r == HitResult.Parried || r == HitResult.Perfect;
        if (Lesson == 2 && (parried || r == HitResult.Guarded) || Lesson == 3 && parried || Lesson == 4 && r == HitResult.Dodged) Teach(Lesson + 1);
    }

    /// <summary>見切りは、当たる前にかすめただけでも成り立つ</summary>
    void Evaded() { if (Now == Step.Lesson && Lesson == 4) Teach(5); }

    /// <summary>境内の外れの小妖を倒した</summary>
    public void Slain() { if (Now == Step.Lesson) { story.Hush(); Go(Step.First); } }

    float lie;

    // ---- 刀を弾かれ、鏡影が目覚める ----
    /// <summary>第一形態の戦いのあいだ、毎フレーム呼ぶ。場面に入ったら true</summary>
    public bool Disarm(float fought)
    {
        if (Now != Step.Path || !story.Pending("disarm")) return false;
        var hp = player.Combat.Health;
        hp.floor = 1;                                  // ここまでは、倒れる代わりに刀を弾かれる
        fox.Floor = fox.maxHealth * .72f;
        bool enough = fox.Health <= fox.maxHealth * .76f || fought > 45 || hp.Current <= 30;
        if (!enough || fox.Now != FoxBoss.Act.Stalk || !player.Motor.OnGround || player.Motor.Path.HasValue) return false;
        fox.Halt();
        story.Tell("disarm", Awaken);
        player.Combat.HasSword = false;
        var to = Flat(fox.transform.position - P).normalized;
        flyFrom = P + Vector3.up * 1.2f + to * .4f;
        flyTo = P + Vector3.Cross(Vector3.up, to) * 2.3f - to * .5f;
        flyTo.y = .10f;
        lie = Quaternion.LookRotation(Vector3.Cross(Vector3.up, Flat(flyTo - fox.transform.position).normalized)).eulerAngles.y + 18;   // カメラに横向きで落ちる
        spin = 0;
        dropped = true;
        swordBack = false;
        fallen.gameObject.SetActive(true);
        CombatSound.Play("parry", 1);
        CombatFx.Sparks(flyFrom, -to, 50, 1.6f);
        player.View.Shake(.2f);
        return true;
    }

    // 刀が手もとへ戻り、つぐみのそばに、もう一人が残る
    void Return()
    {
        if (swordBack) return;
        swordBack = true;
        dropped = false;
        fallen.gameObject.SetActive(false);
        player.Combat.HasSword = true;
        CombatFx.Flash(P + Vector3.up * 1.1f, 3);
        CombatSound.Play("mirror", 1);
        Mirror.images[0].Appear(P + player.transform.right * 1.15f, player.transform.rotation, null, null, Mirror, Mirror.Solid);
        SakuraWorld.Ripple(Mirror.images[0].transform.position, 1.6f);
    }

    void Awaken()
    {
        Return();
        Mirror.Clear(false);
        Mirror.ReplayUnlocked = true;
        fox.Floor = 0;
        var c = player.Combat;
        c.Health.floor = 0;
        c.Health.Restore();
        c.Draw();
        c.Protect(1.6f);
        fox.Resume();
        c.LockOn();
    }

    // ---- 花がひらいたあと ----
    /// <summary>勝ったあと、毎フレーム呼ぶ。鏡鎮めと旅立ちが済むまで true</summary>
    public bool After()
    {
        if (Now == Step.Done) return false;
        if (Now < Step.Calm) Go(Step.Calm, "note_after");
        time += Time.deltaTime;
        switch (Now)
        {
            case Step.Calm:
                if (time > 3 && Far(P, quay) < 2.6f) { Rise(); break; }
                folk.Tick();
                Remind("note_after");
                break;
            case Step.Hold: Settle(); break;
            case Step.Break: Shatter(); break;
            case Step.Glance: Glance(); break;
            case Step.Wait:
                folk.Tick();
                if (story.Talking) break;
                if (time > 4 && Far(P, folk.uro.transform.position) < 3.6f && !hud.PromptAt.HasValue) { folk.Gather(); story.Tell("depart", () => Go(Step.Leave)); break; }
                Remind("note_uro", 9);
                break;
            case Step.Leave: Leave(); break;
        }
        return Now != Step.Done;
    }

    void Rise()
    {
        Stand(quay, great.position);
        great.gameObject.SetActive(true);
        great.position = new Vector3(great.position.x, GreatDeep, great.position.z);
        risen = 0;
        CombatSound.Play("sink", .8f);
        CombatSound.Play("mirror", .8f);
        Go(Step.Rise);
        story.Tell("rise", () => { risen = 1; Go(Step.Hold); });
    }

    // E を押し続けているあいだだけ進む。離すと、少しずつ戻る
    void Settle()
    {
        bool hold = player.Controls.Holding && Far(P, quay) < 2.6f;
        float dt = Time.deltaTime;
        player.Controls.Rooted = hold;
        if (hold && player.State != PlayerAnimation.Reach)
        {
            player.CancelAction();   // 構えや斬撃の途中でも、手を伸ばす動きに切り替える
            Face(great.position);
            player.Anim.Play(PlayerAnimation.Reach, .25f);
            CombatSound.Play("gather", .6f);
        }
        if (!hold && player.State == PlayerAnimation.Reach) player.Anim.Play(PlayerAnimation.Locomotion, .25f);
        Calmed = Mathf.MoveTowards(Calmed, hold ? 1 : 0, dt / (hold ? Quell : 1.2f));
        hud.PromptAt = new Vector3(great.position.x, 1.5f, great.position.z);
        hud.PromptKey = keyQuell;
        hud.PromptFill = Calmed;
        if (hold) player.View.Stage(P + new Vector3(1.5f - Calmed * .3f, 1.45f, -2.7f + Calmed * .5f), new Vector3(great.position.x, 1.45f, great.position.z), 50, 3);
        if (Calmed < 1) { if (Far(P, quay) > 9) Remind("note_after", 12); return; }
        player.Controls.Rooted = false;
        hud.PromptFill = 0;
        player.Anim.Play(PlayerAnimation.Locomotion, .5f);
        great.gameObject.SetActive(false);
        for (int i = 0; i < shards.Length; i++)
        {
            float a = i * 2.4f, r = 1.6f * Mathf.Sqrt((i + .5f) / shards.Length);
            shardFrom[i] = great.position + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
            shards[i].gameObject.SetActive(true);
            shards[i].position = shardFrom[i];
            shards[i].rotation = Random.rotation;
            shards[i].localScale = Vector3.one * Random.Range(.6f, 1.3f);
        }
        foreach (var g in reflected) g.layer = NoReflect;
        CombatFx.Flash(great.position, 7);
        CombatFx.Petals(great.position, Vector3.back, 90, 6);
        CombatSound.Play("crack", 1);
        CombatSound.Play("break", .8f);
        player.View.Shake(.16f);
        Go(Step.Break);
    }
    const int NoReflect = 8;

    // 砕けた鏡は、つぐみの胸へ吸い込まれる。岸の大桜は咲いたまま、水面からだけ消える
    void Shatter()
    {
        player.Controls.Mute(time > 2 ? 0 : 4);
        var heart = P + Vector3.up * 1.15f;
        for (int i = 0; i < shards.Length; i++)
        {
            if (!shards[i].gameObject.activeSelf) continue;
            float u = Mathf.Clamp01((time - .35f - i * .022f) / 1.1f), k = u * u * (3 - 2 * u);
            var burst = (shardFrom[i] - great.position) * .5f + Vector3.back * .4f;
            shards[i].position = Vector3.Lerp(shardFrom[i] + burst * Mathf.Min(1, time * 3), heart, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .5f);
            shards[i].Rotate(new Vector3(130, 210, 90) * Time.deltaTime);
            if (u >= .8f) shards[i].localScale *= Mathf.Exp(-9 * Time.deltaTime);
            if (u < 1) continue;
            shards[i].gameObject.SetActive(false);
            CombatFx.Mote(heart);
        }
        if (time < 2) player.View.Stage(P + new Vector3(1.9f, 1.5f, -2.3f), P + new Vector3(-.1f, 1.15f, .8f), 50, 99);
        else player.View.Stage(shoreEye, new Vector3(folk.tree.x, 1.0f, folk.tree.z), 56, 99);
        if (time - Time.deltaTime < 2 && time >= 2)
        {
            player.View.Cut();
            Mirror.AnchorUnlocked = true;
            CombatHud.Say(CombatHud.Word.Gift);
            CombatSound.Play("win", .7f);
        }
        if (time > BreakTime + 1.4f) { foreach (var s in shards) s.gameObject.SetActive(false); story.Tell("quelled", () => Go(Step.Glance)); }
    }
    /// <summary>大桜と、その映り込みがよく見える所</summary>
    Vector3 shoreEye => new Vector3(quay.x + 3.4f, 1.15f, quay.z + 2.6f);

    /// <summary>足もとから手前まで、水がひらけている所</summary>
    Vector3 open => folk.shore + new Vector3(2.0f, 0, .2f);

    // 背を向けて歩き出すと、水の中の一人だけが残って、背中を見つめる
    void Glance()
    {
        var away = new Vector3(-.35f, 0, -1).normalized;
        if (!watching)
        {
            watching = true;
            Stand(open, open + away);   // 本人の足もとから手前まで、水がひらけている所
            story.Reflect(true);
            story.twin.SetPositionAndRotation(P, Quaternion.LookRotation(away));
            player.View.Cut();
        }
        player.Controls.Mute(-1);
        if (time > .7f) player.Controls.March(away);
        var side = Vector3.Cross(Vector3.up, away);
        player.View.Stage(open - away * 3.7f + side * .3f + Vector3.up * .95f, open - Vector3.up * .22f, 50, 99);
        story.Still = true;   // 水が静まり、映り込みがはっきりする
        if (time < GlanceTime) return;
        story.Still = false;
        watching = false;
        story.Reflect(false);
        player.View.Behind();
        Go(Step.Wait, "note_anchor");
    }

    // 満開の桜の下を歩いていき、暗転して章の名が出る
    /// <summary>自動テスト用: 終わったら第二章へ続ける</summary>
    public static bool Onward { get; set; }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkChapter(int n);
#else
    static void SkChapter(int n) { }
#endif

    void Leave()
    {
        var way = new Vector3(.25f, 0, -1).normalized;
        if (!watching) { watching = true; player.transform.rotation = Quaternion.LookRotation(way); player.View.Cut(); lent = false; }
        hud.Hidden = true;
        player.Controls.Mute(0);
        if (time < 6.2f) player.Controls.March(way);
        player.View.Stage(folk.stand + new Vector3(-.4f, 1.0f, 3.6f), P + Vector3.up * (1.5f + time * .16f), 50, 99);
        hud.Fade = Mathf.Min(Mathf.InverseLerp(4.2f, 5.8f, time), Mathf.InverseLerp(LeaveTime + 1.5f, LeaveTime, time));
        if (time > 5.9f && !lent) { lent = true; CombatHud.Say(CombatHud.Word.Fin); CombatSound.Play("win", .6f); }
        if (time > LeaveTime && lent && Far(P, folk.stand) > .5f) folk.Gather();
        // 暗いまま、第二章へ。自動テストは、頼まれたときだけ続ける
        if (time > LeaveTime && (Onward || !player.Controls.scripted))
        {
            SkChapter(2);
            SuikyoStory.Onward = true;
            CombatTime.Clear();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Suikyo");
            Go(Step.Done);
            return;
        }
        if (time < LeaveTime + 1.5f) return;
        watching = hud.Hidden = false;
        hud.Fade = 0;
        player.View.Behind();
        Go(Step.Done);
    }

    // ---- 会話の行に合わせた動き ----
    void Line(string scene, int i)
    {
        switch (scene)
        {
            case "wake": if (i == 3) player.Anim.Play(PlayerAnimation.Sit, .35f); break;
            case "bare": overlay = i == 1 ? 1 : 0; break;
            case "meet": if (i == 11) Kneel(false); break;
            case "toy": if (i == 0) Show(); break;
            case "blade": if (i == 2) Catch(); break;
            case "disarm": if (i == 3) Return(); break;
            case "fall":
                if (i == 7) seal.Loosen();
                if (i == 9) Hold();
                if (i == 10) fox.Vanish(5.5f);
                break;
            case "thanks": if (i == 2) Kneel(true); if (i == 4) Up(); break;
        }
    }

    void Ended(string scene)
    {
        overlay = 0;
        if (scene == "wake") player.Anim.Play(PlayerAnimation.Locomotion, .45f);
        if (scene == "toy") toy.gameObject.SetActive(false);
        if (scene == "disarm") dropped = false;
        if (kneeling) Up();
    }

    // 眠るマメのそばに膝をつく
    void Kneel(bool water)
    {
        var m = folk.mame.transform.position;
        var d = Flat(folk.stand - m).normalized;
        Stand(m + d * KneelFar, m);
        story.Face(-d);
        player.Anim.Play(PlayerAnimation.Sit, 0);
        cup.SetActive(water);
        kneeling = true;
    }

    Vector3 FoxAhead => Flat(fox.Paw(0) + fox.Paw(1) - fox.Paw(2) - fox.Paw(3)).normalized;

    // 妖狐の前足のそばに膝をついて、手を握る
    void Hold()
    {
        // 顔の反対側にひざをつく。近いほうの前足を取る
        var side = Flat(fox.Paw(0) - fox.Paw(1)).normalized;
        float s = Vector3.Dot(P - fox.transform.position, side) >= 0 ? 1 : -1;
        var paw = Flat(fox.Paw(s > 0 ? 0 : 1));
        var d = (side * s + FoxAhead * .45f).normalized;
        Stand(paw + d * .62f, paw);
        story.Face(-d);
        player.Anim.Play(PlayerAnimation.Sit, 0);
        kneeling = true;
    }

    void Up()
    {
        kneeling = false;
        cup.SetActive(false);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        if (story.Scene is "meet" or "thanks") { Stand(folk.stand, folk.Middle); story.Face(folk.Middle - folk.stand); }
    }

    void Show()
    {
        toy.gameObject.SetActive(true);
        var m = folk.mino.transform;
        m.rotation = Quaternion.LookRotation(Flat(P - m.position));
        toy.localScale = Vector3.one * ToyShown;   // 境内では、見つけやすいように大きめに置いてある
        toy.SetPositionAndRotation(m.TransformPoint(0, .46f, .52f), m.rotation);
    }

    // ---- 毎フレーム: 会話の最中も動くもの ----
    void Update()
    {
        float dt = Time.deltaTime;
        if (Now == Step.None || Now == Step.Done && !veil) return;
        // 飛ばされた刀は、回りながら落ちて、水の上で淡く光る
        if (dropped)
        {
            spin = Mathf.Min(1, spin + dt / .75f);
            fallen.position = Vector3.Lerp(flyFrom, flyTo, spin) + Vector3.up * (Mathf.Sin(spin * Mathf.PI) * 1.3f);
            fallen.rotation = Quaternion.Euler(0, lie + (1 - spin) * 200, 90 + (1 - spin) * 900);
            if (spin >= 1 && spin - dt / .75f < 1 && !lent) { lent = true; SakuraWorld.Ripple(flyTo, 1.6f); CombatSound.Play("splash", .4f); }
        }
        else if (Now == Step.Path) lent = false;
        if (Now == Step.Rise || Now == Step.Hold)
        {
            float was = risen;
            risen = Mathf.MoveTowards(risen, 1, dt / RiseTake);
            float u = risen * risen * (3 - 2 * risen);
            great.position = new Vector3(great.position.x, Mathf.Lerp(GreatDeep, GreatHigh, u) + (risen >= 1 ? .04f * Mathf.Sin(Time.time * 1.3f) : 0), great.position.z);
            if (was < 1) { player.View.Shake(.03f); if (Random.value < dt * 5) SakuraWorld.Ripple(great.position + Vector3.right * Random.Range(-1.6f, 1.6f), 1.2f); }
            face.SetFloat(EmitId, .9f + Calmed * 1.6f + .08f * Mathf.Sin(Time.time * 2));
            greatFace.SetPropertyBlock(face);
        }
        mote -= dt;
        if (mote < 0)
        {
            mote = .22f;
            if (Now == Step.Errand)
            {
                foreach (var h in herbs) if (h.gameObject.activeSelf && Random.value < .5f) CombatFx.Mote(h.position + Random.insideUnitSphere * .25f + Vector3.up * .3f);
                if (!HasToy) CombatFx.Beacon(toy.position);
            }
            if (fallen.gameObject.activeSelf && (!dropped || spin >= 1)) CombatFx.Mote(fallen.position + fallen.forward * Random.Range(0, .8f) + Vector3.up * .05f);
            if (story.Talking && story.Scene == "blade" && player.Combat.HasSword) CombatFx.Mote(player.Combat.Sword.Middle);
            if (story.Talking && story.Scene == "fall" && kneeling) CombatFx.Petals(P + player.transform.forward * .5f + Vector3.up * 1.1f, Vector3.up, 1, .3f);
        }
        // 手水鉢の枝が、目の前の枝に一瞬だけ重なる
        if (overlay > 0 && !veil) { veil = hud.Paint(branch); veil.rectTransform.sizeDelta = new Vector2(1900, 1900f * branch.height / branch.width); }
        if (veil) veil.color = new Color(1, 1, 1, Mathf.MoveTowards(veil.color.a, overlay > 0 && story.LineTime < 1.5f ? .62f : 0, dt * 1.1f));
    }
}
