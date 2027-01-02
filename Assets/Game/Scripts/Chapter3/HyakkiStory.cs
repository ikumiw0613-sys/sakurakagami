using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三章「百鬼夜行」の物語の進行。第一幕・第二幕の流れは Pass / White / Letters / Village、第三幕から第八幕までは Raid / Market / Plain / Bamboo / Mine / Gorge、
/// 第九幕から第十一幕までは Return / Assault / Keep / King、構図は Stage と Shots、道具は Tools と War、始まりの姿は Later(第三幕から)と Siege(第九幕から)に分けてある。
/// 幕の始まりがそのままチェックポイントで、倒れたときも、次に遊ぶときも、その幕の初めの姿(World)を作り直してから始める。
/// 第十二幕と第十三幕は Festival / Street / Parting / Upper、その始まりの姿は Fest。次の章は End から続ける(Upper の After)。
/// </summary>
[DefaultExecutionOrder(105)]
public partial class HyakkiStory : StoryStage
{
    /// <summary>
    /// 幕。名前は保存の印に使うので、変えない。Free は夕方の里(屋敷へ夕餉に向かう)、End は、章を終えたあと
    /// </summary>
    public enum Maku
    {
        Stairs, Tea, Avenue, Letters, Cliff, Slide, Brawl, Broker, Gate, Drum, Free,
        Supper, Bunk, Raid, Roof, Sortie, Pardon,                 // 第三幕 03-08〜03-11
        Castle, Market, Chores,                                   // 第四幕 03-12〜03-14
        Bridge, Flasks, Rapids, Serpent, Cart,                    // 第五幕 03-15〜03-18
        Bamboo, Wagon, Stage, Spider, Watch,                      // 第六幕 03-19〜03-23
        Iron, Furnace, Ox, Reply,                                 // 第七幕 03-24〜03-27
        Leftover, Wings, Crow, Tiles,                             // 第八幕 03-28〜03-31
        Camp,                                                     // 前の段階の終わりだった所。いまは通らず、確認用に里を歩くときだけ使う
        Rematch, Mud, Pretend, Hearth, Eve, Fan,                  // 第九幕 03-32〜03-35
        Courier, Vanguard, Lunch, Dragon, Keep1, Keep2, Keep3,    // 第十幕 03-36〜03-40
        Table, Club, Fists, Beat,                                 // 第十一幕 03-41〜03-45
        Edge,                                                     // 前の段階の終わりだった所。Camp と同じで、いまは通らない。番号は保存の目印に使うので、幕は後ろへ足す
        Home, Offday, Street, Wall, Pin, Dance, Hill,             // 第十二幕 03-46〜03-52
        Mats, Fee, Crane, Upper, Steps,                           // 第十三幕 03-53〜03-56
        End                                                       // 章を終えたあと。次の章は、ここへつなぐ
    }
    /// <summary>第三幕からの人物。名前は台本と同じ</summary>
    [Serializable] public class Role { public string name; public PuppetActor who; }
    [Serializable] public class Prop { public string name; public Transform at; [Tooltip("幕によらず、いつも出しておく")] public bool always; }
    /// <summary>住人の持ち場。幕の範囲ごとに、どこで何をしているか</summary>
    [Serializable]
    public class Post
    {
        public PuppetActor who;
        public Vector3 at, toward;
        [Tooltip("いつもの動き(Animator の状態)。空なら立っている")] public string doing = "";
        public Maku from = Maku.Stairs, until = Maku.Edge;
        [Tooltip("話しかけられるか(まだ台詞はなく、こちらを見て手を振るだけ)")] public Hook hook;
    }

    public Hyakki chapter;
    public Story story;
    public PlayerController player;
    public CombatHud hud;
    public HyakkiGuide guide;
    [Header("人物")] public Atori atori;
    public HumanActor mio;
    public PuppetActor white, rokuro, chidori, karasu, momiji, sangoku, kotaro, tengu;
    public PuppetActor[] bandits;
    [Tooltip("第三幕からの人物")] public Role[] roles;
    public Post[] posts;
    [Header("戦い")] public Executioner executioner;
    [Tooltip("崖下の百鬼衆(仮に、小妖の体と動きを使う)")] public KoyoPack band;
    [Header("仕掛け")] public SledRun sled;
    public DrumBeat drum;
    public Prop[] props;
    public Hook[] hooks;
    public Texture2D keySqueeze, keyCut;

