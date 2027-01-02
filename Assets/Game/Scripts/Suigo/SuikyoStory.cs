using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 第二章「水鏡の迷宮」の物語の進行。幕ごとの流れは SuikyoStory.Opening / Lessons / Maze / Finale に、構図は SuikyoStory.Stage に分けてある。
/// 幕の始まりがそのままチェックポイントで、倒れたときも、次に遊ぶときも、その幕の初めの姿(World)を作り直してから始める。
/// 地形・水・仕掛けは Suikyo、人物は Actor、戦いは Orochi と MioFighter が受け持ち、ここはその順番と条件だけを決める。
/// </summary>
[DefaultExecutionOrder(105)]
public partial class SuikyoStory : StoryStage
{
    public enum Maku { Road, Thirst, Thieves, River, Intake, Lesson1, Lesson2, Lesson3, Lesson4, Lesson5, Lesson6, Supper, Maze, Torii, Under, Gate, Weir, Heart, Flood, Feast, Calm, Depart, Done }
    [Serializable] public class Prop { public string name; public Transform at; }
    [Serializable] public class Talker { public RigActor who; public Hook hook; }
    [Serializable] public class Air { public string name; public SakuraWorld.Mood mood; public float sun = 1.6f; public Vector3 toSun; public Color light = Color.white; public Material sky; }

    public Suikyo chapter;
    public Story story;
    public PlayerController player;
    public CombatHud hud;
    public Guide guide;
    public Shutter shutter;
    public Swing bridge, ladder, pier;
    [Header("人物")] public Atori atori;
    public HumanActor mio;
    public MioFighter spar;
    public RigActor nagi, shizuku, kasa, otter, crab, koi;
    public Talker[] folk;
    [Header("大蛇と水龍")] public Orochi orochi;
    public LongBody ryu;
    [Tooltip("大蛇の手下")] public KoyoPack thieves;
    public Prop[] props;
    public Hook side;                       // 脇の水路の戸
    public Air[] airs;
    public Light sun;
    public GameObject bokken;
    public LineRenderer pour;               // 柄杓から器へ落ちる水
    public GameObject[] rain;               // 水の壁など、出し入れする水
    public Transform[] shards;
    public Texture2D keyQuell, memory;
    public Vector3[] ferryLand;

    const string Flag = "ch2.act.";
    /// <summary>自動テスト用: 物語を出さず、地形と仕掛けだけで進める</summary>
    public static bool Silent { get; set; }

    public bool Active { get; private set; }
    public Maku Now { get; private set; }
    /// <summary>左上の目的の名前。null なら出さない</summary>
    public string Goal { get; private set; }
    /// <summary>演出の最中か(操作を受け付けない)</summary>
    public bool Filming { get; private set; }
    /// <summary>この章を始めてからの、やり直しの回数</summary>
    public int Retries { get; private set; }
    /// <summary>自動テスト用: いまの演出を飛ばす</summary>
    public bool PressSkip { get; set; }
    /// <summary>確認用: いまの幕の中の、どこまで来たか</summary>
    public string Beat { get; private set; } = "";
    public event Action<Maku> Began;

    readonly Dictionary<string, Transform> things = new Dictionary<string, Transform>();
    readonly Dictionary<string, Hook> hung = new Dictionary<string, Hook>();
    Coroutine run;
    bool waiting = true;
    SakuraWorld.Mood day;
    float tallEye;

    SuikyoWater Water => chapter.water;
    MirrorSelf Mirror => player.Combat.Mirror;
    Vector3 P => player.transform.position;
    Transform T(string n) => things[n];
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude;
    static Vector3 G(float x, float y, float z) => Actor.Snap(new Vector3(x, y, z));

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkResume(int act);
#else
    static void SkResume(int act) { }
#endif

    void Awake()
    {
        foreach (var p in props) things[p.name] = p.at;
        story.stage = this;
        Active = !Silent;
        story.Off = Silent;
        chapter.story = this;
    }

