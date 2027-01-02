using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 序章「桜の下の約束」。1855年の春。妹のひわと花見に行き、家に帰って母と夕餉を囲む。夜、鈴に呼ばれて社へ向かい、母から一族の役目を聞く。
/// 旅立ちの朝(仮)は、鳥居で別れ、社に祀られた鏡に触れて鏡世へ渡り、第一章につながる。
/// 舞台は Village(社とは離れた場所)。出来事はどれも旗を持ち、1度しか起きない。終わると、操作・服・光・音を第一章のものへ戻す。
/// 起動画面(HTML)が Choose で、どちらの章から始めるかを決める。途中の保存はなく、開き直すと章の始めから。
/// </summary>
public class Prologue : MonoBehaviour
{
    /// <summary>いま目指していること: 橋→一本桜→(夕)家へ帰る→(夜)鈴の鳴る社→(朝)鳥居→別れ→手を振る→社の鏡→鏡渡り</summary>
    public enum Step { Off, Home, Cherry, Return, Night, Torii, Part, Wave, Mirror, Cross }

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
    [Header("弁当の包みと、桜の下の敷物")] public GameObject bento;
    public GameObject picnic;
    [Header("母と、社の鈴・鏡")] public Sister mother;
    public Transform bell, mirror;   // 鈴は綱の上端、鏡は面の中央
    public GameObject below;         // 手水鉢の水に映る、花のない枝
    public Texture2D waveKey, mirrorKey, bellKey;

    public Step Now { get; private set; }
    /// <summary>序章のあいだ。第一章の戦いと水庭は動かない</summary>
    public bool Running => Now != Step.Off;
    public bool Finished { get; private set; }
    /// <summary>済んだ出来事。どれも1度だけ</summary>
    public bool SawMark { get; private set; }
    public bool Lunched { get; private set; }
    public bool Supper { get; private set; }
    public bool Slept { get; private set; }
    public bool Rang { get; private set; }    // 鈴を調べ、母の話を聞いた
    public int Charms { get; private set; }   // お守りを受け取った回数。1 を超えない
    public bool Parted { get; private set; }
    public bool Waved { get; private set; }
    public int Rescues { get; private set; }

    const float Remind = 45, CrossLength = 5.6f, TouchAt = 1.5f, BellGap = 5.2f;

    float time, idle, veil, birds = 6, wrong, ring, swing, dim, sleeve;
    bool chosen, turnedBack, gate, passed, saidHouse, saidMoon, saidSteps, near, hushed;
    Action next;           // 暗転したら、すること
    Story.Shot? held;      // 暗転するまで見せておく構図
    string note;
    Vector3 startAt, safe;
    float startYaw;
    int wasWorn;
    Material[][] kept;
    AudioSource river;
    float riverLoud;
    Wardrobe wardrobe;
    RawImage[] rings;
    Func<Vector3, float, bool> steps;

    /// <summary>起動画面から: どの章から始めるか。始めたあとは変えられない</summary>
    public void Choose(int n)
    {
        if (player.Session.Started || chosen) return;
        if (n == 2) { UnityEngine.SceneManagement.SceneManager.LoadScene("Suikyo"); return; }   // 第二章は、別のシーンに分けてある
        if (n == 3) { UnityEngine.SceneManagement.SceneManager.LoadScene("Hyakki"); return; }
        chapter = n;
    }