    const string Flag = "ch3.act.";
    /// <summary>自動テスト用: 物語を出さず、地形だけで動かす</summary>
    public static bool Silent { get; set; }
    /// <summary>第二章から続けて来たか。シーンをまたいで渡す</summary>
    public static bool Onward { get; set; }
    /// <summary>自動テスト用: 台本で動かしているときも、第二章の終わりから第三章へ移る</summary>
    public static bool Linked { get; set; }
    /// <summary>開発用: この幕から始める(エディターのメニューと、テストが入れる)</summary>
    public static string StartAt { get; set; }

    public bool Active { get; private set; }
    public Maku Now { get; private set; }
    /// <summary>左上の目的の名前。null なら出さない</summary>
    public string Goal { get; private set; }
    /// <summary>目的の場所。アトリの先導に使う</summary>
    public Vector3? Target { get; private set; }
    public string Tip { get; private set; }
    public float TipFor { get; private set; } = 9;
    /// <summary>「調べる」の代わりに、進行役が直接出す案内</summary>
    public Vector3? AskAt { get; private set; }
    public Texture2D AskKey { get; private set; }
    /// <summary>演出の最中か(操作を受け付けない)</summary>
    public bool Filming { get; private set; }
    /// <summary>橇や太鼓など、いつもの歩きではない遊びの最中か</summary>
    public bool Playing { get; private set; }
    public bool Busy => Filming || Playing || story.Talking;
    public int Retries { get; private set; }
    /// <summary>自動テスト用: いまの演出を飛ばす</summary>
    public bool PressSkip { get; set; }
    /// <summary>確認用: いまの幕の中の、どこまで来たか</summary>
    public string Beat { get; private set; } = "";
    public event Action<Maku> Began;

    readonly Dictionary<string, Transform> things = new Dictionary<string, Transform>();
    readonly Dictionary<string, Pose> homes = new Dictionary<string, Pose>();
    readonly Dictionary<string, Hook> hung = new Dictionary<string, Hook>();
    readonly List<Coroutine> loose = new List<Coroutine>();
    Coroutine run;
    bool waiting = true, fresh;
    string want;

    MirrorSelf Mirror => player.Combat.Mirror;
    Vector3 P => player.transform.position;
    Transform T(string n) => things[n];
    static ProgressState Save => GameProgress.I ? GameProgress.I.State : null;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkResume(int act);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkChapter(int chapter);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkEve(int on);
#else
    static void SkEve(int on) { }
    static void SkResume(int act) { }
    static void SkChapter(int chapter) { }
#endif

