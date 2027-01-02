using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 物語の会話。場面ごとに1度だけ、字幕とカメラの構図を1行ずつ送る(クリック・Space・J で次へ、Enter で場面ごと飛ばす)。
/// 台本は Assets/Game/Story/story.txt。いつ話すかは Duel が決める。
/// </summary>
public class Story : MonoBehaviour
{
    const int Hiwa = 3;   // make_story.py の WHO の並び
    public enum Shot { None, Face, Profile, Water, Torii, Foe, Shoulder, Double, Bird, Sister, Pair, View, River, Mark, Cherry, Lunch, Gap, Charm, Pack, Farewell, House, Basin, Tree, Mino, Uro, Mame, Rope, Hide, Fallen, Shore, Above, Room, Hearth, Mother, Bed, Asleep, Hush, Stairs, Bell, Canopy, Bowl, Kin, Mirror, Gaze, Bare, Overlap, Beside, Toy, Blade, Catch, Tremble, Dropped, Image, Hand, Rising }
    /// <summary>字幕の画像の中の1行。page は何枚目か(0 は letters、1 からは pages)</summary>
    [Serializable] public class Strip { public int x, y, width, page; }
    [Serializable] public class Line : Strip { public string scene, view; public int who, face, shot, letters; }
    [Serializable] public class Script { public int rowHeight; public Strip[] names; public Strip hint; public Line[] lines; }

    public PlayerController player;
    public CombatHud hud;
    [Tooltip("第二章からの舞台。入れてあれば、人の動きと構図はここに任せ、下の社や里の部品は使わない")] public StoryStage stage;
    public Color[] tints;               // 名前の色。空なら Tint
    public FoxBoss fox;
    public KoyoPack pack, stray;
    public Chapter chapter;
    public Atori atori;
    public Prologue prologue;
    public Folk folk;
    public FullBloom bloom;
    public PlanarReflection water;
    public Transform twin;             // 水の中にだけ映る、もう一人のつぐみ
    public Animator twinBody;
    /// <summary>会話の外でも、水を静めて映り込みをはっきりさせる</summary>
    public bool Still { get; set; }
    public Texture2D letters, petal;
    [Tooltip("字幕が1枚に入りきらない章の、2枚目から")] public Texture2D[] pages = new Texture2D[0];
    public Script script;

    const float Speed = 24, Scale = .80f, TipTime = 5, Apart = 7;   // 1秒に出す字数、字の大きさ、戦いの最中の案内を出す秒数
    static readonly Vector3[] Mirrors = { new Vector3(7.5f, .02f, -4.5f), new Vector3(8, .02f, 4) };   // 石畳が沈んでいて、全身が映る水面
    static readonly Color[] Tint = { new Color(.72f, .90f, 1), new Color(.80f, .72f, 1), new Color(1, .66f, .74f), new Color(1, .90f, .55f), new Color(1, .84f, .30f), new Color(1, .72f, .52f), new Color(.72f, .88f, .58f), new Color(.84f, .96f, .66f), new Color(.90f, .80f, .96f), new Color(1, .86f, .62f), new Color(1, .84f, .30f) };
    public const int Mino = 5, Uro = 6, Mame = 7, Mother = 8;
    const int Guide = 12, Voice = 11;   // 案内と地の文。名前を出さない
    bool Named(int who) => who != Voice && who != Guide && who < script.names.Length;

    public bool Talking { get; private set; }
    /// <summary>自動テスト用: 物語を出さない</summary>
    public bool Off { get; set; }
    /// <summary>このフレームに終わったか(飛ばした Enter で、再戦まで始めないため)</summary>
    public bool JustEnded => endFrame == Time.frameCount;
    public string Scene { get; private set; }
    public int Index { get; private set; }
    public event Action<string> SceneFinished;
    /// <summary>場面の何行目かを出した。音や立ち位置を、台詞に合わせて変えるため</summary>
    public event Action<string, int> LineShown;

    readonly HashSet<string> told = new HashSet<string>();
    readonly List<Line> lines = new List<Line>();
    Action done;
    CanvasGroup group, bars;
    RawImage words, who, next, hint;
    Image ground;
    RectTransform top, bottom;
    Line tip;
    float time, shown, tipTime = 99, tipLong = TipTime, black, turned;
    Vector3 foeAt, foeFrom, spot, facing;
    int mask, endFrame = -1;

