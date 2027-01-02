using UnityEngine;
using UnityEngine.UI;

/// <summary>剣戟の画面表示: つぐみの体力、妖狐の体力と霊障、ロックオンの印、短い言葉、暗転。文字は画像で持つ(ブラウザに和文フォントがなくても同じに見える)</summary>
public class CombatHud : MonoBehaviour
{
    public enum Word { Perfect, Evade, Break, Win, Lose, Execute, Ougi, Unmask, Chapter, Fin, Prologue, Gift, Suikyo, SuikyoFin, Hyakki, HyakkiFin }
    public PlayerController player;
    public FoxBoss fox;
    public KoyoPack pack, stray;
    public Texture2D petal, foxName, danger, retry, rematch, keyFlip, keyExecute, keyOugi;
    public Texture2D[] words;   // Word の順

    /// <summary>「調べる」の案内を出す場所(なければ null)</summary>
    public Vector3? PromptAt { get; set; }
    public Texture2D keyTouch;
    /// <summary>「調べる」の代わりに出す案内(なければ null)</summary>
    public Texture2D PromptKey { get; set; }

    /// <summary>「調べる」を押し続けた割合。0 なら出さない</summary>
    public float PromptFill { get; set; }
    /// <summary>妖狐のほかの、名のある相手。体力の割合と名前を、妖狐と同じ所に出す(第三章)</summary>
    public Foe Rival { get; private set; }
    System.Func<float> rivalLife;
    RawImage foeName;
    public void Face(Foe foe, Texture2D name, System.Func<float> life01)
    {
        Rival = foe;
        rivalLife = life01;
        if (!foe) return;
        foe_.shown = 1;
        if (name) Fit(foeName, name, 34);
    }
    Bar foe_ => foe;
    Bar fill;
    Koyo[] heads;

    static CombatHud I;
    static readonly Color Rose = new Color(1, .56f, .72f), Cyan = new Color(.45f, .85f, 1), Dark = new Color(.03f, .04f, .14f, .62f), Pale = new Color(1, .95f, .98f);
    static readonly Color FlipReady = new Color(.72f, .94f, 1), FlipCool = new Color(.64f, .78f, .90f, .95f);

    class Bar { public CanvasGroup group; public RectTransform fill, trail, back; public Image image; public float shown = 1; }
    Bar life, foe, posture, flipWorldBar;
    (Bar life, Bar posture)[] small;   // 小妖の頭の上
    RawImage goal, goalMark, tip;
    Image tipBand;
    float goalTime, tipShow;
    RawImage prompt, mark, warn, word, hint, flip, flipLabel, finish, ougi;
    CanvasGroup flipHud;
    Image flipRing, flipReadyIcon, flipWaitIcon, flipBarImage;
    RectTransform flipMedallion, flipBarFill;
    Sprite[] flipSprites;
    readonly RawImage[] crest = new RawImage[PlayerCombat.CrestMost], crestBack = new RawImage[PlayerCombat.CrestMost];
    readonly float[] crestPop = new float[PlayerCombat.CrestMost];
    Image fade;
    Canvas canvas;
    RectTransform root, front;   // front は暗転より手前の表示すべて。ポーズ中はまとめて消す
    CanvasGroup frontGroup;
    float wordTime = 9, wordLength, foeShow, lifeShow, flipShow, flipFlash;
    bool wasFlipCooling;
    Word current;

    /// <summary>暗転の濃さ(0〜1)</summary>
    public float Fade { get; set; }
    public Texture2D Hint { get; set; }
    /// <summary>左上に出し続ける、いまの目的</summary>
    public Texture2D Goal { get; set; }
    /// <summary>下に出す、仕掛けの前のひとこと</summary>
    public Texture2D Tip { get; set; }
    /// <summary>歩きながらの台詞(Story.Note)が下に出ているか。ひとことは、その帯を避けた所へ出す</summary>
    public bool Noted { get; set; }
    /// <summary>ひとことの帯(テスト用)。出ていなければ null</summary>
    public RectTransform TipBox => tipBand.enabled ? tipBand.rectTransform : null;
    const float TipHome = 150, TipUnder = 92, TipOver = 276, LifeEnd = 410;   // ひとことの高さ: いつもの所、台詞の帯の下、上。LifeEnd は左下の体力の右端
    float tipAt = TipHome;
    /// <summary>会話のあいだ、戦いの表示を消しておく</summary>
    public bool Hidden { get; set; }

