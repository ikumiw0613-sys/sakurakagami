using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 序章「桜の下の約束」。1855年の春、灯野の里を妹のひわと歩き、鳥居で別れ、手水鉢の水から鏡世へ渡って第一章につながる。
/// 舞台は Village(社とは離れた場所)。出来事はどれも旗を持ち、1度しか起きない。終わると、操作・服・光・音を第一章のものへ戻す。
/// 起動画面(HTML)が Choose で、どちらの章から始めるかを決める。途中の保存はなく、開き直すと章の始めから。
/// </summary>
public class Prologue : MonoBehaviour
{
    /// <summary>いま目指していること: 家→(橋)→一本桜→帰り道のお守り→鳥居→別れ→手を振る→手水鉢→鏡渡り</summary>
    public enum Step { Off, Home, Cherry, Back, Torii, Part, Wave, Basin, Cross }

    [Serializable] public class Dye { public Material from, to; }

    public PlayerController player;
    public Duel duel;
    public Story story;
    public CombatHud hud;
    public Atori atori;
    public Garden garden;
    public Village village;
    public Sister sister;
    [Header("0 = 序章から、1 = 第一章から")] public int chapter;
    [Header("つぐみの着物。仮のあいだは、いまの和装を藍に染めて代える")] public int kimono = 1;
    public Dye[] dyes;
    [Header("お守りと旅の荷")] public Transform charm;
    public Transform pack, load;   // 道ばたの荷と、背負った荷
    public Texture2D waveKey, basinKey, petal;

    public Step Now { get; private set; }
    /// <summary>序章のあいだ。第一章の戦いと水庭は動かない</summary>
    public bool Running => Now != Step.Off;
    public bool Finished { get; private set; }
    /// <summary>済んだ出来事。どれも1度だけ</summary>
    public bool SawHouse { get; private set; }
    public bool SawRiver { get; private set; }
    public bool Lunched { get; private set; }
    public int Charms { get; private set; }   // お守りを受け取った回数。1 を超えない
    public bool Parted { get; private set; }
    public bool Waved { get; private set; }
    public int Rescues { get; private set; }

    const float Remind = 45, CrossLength = 5.4f, DropAt = 2.3f;

    float time, idle, veil, birds = 6, wrong;
    bool chosen, turnedBack, gate;
    string note;
    Vector3 startAt, safe;
    float startYaw;
    int wasWorn;
    Material[][] kept;
    AudioSource river;
    float riverLoud;
    Wardrobe wardrobe;
    RawImage leaf;
    RawImage[] rings;
    Func<Vector3, float, bool> steps;

    /// <summary>起動画面から: どの章から始めるか。始めたあとは変えられない</summary>
    public void Choose(int n)
    {
        if (!player.Session.Started && !chosen) chapter = n;
    }

    void Start()
    {
        startAt = player.transform.position;
        startYaw = player.transform.eulerAngles.y;
        wardrobe = player.GetComponent<Wardrobe>();
        load.gameObject.SetActive(false);
        pack.gameObject.SetActive(false);   // 旅の支度は、弁当のあとで初めて見える
        charm.gameObject.SetActive(false);
        atori.Follow(true);
        atori.gameObject.SetActive(false);   // 起動画面には出さない
    }

    void Go(Step s, string remind = null)
    {
        Now = s;
        time = idle = 0;
        note = remind;
        if (remind != null) story.Note(remind);
    }