    bool Has(string scene) { foreach (var l in script.lines) if (l.scene == scene) return true; return false; }
    // 相手が妖狐や小妖ではない場面
    static bool Gentle(string s) => s.StartsWith("pro_") || s is "wake" or "bare" or "meet" or "herb" or "toy" or "blade" or "first" or "eighth" or "thanks" or "rise" or "quelled" or "depart" || s.StartsWith("see_") || s.StartsWith("talk_") || s.StartsWith("after_");
    /// <summary>まだ話していない場面か</summary>
    public bool Pending(string scene) => !Off && !told.Contains(scene) && Has(scene);

    /// <summary>場面を始める。すでに話していれば何もせず false を返す</summary>
    public bool Tell(string scene, Action then = null)
    {
        if (Talking || !Pending(scene)) return false;
        told.Add(scene);
        Scene = scene;
        lines.Clear();
        foreach (var l in script.lines) if (l.scene == scene) lines.Add(l);
        done = then;
        Talking = true;
        Hush(true);
        tipTime = 99;
        hud.Noted = false;
        player.Controls.Mute(-1);   // 押したままのキーで、始まりの1フレームだけ構えてしまわないように
        CombatHud.Quiet();
        CombatTime.Clear();
        player.Combat.Mirror.Clear(false);
        FoxFire.ClearAll();
        player.CancelAction();
        if (stage) stage.Begin(scene);
        bool armed = player.Combat.Armed, still = player.Anim.State == PlayerAnimation.Locomotion, aloft = player.Anim.State == PlayerAnimation.Jump || player.Anim.State == PlayerAnimation.Land;
        if (armed) player.Combat.Sheathe(false);   // 抜いたままの刀が、顔の前を横切らないように
        if (!player.Anim.Posed && (still ? armed : !aloft)) player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        black = scene is "wake" or "pro_open" or "pro_supper" or "pro_sleep" or "pro_night" or "pro_charm" ? 1 : 0;
        spot = player.transform.position;
        if (stage) { facing = player.transform.forward; turned = 0; Show(0); return true; }
        Aim();
        var d = foeAt - spot;
        d.y = 0;
        facing = Gentle(scene) || d.sqrMagnitude < .1f ? player.transform.forward : d.normalized;
        turned = 0;
        if (scene is "disarm" or "unmask" or "fall" && d.magnitude < Apart)   // 妖狐の体が画面をふさがないよう、間合いをとる。壁があれば、その手前まで
        {
            player.Motor.Nudge(facing * (d.magnitude - Apart));
            spot = player.transform.position;
        }
        Show(0);
        return true;
    }

    void Hush(bool on)
    {
        hud.Hidden = on;
        if (stage) return;
        pack.Hushed = stray.Hushed = fox.Hushed = on;
    }

    // 話の相手の顔の位置と、そこから見て正面の向き
    void Aim()
    {
        if (Gentle(Scene))
        {
            foeAt = spot + player.transform.forward * 6 + Vector3.up;
            foeFrom = -player.transform.forward;
            return;
        }
        if (Scene == "scout")
        {
            var k = stray.members[0];
            if (k) { foeAt = k.transform.position + Vector3.up * 1.22f; foeFrom = k.transform.forward; }
            return;
        }
        foeAt = fox.LockPoint;
        foeFrom = -fox.transform.forward;
    }

    void Show(int i)
    {
        bool same = i > 0 && lines[i].shot == lines[Index].shot && lines[i].view == lines[Index].view;
        Index = i;
        time = shown = 0;
        LineShown?.Invoke(Scene, i);
        if (!same) player.View.Cut();
        if (stage) return;
        bool mirrored = lines[i].shot == (int)Shot.Double;
        if (mirrored)
        {
            // 構図が切り替わる間に、妖狐から離れた、よく映る水の上へ立たせる。こちらには横顔を向ける
            var f = fox.transform.position;
            player.Motor.Warp((Mirrors[0] - f).sqrMagnitude > (Mirrors[1] - f).sqrMagnitude ? Mirrors[0] : Mirrors[1]);
            player.transform.rotation = Quaternion.LookRotation(facing = Vector3.right);
        }
        bool shore = lines[i].shot == (int)Shot.Shore;
        if (shore)
        {
            folk.Bank();
            spot = player.transform.position;
            facing = player.transform.forward;
        }
        Reflect(mirrored || shore);
        folk.Act(Scene, (Shot)lines[i].shot, lines[i].who, false);
    }

