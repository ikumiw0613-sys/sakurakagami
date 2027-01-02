using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 第三章「百鬼夜行」のマップ。地域ごとの名前と空気、仕掛けの案内、深い川や奈落からの引き上げ、倒れたときのやり直しを受け持つ。
/// 会話と順番は HyakkiStory、形は SceneBuilder.Hyakki* が決める。ここは、どの幕でも同じ働きをする物だけを持つ。
/// </summary>
[DefaultExecutionOrder(110)]   // つぐみが動き終わったあとに見る
public class Hyakki : MonoBehaviour
{
    [Serializable]
    public class Area
    {
        public string name;
        public Vector3 at;
        [Tooltip("名前を出す範囲 (m)")] public float radius = 30;
        [Tooltip("空気の色が届く広さ (m)")] public float reach = 90;
        public Texture2D title;
        public SakuraWorld.Mood mood;
        public float sun = 1.5f;
    }

    public PlayerController player;
    public CombatHud hud;
    public SakuraWorld world;
    public Area[] areas;
    public Hook[] hooks;
    public GameObject[] waters;
    [Header("深い水の底から引き上げる深さ (m)")] public float deep = .95f;
    [Header("確認用のキー: [ ] で地域を移る")] public bool dev;
    /// <summary>物語の進行。なければ(または止めてあれば)、地形だけを歩ける</summary>
    [HideInInspector] public HyakkiStory story;

    const float FadeTime = .32f;
    readonly SakuraWorld.Mood mood = new SakuraWorld.Mood();
    int rescue;                 // 0 なし、1 暗くしている、2 明けている
    float safeTime, safeYaw, down, wedge;
    bool fell;
    Vector3 safe, wedged;
    Area last;
    int jump;

    bool Told => story && story.Active;
    public int Rescues { get; private set; }
    public bool Rescuing => rescue != 0;
    public Area Here => last;
    public Hook Near { get; private set; }
    public Vector3 Safe => safe;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkScene(int chapter);
#else
    static void SkScene(int chapter) { }
#endif

    /// <summary>その場所の水面の高さ。水のない所は、ずっと下</summary>
    public static float Surface(Vector3 p) => p.y < 12 ? 0 : -50;

    void Start()
    {
        CombatTime.Clear();
        player.View.Water = Surface;
        player.Effects.Water = Surface;
        safe = player.transform.position;
        safeYaw = player.transform.eulerAngles.y;
        player.Combat.Health.Died += _ => fell = true;
        player.Motor.Slippery = c => c.name.StartsWith("hyakki_ground");   // 滑るのは地面の崖だけ
        Air(true);
        SkScene(3);
        if (Application.isEditor) dev = true;
    }

    void OnDestroy() => FoxFire.ClearAll();

    /// <summary>HTML から: 確認用のキーを使えるようにする</summary>
    public void SetDev(int on) => dev = on != 0;

    void Update()
    {
        Air(false);
        if (!(player.Session.Playing || player.Controls.scripted)) { hud.PromptAt = null; return; }
        if (Told && story.Busy || rescue != 0) { hud.PromptAt = null; Near = null; }
        else { Touch(); Footing(); }
        Rescue();
        Arrive();
        if (dev) Keys();
    }

    // ---- 仕掛け ----
    void Touch()
    {
        Near = null;
        if (Told && story.AskAt.HasValue) { hud.PromptKey = story.AskKey; hud.PromptAt = story.AskAt; return; }
        float best = 99;
        if (!Foe.AnyFighting && player.Motor.OnGround)
            foreach (var h in hooks)
            {
                float d = h.Within(player.transform.position);
                if (d >= 0 && d < best) { best = d; Near = h; }
            }
        hud.PromptKey = Near ? Near.key : null;
        hud.PromptAt = Near ? Near.transform.position + Vector3.up * Near.rise : (Vector3?)null;
        if (Near && player.Controls.Touched) Near.Use();
    }

