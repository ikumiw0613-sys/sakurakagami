using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 第二章「水鏡の迷宮」のマップの進行(第1段階)。場所の名前、仕掛けの案内、深みに落ちたときの引き上げ、
/// 地下の暗さ、仮の戦いと通水の見せ場を受け持つ。会話と本来の敵は、この上に足していく。
/// </summary>
[DefaultExecutionOrder(110)]   // つぐみが動き終わったあとに見る
public class Suikyo : MonoBehaviour
{
    [Serializable] public class Place { public string name; public Vector3 at; public float radius = 9; public Texture2D title; }

    public PlayerController player;
    public CombatHud hud;
    public SakuraWorld world;
    public SuikyoWater water;
    public Hook[] hooks;
    public Hook sluice, feast, calm;
    [Tooltip("通水で水かさが上がると、てこを引いていなくても下りる物(回廊の橋と梯子段)。水が下段を沈めたあとに、行き来できなくならないようにする")] public Swing[] afloat;
    public Ferry[] ferries;
    [Tooltip("仮の戦い。取水口に近づくと始まる")] public KoyoPack pack;
    public Place[] places;
    /// <summary>物語の進行。なければ(または止めてあれば)、地形と仕掛けだけで進む</summary>
    [HideInInspector] public SuikyoStory story;
    bool Told => story && story.Active;
    [Header("地上と地下の、光と空気")] public SakuraWorld.Mood day;
    public SakuraWorld.Mood cave;
    public float sunPower = 1.6f, cavePower = .05f;
    [Tooltip("地下の明かり")] public Vector3[] lamps;
    [Header("通水の見せ場 (カメラの位置と、見る先)")] public Vector3[] shotAt;
    public Vector3[] shotLook;
    public float[] shotFrom;
    [Header("確認用のキー: [ ] で場所を移る、O で水位を切り替える")] public bool dev;

    const float Deep = .92f, FadeTime = .32f, Wake = 11;
    readonly SakuraWorld.Mood mood = new SakuraWorld.Mood();
    readonly Vector4[] glow = new Vector4[8];
    int rescue;                 // 0 なし、1 暗くしている、2 明けている
    float under, safeTime, fightTime;
    bool fell, fighting;
    Vector3 safe;
    float safeYaw;
    Place last;
    Hook near;

    /// <summary>深みから引き上げた回数(確認用)</summary>
    public int Rescues { get; private set; }
    /// <summary>通水から章の終わりまで。必ずこの順に1つずつ進む</summary>
    public enum Step { Drought, Flooded, Feasted, Calmed, Finished }
    public Step Stage { get; private set; }
    /// <summary>鏡鎮め(仮)を済ませたか。水位は変わらない</summary>
    public bool Calmed => Stage >= Step.Calmed;
    /// <summary>鏡を鎮めたあとの盆地を、見晴らしの丘から見届けたか</summary>
    public bool Finished => Stage == Step.Finished;
    public bool Rescuing => rescue != 0;
    /// <summary>舟や宴で、自分では動けないとき</summary>
    public bool Away => Riding || party > 0;
    public Place Here => last;
    /// <summary>いま案内を出している仕掛け</summary>
    public Hook Near => near;
    public Vector3 Safe => safe;
    /// <summary>地上の、水路の灯りの代わりに照らす物(宴の提灯)</summary>
    public Transform Glow { get; set; }
    /// <summary>空と光を、すぐに切り替える</summary>
    public void Refresh() => Air(true);
    /// <summary>物語の場面で、つぐみを立たせる</summary>
    public void Move(Vector3 at, float yaw) { player.Motor.Path = null; Stand(at, yaw); safe = at; safeYaw = yaw; }
    /// <summary>足場が崩れて水に落ちる。引き上げられる場所も決める</summary>
    public void Fall(Vector3 to, float yaw) { safe = to; safeYaw = yaw; Begin(); }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkScene(int chapter);
#else
    static void SkScene(int chapter) { }
#endif