    /// <summary>第二章の終わりから呼ぶ: 余韻のあと暗くして、第三章のシーンへ移る</summary>
    public static IEnumerator Travel(CombatHud hud, PlayerController player)
    {
        if (player.Controls.scripted && !Linked || !Application.CanStreamedLevelBeLoaded("Hyakki")) yield break;
        SkChapter(3);   // 次に開いたときは、第三章が選ばれている
        for (float t = 0; t < 4.5f; t += Time.deltaTime) yield return null;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.2f) { hud.Fade = t; player.Controls.Mute(-1); yield return null; }
        hud.Fade = 1;
        Onward = true;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Hyakki");
    }

    void Awake()
    {
        foreach (var p in props) { things[p.name] = p.at; homes[p.name] = new Pose(p.at.position, p.at.rotation); }
        foreach (var h in hooks) { var n = h.name; hung[n] = h; h.Ready = () => Active && !Busy && (want == n || any.Contains(n)); h.Used += () => { if (want == n) want = null; if (any.Remove(n)) used = n; }; }
        foreach (var r in roles) cast3[r.name] = r.who;
        Enlist();
        story.stage = this;
        Active = !Silent;
        story.Off = Silent;
        chapter.story = this;
    }

    IEnumerator Start()
    {
        foreach (var p in posts) if (p.hook) { var me = p; p.hook.Ready = () => Active && !Busy && me.who.Shown && !Foe.AnyFighting; p.hook.Used += () => Side(Greet(me)); }
        executioner.On(false);
        band.Passive = false;
        yield return null;
        if (!Active) { Vacant(); yield break; }
        if (fresh) Wipe();   // 消すのは「初めから」を選んだときだけ。第二章から続けて来ても、保存した幕から始める
        Now = Saved();
        if (!string.IsNullOrEmpty(StartAt)) { if (Enum.TryParse(StartAt, true, out Maku a)) Now = a; StartAt = null; }
        SkResume((int)Now);
        SkEve(HasEve ? 1 : 0);
        World(Now);
        if (Onward) { Onward = false; hud.Fade = 1; player.Session.Begin(); Side(Dawn()); }
        while (!(player.Session.Started || player.Controls.scripted)) yield return null;   // 起動画面では、始めるのを待つ
        waiting = false;
        if (Now != Maku.Stairs) player.View.SkipTitle();   // 起動画面は石段の下。途中の幕は遠い
        SkChapter(3);
        run = StartCoroutine(Unfold(Run()));
    }

    void Vacant()
    {
        foreach (var a in Everyone()) a.Show(false);
        foreach (var p in props) p.at.gameObject.SetActive(p.always);
        atori.gameObject.SetActive(false);
        sled.Hide();
        drum.Hide();
        horde.Settle();
    }

    IEnumerable<Actor> Everyone()
    {
        yield return mio;
        foreach (var a in new[] { white, rokuro, chidori, karasu, momiji, sangoku, kotaro, tengu }) yield return a;
        foreach (var b in bandits) yield return b;
        foreach (var r in roles) yield return r.who;
        foreach (var p in posts) yield return p.who;
    }

    // ---- 途中からの再開 ----
    static Maku Saved() => Save == null ? Maku.Stairs : After3(Furthest(Save.HasFlag));   // 前の段階の終わりまで進めてあれば、そのつづきから
    /// <summary>前の段階の終わりだった所は、そのつづきの幕へ読み替える</summary>
    static Maku After3(Maku a) => a switch { Maku.Camp => Maku.Rematch, Maku.Edge => Maku.Home, _ => a };

    /// <summary>起動画面から: 第三章を初めからやり直す</summary>
    public void Restart()
    {
        if (!waiting) return;
        fresh = true;
        if (things.Count == 0) return;
        Wipe();
        Now = Maku.Stairs;
        World(Now);
        SkResume(0);
    }

    /// <summary>確認用: 幕の名前で移る</summary>
    public void Jump(string act)
    {
        if (!Enum.TryParse(act, true, out Maku a)) return;
        if (waiting) { StartAt = act; if (Active && things.Count > 0) { Now = a; World(a); } return; }
        if (Active) Begin(a);
    }

    void Begin(Maku a) { Stop(); Now = a; World(a); run = StartCoroutine(Unfold(Run())); }
    void Stop()
    {
        if (run != null) StopCoroutine(run);
        foreach (var l in loose) if (l != null) StopCoroutine(l);
        loose.Clear();
        run = null;
        Quiet();
    }
    Coroutine Side(IEnumerator e) { var c = StartCoroutine(Unfold(e)); loose.Add(c); return c; }

    /// <summary>倒れたとき。画面が暗いうちに、いまの幕の初めへ戻す</summary>
    public void Retry() { Retries++; Begin(Now); }

    IEnumerator Run()
    {
        while (true)
        {
            Beat = "";
            Save?.Wars.Begin(Flag + Now);   // 倒れてやり直したときは、ここで前の控えを捨てる
            Began?.Invoke(Now);
            if (Now > Maku.Stairs) { Save?.SetFlag(Flag + Now); SkResume((int)Now); }
            yield return Now switch
            {
                Maku.Stairs => Stairs(), Maku.Tea => Tea(), Maku.Avenue => Avenue(), Maku.Letters => Letters(), Maku.Cliff => Cliff(),
                Maku.Slide => Slide(), Maku.Brawl => Brawl(), Maku.Broker => Broker(), Maku.Gate => Gate(), Maku.Drum => Drum(), Maku.Free => Free(),
                _ => Onward3(Now),
            };
            if (Now is Maku.Camp or Maku.Edge or Maku.End) yield break;
            Break3();
            Save?.CommitWar();
            Disband();
            Now = After3(Now + 1);
            if (Now > Maku.Free) yield return Turn3(Now);
        }
    }

    // 途中で止めても、操作や表示が残らないようにする
    void Quiet()
    {
        Filming = Playing = false;
        hud.Hidden = false;
        hud.PromptFill = 0;
        AskAt = null;
        want = null;
        Tip = null;
        keep = null;
        cradled = null;
        cradle = 0;
        white.Led = false;
        Unbow(true);
        Quiet9();
        player.Controls.Rooted = false;
        player.Combat.Health.floor = 0;
        player.Motor.Path = null;
        executioner.On(false);
        band.Settle();
        sled.Hide();
        drum.Hide();
        Disband();
        if (player.Anim.State != PlayerAnimation.Locomotion) player.Anim.Play(PlayerAnimation.Locomotion, .1f);
    }

    // ---- 幕の始まりの姿 ----
    /// <summary>その幕を始めるときの、人・物・つぐみの立つ所。前の幕から続けて来ても、途中から始めても、同じ姿になる</summary>
    void World(Maku a)
    {
        foreach (var p in props) { var h = homes[p.name]; p.at.SetPositionAndRotation(h.position, h.rotation); p.at.gameObject.SetActive(p.always); }
        foreach (var x in Everyone()) { x.Gaze = null; x.Mood = 0; x.Grounded = true; x.transform.localScale = Vector3.one; if (x is PuppetActor s) { s.Ledge = null; s.Swing = Vector2.zero; } if (x is PuppetActor q && upended.Contains(q)) Invert(q, false); x.Show(false); }
        foreach (var r in roles) { r.who.curious = true; r.who.gap = 1.7f; r.who.Armed = false; r.who.body.transform.localScale = Vector3.one * r.who.tall; }
        foreach (var f in allies) f.actor.Armed = false;
        mio.Armed = true;
        mio.Rest = true;
        Mirror.Clear(true);
        player.Combat.Health.Restore();
        atori.gameObject.SetActive(true);
        atori.Ahead = null;
        atori.Follow(true);
        sled.Hide();
        drum.Hide();

        T("枝").gameObject.SetActive(a <= Maku.Tea);
        T("空の鯉").gameObject.SetActive(a == Maku.Stairs);
        T("六郎の鯉").gameObject.SetActive(a > Maku.Tea);
        T("手拭い").gameObject.SetActive(a == Maku.Stairs);
        T("並木の獣").gameObject.SetActive(a <= Maku.Avenue);
        T("枝の荷").gameObject.SetActive(false);
        T("橇の板").gameObject.SetActive(a <= Maku.Slide);
        T("散った荷").gameObject.SetActive(a == Maku.Broker);
        foreach (Transform c in T("散った荷")) c.gameObject.SetActive(true);
        T("楔").gameObject.SetActive(a > Maku.Gate);
        T("丸").gameObject.SetActive(a >= Maku.Free);
        Gateway(a > Maku.Gate);
        Water(0);
        People(a);
        chapter.Night = Dusk(a);
        chapter.Starry = a is >= Maku.Street and <= Maku.Hill ? Mathf.Max(.92f, Dusk(a)) : 0;   // 祭りの夜だけは、空の色も夜にする
        var (at, to) = Entry(a);
        Put(at, to);
        if (a > Maku.Free) Scenery(a);
        Goal = null;
        Target = null;
        want = null;
    }

    /// <summary>幕を始める場所と、向く先</summary>
    (Vector3, Vector3) Entry(Maku a) => a switch
    {
        Maku.Stairs => (HyakkiMap.Start, HyakkiMap.StairFoot),
        Maku.Tea => (HyakkiMap.Top, HyakkiMap.Branch),
        Maku.Avenue => (HyakkiMap.Tea + new Vector3(-6, 0, 7), HyakkiMap.White),
        Maku.Letters => (HyakkiMap.White + new Vector3(2.5f, 0, 2.5f), HyakkiMap.Tea),
        Maku.Cliff => (HyakkiMap.Tea + new Vector3(4, 0, 9), HyakkiMap.Dosojin),
        Maku.Slide => (HyakkiMap.CliffTop, HyakkiMap.SledTop),
        Maku.Brawl => (HyakkiMap.SledEnd + new Vector3(-3, 0, 3), HyakkiMap.Below),
        Maku.Broker => (HyakkiMap.Below + new Vector3(2, 0, -2), HyakkiMap.Gate),
        Maku.Gate => (HyakkiMap.Below + new Vector3(-6, 0, 3), HyakkiMap.Gate),
        Maku.Drum => (HyakkiMap.Gate + new Vector3(-4, 0, 3), HyakkiMap.Plaza),
        Maku.Free => (HyakkiMap.Plaza + new Vector3(4, 0, -5), HyakkiMap.Plaza),
        _ => Opening(a),
    };

    // ---- 里の人々 ----
    void People(Maku a)
    {
        foreach (var p in posts)
        {
            if (a < p.from || a > p.until && p.until != Maku.Edge || a is >= Maku.Supper and <= Maku.Castle or Maku.Hearth or >= Maku.Fan and < Maku.Edge or Maku.Home or Maku.Offday or Maku.Dance or Maku.Mats) continue;   // 夜は、みな家の中。城へ向かう日は、里の様子を見せない
            p.who.Place(p.at, p.toward);
            if (p.doing != "") p.who.Play(p.doing, 0);
            if (p.hook) p.hook.transform.position = p.who.transform.position;
        }
        // 章のはじめから終わりまで、茶屋には六郎がいる
        rokuro.Place(HyakkiMap.Tea + new Vector3(-1.2f, 0, 2.6f), HyakkiMap.View);
        if (a > Maku.Free) return;   // 第三幕からは、Scenery が幕ごとに立たせる
        if (a <= Maku.Letters) mio.Place(a == Maku.Stairs ? HyakkiMap.Top + new Vector3(-1.6f, 0, 1) : Entry(a).Item1 + new Vector3(1.4f, 0, -.8f), P);
        if (a >= Maku.Brawl) { mio.Place(a == Maku.Brawl ? HyakkiMap.Below + new Vector3(4, 0, 1) : Entry(a).Item1 + new Vector3(1.6f, 0, 1.1f), P); chidori.Place(Entry(a).Item1 + new Vector3(1.5f, 0, -1.3f), P); }
        if (a >= Maku.Broker) karasu.Place(a == Maku.Free || a == Maku.Drum ? HyakkiMap.Gate + new Vector3(-9, 0, 9) : Entry(a).Item1 + new Vector3(-2.4f, 0, 1.6f), HyakkiMap.Plaza);
        momiji.Place(a <= Maku.Gate ? HyakkiMap.Gate + new Vector3(-1.5f, 0, 4.6f) : HyakkiMap.Gate + new Vector3(-7, 0, -3), HyakkiMap.Gate);
        sangoku.Place(a <= Maku.Gate ? GateSpot : HyakkiMap.Gate + new Vector3(-9.5f, 0, -1), a <= Maku.Gate ? HyakkiMap.Below : HyakkiMap.Gate);
        tengu.Place(HyakkiMap.Gate + new Vector3(4, 0, 4.2f), HyakkiMap.Gate);
        kotaro.Place(TubSpot + new Vector3(0, 0, .95f), TubSpot);
        kotaro.Play(PlayerAnimation.Sit, 0);
        if (a == Maku.Free) { mio.Place(HyakkiMap.Plaza + new Vector3(7, 0, -7), P); chidori.Place(HyakkiMap.Plaza + new Vector3(-5, 0, -6), P); }
    }

    Vector3 GateSpot => T("門の軸").position;
    Vector3 TubSpot => T("桶").position;

    public int Greetings { get; private set; }
    // まだ台詞のない住人は、こちらを向いて手を振る
    IEnumerator Greet(Post p)
    {
        Greetings++;
        p.who.Stay(P);
        p.who.Gaze = P + Vector3.up * 1.3f;
        if (p.doing is "" or PlayerAnimation.Wave) p.who.Play(PlayerAnimation.Wave, .2f);
        CombatSound.Play("bell", .2f);
        yield return Pause(2.2f);
        if (p.doing == "") p.who.Idle(); else p.who.Play(p.doing, .3f);
        p.who.Stay(p.toward);
    }

    void Update()
    {
        if (!Active) return;
        player.View.Shoulder = Now == Maku.Chores;   // 角の家の戸口は、家と屋台に挟まれている
        Camps();
        // 峠から茶屋へ戻るまでは、斜面と六郎がカメラの前をふさぎやすい
        player.View.Careful = Now <= Maku.Letters;
        player.View.Blocker = Now <= Maku.Letters && rokuro.Shown && !Busy ? rokuro.transform.position + Vector3.up * 1.1f : (Vector3?)null;
        if (story.Talking || Filming) return;
        // 近くにいるあいだ、つぐみの方を見る
        foreach (var a in Everyone())
            if (a.Shown && !(a is PuppetActor { Led: true } or PuppetActor { curious: false })) a.Gaze = Far(P, a.transform.position) < 6 ? P + Vector3.up * 1.3f : (Vector3?)null;
    }
}