    // 会話を始める。もう話した・話を出さない設定なら、すぐ次へ
    void Talk(string scene, Action then)
    {
        if (!story.Tell(scene, then)) then?.Invoke();
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    Vector3 Local => player.transform.position - village.transform.position;

    // 二人を持ち場に立たせ、向かい合わせる
    void Meet(Vector3 me, Vector3 her, Vector3? look = null)
    {
        player.CancelAction();
        player.Motor.Warp(me + Vector3.up * .03f);
        Turn((look ?? her) - me);
        sister.Place(her, look ?? me);
    }

    void Turn(Vector3 d)
    {
        d.y = 0;
        player.transform.rotation = Quaternion.LookRotation(d);
        player.View.Behind();
    }

    /// <summary>始める。Duel が、第一章の最初の会話より先に呼ぶ。序章を遊ぶなら true</summary>
    public bool Begin()
    {
        if (chosen) return Running;
        chosen = true;
        if (chapter > 0) { Wake(); return false; }
        village.Show(true);
        garden.enabled = false;
        duel.fox.Hide();
        player.Controls.Peaceful = true;
        steps = player.Effects.Stepped;
        player.Effects.Stepped = Stepped;
        Dress(true);
        Sound(true);
        Vector3 at = village["start"], her = village["sister"];
        player.Motor.Warp(at);
        player.transform.rotation = Quaternion.Euler(0, 200, 0);
        player.View.yaw = 28;
        player.View.pitch = 8;
        sister.gameObject.SetActive(true);
        sister.Place(her, at);
        sister.Walk(at + new Vector3(-.75f, 0, -.85f), at, 3.6f);
        safe = at;
        hud.Fade = 0;
        Go(Step.Home);
        Talk("pro_open", () =>
        {
            Turn(village["viewpoint"] - at);
            sister.Follow();
            CombatHud.Say(CombatHud.Word.Prologue);
            Go(Step.Home, "note_home");
        });
        return true;
    }

    void Wake()
    {
        atori.gameObject.SetActive(true);
        atori.Follow(true);
    }

    // 刀と水鏡の飾りを外し、着物の色を替える
    void Dress(bool on)
    {
        if (on)
        {
            wasWorn = wardrobe.worn;
            wardrobe.SetOutfit(kimono);
            wardrobe.Locked = true;
        }
        var skins = wardrobe.looks[kimono].GetComponentsInChildren<Renderer>(true);
        if (on) kept = Array.ConvertAll(skins, r => r.sharedMaterials);
        for (int k = 0; k < skins.Length; k++)   // 動いているあいだの材質は VRM が作った写しなので、名前で見分ける
            skins[k].sharedMaterials = on ? Array.ConvertAll(kept[k], m => Array.Find(dyes, d => m && d.from.name == m.name)?.to ?? m) : kept[k];
        var sword = player.Combat.Sword;
        foreach (var s in new[] { sword.hand, sword.saya }) foreach (var r in s.GetComponentsInChildren<Renderer>(true)) r.enabled = !on;
        if (on) return;
        int wish = wardrobe.Wish;
        wardrobe.Locked = false;
        wardrobe.SetOutfit(wish >= 0 ? wish : wasWorn);
    }

    // ---- 音 ----
    void Sound(bool on)
    {
        if (!on) { if (river) river.Stop(); return; }
        river = river ? river : gameObject.AddComponent<AudioSource>();
        river.clip = CombatSound.Clip("river");
        river.loop = true;
        river.volume = 0;
        river.Play();
        riverLoud = 1;
    }

    void Listen(float dt)
    {
        if (!river) return;
        float near = Mathf.InverseLerp(48, 5, village.River(player.transform.position));
        river.volume = Mathf.Lerp(river.volume, (.05f + .40f * near * near) * riverLoud, 1 - Mathf.Exp(-4 * dt));
        birds -= dt;
        if (birds > 0 || Now >= Step.Cross) return;
        birds = UnityEngine.Random.Range(11f, 24);
        CombatSound.Play("uguisu", UnityEngine.Random.Range(.25f, .5f));
    }

    bool Stepped(Vector3 foot, float speed)
    {
        var p = foot - village.transform.position;
        bool wood = Mathf.Abs(p.x) < 1.9f && Mathf.Abs(p.z) < 7.8f;
        CombatSound.Play(wood ? "step_wood" : "step_soil", (wood ? .5f : .28f) * Mathf.Lerp(.55f, 1, speed / 5));
        return true;
    }

    // ---- 進行 ----
    /// <summary>Duel が毎フレーム呼ぶ。会話のあいだは呼ばれない</summary>
    public void Tick()
    {
        float dt = Time.deltaTime;
        hud.PromptAt = null;
        hud.PromptKey = null;
        if (!(player.Session.Playing || player.Controls.scripted)) return;
        time += dt;
        idle += dt;
        if (note != null && idle > Remind) { idle = 0; story.Note(note); }
        if (Now != Step.Cross) Rescue(dt);
        var p = Local;
        switch (Now)
        {
            case Step.Home:
                sister.Follow();
                if (!SawHouse && p.z > -19.5f && p.z < -8) { House(); break; }
                if (!SawRiver && Mathf.Abs(p.x) < 2 && p.z > -1.5f && p.z < 7) { River(); break; }
                if (p.z > 7) Go(Step.Cherry, "note_cherry");
                break;
            case Step.Cherry: ToCherry(p); break;
            case Step.Back:
                sister.Follow();
                if (Flat(player.transform.position, village["back"]) < 3.6f || p.x < 2 && p.z > 9 || p.z < 7 && p.x < 12) Charm();
                break;
            case Step.Torii:
                sister.Follow();
                if (!gate && p.x < -8 && p.x > -14.5f && p.z > 13.6f) Gate();
                break;
            case Step.Part:
                Stay();
                if (p.x < -4 && p.z > 25) Part();
                break;
            case Step.Wave: Wave(dt); break;
            case Step.Basin:
                Stay();
                if (Flat(player.transform.position, village["basin"]) > 1.9f || p.y < 5) break;
                hud.PromptAt = village["basin"] + new Vector3(-1.2f, 1.15f, 0);
                hud.PromptKey = basinKey;
                if (player.Controls.Touched) { Turn(Vector3.left); Talk("pro_basin", Cross); }
                break;
            case Step.Cross: Crossing(); break;
        }
    }

    // 音と幕は、会話のあいだも動かし続ける
    void Update()
    {
        if (!Running) return;
        float dt = Time.deltaTime;
        Listen(dt);
        if (veil > 0 && !story.Talking && Now != Step.Cross) { veil = Mathf.MoveTowards(veil, 0, dt * 1.6f); hud.Fade = veil; }
    }

    // 川へ落ちたら、直前にいた安全な所へ
    void Rescue(float dt)
    {
        var p = player.transform.position;
        if (p.y < -.32f)
        {
            CombatSound.Play("splash", .5f);
            for (int i = 0; i < 3; i++) SakuraWorld.Ripple(p, 1.5f);
            player.CancelAction();
            player.Motor.Warp(safe + Vector3.up * .05f);
            sister.Place(safe - player.transform.forward * .9f, safe);
            if (Now < Step.Part) sister.Follow();
            Rescues++;
            veil = 1;
            hud.Fade = 1;
        }
        else if (player.Motor.OnGround && p.y > .55f && player.State == PlayerAnimation.Locomotion) { if (Flat(p, safe) > .8f) { safe = (safe + p) / 2; safe = p - (p - safe).normalized * .6f; } }
    }

    // 昼になっても戸の閉まった、となりの家。里で起きている、小さな困りごと
    void House()
    {
        SawHouse = true;
        var o = village.transform.position;
        var me = player.transform.position;
        Meet(me, me + new Vector3(.95f, 0, .25f), o + new Vector3(-9.2f, 0, -11.6f));
        Talk("pro_house", () => { Turn(o + new Vector3(0, 0, -4) - me); sister.Follow(); Go(Step.Home, "note_home"); });
    }

    void River()
    {
        SawRiver = true;
        var o = village.transform.position;
        Meet(o + new Vector3(.25f, 1.05f, .5f), o + new Vector3(1.02f, 1.05f, 1.35f), o + new Vector3(9, 0, 3.4f));
        Talk("pro_river", () => { Turn(Vector3.forward); sister.Follow(); Go(Step.Cherry, "note_cherry"); });
    }

    // ひわが前を行く。社の方へ先に行っても何も起こらず、ひわが桜を指して待つ
    void ToCherry(Vector3 p)
    {
        if (Flat(player.transform.position, village["cherry"]) < 3.4f) { Lunch(); return; }
        bool away = p.z > 11 && p.x < -5;
        if (away && !turnedBack)
        {
            turnedBack = true;
            wrong = 0;
            var me = player.transform.position;
            sister.Place(me + (village["cherry"] - me).normalized * 1.5f, me);
            Turn(sister.transform.position - me);
            Talk("pro_notyet", () => story.Note("note_cherry"));
            return;
        }
        if (away) { wrong += Time.deltaTime; if (wrong > 14) { wrong = 0; story.Note("note_cherry"); } }
        var to = village.Along("east", player.transform.position, 4.2f, out float off);
        if (p.z > 6.5f && off < 5 && !away) sister.Walk(to, Flat(sister.transform.position, player.transform.position) > 3 ? player.transform.position : village["cherry"], player.Speed > 4.5f ? 7 : 4.6f);
        else sister.Follow();
    }

    void Lunch()
    {
        Lunched = true;
        Meet(village["cherry"], village["cherry_sis"]);
        Talk("pro_lunch", () => { pack.gameObject.SetActive(true); Turn(village["back"] - village["cherry"]); sister.Follow(); Go(Step.Back, "note_back"); });
    }

    void Charm()
    {
        if (Charms > 0) return;
        Charms = 1;
        var at = village["back"];
        Meet(at, at + new Vector3(.95f, 0, .35f));
        Talk("pro_charm", () =>
        {
            charm.gameObject.SetActive(false);
            pack.gameObject.SetActive(false);
            load.gameObject.SetActive(true);
            CombatSound.Play("garden_bloom", .35f);
            Turn(village["torii"] - at);
            sister.Follow();
            Go(Step.Torii, "note_torii");
        });
        charm.position = sister.transform.position + sister.transform.forward * .34f + Vector3.up * .80f;
        charm.rotation = Quaternion.LookRotation(-sister.transform.forward);
    }

    void Gate()
    {
        gate = true;
        var o = village.transform.position;
        Meet(o + Farewell.Sister + new Vector3(-.95f, 0, .5f), o + Farewell.Sister);
        Talk("pro_gate", () => { Turn(Vector3.forward); Stay(); Go(Step.Part, "note_part"); });
    }

    // ひわは、鳥居の手前から先へは来ない
    void Stay()
    {
        var at = village.World(Farewell.Sister);
        if (Flat(sister.transform.position, at) > .4f) sister.Walk(at, player.transform.position);
        else sister.Stay(player.transform.position);
    }

    void Part()
    {
        if (Parted) return;
        Parted = true;
        var o = village.transform.position;
        Meet(o + Farewell.Tsugumi, o + Farewell.Sister);
        Talk("pro_part", () => Go(Step.Wave, "note_wave"));
    }

    // 手を振ると、ひわが大きく振り返す。振らずに先へ進んでも(Enter でも)、別れは済む
    void Wave(float dt)
    {
        var here = village.World(Farewell.Tsugumi);
        bool waving = player.Action is WaveAction;
        if (!Waved)
        {
            sister.Stay(player.transform.position);
            hud.PromptAt = player.transform.position + Vector3.up * 1.95f;
            hud.PromptKey = waveKey;
            if (Flat(player.transform.position, here) < 1) player.View.Stage(village.World(Farewell.Camera), village.World(Farewell.Look), Farewell.Fov, 99);
            if (!waving && player.Controls.Touched && player.State == PlayerAnimation.Locomotion && player.Motor.OnGround) { player.Do(player.GetComponent<WaveAction>()); waving = true; }
            var k = Keyboard.current;
            bool skip = k != null && k.enterKey.wasPressedThisFrame && !player.Session.JustBegan && !player.Controls.scripted && !story.JustEnded;
            if (!waving && !skip && Flat(player.transform.position, here) < 4) return;
            Waved = true;
            time = 0;
            if (waving) player.transform.rotation = Quaternion.LookRotation(new Vector3(sister.transform.position.x - player.transform.position.x, 0, sister.transform.position.z - player.transform.position.z));
            sister.Wave(4);
            return;
        }
        if (Flat(player.transform.position, here) < 1.2f && time < 2.6f) { player.View.Stage(village.World(Farewell.Camera), village.World(Farewell.Look), Farewell.Fov, 99); return; }
        sister.Wave(3);
        Talk("pro_bye", () => { Turn(village["basin"] - player.transform.position); sister.Wave(2); Go(Step.Basin, "note_basin"); });
    }

    // ---- 鏡渡り: 花びらが落ち、波紋が画面を覆い、暗くなる。絵は2Dなので、画質によらず同じに出る ----
    void Cross()
    {
        if (Now == Step.Cross) return;
        Go(Step.Cross);
        player.CancelAction();
        var at = village["basin"];
        player.Motor.Warp(at + Vector3.up * .03f);
        Turn(Vector3.left);
        leaf = hud.Paint(petal);
        rings = new RawImage[4];
        var ring = RingTexture();
        for (int i = 0; i < rings.Length; i++) rings[i] = hud.Paint(ring);
        dropped = false;
    }
    bool dropped;

    static Texture2D RingTexture()
    {
        const int N = 256;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var c = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float r = new Vector2(x - N / 2 + .5f, y - N / 2 + .5f).magnitude / (N / 2);
                float a = Mathf.Exp(-Mathf.Pow((r - .90f) / .035f, 2)) + .35f * Mathf.Exp(-Mathf.Pow((r - .74f) / .05f, 2)) + .10f * Mathf.Clamp01(1 - r / .9f);
                c[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(a)));
            }
        t.SetPixels32(c);
        t.Apply(false, true);
        return t;
    }

    void Crossing()
    {
        player.Controls.Mute(time < DropAt ? -1 : 4);
        var bowl = village["basin"] + new Vector3(-1.35f, .67f, 0);   // 水面の中央
        float u = Mathf.SmoothStep(0, 1, time / 2.2f);
        player.View.Stage(bowl + new Vector3(Mathf.Lerp(1.05f, .55f, u), Mathf.Lerp(1.15f, .78f, u), Mathf.Lerp(-.75f, -.30f, u)), bowl + Vector3.up * .02f, Mathf.Lerp(46, 40, u), 99);
        // 花びら: 左右に揺れながら水へ
        float d = Mathf.Clamp01((time - .3f) / (DropAt - .3f)), sway = Mathf.Sin(d * 9) * .10f * (1 - d);
        var at = bowl + new Vector3(sway, Mathf.Lerp(.62f, 0, d), sway * .6f);
        leaf.enabled = hud.Spot(at, out var on) && time > .3f;
        leaf.rectTransform.anchoredPosition = on;
        leaf.rectTransform.sizeDelta = new Vector2(62, 62 * Mathf.Lerp(.5f + .5f * Mathf.Abs(Mathf.Cos(d * 8)), .55f, d));
        leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, 40 + d * 260);
        leaf.color = new Color(1, .86f, .91f, Mathf.Clamp01((time - .3f) * 4) * Mathf.Clamp01((CrossLength - 1.2f - time) * 2));
        if (d >= 1 && !dropped) { dropped = true; CombatSound.Play("petal_drop", .9f); CombatSound.Play("mirror", .5f); }
        hud.Spot(bowl, out var heart);
        for (int i = 0; i < rings.Length; i++)
        {
            float t = (time - DropAt - i * .42f) / 1.9f;
            rings[i].enabled = t > 0 && t < 1;
            if (!rings[i].enabled) continue;
            float w = 40 + 3300 * t * t;
            rings[i].rectTransform.anchoredPosition = Vector2.Lerp(heart, Vector2.zero, t);
            rings[i].rectTransform.sizeDelta = new Vector2(w, w * Mathf.Lerp(.62f, 1, t));
            rings[i].color = new Color(.80f, .93f, 1, .85f * Mathf.Clamp01(t * 12) * (1 - t * t));
        }
        if (dropped) riverLoud = Mathf.MoveTowards(riverLoud, 0, Time.deltaTime / 1.4f);   // 川の音が遠のく
        hud.Fade = Mathf.Clamp01((time - DropAt - .7f) / 1.5f);
        if (time >= CrossLength) Close();
    }

    /// <summary>鏡世へ。里をしまい、戦いの服と操作へ戻して、第一章のいつもの出発点に立たせる</summary>
    void Close()
    {
        if (Finished) return;
        Finished = true;
        Destroy(leaf.gameObject);
        foreach (var r in rings) Destroy(r.gameObject);
        sister.gameObject.SetActive(false);
        load.gameObject.SetActive(false);
        Sound(false);
        village.Show(false);
        garden.enabled = true;
        player.Effects.Stepped = steps;   // 足音も、水庭の決まりに戻る
        Dress(false);
        player.Motor.Warp(startAt);
        player.transform.rotation = Quaternion.Euler(0, startYaw, 0);
        player.View.yaw = startYaw;
        player.View.pitch = 9;
        player.Motor.Settle();
        player.Controls.Peaceful = false;
        hud.PromptAt = null;
        hud.PromptKey = null;
        hud.Fade = story.Off ? 0 : 1;   // いつもは、第一章の最初の会話が暗転から明ける
        Wake();
        atori.Ring(1);   // 鈴が一度だけ鳴る
        Go(Step.Off);
        SkChapter(1);
    }

    // ---- 会話の構図 ----
    /// <summary>序章だけの構図: カメラの位置、見る所、画角</summary>
    public (Vector3 at, Vector3 look, float fov) Frame(Story.Shot shot, float t)
    {
        var o = village.transform.position;
        Vector3 p = player.transform.position, s = sister.transform.position, mid = (p + s) / 2 + Vector3.up * .98f;
        var f = s - p;
        f.y = 0;
        f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized;
        var r = Vector3.Cross(Vector3.up, f);
        charm.gameObject.SetActive(shot == Story.Shot.Charm);   // 手もとを大きく写すときだけ見せる
        switch (shot)
        {
            case Story.Shot.Sister:
                // つぐみの肩が前をふさがないよう、斜めから
                Vector3 e = sister.Eye, sf = Quaternion.Euler(0, Now >= Step.Wave ? 14 : gate ? -48 : 44, 0) * sister.transform.forward;
                return (e + sf * (1.32f - t * .012f) + Vector3.up * .02f, e - Vector3.up * .06f, 36);
            case Story.Shot.Pair:
                float way = Vector3.Dot(r, Aim()) > 0 ? -1 : 1;   // 背景に見せたい方の、反対側から
                return (mid + r * (way * (2.7f - t * .02f)) + Vector3.up * .22f - f * .2f, mid + Vector3.up * .10f, 42);
            case Story.Shot.View: return (o + new Vector3(-.15f + t * .02f, 2.95f, -18.2f + t * .13f), o + new Vector3(.9f, 2.5f, 0), 48);
            case Story.Shot.River: return (o + new Vector3(-1.45f, 2.55f, 2.0f + t * .03f), o + new Vector3(6.5f, .1f, .9f), 50);
            case Story.Shot.Mark: return (o + new Vector3(2.55f, 2.05f, 6.5f + t * .02f), o + new Vector3(3.72f, .74f, 7.94f), 32);
            case Story.Shot.Cherry: return (o + new Vector3(15.6f, 3.5f + t * .05f, 13.2f), o + new Vector3(23.2f, 6.6f, 23), 56);
            case Story.Shot.Lunch: var b = o + new Vector3(20.5f, 2.75f, 19.2f); return (b + new Vector3(-1.1f, 1.25f, -1.35f + t * .02f), b + new Vector3(.05f, 0, .1f), 40);
            case Story.Shot.Gap: return (o + new Vector3(19.6f, 4.7f, 18.6f), o + new Vector3(-11, 5.0f, 24.2f), 27 - t * .2f);
            case Story.Shot.Charm: return (charm.position + sister.transform.forward * .34f + Vector3.up * .06f + sister.transform.right * (.05f - t * .004f), charm.position, 26);
            case Story.Shot.Pack: return (pack.position + new Vector3(-1.5f, .85f, -1.7f + t * .02f), pack.position + Vector3.up * .28f, 36);
            case Story.Shot.House: return (o + new Vector3(-1.9f + t * .03f, 2.5f, -17.6f), o + new Vector3(-8.2f, 2.1f, -11.8f), 46);
            case Story.Shot.Basin: { var bowl = village["basin"] + new Vector3(-1.35f, .67f, 0); return (bowl + new Vector3(1.05f, 1.15f - t * .01f, -.75f), bowl + Vector3.up * .02f, 46); }
            default: return (village.World(Farewell.Camera) + Vector3.forward * (t * .02f), village.World(Farewell.Look), Farewell.Fov);
        }
        Vector3 Aim() => (Lunched && Charms == 0 ? village["cherry"] + new Vector3(4, 0, 6) : gate ? village.World(new Vector3(-11, 0, 24)) : Charms > 0 ? village.World(new Vector3(24, 0, 23)) : village["cherry"]) - mid;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkChapter(int n);
#else
    static void SkChapter(int n) { }
#endif
}