    // ---- 足場と水 ----
    void Footing()
    {
        var p = player.transform.position;
        if (player.Motor.Path.HasValue) { safeTime = 0; return; }
        if (Fell?.Invoke(p) is { } beam) { (safe, safeYaw) = beam; Begin(false); return; }
        bool stands = Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out var hit, .75f, player.Combat.Mirror.Solid, QueryTriggerInteraction.Ignore);
        float depth = Surface(p) - p.y;
        // 登れない斜面のすき間に挟まって、動けないとき
        if (stands && hit.normal.y < .66f && (p - wedged).sqrMagnitude < .16f) { if ((wedge += Time.deltaTime) > 2.5f) { wedge = 0; Begin(); return; } }
        else { wedge = 0; wedged = p; }
        if (depth > deep || p.y < player.Motor.fallLimit + 6) { Begin(); return; }
        if (!stands || !player.Motor.OnGround || depth > .3f || Foe.AnyFighting) { safeTime = 0; return; }
        if ((safeTime += Time.deltaTime) < .3f || hit.normal.y < .8f) return;
        safe = p;
        safeYaw = player.View.yaw;
    }

    /// <summary>幕ごとの落とし穴。落ちていれば、戻す所と向きを返す(水でも奈落でもない、割れた床など)</summary>
    public Func<Vector3, (Vector3 at, float yaw)?> Fell { get; set; }

    void Begin(bool wet = true)
    {
        rescue = 1;
        Rescues++;
        Near = null;
        hud.PromptAt = null;
        CombatSound.Play(wet ? "splash" : "land", .9f);
    }

    void Rescue()
    {
        if (rescue == 0) { if (fell && !Defeat()) fell = false; return; }
        player.Controls.Mute(-1);
        if (Fell != null) player.Combat.Protect(.5f);   // 戦いの途中で引き上げるあいだは、斬られない
        hud.Fade = Mathf.MoveTowards(hud.Fade, rescue == 1 ? 1 : 0, Time.deltaTime / FadeTime);
        if (rescue == 1 && hud.Fade >= 1) { Stand(safe, safeYaw); rescue = 2; }
        else if (rescue == 2 && hud.Fade <= 0) rescue = 0;
    }

    // 倒れたら、いまの幕の初めから
    bool Defeat()
    {
        if ((down += Time.deltaTime) < 1.4f) return true;
        hud.Fade = Mathf.MoveTowards(hud.Fade, 1, Time.deltaTime / .5f);
        if (hud.Fade < 1) return true;
        down = 0;
        player.Combat.Revive();
        if (Told) story.Retry(); else Stand(safe, safeYaw);
        rescue = 2;
        return false;
    }

    /// <summary>物語の場面で、つぐみを立たせる</summary>
    public void Move(Vector3 at, float yaw) { player.Motor.Path = null; Stand(at, yaw); safe = at; safeYaw = yaw; }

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

    // ---- 地域 ----
    public Area Find(string name)
    {
        foreach (var a in areas) if (a.name == name) return a;
        throw new ArgumentException("第三章にない地域: " + name);
    }

    void Arrive()
    {
        var p = player.transform.position;
        foreach (var a in areas)
        {
            if (a == last || new Vector2(p.x - a.at.x, p.z - a.at.z).magnitude > a.radius) continue;
            last = a;
            CombatHud.Place(a.title);
            break;
        }
    }

    /// <summary>近い地域ほど強く混ぜて、境目のない空気にする</summary>
    void Air(bool now)
    {
        var p = player.transform.position;
        float total = 0, sun = 0;
        Clear();
        foreach (var a in areas)
        {
            float d = new Vector2(p.x - a.at.x, p.z - a.at.z).magnitude / a.reach, w = Mathf.Exp(-d * d * 1.6f) + 1e-5f;
            total += w;
            sun += a.sun * w;
            Mix(a.mood, w);
        }
        float k = now ? 1 : 1 - Mathf.Exp(-1.2f * Time.deltaTime), n = 1 / total;
        shown ??= new SakuraWorld.Mood();
        Color L(Color a, Color b) => Color.Lerp(a, b * n, k);
        float F(float a, float b) => Mathf.Lerp(a, b * n, k);
        shown.fogAway = L(shown.fogAway, mood.fogAway); shown.fogToward = L(shown.fogToward, mood.fogToward); shown.sky = L(shown.sky, mood.sky); shown.ground = L(shown.ground, mood.ground); shown.fill = L(shown.fill, mood.fill); shown.sun = L(shown.sun, mood.sun); shown.fire = L(shown.fire, mood.fire);
        shown.density = F(shown.density, mood.density); shown.low = F(shown.low, mood.low); shown.height = F(shown.height, mood.height); shown.start = F(shown.start, mood.start); shown.people = F(shown.people, mood.people);
        Darken(sun * n, now);
    }

    // ---- 夜 ----
    /// <summary>夜の深さ。0 は昼、1 は夜更け。幕の初めに物語が決める</summary>
    public float Night { get; set; }
    /// <summary>空の色と、山や地面の照り返しまで夜にする深さ。Night だけでは、空は昼の色のまま星が出る(祭りより前の幕はそのまま)</summary>
    public float Starry { get; set; }
    float starry, painted;
    static readonly string[] SkyTints = { "_Top", "_Mid", "_Low", "_Glow", "_CloudLit", "_CloudDark" };
    static readonly Color[] NightTints = { new Color(.018f, .05f, .18f), new Color(.04f, .11f, .32f), new Color(.14f, .22f, .44f), new Color(.24f, .20f, .30f), new Color(.30f, .38f, .62f), new Color(.07f, .12f, .28f) };
    Color[] dayTints;
    /// <summary>屋根の下か。行灯の色に寄せ、霧を消す</summary>
    public float Indoor { get; set; }
    float night, indoor, light = 1.5f;
    Material sky;
    Color day;
    readonly SakuraWorld.Mood seen = new SakuraWorld.Mood();

    void Darken(float sun, bool now)
    {
        if (!sky) { sky = RenderSettings.skybox = new Material(RenderSettings.skybox); day = world.moon.color; dayTints = System.Array.ConvertAll(SkyTints, t => sky.GetColor(t)); }   // 元のマテリアルは書き換えない
        light = now ? sun : Mathf.Lerp(light, sun, 1 - Mathf.Exp(-1.2f * Time.deltaTime));
        bool cut = now || hud.Fade > .9f;   // 暗転のあいだに、時刻を切り替える
        night = cut ? Night : Mathf.MoveTowards(night, Night, Time.deltaTime * .25f);
        indoor = cut ? Indoor : Mathf.MoveTowards(indoor, Indoor, Time.deltaTime);
        starry = cut ? Starry : Mathf.MoveTowards(starry, Starry, Time.deltaTime * .25f);
        if (starry != painted) { painted = starry; for (int i = 0; i < SkyTints.Length; i++) sky.SetColor(SkyTints[i], Color.Lerp(dayTints[i], NightTints[i], starry)); }
        if (night <= 0 && indoor <= 0 && starry <= 0) { world.Place = shown; world.moon.intensity = light; world.moon.color = day; sky.SetFloat("_Night", 0); return; }
        float n = night;
        Color C(Color a, Color dark, Color lamp) => Color.Lerp(Color.Lerp(a, dark, n), lamp, indoor * .8f);
        seen.fogAway = C(shown.fogAway, new Color(.05f, .08f, .19f), new Color(.20f, .15f, .12f));
        seen.fogToward = C(shown.fogToward, new Color(.13f, .14f, .26f), new Color(.34f, .22f, .14f));
        seen.sky = C(shown.sky, new Color(.34f, .38f, .54f), new Color(.66f, .56f, .46f));
        seen.ground = C(shown.ground, new Color(.20f, .19f, .24f), new Color(.52f, .38f, .26f));
        seen.fill = C(shown.fill, new Color(.06f, .06f, .09f), new Color(.24f, .17f, .10f));
        seen.sun = C(shown.sun, new Color(.70f, .76f, .96f), new Color(1, .80f, .54f));
        seen.fire = shown.fire;
        seen.density = Mathf.Lerp(Mathf.Lerp(shown.density, .0016f, n), 0, indoor);
        seen.low = shown.low; seen.height = shown.height; seen.start = shown.start; seen.people = shown.people;
        world.Place = seen;
        world.moon.color = Color.Lerp(day, new Color(.72f, .80f, 1), n);
        world.moon.intensity = Mathf.Lerp(Mathf.Lerp(light, .62f, n), .75f, indoor);
        sky.SetFloat("_Night", Mathf.Max(n, starry));
        if (starry <= 0) return;
        // 遠い山は夜空に沈め、人と道は、月と空の青で見えるだけ残す
        float s = starry * (1 - indoor);
        seen.fogAway = Color.Lerp(seen.fogAway, new Color(.05f, .09f, .22f), s);
        seen.fogToward = Color.Lerp(seen.fogToward, new Color(.12f, .17f, .34f), s);
        seen.sky = Color.Lerp(seen.sky, new Color(.25f, .31f, .52f), s);
        seen.ground = Color.Lerp(seen.ground, new Color(.16f, .15f, .22f), s);
        seen.fill = Color.Lerp(seen.fill, new Color(.09f, .09f, .13f), s);
        world.moon.intensity = Mathf.Lerp(world.moon.intensity, .62f, s);
    }
    SakuraWorld.Mood shown;
    void Clear() { mood.fogAway = mood.fogToward = mood.sky = mood.ground = mood.fill = mood.sun = mood.fire = Color.clear; mood.density = mood.low = mood.height = mood.start = mood.people = 0; }
    void Mix(SakuraWorld.Mood m, float w)
    {
        mood.fogAway += m.fogAway * w; mood.fogToward += m.fogToward * w; mood.sky += m.sky * w; mood.ground += m.ground * w; mood.fill += m.fill * w; mood.sun += m.sun * w; mood.fire += m.fire * w;
        mood.density += m.density * w; mood.low += m.low * w; mood.height += m.height * w; mood.start += m.start * w; mood.people += m.people * w;
    }

    // ---- 確認用 ----
    void Keys()
    {
        var k = Keyboard.current;
        if (k == null || rescue != 0) return;
        int step = (k.rightBracketKey.wasPressedThisFrame ? 1 : 0) - (k.leftBracketKey.wasPressedThisFrame ? 1 : 0);
        if (step != 0) { jump = (jump + step + areas.Length) % areas.Length; Visit(areas[jump].name); }
    }

    /// <summary>確認用: 名前の地域へ移る</summary>
    public void Visit(string name)
    {
        if (rescue != 0 || Told && story.Busy) return;
        Move(Actor.Snap(Find(name).at), player.View.yaw);
    }
}