    void Start()
    {
        CombatTime.Clear();
        player.View.Water = p => Mathf.Max(water.Surface(p), p.y < -3 ? -6.4f : -50);
        player.Effects.Water = water.Surface;
        safe = player.transform.position;
        safeYaw = player.transform.eulerAngles.y;
        player.Combat.Foe = pack.members[0];
        player.Combat.Health.Died += _ => fell = true;
        pack.Cleared += () => { fighting = false; player.Combat.Health.Restore(); player.Combat.Mirror.LeaveCombat(); };
        water.Filled += Submerge;
        sluice.Ready = () => !water.Flooded && !water.Running;
        sluice.Used += () => { water.Open(); CombatSound.Play("garden_door", .9f); };
        water.Drained += () => { if (Told) return; Stage = Step.Drought; party = 0; hud.Fade = 0; };   // 確認用に渇水へ戻したら、通水のあとの出来事もやり直し
        feast.Ready = () => water.Flooded && Stage == Step.Flooded;
        feast.Used += () => party = Feast;
        calm.Ready = () => water.Flooded && Stage == Step.Feasted;
        calm.Used += () => { Stage = Step.Calmed; SakuraWorld.Ripple(calm.transform.position, 2.4f); CombatSound.Play("mirror", .9f); };
        Air(true);
        SkScene(2);
        player.Motor.Slippery = c => c.name.StartsWith("mizu_ground");   // 滑るのは土の崖だけ。石や木の角では踏ん張れる
        if (Application.isEditor) dev = true;
    }

    void OnDestroy()
    {
        Shader.SetGlobalFloat("_SkShore", 0);
        FoxFire.ClearAll();
    }

    /// <summary>HTML から: 確認用のキーを使えるようにする</summary>
    public void SetDev(int on) => dev = on != 0;

    void Update()
    {
        bool playing = player.Session.Playing || player.Controls.scripted;
        Air(false);
        if (!playing) { hud.PromptAt = null; return; }
        if (Told && story.Filming) { hud.PromptAt = null; near = null; }
        else if (party > 0) Banquet();
        else if (rescue == 0 && !Riding) { Show(); Touch(); Brawl(); Footing(); }
        else if (rescue == 0) hud.PromptAt = null;
        Rescue();
        Arrive();
        if (dev) Keys();
    }

    bool Riding { get { foreach (var f in ferries) if (f.Aboard) return true; return false; } }

    // ---- 仕掛け ----
    void Touch()
    {
        near = null;
        if (Told && story.Asking) { hud.PromptKey = story.keyQuell; hud.PromptAt = story.AskAt; return; }
        float best = 99;
        if (!water.Running && !Foe.AnyFighting && player.Motor.OnGround)   // 飛び降りる途中の空中からは使えない
            foreach (var h in hooks)
            {
                float d = h.Within(player.transform.position);
                if (d >= 0 && d < best) { best = d; near = h; }
            }
        hud.PromptKey = near ? near.key : null;
        hud.PromptAt = near ? near.transform.position + Vector3.up * near.rise : (Vector3?)null;
        if (near && player.Controls.Touched) near.Use();
    }

    // 里の宴(仮)。暗くして、明けるだけ。会話と演出は、ここに入れる
    const float Feast = 2.4f;
    float party;
    void Banquet()
    {
        near = null;
        hud.PromptAt = null;
        player.Controls.Mute(-1);
        party -= Time.deltaTime;
        hud.Fade = party <= 0 ? 0 : Mathf.Clamp01(Mathf.Min(Feast - party, party) / .5f);
        if (party <= 0) Stage = Step.Feasted;
    }