    IEnumerator Start()
    {
        foreach (var f in folk) { var me = f; f.hook.Ready = () => Active && me.who.Shown && !Filming && !Foe.AnyFighting && SayOf(me) != null; f.hook.Used += () => Chat(me); }
        side.Ready = () => Active && Now == Maku.Gate && pier.Done && !opened;
        side.Used += () => opened = true;
        orochi.Held = () => pressed;
        yield return null;
        if (!Active) { Vacant(); yield break; }
        chapter.sluice.gameObject.SetActive(false); chapter.feast.gameObject.SetActive(false); chapter.calm.gameObject.SetActive(false);
        day = chapter.day;
        tallEye = mio.eye;
        thieves.Passive = true;
        if (Onward || fresh) Save?.ClearFlags(Flag);   // 第一章から続けて来たときは、いつも初めから
        Now = Saved();
        SkResume((int)Now);
        World(Now);
        if (Onward) { Onward = false; hud.Fade = 1; player.Session.Begin(); Side(Dawn()); }
        // 起動画面では、始めるのを待つ
        while (!(player.Session.Started || player.Controls.scripted)) yield return null;
        waiting = false;
        run = StartCoroutine(Unfold(Run()));
    }

    // 物語を使わないときは、人物も小物も出さない
    void Vacant()
    {
        foreach (var a in new Actor[] { mio, nagi, shizuku, kasa, otter, crab, koi }) a.Show(false);
        foreach (var f in folk) f.who.Show(false);
        foreach (var p in props) if (p.name is not ("柱の傾き" or "逆さの社")) p.at.gameObject.SetActive(false);
        orochi.Appear(false); ryu.Shown = false; pour.enabled = false; atori.gameObject.SetActive(false);
        foreach (var s in shards) s.gameObject.SetActive(false);
        side.gameObject.SetActive(false);
        Wood(false);
    }

    // ---- 途中からの再開 ----
    static ProgressState Save => GameProgress.I ? GameProgress.I.State : null;
    static Maku Saved()
    {
        // 幕の印は章を終えたときに消える。クリア済みでも残っていれば、二周目の途中
        if (Save == null) return Maku.Road;
        for (var a = Maku.Depart; a > Maku.Road; a--) if (Save.HasFlag(Flag + a)) return a;
        return Maku.Road;
    }

    /// <summary>第一章を終えて、そのまま続けて来たか。シーンをまたいで渡す</summary>
    public static bool Onward { get; set; }
    bool fresh;
    IEnumerator Dawn() { yield return Pause(.6f); for (float t = 1; t > 0; t -= Time.deltaTime / 1.6f) { hud.Fade = t; yield return null; } hud.Fade = 0; }

    /// <summary>起動画面から: 第二章を初めからやり直す</summary>
    public void Restart()
    {
        if (!waiting) return;
        fresh = true;
        if (things.Count == 0 || day == null) return;   // まだ組み上がっていなければ、始まるときに消す
        Save?.ClearFlags(Flag);
        // 途中の幕の姿で待っていたあいだに開いた仕掛けを閉じ、参道の入り口へ戻す
        shutter.Bar(); bridge.Raise(); ladder.Raise(); pier.Raise();
        Now = Maku.Road;
        World(Now);
        var (at, to) = Entry(Now);
        Put(at, to);
        SkResume(0);
    }

    /// <summary>確認用: 幕の名前で移る</summary>
    public void Jump(string act)
    {
        if (!Active || !Enum.TryParse(act, true, out Maku a)) return;
        if (waiting) { Now = a; World(a); return; }
        Begin(a);
    }

    void Begin(Maku a) { Stop(); Now = a; World(a); run = StartCoroutine(Unfold(Run())); }
    // 大蛇の知らせを聞くのをやめる手続き。戦いが済んだときも、途中で止めたときも、ここから一度だけ外す
    Action unhook;
    void Unhook() { var off = unhook; unhook = null; off?.Invoke(); }
    void Stop() { Unhook(); if (run != null) StopCoroutine(run); foreach (var l in loose) if (l != null) StopCoroutine(l); loose.Clear(); run = null; Quiet(); }
    readonly List<Coroutine> loose = new List<Coroutine>();
    Coroutine Side(IEnumerator e) { var c = StartCoroutine(Unfold(e)); loose.Add(c); return c; }