    FlipAction flipArt;
    ExecuteAction finishArt;
    RendAction rendArt;
    OugiAction ougiArt;

    void Awake()
    {
        I = this;
        flipArt = player.GetComponent<FlipAction>();
        finishArt = player.GetComponent<ExecuteAction>();
        rendArt = player.GetComponent<RendAction>();
        ougiArt = player.GetComponent<OugiAction>();
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var s = gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1600, 900);
        s.matchWidthOrHeight = .5f;
        root = (RectTransform)transform;
        frontGroup = new GameObject("表示", typeof(RectTransform)).AddComponent<CanvasGroup>();
        front = (RectTransform)frontGroup.transform;
        front.SetParent(root, false);
        front.anchorMin = Vector2.zero;
        front.anchorMax = Vector2.one;
        front.offsetMin = front.offsetMax = Vector2.zero;
        frontGroup.blocksRaycasts = false;
        life = MakeBar("体力", new Vector2(0, 0), new Vector2(64, 74), 330, 9, Rose, false);
        foe = MakeBar("妖狐の体力", new Vector2(.5f, 1), new Vector2(0, -78), 760, 9, Rose, true);
        posture = MakeBar("霊障", new Vector2(.5f, 1), new Vector2(0, -95), 560, 5, Cyan, true);
        Picture("花", life.group.transform, petal, new Vector2(0, .5f), new Vector2(-20, 0), 34, Pale);
        foeName = Picture("名", foe.group.transform, foxName, new Vector2(.5f, 1), new Vector2(0, 24), 34, Pale);
        var all = new System.Collections.Generic.List<Koyo>();   // 妖狐や外れの小妖のいない章もある
        if (pack) all.AddRange(pack.members);
        if (stray) all.AddRange(stray.members);
        heads = all.ToArray();
        fill = MakeBar("押し続けた割合", new Vector2(.5f, .5f), Vector2.zero, 220, 6, Cyan, false);
        fill.back.pivot = new Vector2(.5f, .5f);
        small = new (Bar, Bar)[heads.Length];
        for (int i = 0; i < small.Length; i++) small[i] = (MakeBar("小妖の体力", new Vector2(.5f, .5f), Vector2.zero, 96, 5, Rose, true), MakeBar("小妖の霊障", new Vector2(.5f, .5f), Vector2.zero, 72, 3, Cyan, true));
        mark = Picture("印", front, petal, new Vector2(.5f, .5f), Vector2.zero, 26, Rose);
        warn = Picture("危", front, danger, new Vector2(.5f, .5f), Vector2.zero, 92, new Color(1, .16f, .12f));
        word = Picture("言葉", front, words[0], new Vector2(.5f, .5f), new Vector2(0, -150), 60, Pale);
        hint = Picture("案内", front, retry, new Vector2(.5f, .5f), new Vector2(0, -190), 30, Pale);
        goalMark = Picture("目的の印", front, petal, new Vector2(0, 1), new Vector2(52, -56), 26, Rose);
        goal = Picture("目的", front, retry, new Vector2(0, 1), new Vector2(66, -56), 42, Pale);
        goal.rectTransform.pivot = new Vector2(0, .5f);
        tipBand = Box("ひとことの帯", front, Dark);   // 明るい地面に重なっても読めるように
        tipBand.rectTransform.anchorMin = tipBand.rectTransform.anchorMax = new Vector2(.5f, 0);
        tipBand.rectTransform.anchoredPosition = new Vector2(0, 150);
        tip = Picture("ひとこと", front, retry, new Vector2(.5f, 0), new Vector2(0, 150), 44, Pale);
        goal.enabled = goalMark.enabled = tip.enabled = tipBand.enabled = false;
        Shade(goal);
        Shade(tip);
        for (int i = 0; i < crest.Length; i++)
        {
            var at = new Vector2(16 + i * 34, 34);
            crestBack[i] = Picture("紋の跡", life.group.transform, petal, new Vector2(0, .5f), at, 27, new Color(.08f, .08f, .22f, .7f));
            crest[i] = Picture("紋", life.group.transform, petal, new Vector2(0, .5f), at, 27, Rose);
        }
        ougi = Picture("奥義の案内", life.group.transform, keyOugi, new Vector2(0, .5f), new Vector2(238, 34), 30, Pale);
        flip = Picture("鏡転の案内", front, keyFlip, new Vector2(.5f, .5f), Vector2.zero, 36, new Color(.75f, .93f, 1));
        flipWorldBar = MakeBar("鏡転の冷却", new Vector2(.5f, .5f), Vector2.zero, 68, 4, FlipCool, false);
        flipWorldBar.back.pivot = new Vector2(.5f, .5f);
        flipWorldBar.group.alpha = 0;
        BuildFlipHud();
        if (flipArt) flipArt.CooldownCleared += OnFlipReset;
        finish = Picture("断妖の案内", front, keyExecute, new Vector2(.5f, .5f), new Vector2(0, -262), 42, Pale);
        foreach (var i in new[] { word, hint, flip, flipLabel, finish, ougi }) Shade(i);
        prompt = Picture("調べるの案内", front, keyTouch, new Vector2(.5f, .5f), Vector2.zero, 46, Pale);
        Shade(prompt);
        fade = Box("暗転", root, new Color(.02f, .02f, .07f, 0));
        fade.rectTransform.anchorMin = Vector2.zero;
        fade.rectTransform.anchorMax = Vector2.one;
        fade.rectTransform.sizeDelta = Vector2.zero;
        fade.transform.SetAsFirstSibling();
        LateUpdate();
    }
    void OnDestroy()
    {
        if (flipArt) flipArt.CooldownCleared -= OnFlipReset;
        if (flipSprites != null) foreach (var s in flipSprites) if (s) { Destroy(s.texture); Destroy(s); }
        if (I == this) I = null;
    }

    void OnFlipReset() => flipFlash = 1;

    // 画面左下の和風 鏡転インジケーター(和鏡の円環ゲージ + 状態アイコン + 横ゲージ + 「F 鏡転」)
    void BuildFlipHud()
    {
        var disc = MakeIconSprite(0);
        var ring = MakeIconSprite(1);
        var diamond = MakeIconSprite(2);
        var slash = MakeIconSprite(3);
        flipSprites = new[] { disc, ring, diamond, slash };

        flipHud = new GameObject("鏡転の調律", typeof(RectTransform)).AddComponent<CanvasGroup>();
        var r = (RectTransform)flipHud.transform;
        r.SetParent(front, false);
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.pivot = new Vector2(0, .5f);
        r.anchoredPosition = new Vector2(64, 40);
        r.sizeDelta = new Vector2(210, 32);
        flipHud.alpha = 0;

        var med = new GameObject("鏡転の紋", typeof(RectTransform));
        flipMedallion = (RectTransform)med.transform;
        flipMedallion.SetParent(r, false);
        flipMedallion.anchorMin = flipMedallion.anchorMax = new Vector2(0, .5f);
        flipMedallion.anchoredPosition = new Vector2(-20, 0);
        flipMedallion.sizeDelta = Vector2.one * 30;

        Image Layer(string n, Sprite s, Color c, float size)
        {
            var img = new GameObject(n).AddComponent<Image>();
            img.transform.SetParent(flipMedallion, false);
            img.raycastTarget = false;
            img.sprite = s;
            img.color = c;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(.5f, .5f);
            img.rectTransform.sizeDelta = Vector2.one * size;
            return img;
        }
        Layer("鏡転の盤", disc, Dark, 30);
        Layer("鏡転の枠", ring, new Color(.70f, .84f, .96f, .24f), 30);
        flipRing = Layer("鏡転の円環", ring, FlipReady, 30);
        flipRing.type = Image.Type.Filled;
        flipRing.fillMethod = Image.FillMethod.Radial360;
        flipRing.fillOrigin = (int)Image.Origin360.Top;
        flipRing.fillClockwise = true;
        flipReadyIcon = Layer("鏡転の可印", diamond, Pale, 20);
        flipWaitIcon = Layer("鏡転の封印", slash, new Color(.84f, .88f, .96f, .85f), 20);

        flipLabel = Picture("鏡転の名", r, keyFlip, new Vector2(0, .5f), new Vector2(0, 9), 21, FlipReady);
        flipLabel.rectTransform.pivot = new Vector2(0, .5f);

        var track = Box("鏡転のゲージ", r, Dark);
        var tr = track.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0, .5f);
        tr.pivot = new Vector2(0, .5f);
        tr.anchoredPosition = new Vector2(0, -7);
        tr.sizeDelta = new Vector2(152, 9);
        flipBarImage = Box("鏡転の充填", tr, FlipReady);
        flipBarFill = flipBarImage.rectTransform;
        Span(flipBarFill, 1, false);
    }

    // 0: 円盤, 1: 円環, 2: 四菱の鏡紋(使用可), 3: 斜線の封印(冷却中)
    static Sprite MakeIconSprite(int kind)
    {
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = 0;
                if (kind == 0) a = 1 - Smooth(.86f, .96f, d);
                else if (kind == 1) a = Smooth(.66f, .74f, d) * (1 - Smooth(.88f, .97f, d));
                else if (kind == 2)
                {
                    float star = Mathf.Pow(Mathf.Abs(u), .72f) + Mathf.Pow(Mathf.Abs(v), .72f);
                    a = 1 - Smooth(.44f, .58f, star);
                }
                else
                {
                    float bar = Mathf.Abs(u + v) * .7071f;
                    a = (1 - Smooth(.10f, .17f, bar)) * (1 - Smooth(.48f, .58f, d));
                }
                px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(.5f, .5f), S);
    }

    static Image Box(string n, Transform p, Color c)
    {
        var i = new GameObject(n).AddComponent<Image>();
        i.transform.SetParent(p, false);
        i.color = c;
        i.raycastTarget = false;
        return i;
    }

    static RawImage Picture(string n, Transform p, Texture2D t, Vector2 anchor, Vector2 at, float height, Color c)
    {
        var i = new GameObject(n).AddComponent<RawImage>();
        i.transform.SetParent(p, false);
        i.raycastTarget = false;
        i.rectTransform.anchorMin = i.rectTransform.anchorMax = anchor;
        i.rectTransform.anchoredPosition = at;
        i.color = c;
        Fit(i, t, height);
        return i;
    }
    // 白い毛並みや桜に重なっても読めるように、文字へ薄い影を付ける
    static void Shade(RawImage i)
    {
        var edge = i.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(.02f, .02f, .12f, .38f);
        edge.effectDistance = new Vector2(1.6f, 1.6f);
        var drop = i.gameObject.AddComponent<Shadow>();
        drop.effectColor = new Color(.02f, .02f, .12f, .5f);
        drop.effectDistance = new Vector2(0, -3);
    }
    static void Fit(RawImage i, Texture2D t, float height)
    {
        i.texture = t;
        i.rectTransform.sizeDelta = new Vector2(height * t.width / t.height, height);
    }

    Bar MakeBar(string n, Vector2 anchor, Vector2 at, float w, float h, Color c, bool centered)
    {
        var b = new Bar();
        var back = Box(n, front, Dark);
        var r = back.rectTransform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(centered ? .5f : 0, .5f);
        r.anchoredPosition = at;
        r.sizeDelta = new Vector2(w + 4, h + 4);
        b.back = r;
        b.group = back.gameObject.AddComponent<CanvasGroup>();
        RectTransform Part(string m, Color k, out Image i)
        {
            i = Box(m, r, k);
            i.rectTransform.offsetMin = new Vector2(2, 2);
            i.rectTransform.offsetMax = new Vector2(-2, -2);
            return i.rectTransform;
        }
        b.trail = Part("減った分", new Color(1, .95f, .9f, .75f), out _);
        b.fill = Part("いま", c, out b.image);
        return b;
    }

    static void Set(Bar b, float v, float dt, bool centered)
    {
        v = Mathf.Clamp01(v);
        b.shown = v > b.shown ? v : Mathf.MoveTowards(b.shown, v, dt * .45f);
        Span(b.fill, v, centered);
        Span(b.trail, b.shown, centered);
    }
    static void Span(RectTransform r, float v, bool centered)
    {
        r.anchorMin = new Vector2(centered ? .5f - v / 2 : 0, 0);
        r.anchorMax = new Vector2(centered ? .5f + v / 2 : v, 1);
        r.offsetMin = new Vector2(2, 2);
        r.offsetMax = new Vector2(-2, -2);
    }

    public static void Quiet() { if (I) I.wordTime = 99; }

    /// <summary>短い言葉を出す</summary>
    public static void Say(Word w)
    {
        if (!I) return;
        I.current = w;
        I.wordTime = 0;
        bool big = w == Word.Win || w == Word.Lose, card = w == Word.Chapter || w == Word.Fin || w == Word.Prologue || w == Word.Gift || w == Word.Suikyo || w == Word.SuikyoFin || w == Word.Hyakki || w == Word.HyakkiFin;
        bool grand = w == Word.Ougi || w == Word.Unmask;
        I.wordLength = card ? 4 : big ? 4.5f : grand ? 2.0f : 1.0f;
        Fit(I.word, I.words[(int)w], big ? 190 : w == Word.Gift ? 92 : card ? 128 : grand ? 118 : w == Word.Break || w == Word.Execute ? 78 : 54);
        I.word.rectTransform.anchoredPosition = new Vector2(0, big ? 235 : card ? 60 : grand ? -250 : -205);
    }

    /// <summary>場所の名前を、画面の上のほうに出す</summary>
    public static void Place(Texture2D name)
    {
        if (!I || !name) return;
        I.wordTime = 0;
        I.wordLength = 3.2f;
        Fit(I.word, name, 74);
        I.word.rectTransform.anchoredPosition = new Vector2(0, 250);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        frontGroup.alpha = player.Session && player.Session.Paused ? 0 : 1;   // 設定の画面と重ねない
        var hp = player.Combat ? player.Combat.Health : null;
        bool rival = Rival && Rival.Fighting;
        bool fighting = (rival || fox && fox.Fighting) && !Hidden, any = Foe.AnyFighting && !Hidden;
        foeShow = Mathf.MoveTowards(foeShow, fighting ? 1 : 0, dt * (fighting ? 1.2f : Hidden ? 4 : .5f));
        lifeShow = Mathf.MoveTowards(lifeShow, any || !Hidden && (hp && hp.Current < hp.max || player.Anim && player.Anim.Armed) ? 1 : 0, dt * (Hidden ? 4 : 2));
        foe.group.alpha = foeShow;
        posture.group.alpha = Rival ? 0 : foeShow;
        if (Rival) Set(foe, rivalLife(), dt, false);
        life.group.alpha = lifeShow;
        if (hp) Set(life, hp.Current / hp.max, dt, false);
        if (fox) Set(foe, fox.Health / fox.maxHealth, dt, false);
        if (fox) Set(posture, fox.Posture / fox.maxPosture, dt * 3, true);
        if (fox) posture.image.color = Color.Lerp(new Color(1, .75f, .3f), Cyan, Mathf.InverseLerp(.15f, .5f, fox.Posture / fox.maxPosture));

        bool locked = player.Combat && player.Combat.Locked && !Hidden;
        Place(mark, locked, locked ? player.Combat.Foe.LockPoint : Vector3.zero, 0);
        Heads(dt);
        mark.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 60);
        Foe red = rival ? Rival : fox;
        bool alarm = red && red.Danger && red.ActTime > .1f && !Hidden;
        Place(warn, alarm, player.transform.position + Vector3.up * 1.62f, 96);
        float pop = red ? Mathf.Clamp01((red.ActTime - .1f) * 7) : 0;
        warn.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1, pop);
        warn.color = new Color(1, .22f, .16f, pop);

        Arts(dt, locked);
        var key = PromptKey ? PromptKey : keyTouch;
        if (prompt.texture != key) Fit(prompt, key, 46);
        Place(prompt, PromptAt.HasValue && !Hidden, PromptAt ?? Vector3.zero, 0);
        bool pressing = PromptFill > 0 && PromptAt.HasValue && !Hidden && Spot(PromptAt.Value, out var under);
        fill.group.alpha = pressing ? 1 : 0;
        if (pressing) { Spot(PromptAt.Value, out under); Set(fill, PromptFill, dt, false); fill.back.anchoredPosition = under + Vector2.down * 40; }
        wordTime += dt;
        float a = Mathf.Clamp01(wordTime * 9) * Mathf.Clamp01((wordLength - wordTime) * (wordLength > 2 ? 1.2f : 3));
        word.color = new Color(Pale.r, Pale.g, Pale.b, a);
        word.rectTransform.localScale = Vector3.one * (1 + .5f * Mathf.Exp(-wordTime * 14) + wordTime * .02f);
        hint.enabled = Hint;
        if (Hint && hint.texture != Hint) Fit(hint, Hint, 30);
        hint.color = new Color(Pale.r, Pale.g, Pale.b, .65f + .35f * Mathf.Sin(Time.time * 3));
        fade.color = new Color(.02f, .02f, .07f, Fade);
        Lead(dt);
    }

    // 目的は、変わったときだけ少し大きく出して、あとは静かに残す。ひとことは、ふわっと出して消す
    void Lead(float dt)
    {
        bool on = Goal && !Hidden && Fade < .5f;
        goal.enabled = goalMark.enabled = on;
        if (on)
        {
            if (goal.texture != Goal) { Fit(goal, Goal, 42); goalTime = 0; }
            goalTime += dt;
            float fresh = Mathf.Clamp01(4 - goalTime), a = Mathf.Clamp01(goalTime * 2) * Mathf.Lerp(.82f, 1, fresh);
            goal.color = new Color(Pale.r, Pale.g, Pale.b, a);
            goal.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 1.18f, Mathf.SmoothStep(0, 1, fresh));
            goalMark.color = new Color(Rose.r, Rose.g, Rose.b, a);
            goalMark.rectTransform.localRotation = Quaternion.Euler(0, 0, fresh * 180);
        }
        bool say = Tip && !Hidden && Fade < .5f;
        if (say && tip.texture != Tip) { Fit(tip, Tip, 44); tipShow = 0; }
        float room = root.rect.width, wide = tip.rectTransform.sizeDelta.x + 36, size = Mathf.Min(1, (room - 48) / wide);
        // 台詞と重ねない。下に入れば台詞の下、左下の体力にかかる幅なら台詞の上
        float want = !Noted ? TipHome : (room - wide * size) / 2 > LifeEnd ? TipUnder : TipOver;
        tipAt = tipShow <= 0 || Noted ? want : Mathf.MoveTowards(tipAt, want, dt * 400);
        tipBand.rectTransform.anchoredPosition = tip.rectTransform.anchoredPosition = new Vector2(0, tipAt);
        tipBand.rectTransform.localScale = tip.rectTransform.localScale = Vector3.one * size;
        tipBand.rectTransform.sizeDelta = tip.rectTransform.sizeDelta + new Vector2(36, 14);
        tipShow = Mathf.MoveTowards(tipShow, say ? 1 : 0, dt * 3);
        tip.enabled = tipBand.enabled = tipShow > 0;
        tipBand.color = new Color(Dark.r, Dark.g, Dark.b, .5f * tipShow);
        tip.color = new Color(Pale.r, Pale.g, Pale.b, tipShow);
    }

    // 小妖の体力と霊障は、それぞれの頭の上に出す
    void Heads(float dt)
    {
        for (int i = 0; i < small.Length; i++)
        {
            var k = heads[i];
            var (hp, stance) = small[i];
            bool on = Spot(k.transform.position + Vector3.up * 1.78f, out var at) && k.Lockable && !Hidden;
            hp.group.alpha = stance.group.alpha = on ? 1 : 0;
            if (!k.Lockable) hp.shown = stance.shown = 1;
            if (!on) continue;
            Set(hp, k.Health / k.maxHealth, dt, true);
            Set(stance, k.Posture / k.maxPosture, dt * 3, true);
            hp.back.anchoredPosition = at;
            stance.back.anchoredPosition = at + Vector2.down * 9;
        }
    }

    /// <summary>画面いっぱいの演出に使う絵を、暗転のすぐ上に置く</summary>
    public RawImage Paint(Texture2D t)
    {
        var i = Picture("演出", root, t, new Vector2(.5f, .5f), Vector2.zero, 100, Color.clear);
        i.transform.SetSiblingIndex(1);
        return i;
    }

    /// <summary>世界の場所が、画面のどこに映るか</summary>
    public bool Spot(Vector3 at, out Vector2 on)
    {
        on = Vector2.zero;
        var cam = player.View ? player.View.cam : null;
        var s = cam ? cam.WorldToScreenPoint(at) : Vector3.back;
        return s.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(root, s, canvas.worldCamera, out on);
    }

    // 桜の紋と、いま出せる技の案内
    void Arts(float dt, bool locked)
    {
        var c = player.Combat;
        if (!c) return;
        bool full = c.Crest >= PlayerCombat.CrestMost;
        for (int i = 0; i < crest.Length; i++)
        {
            float v = Mathf.Clamp01(c.Crest - i);
            crestPop[i] = v >= 1 ? Mathf.MoveTowards(crestPop[i], 1, dt * 4) : 0;
            float pop = v >= 1 ? 1 + .7f * Mathf.Sin(crestPop[i] * Mathf.PI) : v;
            crest[i].rectTransform.localScale = Vector3.one * (pop + (full ? .10f * Mathf.Sin(Time.time * 5 + i) : 0));
            crest[i].color = v >= 1 ? Color.Lerp(Rose, Color.white, 1 - crestPop[i]) : new Color(Rose.r, Rose.g, Rose.b, .45f);
        }
        ougi.enabled = ougiArt.Ready && !Hidden;   // 案内は、押せば出るときだけ
        ougi.color = new Color(Pale.r, Pale.g, Pale.b, .7f + .3f * Mathf.Sin(Time.time * 5));
        var image = c.Mirror.Latest;
        Place(flip, flipArt.Ready && !Hidden, image ? image.transform.position + Vector3.up * 1.95f : Vector3.zero, 0);
        UpdateFlipCooldownUi(dt, image);
        finish.enabled = (finishArt.Ready || rendArt.Ready) && !Hidden;
        finish.rectTransform.localScale = Vector3.one * (1 + .05f * Mathf.Sin(Time.time * 8));
    }

    void UpdateFlipCooldownUi(float dt, MirrorImage image)
    {
        if (!flipArt || !flipHud) return;
        bool cooling = flipArt.OnCooldown;
        if (wasFlipCooling && !cooling) flipFlash = Mathf.Max(flipFlash, .75f);
        wasFlipCooling = cooling;
        flipFlash = Mathf.MoveTowards(flipFlash, 0, dt * 3.0f);

        bool show = !Hidden && (image || cooling);
        flipShow = Mathf.MoveTowards(flipShow, show ? 1 : 0, dt * (Hidden ? 5 : 4));
        flipHud.alpha = flipShow;

        float ratio = flipArt.CooldownFill;
        flipRing.fillAmount = ratio;
        Span(flipBarFill, ratio, false);
        flipReadyIcon.enabled = !cooling;
        flipWaitIcon.enabled = cooling;

        var flashColor = Color.Lerp(FlipReady, Color.Lerp(Rose, Color.white, .55f), flipFlash);
        flipRing.color = cooling ? FlipCool : flashColor;
        flipBarImage.color = cooling ? FlipCool : Color.Lerp(Cyan, Color.white, flipFlash * .8f);
        flipReadyIcon.color = Color.Lerp(Pale, Rose, flipFlash * .45f);
        flipLabel.color = cooling
            ? new Color(FlipCool.r, FlipCool.g, FlipCool.b, .52f)
            : Color.Lerp(FlipReady, Pale, .25f + .25f * Mathf.Sin(Time.time * 4) + flipFlash * .5f);

        float pop = 1 + .24f * Mathf.Sin(flipFlash * Mathf.PI);
        flipMedallion.localScale = Vector3.one * (cooling ? 1 : pop);

        Vector2 at = default;
        bool worldCool = !Hidden && image && cooling && Spot(image.transform.position + Vector3.up * 1.95f, out at);
        flipWorldBar.group.alpha = worldCool ? 1 : 0;
        if (worldCool)
        {
            Span(flipWorldBar.fill, ratio, false);
            Span(flipWorldBar.trail, ratio, false);
            flipWorldBar.back.anchoredPosition = at;
        }
    }

    void Place(RawImage i, bool on, Vector3 at, float rise)
    {
        var cam = player.View ? player.View.cam : null;
        var s = cam ? cam.WorldToScreenPoint(at) : Vector3.back;
        i.enabled = on && s.z > 0;
        if (i.enabled && RectTransformUtility.ScreenPointToLocalPointInRectangle(root, s, canvas.worldCamera, out var at2)) i.rectTransform.anchoredPosition = at2 + Vector2.up * rise;
    }
}