    // 通水のあいだは、水の行方をカメラで追う。Enter か E で飛ばせる
    void Show()
    {
        if (!water.Running || Told && (story.Filming || story.story.Talking)) return;
        player.Controls.Mute(-1);
        int i = 0;
        while (i + 1 < shotAt.Length && water.Clock >= shotFrom[i + 1]) i++;
        if (i != shot) { player.View.Cut(); shot = i; }
        player.View.Stage(shotAt[i], shotLook[i], 50);
        var k = Keyboard.current;
        if (water.Clock > 1 && k != null && (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) water.Set(true);
    }
    int shot = -1;

    // ---- 足場と水 ----
    float wedge;
    Vector3 wedged;
    void Footing()
    {
        var p = player.transform.position;
        bool stands = Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out var hit, .75f, player.Combat.Mirror.Solid, QueryTriggerInteraction.Ignore);
        var stone = stands ? hit.collider.GetComponentInParent<SinkStone>() : null;
        if (stone && player.Motor.OnGround) stone.Step();
        float depth = water.Surface(p) - p.y;
        // 登れない斜面のすき間に挟まって、動けないとき
        if (stands && hit.normal.y < .66f && (p - wedged).sqrMagnitude < .16f) { if ((wedge += Time.deltaTime) > 2.5f) { wedge = 0; Begin(); return; } }
        else { wedge = 0; wedged = p; }
        if (p.y > -5 && depth > Deep || p.y < player.Motor.fallLimit + 6) { Begin(); return; }
        if (!stands || !player.Motor.OnGround || stone || depth > .3f || Foe.AnyFighting) { safeTime = 0; return; }
        if ((safeTime += Time.deltaTime) < .3f) return;
        if (hit.normal.y < .8f) return;   // 急な斜面は、戻る場所にしない
        safe = p;
        safeYaw = player.View.yaw;
    }

    void Begin()
    {
        rescue = 1;
        Rescues++;
        near = null;
        hud.PromptAt = null;
        CombatSound.Play("splash", .9f);
    }

    void Rescue()
    {
        if (rescue == 0) { if (fell && !Defeat()) fell = false; return; }
        player.Controls.Mute(-1);
        hud.Fade = Mathf.MoveTowards(hud.Fade, rescue == 1 ? 1 : 0, Time.deltaTime / FadeTime);
        if (rescue == 1 && hud.Fade >= 1) { Stand(Dry(safe), safeYaw); rescue = 2; }
        else if (rescue == 2 && hud.Fade <= 0) rescue = 0;
    }

    /// <summary>そこが水に沈んでいれば、いちばん近い、沈んでいない場所</summary>
    Vector3 Dry(Vector3 at)
    {
        if (water.Surface(at) - at.y < .35f) return at;
        var best = places[0].at;
        float least = 1e9f;
        foreach (var q in places)
        {
            float d = (q.at - at).sqrMagnitude;
            if (d < least && water.Surface(q.at) - q.at.y < .1f) { least = d; best = q.at; }
        }
        return best;
    }

    void Stand(Vector3 at, float yaw)
    {
        player.CancelAction();
        player.Motor.Warp(at + Vector3.up * .05f);
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        player.View.yaw = yaw;
        player.View.pitch = 9;
        player.View.Snap();
        safeTime = 0;
    }

    // 通水で沈んだ場所にいた、つぐみと鏡影
    void Submerge()
    {
        foreach (var i in player.Combat.Mirror.images) if (i.Alive && water.Surface(i.transform.position) - i.transform.position.y > .5f) i.Scatter();
        foreach (var s in afloat) s.Go();
        if (Stage < Step.Flooded) Stage = Step.Flooded;
        safe = Dry(safe);
        shot = -1;
    }

    // ---- 仮の戦い ----
    void Brawl()
    {
        if (Told) return;   // 敵を出すのは、物語の進行が決める
        fightTime += Time.deltaTime;
        if (fell) return;
        if (!fighting)
        {
            if (pack.Done || water.Flooded || pack.Near(player.transform.position) > Wake || Mathf.Abs(player.transform.position.y - pack.arena.y) > 2) return;
            fighting = true;
            fightTime = 0;
            player.Combat.PrepareFight();
            pack.Rouse();
            return;
        }
        if (fightTime > 1.3f && fightTime - Time.deltaTime <= 1.3f) player.Combat.LockOn();
        if (pack.Near(player.transform.position) > 26) { fighting = false; pack.Settle(); player.Combat.Health.Restore(); player.Combat.Mirror.LeaveCombat(); }
    }