    /// <summary>倒れたとき。画面が暗いうちに、いまの幕の初めへ戻す</summary>
    public void Retry()
    {
        Retries++;
        Begin(Now);
    }

    IEnumerator Run()
    {
        while (Now != Maku.Done)
        {
            Beat = "";
            Began?.Invoke(Now);
            if (Now > Maku.Road) { Save?.SetFlag(Flag + Now); SkResume((int)Now); }   // 起動画面の「続きから」が、次に開いたときすぐ出るように
            yield return Now switch
            {
                Maku.Road => Road(), Maku.Thirst => Thirst(), Maku.Thieves => Thieves(), Maku.River => River(), Maku.Intake => Intake(),
                Maku.Lesson1 => Lesson1(), Maku.Lesson2 => Lesson2(), Maku.Lesson3 => Lesson3(), Maku.Lesson4 => Lesson4(), Maku.Lesson5 => Lesson5(), Maku.Lesson6 => Lesson6(),
                Maku.Supper => Supper(), Maku.Maze => Maze(), Maku.Torii => Torii(), Maku.Under => Under(), Maku.Gate => Gate(), Maku.Weir => Weir(), Maku.Heart => Heart(),
                Maku.Flood => Flood(), Maku.Feast => Feast(), Maku.Calm => Calm(), _ => Depart(),
            };
            Now++;
        }
        Save?.SetFlag("story.ch2.done");
        Save?.ClearFlags(Flag);
        Goal = "end";
        SkResume(0);
        yield return HyakkiStory.Travel(hud, player);   // 第三章へ
    }

    // 途中で止めても、操作や表示が残らないようにする
    void Quiet()
    {
        EndGlimpse();
        Filming = false;
        hud.Hidden = false;
        hud.PromptFill = 0;
        player.Controls.Rooted = false;
        player.Combat.Health.floor = 0;
        pour.enabled = false;
        spar.On(false);
        orochi.Appear(false);
        ryu.Shown = pressed = false;
        foreach (var r in rain) r.SetActive(false);
        thieves.Settle();
        if (player.Anim.Posed) player.Anim.Play(PlayerAnimation.Locomotion, .1f);
    }

    // ---- 幕の始まりの姿 ----
    /// <summary>その幕を始めるときの、人・仕掛け・水・空・つぐみの立つ所。前の幕から続けて来ても、途中から始めても、同じ姿になる</summary>
    void World(Maku a)
    {
        foreach (var p in props) p.at.gameObject.SetActive(false);
        foreach (var s in shards) s.gameObject.SetActive(false);
        foreach (var x in new Actor[] { mio, nagi, shizuku, kasa, otter, crab, koi }) x.Show(false);
        nagi.Performing = shizuku.Performing = -1;
        nagi.Drink = shizuku.Drink = 0; nagi.Wave = shizuku.Wave = nagi.Asleep = shizuku.Asleep = false; nagi.Mood = shizuku.Mood = 0;
        mio.Armed = true; mio.Rest = true; mio.eye = tallEye;
        orochi.Appear(false); ryu.Shown = false; pour.enabled = false;
        player.Combat.Mirror.Clear(true);
        player.Combat.Health.Restore();
        atori.gameObject.SetActive(true); atori.Ahead = null; atori.Follow(true);
        opened = a > Maku.Gate; pressed = false;
        Wood(a >= Maku.Lesson1 && a <= Maku.Supper);

        if (a >= Maku.Thirst && !shutter.Unbarred) shutter.unbar.Use();
        if (a >= Maku.Torii) { bridge.Go(); ladder.Go(); }
        if (a > Maku.Gate) pier.Go();
        T("板").gameObject.SetActive(a <= Maku.Thirst);
        T("石蓋").gameObject.SetActive(a <= Maku.Torii); T("石蓋").position = lid;
        T("点検板").gameObject.SetActive(a <= Maku.Under);
        T("地蔵").gameObject.SetActive(true); T("格子窓").gameObject.SetActive(true);
        T("溝").gameObject.SetActive(true); T("溝の水").gameObject.SetActive(a > Maku.Gate);
        T("柱の傾き").gameObject.SetActive(true);
        T("柱の傾き").localRotation = Quaternion.Euler(a > Maku.Intake ? new Vector3(7, 0, 5) : Vector3.zero);
        T("留め綱1").gameObject.SetActive(a <= Maku.Weir); T("留め綱2").gameObject.SetActive(a <= Maku.Weir);
        T("ころがる綱").gameObject.SetActive(false);
        T("逆さの社").gameObject.SetActive(a <= Maku.Calm);
        T("桶の山").gameObject.SetActive(a is Maku.Weir or Maku.Heart);
        T("足場").gameObject.SetActive(true); T("足場").localRotation = Quaternion.identity;

        Water.Limit = a <= Maku.Flood ? Halted : 99;
        if (a is Maku.Heart or Maku.Flood) Water.Begin(Halted);
        else if (Water.Flooded != a > Maku.Flood || Water.Clock > 0 && a < Maku.Flood) Water.Set(a > Maku.Flood);
        Sky(a is Maku.Supper ? "夕" : a == Maku.Feast ? "夜" : a is Maku.Calm or Maku.Lesson1 or Maku.Lesson2 or Maku.Lesson3 ? "朝" : "昼");
        People(a);
        var (at, to) = Entry(a);
        if (a != Maku.Road || run != null) Put(at, to);
        Goal = null;
    }
    static readonly Vector3 lid = new Vector3(8, 3.02f, 14.9f);
    /// <summary>堰を外してから、大蛇との決着まで、水を止めておく時刻(脇の流れまで)</summary>
    const float Halted = 4;