    // 水辺の場面では、水の中の一人も同じように立つ。ただし笑わず、仲間ではなく水面を見ている。誰も気づかないので、台詞でもカメラでも知らせない
    void LateUpdate()
    {
        if (stage || !Talking || !twin.gameObject.activeSelf || lines[Index].shot != (int)Shot.Shore) return;
        twin.SetPositionAndRotation(player.transform.position, player.transform.rotation);
        gaze ??= twinBody.GetBoneTransform(HumanBodyBones.Head);
        var to = player.View.cam.transform.position - twin.position;   // 水の側
        float side = Mathf.Clamp(Vector3.SignedAngle(twin.forward, new Vector3(to.x, 0, to.z), Vector3.up), -70, 70);
        gaze.rotation = Quaternion.AngleAxis(side, Vector3.up) * Quaternion.AngleAxis(16, twin.right) * gaze.rotation;
    }
    Transform gaze;

    void Finish()
    {
        Talking = false;
        Hush(false);
        endFrame = Time.frameCount;
        if (stage) stage.Leave(Scene);
        else { Reflect(false); folk.Leave(); }
        hud.Fade = black = 0;
        player.View.Behind();
        var ended = Scene;
        var then = done;
        done = null;
        if (!string.IsNullOrEmpty(ended)) SceneFinished?.Invoke(ended);
        then?.Invoke();
    }

    /// <summary>戦いの最中に、技の使いどころを1度だけ知らせる。動きは止めない</summary>
    public void Tips(bool fighting)
    {
        if (Off || !fighting || tipTime < tipLong) return;
        if (player.Combat.Locked && Pending("tip_lock")) Tip("tip_lock");
        else if (player.Combat.Mirror.Count > 0 && Pending("tip_mirror")) Tip("tip_mirror");
        else if (player.Combat.Crest >= PlayerCombat.CrestMost && Pending("tip_ougi")) Tip("tip_ougi");
    }

    /// <summary>戦いのない場面の案内。動きを止めずに出す。同じものを何度でも出せる</summary>
    public void Note(string scene, float seconds = TipTime) { if (Off) return; Tip(scene); tipLong = seconds; }
    /// <summary>出している案内を消す</summary>
    public void Hush() => tipTime = Mathf.Max(tipTime, tipLong);
    /// <summary>歩きながらの台詞の帯(テスト用)。出ていなければ null</summary>
    public RectTransform NoteBox => !Talking && group.alpha > 0 ? ground.rectTransform : null;
    /// <summary>もう一度話せるようにする(やり直しのため)</summary>
    public void Forget(string scene) => told.Remove(scene);
    /// <summary>いまの行を出してからの秒数</summary>
    public float LineTime => time;
    /// <summary>会話の途中で、つぐみの向く方を変える</summary>
    public void Face(Vector3 to) { to.y = 0; facing = to.normalized; turned = 0; }

    void Tip(string scene)
    {
        told.Add(scene);
        foreach (var l in script.lines) if (l.scene == scene) tip = l;
        tipTime = 0;
        tipLong = TipTime;
    }