    // 倒れたら、里の入り口からやり直す
    float down;
    bool Defeat()
    {
        down += Time.deltaTime;
        if (down < 1.4f) return true;
        hud.Fade = Mathf.MoveTowards(hud.Fade, 1, Time.deltaTime / .5f);
        if (hud.Fade < 1) return true;
        down = 0;
        if (Told) { player.Combat.Revive(); story.Retry(); rescue = 2; return false; }   // いまの幕の初めから
        fighting = false;
        pack.Settle();
        player.Combat.Revive();
        Stand(Find("village").at, 180);
        rescue = 2;
        return false;
    }

    public Place Find(string name)
    {
        foreach (var p in places) if (p.name == name) return p;
        throw new ArgumentException("第二章にない場所: " + name);
    }

    // ---- 場所 ----
    static bool In(Place q, Vector3 p) => Mathf.Abs(p.y - q.at.y) <= 4 && new Vector2(p.x - q.at.x, p.z - q.at.z).magnitude <= q.radius;

    void Arrive()
    {
        var p = player.transform.position;
        foreach (var q in places)
        {
            if (q == last || !In(q, p)) continue;
            last = q;
            if (!water.Running) CombatHud.Place(q.title);
        }
        if (Stage == Step.Calmed && In(Find("hill"), p)) Stage = Step.Finished;
    }

    // 地下へ下りるほど、日の光を消して、灯りだけにする
    void Air(bool now)
    {
        float want = Mathf.InverseLerp(1.2f, -3.2f, player.View.cam ? Mathf.Max(player.transform.position.y, -4) : 5);
        under = now ? want : Mathf.MoveTowards(under, want, Time.deltaTime * 1.6f);
        Color L(Color a, Color b) => Color.Lerp(a, b, under);
        mood.fogAway = L(day.fogAway, cave.fogAway); mood.fogToward = L(day.fogToward, cave.fogToward); mood.sky = L(day.sky, cave.sky); mood.ground = L(day.ground, cave.ground); mood.fill = L(day.fill, cave.fill); mood.sun = L(day.sun, cave.sun); mood.fire = cave.fire; mood.people = Mathf.Lerp(1, cave.people, under);
        mood.density = Mathf.Lerp(day.density, cave.density, under); mood.low = Mathf.Lerp(day.low, cave.low, under); mood.height = Mathf.Lerp(day.height, cave.height, under); mood.start = Mathf.Lerp(day.start, cave.start, under);
        for (int i = 0; i < 8; i++) glow[i] = Glow && under < .5f ? (i < Glow.childCount ? Pack(Glow.GetChild(i).position, 4.2f) : Vector4.zero) : i < lamps.Length ? new Vector4(lamps[i].x, lamps[i].y, lamps[i].z, 2.6f) : Vector4.zero;
        mood.glow = glow;
        world.Place = mood;
        world.moon.intensity = Mathf.Lerp(sunPower, cavePower, under);
    }

    static Vector4 Pack(Vector3 p, float w) => new Vector4(p.x, p.y, p.z, w);

    // ---- 確認用 ----
    int jump;
    void Keys()
    {
        var k = Keyboard.current;
        if (k == null || Riding || rescue != 0 || party > 0) return;
        int step = (k.rightBracketKey.wasPressedThisFrame ? 1 : 0) - (k.leftBracketKey.wasPressedThisFrame ? 1 : 0);
        if (step != 0) { jump = (jump + step + places.Length) % places.Length; Visit(places[jump].name); }
        if (k.oKey.wasPressedThisFrame) water.Set(!water.Flooded);
    }

    /// <summary>確認用: 名前の場所へ移る</summary>
    public void Visit(string name)
    {
        if (Riding || rescue != 0 || party > 0) return;
        for (int i = 0; i < places.Length; i++) if (places[i].name == name) jump = i;
        Stand(Dry(Find(name).at), player.View.yaw);
        safe = player.transform.position;
    }
}