    /// <summary>幕を始める場所と、向く先</summary>
    (Vector3, Vector3) Entry(Maku a) => a switch
    {
        Maku.Road => (chapter.Find("sando").at, new Vector3(-6, 10, -100)),
        Maku.Thirst => (chapter.Find("hill").at, new Vector3(-8, 2, 14)),
        Maku.Thieves => (new Vector3(-99, 5.5f, 20), new Vector3(-88, 4.3f, 18)),
        Maku.River => (new Vector3(-66, .95f, -10), Divide),
        Maku.Intake => (new Vector3(-62, .95f, -3), Arena),
        Maku.Lesson1 => (Sand + new Vector3(-1.6f, 0, -2.6f), Sand),
        Maku.Lesson2 => (Sand + new Vector3(-1.6f, 0, -2.6f), Sand),
        Maku.Lesson3 => (Slope[0], Slope[^1]),
        Maku.Lesson4 => (Stake + new Vector3(1.6f, 0, -1.4f), Stake),
        Maku.Lesson5 or Maku.Lesson6 => (Grove + new Vector3(0, 0, -3), Grove),
        Maku.Supper => (Fire + new Vector3(-1.25f, 0, .5f), Fire),
        Maku.Maze => (Mill + new Vector3(-3.0f, 0, 1.4f), Mill),
        Maku.Torii => (new Vector3(84, 6.3f, 13.6f), new Vector3(70, 5, 11)),
        Maku.Under => (new Vector3(8.6f, 3.05f, 9.6f), new Vector3(8, 3, 15)),
        Maku.Gate => (new Vector3(-24.6f, 3.7f, 73.2f), new Vector3(-25, 8, 83)),
        Maku.Weir => (new Vector3(63, 8, 88), new Vector3(78, 8, 88)),
        Maku.Heart => (Shore, orochi.Neck),
        Maku.Flood => (Shore, new Vector3(76, 8, 84)),
        Maku.Feast => (chapter.Find("village").at, Mill),
        Maku.Calm => (new Vector3(-80.5f, 3.2f, 28.6f), new Vector3(-60, 3, 27)),
        _ => (chapter.Find("shrine").at, new Vector3(0, 4, 16)),
    };