    void Awake()
    {
        if (water) mask = water.mask;
        if (twin) twin.gameObject.SetActive(false);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;
        var s = gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1600, 900);
        s.matchWidthOrHeight = .5f;
        bars = Group("帯");
        top = Band(1);
        bottom = Band(0);
        group = Group("字幕");
        ground = new GameObject("下地").AddComponent<Image>();
        ground.transform.SetParent(group.transform, false);
        ground.raycastTarget = false;
        ground.color = new Color(.03f, .04f, .16f, .74f);
        words = Picture("文", letters);
        who = Picture("名", letters);
        hint = Picture("送り方", letters);
        next = Picture("次へ", petal);
        next.rectTransform.sizeDelta = Vector2.one * 22;
        group.alpha = bars.alpha = 0;
    }

    CanvasGroup Group(string n)
    {
        var g = new GameObject(n, typeof(RectTransform)).AddComponent<CanvasGroup>();
        var r = (RectTransform)g.transform;
        r.SetParent(transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        g.blocksRaycasts = false;
        return g;
    }

    RectTransform Band(float y)
    {
        var i = new GameObject("帯").AddComponent<Image>();
        i.raycastTarget = false;
        i.color = new Color(.01f, .01f, .05f, 1);
        var r = i.rectTransform;
        r.SetParent(bars.transform, false);
        r.anchorMin = new Vector2(0, y);
        r.anchorMax = new Vector2(1, y);
        r.pivot = new Vector2(.5f, y);
        return r;
    }

    RawImage Picture(string n, Texture2D t)
    {
        var i = new GameObject(n).AddComponent<RawImage>();
        i.transform.SetParent(group.transform, false);
        i.raycastTarget = false;
        i.texture = t;
        i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(.5f, 0);
        return i;
    }

    // 字幕の画像から1行を切り出し、左から part(0〜1)だけ見せる
    void Put(RawImage i, Strip s, float x, float y, float scale, float part, Color c)
    {
        var sheet = s.page == 0 ? letters : pages[s.page - 1];
        if (i.texture != sheet) i.texture = sheet;
        float w = s.width * part, W = sheet.width, H = sheet.height;
        i.uvRect = new Rect(s.x / W, 1 - (s.y + script.rowHeight) / H, w / W, script.rowHeight / H);
        i.rectTransform.pivot = new Vector2(0, .5f);
        i.rectTransform.sizeDelta = new Vector2(w, script.rowHeight) * scale;
        i.rectTransform.anchoredPosition = new Vector2(x, y);
        i.color = c;
        i.enabled = part > 0;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool playing = player.Session.Playing || player.Controls.scripted;
        bool rising = fox && fox.Emerging || bloom && bloom.Running, calm = Talking && lines[Index].shot is (int)Shot.Double or (int)Shot.Shore || fox && fox.Emerging && fox.Reflected || Still;
        SakuraWorld.I.Still = Mathf.MoveTowards(SakuraWorld.I.Still, calm ? 1 : 0, dt * (calm ? .9f : 2));
        bars.alpha = Mathf.MoveTowards(bars.alpha, Talking || rising ? 1 : 0, dt * 2.5f);
        top.sizeDelta = bottom.sizeDelta = new Vector2(0, 62 * Mathf.SmoothStep(0, 1, bars.alpha));
        if (!Talking) { DrawTip(dt); return; }

        player.Controls.Mute(lines[Index].face);
        player.Combat.Protect(.6f);
        if (!playing) return;
        time += dt;
        black = Mathf.MoveTowards(black, 0, dt * .55f);
        hud.Fade = black;
        var line = lines[Index];
        if (black < .5f) shown += dt * Speed;
        bool full = shown >= line.letters;
        if (line.who == 0 && !full && black < .5f) player.Face.Speak();
        if (stage) stage.Act(line, !full);
        else
        {
            if (line.who == Hiwa && !full && black < .5f) prologue.sister.Speak();
            if (line.who == Mother && !full && black < .5f) prologue.mother.Speak();
            folk.Act(Scene, (Shot)line.shot, line.who, !full && black < .5f);
        }
        group.alpha = Mathf.MoveTowards(group.alpha, black < .6f ? 1 : 0, dt * 6);
        Draw(line, full);
        if (stage) Film(line.view); else Film((Shot)line.shot);

        if (Skip()) { Finish(); return; }
        if (!Advance() || time < .12f) return;
        if (!full) shown = line.letters;   // 途中で押したら、まず最後まで出す
        else if (Index + 1 < lines.Count) Show(Index + 1);
        else Finish();
    }

    /// <summary>自動テスト用: 次の1回だけ、送る・飛ばすを押したことにする</summary>
    public bool Press { get; set; }
    public bool PressSkip { get; set; }

    bool Advance()
    {
        if (Press) { Press = false; return true; }
        if (player.Session.JustBegan) return false;
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame || g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame);
    }

    bool Skip()
    {
        if (PressSkip) { PressSkip = false; return true; }
        if (player.Session.JustBegan) return false;
        var k = Keyboard.current;
        var g = Gamepad.current;
        return k != null && k.enterKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame;
    }

    void Draw(Line l, bool full)
    {
        float w = l.width * Scale, x = -w / 2, y = 128;
        bool guide = l.who == Guide;
        Ground(w + 150, y, Named(l.who) ? 108 : 66);
        Put(words, l, x, y, Scale, Mathf.Clamp01(shown / l.letters), guide ? new Color(1, .90f, .62f) : l.who == Voice ? new Color(.86f, .88f, 1) : Color.white);
        if (Named(l.who)) Put(who, script.names[l.who], x, y + 42, .62f, 1, Dye(l.who)); else who.enabled = false;
        Put(hint, script.hint, 800 - script.hint.width * .42f - 40, 31, .42f, 1, new Color(1, 1, 1, .55f));
        next.enabled = full;
        next.rectTransform.anchoredPosition = new Vector2(x + w + 28, y - 4 + Mathf.Sin(Time.time * 5) * 4);
        next.color = new Color(1, .62f, .76f);
    }

    void Ground(float width, float y, float height)
    {
        var r = ground.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(.5f, 0);
        r.anchoredPosition = new Vector2(0, y + (height > 80 ? 19 : 0));
        r.sizeDelta = new Vector2(width, height);
    }

    void DrawTip(float dt)
    {
        tipTime += dt;
        bool on = tip != null && tipTime < tipLong && !hud.Hidden;
        group.alpha = Mathf.MoveTowards(group.alpha, on ? 1 : 0, dt * 4);
        hud.Noted = on || hud.Noted && group.alpha > 0;   // 消えきるまで、ひとことに場所を空けておく
        if (!on) return;
        float w = tip.width * Scale;
        bool spoken = Named(tip.who);   // 歩きながらの、ひとこと
        Ground(w + 90, 168, spoken ? 96 : 54);
        Put(words, tip, -w / 2, 168, Scale, 1, spoken ? Color.white : new Color(1, .90f, .62f));
        if (spoken) Put(who, script.names[tip.who], -w / 2, 210, .62f, 1, Dye(tip.who)); else who.enabled = false;
        hint.enabled = next.enabled = false;
    }

    Color Dye(int who) => tints != null && who < tints.Length ? tints[who] : Tint[who];

    // ---- 構図 ----
    void Film(string view)
    {
        turned += Time.deltaTime;
        if (turned < 1) player.Motor.Face(facing, 9, Time.deltaTime);
        var (at, look, wide) = stage.Frame(view, Mathf.Min(time, 12));
        if ((look - at).magnitude > 4) look = at + (look - at).normalized * 1.3f;   // 見る先の物に、カメラを引き寄せられないように
        View(at, look, wide);
    }
    void Film(Shot shot)
    {
        Aim();
        float dt = Time.deltaTime;
        turned += dt;
        if (turned < 1) player.Motor.Face(facing, 9, dt);
        var p = player.transform.position;
        var f = player.transform.forward;
        var r = player.transform.right;
        float slow = Mathf.Min(time, 12);
        var eye = p + Vector3.up * (player.State == PlayerAnimation.Sit ? 1.36f - PlayerAnimation.SitDrop : 1.36f);
        if (shot >= Shot.Tree && shot <= Shot.Shore && shot != Shot.Fallen)   // 第一章だけの構図
        {
            var (from, to_, wide) = folk.Frame(shot, slow);
            View(from, to_, wide);
            return;
        }
        if (shot >= Shot.Bare)   // 第一章の進行に関わる構図
        {
            var (from, to_, wide) = chapter.Frame(shot, slow);
            if ((to_ - from).magnitude > 4) to_ = from + (to_ - from).normalized * 1.3f;
            View(from, to_, wide);
            return;
        }
        if (shot >= Shot.Sister && shot != Shot.Fallen)   // 序章だけの構図
        {
            var (from, to_, wide) = prologue.Frame(shot, slow);
            if ((to_ - from).magnitude > 4) to_ = from + (to_ - from).normalized * 1.3f;   // 遠くを写すとき、見る先の木や柱にカメラを引き寄せられないように
            View(from, to_, wide);
            return;
        }
        switch (shot)
        {
            case Shot.Face: View(eye + f * (1.25f - slow * .012f) + r * .34f - Vector3.up * .03f, eye - Vector3.up * .05f - r * .02f, 34); break;
            case Shot.Profile: View(eye + r * (2.0f - slow * .02f) + f * .9f - Vector3.up * .25f, eye - Vector3.up * .28f + f * .12f, 40); break;
            case Shot.Water: View(p + f * (2.2f + slow * .10f) + r * .5f + Vector3.up * .42f, p + f * 12 + r * 1.5f + Vector3.up * .35f, 46); break;   // 本人の目で、水面すれすれを見渡す
            case Shot.Torii: View(p - f * (2.6f + slow * .04f) - r * .75f + Vector3.up * 1.35f, p + f * 8 + Vector3.up * 1.5f, 46); break;
            case Shot.Foe:
                var side = Vector3.Cross(Vector3.up, foeFrom);
                if (Scene == "scout") View(foeAt + foeFrom * (2.1f - slow * .03f) + side * .7f + Vector3.up * .02f, foeAt - Vector3.up * .12f, 40);
                else View(foeAt + foeFrom * (6.6f - slow * .08f) + side * 2.0f - Vector3.up * .7f, foeAt + Vector3.up * .35f, 42);
                break;
            case Shot.Fallen: View(foeAt + foeFrom * (5.4f - slow * .07f) + Vector3.Cross(Vector3.up, foeFrom) * 1.9f + Vector3.up * .55f, foeAt + Vector3.up * .05f, 38); break;   // 倒れた妖狐の顔
            case Shot.Shoulder:
                var to = foeAt - p;
                to.y = 0;
                to = to.sqrMagnitude < .1f ? f : to.normalized;
                View(p - to * 2.5f + Vector3.Cross(Vector3.up, to) * 1.0f + Vector3.up * 1.75f, p + to * 4 + Vector3.up * 1.1f, 46);
                break;
            case Shot.Bird:
                var way = p - atori.transform.position;
                way.y = 0;
                way = way.sqrMagnitude < .01f ? f : way.normalized;
                if (player.State == PlayerAnimation.Lie) { View(atori.Eye + way * .55f + Vector3.Cross(Vector3.up, way) * .85f + Vector3.up * .38f, atori.Eye, 34); break; }   // 寝ているつぐみの袖ごしにならない所
                if (player.State == PlayerAnimation.Sit) { View(atori.Eye + way * (.66f - slow * .02f) + Vector3.Cross(Vector3.up, way) * .74f + Vector3.up * .16f, atori.Eye - Vector3.up * .03f, 32); break; }   // 座ったつぐみの長い袖も同じ
                View(atori.Eye + way * (.95f - slow * .02f) + Vector3.Cross(Vector3.up, way) * .42f + Vector3.up * .16f, atori.Eye - Vector3.up * .03f, 32);
                break;
            case Shot.Double:
                // 本人は横を向いたまま。水の中の一人だけが、見ている側へ振り向く
                float near = Mathf.SmoothStep(0, 1, (time - 2.2f) / 3);   // 振り向くのに合わせ、映った顔へ寄る
                View(p + r * (4.3f - slow * .05f) + Vector3.up * .80f, p - Vector3.up * Mathf.Lerp(.22f, 1.12f, near), Mathf.Lerp(54, 26, near));
                twin.SetPositionAndRotation(p, Quaternion.LookRotation(Quaternion.Euler(0, Mathf.Lerp(0, 90, Mathf.SmoothStep(0, 1, (time - 1.4f) / 2.4f)), 0) * f));
                break;
        }
    }

    void View(Vector3 at, Vector3 look, float wide) => player.View.Stage(at, look, wide, 99);

    // つぐみ自身を映り込みから外し、代わりに twin だけを映す
    public void Reflect(bool on)
    {
        if (!twin || twin.gameObject.activeSelf == on) return;
        twin.gameObject.SetActive(on);
        water.mask = on ? mask & ~(1 << player.gameObject.layer) : mask;
        if (!on) return;
        twin.position = player.transform.position;
        twinBody.Play(PlayerAnimation.Locomotion, 0, player.Anim.animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
    }

    void OnDisable() { if (water) water.mask = mask; }
}