    void Start()
    {
        startAt = player.transform.position;
        startYaw = player.transform.eulerAngles.y;
        wardrobe = player.GetComponent<Wardrobe>();
        load.gameObject.SetActive(false);
        pack.gameObject.SetActive(false);   // 旅の支度は、弁当のあとで初めて見える
        charm.gameObject.SetActive(false);
        bento.SetActive(false);
        below.SetActive(false);
        mirror.gameObject.SetActive(false);   // 旅立ちの朝までは、曇った銅の鏡。向こう側は映らない
        mother.gameObject.SetActive(false);
        story.LineShown += Cue;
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

    // 暗転して、場所や時刻を変える。held があれば、暗くなるまでその構図を見せておく
    void Shift(Action mid, Story.Shot? hold = null)
    {
        next = mid;
        held = hold;
        dim = 0;
    }

    void Dimming(float dt)
    {
        player.Controls.Mute(-1);
        if (held is Story.Shot s) { var (at, look, fov) = Frame(s, 6); player.View.Stage(at, look, fov, 99); }
        dim += dt;
        hud.Fade = Mathf.Clamp01(dim / .7f);
        if (dim < 1.0f) return;
        var mid = next;
        next = null;
        held = null;
        player.View.Cut();
        mid();
        if (next == null && !story.Talking) veil = 1;
    }

    // 姿勢を変える。正座や寝た姿勢は、会話のあいだも続く
    void Pose(string state) { player.CancelAction(); if (player.State != state) player.Anim.Play(state, 0); }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    Vector3 Local => player.transform.position - village.transform.position;

    // 二人を持ち場に立たせ、向かい合わせる
    void Meet(Vector3 me, Vector3 her, Vector3? look = null)
    {
        Pose(PlayerAnimation.Locomotion);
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
        Vector3 at = village["start"], her = at + new Vector3(3.1f, 0, 4.6f);   // ひわは、道の先で手を振っている
        player.Motor.Warp(at);
        player.transform.rotation = Quaternion.Euler(0, 34, 0);
        player.View.yaw = 34;
        player.View.pitch = 8;
        sister.gameObject.SetActive(true);
        sister.Place(her, at);
        bento.SetActive(true);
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
        float inside = village.Time >= Village.Hour.Hearth ? .25f : 1, near = Mathf.InverseLerp(48, 5, village.River(player.transform.position));
        river.volume = Mathf.Lerp(river.volume, (.05f + .40f * near * near) * riverLoud * inside, 1 - Mathf.Exp(-4 * dt));
        birds -= dt;
        if (birds > 0 || Now >= Step.Cross || village.Time != Village.Hour.Day) return;
        birds = UnityEngine.Random.Range(11f, 24);
        CombatSound.Play("uguisu", UnityEngine.Random.Range(.25f, .5f));
    }

    // ---- 守りの鈴 ----
    // 夜の里では、ひとりでに鳴り続ける。社へ近づくほど大きく聞こえる
    void Toll(float dt)
    {
        bool calls = Now == Step.Night && !hushed;
        swing = Mathf.MoveTowards(swing, calls ? .25f : 0, dt * (calls ? .22f : 1.2f));
        bell.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 5.1f) * 26 * swing, 0, Mathf.Sin(Time.time * 4.3f) * 13 * swing);
        if (!calls || next != null) return;
        ring -= dt;
        if (ring > 0) return;
        ring = BellGap;
        Ring(Mathf.Lerp(.16f, .95f, Mathf.InverseLerp(62, 4, Flat(player.transform.position, bell.position))));
    }

    void Ring(float loud)
    {
        CombatSound.Play("bell", loud);
        swing = 1;
    }

    /// <summary>台詞に合わせて、音・立ち位置・見せるものを変える</summary>
    void Cue(string scene, int line)
    {
        if (!Running) return;
        if (scene == "pro_open" && line == 3) sister.Wave(2);
        if (scene == "pro_open" && line == 5) { var p = player.transform.position; sister.Place(p + player.transform.forward * 1.25f + player.transform.right * .3f, p); }
        if (scene == "pro_sleep" && line == 6) sister.Asleep = true;   // 寝息が聞こえはじめる
        if (scene == "pro_sleep" && line is 7 or 8) CombatSound.Play("bell", line == 7 ? .14f : .2f);
        if (scene == "pro_night" && line == 1) { ring = BellGap; Ring(.2f); }
        if (scene != "pro_bell") return;
        if (line == 0) Ring(.8f);
        if (line == 2) hushed = true;
        var bowl = village["basin"];
        if (line == 3)   // 手水鉢の前へ。母は、まだ後ろにいる
        {
            player.Motor.Warp(bowl + Vector3.up * .03f);
            player.transform.rotation = Quaternion.LookRotation(Vector3.left);
            mother.gameObject.SetActive(true);
            mother.Place(bowl + new Vector3(1.25f, 0, -.75f), bowl);
        }
        if (line == 6) player.transform.rotation = Quaternion.LookRotation(mother.transform.position - player.transform.position);
        if (line == 8) mother.Place(bowl + new Vector3(.92f, 0, -.55f), bowl);   // 手を取って、水際から下がらせる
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
        if (next != null) { Dimming(dt); return; }
        time += dt;
        idle += dt;
        if (note != null && idle > Remind) { idle = 0; story.Note(note); }
        if (Now != Step.Cross) Rescue(dt);
        var p = Local;
        switch (Now)
        {
            case Step.Home:
                sister.Follow();
                if (!SawMark && Mathf.Abs(p.x) < 2 && p.z > -.5f && p.z < 7) { SawMark = true; story.Note("note_mark"); }
                if (p.z > 7) { Go(Step.Cherry); note = "note_cherry"; }
                break;
            case Step.Cherry: ToCherry(p); break;
            case Step.Return: Homeward(p, dt); break;
            case Step.Night: Calling(p); break;
            case Step.Torii:
                sister.Follow();
                if (!gate && p.x < -8 && p.x > -14.5f && p.z > 13.6f) Gate();
                break;
            case Step.Part:
                Stay();
                if (p.x < -4 && p.z > 25) Part();
                break;
            case Step.Wave: Wave(dt); break;
            case Step.Mirror:
                Stay();
                if (Flat(player.transform.position, village["mirror"]) > 1.7f || p.y < 5) break;
                hud.PromptAt = mirror.position + new Vector3(0, .55f, 0);
                hud.PromptKey = mirrorKey;
                if (player.Controls.Touched) { player.Motor.Warp(village["mirror"] + Vector3.up * .03f); Turn(mirror.position - village["mirror"]); Talk("pro_mirror", Cross); }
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
        Toll(dt);
        if (veil > 0 && next == null && !story.Talking && Now != Step.Cross) { veil = Mathf.MoveTowards(veil, 0, dt * 1.6f); hud.Fade = veil; }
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
            if (Now != Step.Night) sister.Place(safe - player.transform.forward * .9f, safe);
            if (Now < Step.Part && Now != Step.Night) sister.Follow();
            Rescues++;
            veil = 1;
            hud.Fade = 1;
        }
        else if (player.Motor.OnGround && p.y > .55f && player.State == PlayerAnimation.Locomotion) { if (Flat(p, safe) > .8f) { safe = (safe + p) / 2; safe = p - (p - safe).normalized * .6f; } }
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

    // 桜の下。二人で敷物に座り、食べて、寝転ぶ。暗転すると夕方になっている
    void Lunch()
    {
        Lunched = true;
        bento.SetActive(false);
        picnic.SetActive(true);
        var c = picnic.transform.position;
        Meet(c + new Vector3(.55f, 0, -.62f), c + new Vector3(-.92f, 0, .10f));
        Pose(PlayerAnimation.Sit);
        sister.Pose(PlayerAnimation.Sit);
        Talk("pro_lunch", () => Shift(Dusk, Story.Shot.Above));
    }

    void Dusk()
    {
        village.At(Village.Hour.Dusk);
        picnic.SetActive(false);
        sister.Pose(PlayerAnimation.Locomotion);
        var at = village["dusk"];
        safe = at;
        Meet(at, at + new Vector3(.9f, 0, .3f));
        Turn(Vector3.back);
        sister.Follow();
        Go(Step.Return, "note_return");
    }

    // 帰り道。与平の家の前で、ひわは手を振りかけてやめ、つぐみの袖をつかむ。足は止めない
    void Homeward(Vector3 p, float dt)
    {
        sister.Follow();
        if (!passed && p.z < -8) { passed = true; sleeve = .75f; sister.Wave(1); }
        if (sleeve > 0) { sleeve -= dt; if (sleeve <= 0) { sister.Lower(); sister.Close = true; } }
        if (Flat(player.transform.position, village["door"]) < 3.4f) Shift(Evening);
    }

    void Evening()
    {
        Supper = true;
        sister.Close = false;
        village.At(Village.Hour.Hearth);
        var o = village.hearth.transform.position;
        Meet(o + new Vector3(-1.32f, 0, 0), o + new Vector3(1.32f, 0, 0), o);
        mother.gameObject.SetActive(true);
        mother.Place(o + new Vector3(0, 0, 1.36f), o);
        Pose(PlayerAnimation.Sit);
        sister.Pose(PlayerAnimation.Sit);
        mother.Pose(PlayerAnimation.Sit);
        Talk("pro_supper", () => Shift(Bedtime, Story.Shot.Room));
    }

    void Bedtime()
    {
        Slept = true;
        village.At(Village.Hour.Bed);
        mother.Pose(PlayerAnimation.Locomotion);
        mother.gameObject.SetActive(false);
        var o = village.bed.transform.position;
        Meet(o + new Vector3(-.62f, 0, .34f), o + new Vector3(.62f, 0, .48f), o + new Vector3(-.62f, 0, -5));
        sister.Place(o + new Vector3(.62f, 0, .48f), o + new Vector3(.62f, 0, -5));
        Pose(PlayerAnimation.Lie);
        sister.Pose(PlayerAnimation.Lie);
        Talk("pro_sleep", () => Shift(Outside, Story.Shot.Asleep));
    }

    // ---- 社へ ----
    void Outside()
    {
        village.At(Village.Hour.Night);
        sister.Pose(PlayerAnimation.Locomotion);
        sister.gameObject.SetActive(false);
        var at = village["start"];
        safe = at;
        Pose(PlayerAnimation.Locomotion);
        player.Motor.Warp(at + Vector3.up * .03f);
        Turn(village["viewpoint"] - at);
        ring = 2;
        Go(Step.Night);
        Talk("pro_night", () => { Turn(village["viewpoint"] - at); story.Note(note = "note_night"); });
    }

    // 鈴をたよりに、寝静まった里を抜けて社へ。寄り道や、話を聞かずに進むのは自由
    void Calling(Vector3 p)
    {
        if (!saidHouse && p.z > -19.5f && p.z < -9) { saidHouse = true; story.Note("note_yohei"); }
        if (!saidMoon && Mathf.Abs(p.x) < 2 && p.z > -1.5f && p.z < 7)
        {
            saidMoon = true;
            Talk("pro_moon", () => { Turn(Vector3.forward); note = "note_steps"; });
            return;
        }
        if (!saidSteps && Flat(player.transform.position, village["steps"]) < 2.6f)
        {
            saidSteps = true;
            player.Motor.Warp(village["steps"] + new Vector3(-.4f, .05f, -1.5f));   // 石段と灯籠から離れた、道の上
            Turn(new Vector3(-.6f, 0, 6));
            Talk("pro_steps", () => { Turn(Vector3.forward); story.Note(note = "note_steps"); });
            return;
        }
        if (!near && p.y > 5.4f && p.z > 35.5f) { near = true; story.Note(note = "note_bell"); }
        if (Flat(player.transform.position, village["bell"]) > 1.9f || p.y < 5) return;
        hud.PromptAt = bell.position + Vector3.down * .35f;
        hud.PromptKey = bellKey;
        if (!player.Controls.Touched) return;
        Rang = true;
        below.SetActive(true);
        player.CancelAction();
        player.Motor.Warp(village["bell"] + Vector3.up * .03f);
        Turn(bell.position - village["bell"]);
        Talk("pro_bell", () => Shift(Morning, Story.Shot.Bowl));
    }

    // 仮: 旅立ちの朝。つぐみがどう決めたかは、続きの台本が決まるまで語らない
    void Morning()
    {
        village.At(Village.Hour.Day);
        below.SetActive(false);
        mirror.gameObject.SetActive(true);
        mother.gameObject.SetActive(false);
        sister.gameObject.SetActive(true);
        pack.gameObject.SetActive(true);
        safe = village["morning"];
        Charm();
    }

    void Charm()
    {
        if (Charms > 0) return;
        Charms = 1;
        var at = village["morning"];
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
        Talk("pro_bye", () => { Turn(village["mirror"] - player.transform.position); sister.Wave(2); Go(Step.Mirror, "note_mirror"); });
    }

    // ---- 鏡渡り: 手をのばして鏡に触れると、波紋が画面を覆い、暗くなる。波紋は2Dなので、画質によらず同じに出る ----
    void Cross()
    {
        if (Now == Step.Cross) return;
        Go(Step.Cross);
        var at = mirror.position + new Vector3(-.02f, 0, -.60f);
        at.y = village["mirror"].y;
        player.CancelAction();
        player.Motor.Warp(at + Vector3.up * .03f);
        Turn(Vector3.forward);
        player.Anim.Play(PlayerAnimation.Reach, .25f);
        rings = new RawImage[4];
        var ring = RingTexture();
        for (int i = 0; i < rings.Length; i++) rings[i] = hud.Paint(ring);
        touched = false;
    }
    bool touched;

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
        player.Controls.Mute(time < TouchAt ? -1 : 4);
        var face = mirror.position;
        float u = Mathf.SmoothStep(0, 1, time / 1.6f), w_ = Mathf.SmoothStep(0, 1, (time - TouchAt) / 2.4f);
        player.View.Stage(face + Vector3.Lerp(new Vector3(-.95f, .34f, -1.15f + u * .08f), new Vector3(-.10f, .06f, -.62f), w_), face + new Vector3(0, -.02f, 0), Mathf.Lerp(42, 34, w_), 99);
        if (time >= TouchAt && !touched) { touched = true; CombatSound.Play("petal_drop", .9f); CombatSound.Play("mirror", .6f); }
        hud.Spot(face, out var heart);
        for (int i = 0; i < rings.Length; i++)
        {
            float t = (time - TouchAt - i * .42f) / 1.9f;
            rings[i].enabled = t > 0 && t < 1;
            if (!rings[i].enabled) continue;
            float w = 40 + 3300 * t * t;
            rings[i].rectTransform.anchoredPosition = Vector2.Lerp(heart, Vector2.zero, t);
            rings[i].rectTransform.sizeDelta = new Vector2(w, w);
            rings[i].color = new Color(.80f, .93f, 1, .85f * Mathf.Clamp01(t * 12) * (1 - t * t));
        }
        if (touched) riverLoud = Mathf.MoveTowards(riverLoud, 0, Time.deltaTime / 1.4f);   // 川の音が遠のく
        hud.Fade = Mathf.Clamp01((time - TouchAt - 1.3f) / 1.5f);
        if (time >= CrossLength) Close();
    }

    /// <summary>鏡世へ。里をしまい、戦いの服と操作へ戻して、第一章のいつもの出発点に立たせる</summary>
    void Close()
    {
        if (Finished) return;
        Finished = true;
        Pose(PlayerAnimation.Locomotion);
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
        Vector3 p = player.transform.position, s = village.Time == Village.Hour.Night ? mother.transform.position : sister.transform.position, mid = (p + s) / 2 + Vector3.up * .98f;
        if (player.State == PlayerAnimation.Sit) mid -= Vector3.up * .52f;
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
            case Story.Shot.Above: return (picnic.transform.position + new Vector3(-.2f, .42f, .1f), village.World(new Vector3(23.4f + t * .03f, 8.6f, 21.6f)), 58);   // 寝転んで見上げた枝
            case Story.Shot.Room: { var h = village.hearth.transform.position; return (h + new Vector3(-.35f + t * .02f, 1.62f, -2.75f), h + new Vector3(0, .52f, .4f), 46); }
            case Story.Shot.Hearth: { var h = village.hearth.transform.position; return (h + new Vector3(1.75f, 1.0f, 1.25f - t * .01f), h + new Vector3(-1.1f, .58f, -.05f), 38); }
            case Story.Shot.Mother: { var m = mother.Eye; var mf = Quaternion.Euler(0, village.Time == Village.Hour.Night ? -34 : -24, 0) * mother.transform.forward; return (m + mf * (1.34f - t * .012f) + Vector3.up * .04f, m - Vector3.up * .06f, 36); }
            case Story.Shot.Bed: { var h = village.bed.transform.position; return (h + new Vector3(.95f - t * .01f, 1.45f, -.55f), h + new Vector3(.12f, .16f, .74f), 40); }
            case Story.Shot.Asleep: { var h = village.bed.transform.position; return (h + new Vector3(-.30f, .98f - t * .008f, .12f), h + new Vector3(-.62f, .18f, .80f), 36); }
            case Story.Shot.Hush: return (o + new Vector3(-8.4f, 3.7f, -29.6f + t * .10f), o + new Vector3(1.5f, 2.4f, 0), 50);
            case Story.Shot.Stairs: return (o + new Vector3(-9.3f, 2.25f, 12.0f + t * .05f), o + new Vector3(-11.1f, 4.5f, 24), 46);
            case Story.Shot.Bell: return (bell.position + new Vector3(1.0f, -1.25f, -1.45f + t * .02f), bell.position + new Vector3(-.05f, -.66f, 0), 38);
            case Story.Shot.Canopy: { var b0 = village["basin"]; return (b0 + new Vector3(-.62f, 1.55f, .1f), b0 + new Vector3(-2.5f, 5.6f, -1.3f + t * .03f), 60); }
            case Story.Shot.Kin: return (mid + r * -(2.5f - t * .02f) + Vector3.up * .26f, mid + Vector3.up * .12f, 42);
            case Story.Shot.Gaze: return (mirror.position + new Vector3(.66f, .14f, -.14f + t * .006f), p + Vector3.up * 1.30f, 36);   // 鏡の側から見た顔
            case Story.Shot.Mirror: return (mirror.position + new Vector3(.62f - t * .01f, .16f, -.92f), mirror.position, 40);
            case Story.Shot.Cherry: return (o + new Vector3(15.6f, 3.5f + t * .05f, 13.2f), o + new Vector3(23.2f, 6.6f, 23), 56);
            case Story.Shot.Lunch: var b = picnic.transform.position; return (b + new Vector3(-1.1f, 1.25f, -1.35f + t * .02f), b + new Vector3(.05f, 0, .1f), 40);
            case Story.Shot.Charm: return (charm.position + sister.transform.forward * .34f + Vector3.up * .06f + sister.transform.right * (.05f - t * .004f), charm.position, 26);
            case Story.Shot.Pack: return (pack.position + new Vector3(-1.5f, .85f, -1.7f + t * .02f), pack.position + Vector3.up * .28f, 36);
            case Story.Shot.Bowl: { var bowl = village["basin"] + new Vector3(-1.35f, .67f, 0); return (bowl + new Vector3(1.05f, 1.15f - t * .01f, -.75f), bowl + Vector3.up * .02f, 46); }
            default: return (village.World(Farewell.Camera) + Vector3.forward * (t * .02f), village.World(Farewell.Look), Farewell.Fov);
        }
        Vector3 Aim() => (!Lunched && Now == Step.Home ? village["viewpoint"] : Lunched && Charms == 0 ? village["cherry"] + new Vector3(4, 0, 6) : gate ? village.World(new Vector3(-11, 0, 24)) : Charms > 0 ? village.World(new Vector3(24, 0, 23)) : village["cherry"]) - mid;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkChapter(int n);
#else
    static void SkChapter(int n) { }
#endif
}