    void Put(Vector3 at, Vector3 toward)
    {
        var d = Flat(toward - at);
        chapter.Move(Actor.Snap(at), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        if (atori.Now == Atori.Mode.Follow) atori.Follow(true);
    }

    void Sky(string name)
    {
        var a = Array.Find(airs, x => x.name == name);
        chapter.day = a.mood ?? day;
        chapter.sunPower = a.sun;
        sun.transform.rotation = Quaternion.LookRotation(-a.toSun.normalized);
        sun.color = a.light;
        RenderSettings.skybox = a.sky;
        bool night = name == "夜";
        T("宴の灯").gameObject.SetActive(night);
        chapter.Glow = night ? T("宴の灯") : null;
        chapter.Refresh();
    }

    /// <summary>木刀に持ち替える。父の刀は、小屋の柱に立て掛けてある</summary>
    void Wood(bool on)
    {
        var s = player.Combat.Sword;
        foreach (var r in s.blade.GetComponentsInChildren<Renderer>(true)) r.enabled = !on;
        foreach (var r in s.saya.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(s.blade)) r.enabled = !on;
        foreach (var r in bokken.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        Wooden = on;
    }
    public bool Wooden { get; private set; }

    // ---- 流れを書くための道具 ----
    // 入れ子の流れを1本にして動かす。止めたときに、内側だけが動き続けることがない
    static IEnumerator Unfold(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            if (!top.MoveNext()) { stack.Pop(); continue; }
            if (top.Current is IEnumerator inner) stack.Push(inner);
            else yield return top.Current;
        }
    }

    IEnumerator Until(Func<bool> done) { while (!done()) yield return null; }
    IEnumerator Reach(Vector3 at, float r) => Until(() => Far(P, at) < r && Mathf.Abs(P.y - at.y) < 3.5f && player.Motor.OnGround && !chapter.Rescuing);
    IEnumerator Pause(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

    IEnumerator Talk(string scene)
    {
        while (chapter.Rescuing || story.Talking || !player.Motor.OnGround && !player.Motor.Path.HasValue) yield return null;
        if (!story.Tell(scene)) yield break;
        while (story.Talking) yield return null;
    }

    static bool Pressed()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return k != null && k.enterKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame;
    }

    /// <summary>操作を止めて見せる場面。frame には 0 から始まる秒数が毎フレーム渡り、飛ばしても、終わりの姿で必ず一度は呼ばれる</summary>
    IEnumerator Film(float seconds, Action<float> frame, int face = -1)
    {
        Filming = hud.Hidden = true;
        PressSkip = false;
        player.CancelAction();
        player.View.Cut();
        float t = 0;
        while (t < seconds)
        {
            player.Controls.Mute(face);
            player.Combat.Protect(.6f);
            frame(t);
            yield return null;
            if (!player.Session.Playing && !player.Controls.scripted) continue;
            t += Time.deltaTime;
            if (t > .3f && (PressSkip || Pressed())) break;
        }
        PressSkip = false;
        frame(seconds);
        player.Controls.Mute(face);
        Filming = hud.Hidden = false;
        player.View.Behind();
    }
    void Shoot(Vector3 at, Vector3 look, float fov = 40) { if ((look - at).magnitude > 4) look = at + (look - at).normalized * 1.3f; player.View.Stage(at, look, fov, 99); }

    /// <summary>暗くして、そのあいだに場面を替え、明ける</summary>
    IEnumerator Dark(Action change, float slow = .7f)
    {
        Filming = true;
        for (float t = 0; t < 1; t += Time.deltaTime / slow) { player.Controls.Mute(-1); player.Combat.Protect(.6f); hud.Fade = t; yield return null; }
        hud.Fade = 1;
        change();
        for (int i = 0; i < 3; i++) { player.Controls.Mute(-1); yield return null; }
        for (float t = 1; t > 0; t -= Time.deltaTime / slow) { player.Controls.Mute(-1); hud.Fade = t; yield return null; }
        hud.Fade = 0;
        Filming = false;
    }

    /// <summary>次の幕の姿へ、暗転して移る</summary>
    IEnumerator Turn(Maku next) => Dark(() => { Quiet(); Filming = true; World(next); }, .9f);

    // つぐみを a の前へ向かせる
    void Face(Vector3 to) { var d = Flat(to - P); if (d.sqrMagnitude > .01f) player.transform.rotation = Quaternion.LookRotation(d); }

    // ---- 里の住人 ----
    void People(Maku a)
    {
        bool night = a == Maku.Feast;
        for (int i = 0; i < folk.Length; i++)
        {
            var (at, to) = Seat(i, a);
            bool here = !(a is Maku.Intake or Maku.Lesson5 && i < 3);
            if (!here) { folk[i].who.Show(false); continue; }
            folk[i].who.Mood = a >= Maku.Flood ? 1 : -.5f;
            folk[i].who.Place(at, to);
            folk[i].hook.transform.position = folk[i].who.transform.position;
        }
        T("屋台").gameObject.SetActive(night);
    }

    // 幕ごとの立つ所。渇いているあいだは軒先で桶をのぞき、水が戻れば岸や店へ出てくる
    static (Vector3, Vector3) Seat(int i, Maku a)
    {
        if (a >= Maku.Flood && a != Maku.Feast) return i switch { 0 => (new Vector3(-104.5f, 5.6f, 18.5f), Wheel), 1 => (new Vector3(-88.4f, 5.0f, 28.6f), new Vector3(-80, 3, 29)), 2 => (new Vector3(-111.5f, 5.6f, 25.2f), new Vector3(-104, 5, 22)), 3 => (new Vector3(-104.4f, 5.6f, 31.6f), new Vector3(-108, 5, 24)), _ => (new Vector3(-101.4f, 5.6f, 24.6f), Wheel) };
        if (a == Maku.Feast) return i switch { 0 => (new Vector3(-112.4f, 5.6f, 26.9f), new Vector3(-107, 5, 22)), 1 => (new Vector3(-104.0f, 5.6f, 28.6f), new Vector3(-108, 5, 22)), 2 => (new Vector3(-103.2f, 5.6f, 24.2f), new Vector3(-108, 5, 22)), 3 => (new Vector3(-84.6f, 4.2f, 28.4f), new Vector3(-79, 3, 29)), _ => (new Vector3(-109.8f, 5.6f, 29.6f), new Vector3(-107, 5, 22)) };
        return i switch { 0 => (new Vector3(-114.0f, 5.6f, 24.2f), new Vector3(-115, 5, 22)), 1 => (new Vector3(-96.4f, 5.6f, 29.2f), new Vector3(-95, 5, 30.4f)), 2 => (new Vector3(-113.6f, 5.6f, 17.4f), Wheel), 3 => (new Vector3(-105.0f, 5.7f, 34.6f), new Vector3(-108, 5, 24)), _ => (new Vector3(-111.2f, 5.6f, 29.6f), new Vector3(-108, 5, 24)) };
    }

    string SayOf(Talker t)
    {
        int i = Array.IndexOf(folk, t);
        if (Now is Maku.Intake or Maku.Lesson5 or Maku.Lesson6) return null;
        string[] s = Now < Maku.Intake ? new[] { "npc_dry_a", "npc_dry_b" } : Now < Maku.Flood ? new[] { "npc_lost_a", "npc_lost_b" } : Now == Maku.Flood ? new[] { "npc_wet_a", "npc_wet_b" } : Now == Maku.Feast ? new[] { "npc_feast_a", "npc_feast_b", "npc_feast_c" } : new[] { "npc_dawn_a", "npc_dawn_b" };
        return s[i % s.Length];
    }
    void Chat(Talker t) { t.who.Stay(P); t.who.Gaze = player.transform.position + Vector3.up * 1.3f; t.who.Speak(); chatter = t.who; chatFor = 2.4f; story.Note(SayOf(t), 4.5f); CombatSound.Play("bell", .25f); Chats++; }
    RigActor chatter;
    float chatFor;
    public int Chats { get; private set; }

    void Update()
    {
        if (!Active) return;
        if (chatFor > 0) { chatFor -= Time.deltaTime; chatter.Speak(); }
        // 近くにいるあいだ、つぐみの方を見る
        if (story.Talking || Filming) return;
        foreach (var f in folk) if (f.who.Shown) f.who.Gaze = Far(P, f.who.transform.position) < 5 ? P + Vector3.up * 1.3f : (Vector3?)null;
        foreach (var a in new Actor[] { nagi, shizuku, mio }) if (a.Shown) a.Gaze = Far(P, a.transform.position) < 6 ? P + Vector3.up * 1.3f : (Vector3?)null;
    }
}
