using System;
using UnityEngine;

/// <summary>
/// 第二章の案内: いまの目的、行き先へ流れる灯り、仕掛けの前のひとこと。
/// 文は仮のもの。会話を入れるときは、画像(ui_goal_*, ui_tip_*)と、ここの条件を差し替える
/// </summary>
[DefaultExecutionOrder(120)]   // 進行(Suikyo)が決まったあとに見る
public class Guide : MonoBehaviour
{
    [Serializable] public class Goal { public string name; public Texture2D text; [Tooltip("行き先までの道。灯りはこの上を流れる")] public Vector3[] way; }
    [Serializable] public class Tip { public string name; public Texture2D text; }

    public Suikyo chapter;
    public Shutter shutter;
    public Swing bridge;
    public Goal[] goals;
    public Tip[] tips;
    public Transform[] lights;
    [Tooltip("これだけの秒数、行き先へ近づいていなければ灯りを出す")] public float patience = 12;

    const int LastDry = 11;             // 堰を開くまで
    const float Near = 3, Gap = 3, Follow = 10, Show = 7, Again = 40;

    PlayerController player;
    int dry, index = -1;
    float best, idle, litFrom, glow, stay;
    int tip = -1;
    float tipTime;
    bool[] heard;
    float[] toldAt;

    public string Now => index < 0 ? null : goals[index].name;
    /// <summary>行き先への灯りを出しているか</summary>
    public bool Lit { get; private set; }
    /// <summary>いま出している、ひとことの名前</summary>
    public string Telling => tip < 0 ? null : tips[tip].name;

    void Start()
    {
        player = chapter.player;
        heard = new bool[tips.Length];
        toldAt = new float[tips.Length];
        for (int i = 0; i < toldAt.Length; i++) toldAt[i] = -999;
        foreach (var l in lights) l.localScale = Vector3.zero;
    }

    void Update()
    {
        var hud = chapter.hud;
        bool playing = player.Session.Playing || player.Controls.scripted;
        var told = Told;
        bool quiet = !playing || told && (told.Filming || told.story.Talking) || chapter.water.Running || chapter.Rescuing || chapter.Away || Foe.AnyFighting;
        if (told) Follow_(told.Goal); else if (playing && !chapter.water.Running) Advance();
        hud.Goal = playing && !chapter.water.Running && index >= 0 ? goals[index].text : null;
        if (!quiet && index >= 0) { Seek(); Teach(); }
        hud.Tip = quiet || tip < 0 ? null : tips[tip].text;
        glow = Mathf.MoveTowards(glow, Lit && !quiet ? 1 : 0, Time.deltaTime * 1.5f);
        Flow();
    }

    // ---- 目的 ----
    SuikyoStory Told => chapter.story && chapter.story.Active ? chapter.story : null;
    // 物語が進めているあいだは、進行役の決めた目的に従う
    void Follow_(string goal)
    {
        int want = goal == null ? -1 : Array.FindIndex(goals, g => g.name == goal);
        if (goal != null && want < 0) throw new ArgumentException("第二章にない目的: " + goal);
        Turn(want);
    }
    bool At(string place) => chapter.Here != null && chapter.Here.name == place;
    float Beyond => Vector3.Dot(player.transform.position - shutter.transform.position, shutter.transform.forward);
    bool ByDoor(float r) { var d = player.transform.position - shutter.transform.position; return Mathf.Abs(d.y) < 4 && d.magnitude < r; }

    bool Passed(int i) => i switch
    {
        0 => ByDoor(8),
        1 => shutter.Unbarred || ByDoor(12) && Beyond > 1,
        2 => At("hill"),
        3 => At("village"),
        4 => At("bed") || player.transform.position.y < 1.6f && chapter.pack.Near(player.transform.position) < 26,   // 川底のどこへ下りても
        5 => chapter.pack.Done,
        6 => At("marsh"),
        7 => At("cloister"),
        8 => bridge.Moved,
        9 => At("shrine"),
        10 => At("gate"),
        _ => false,
    };

    void Advance()
    {
        int want;
        if (chapter.Stage == Suikyo.Step.Drought)
        {
            for (int i = LastDry - 1; i >= dry; i--) if (Passed(i)) { dry = i + 1; break; }   // 寄り道や近道で先に着いたら、そこから
            want = dry;
        }
        else want = LastDry + (int)chapter.Stage;
        Turn(want);
    }

    void Turn(int want)
    {
        if (want == index) return;
        index = want;
        tip = -1;   // 前の仕掛けのひとことは、持ち越さない
        Lit = false;
        idle = stay = 0;
        best = 1e9f;
        litFrom = 0;
    }

    // ---- 行き先への灯り ----
    float along, off, total;
    Vector3 foot;

    // 道の上の、いちばん近い所を探す。上下に重なる場所(回廊、地下水路)は高さで見分ける
    void Locate()
    {
        var way = goals[index].way;
        var p = player.transform.position;
        float least = 1e9f, s = 0;
        for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector3 a = way[i], d = way[i + 1] - a;
            float len = d.magnitude;
            if (len < .01f) continue;
            var q = a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / (len * len));
            var e = p - q;
            float far = Mathf.Sqrt(e.x * e.x + e.z * e.z + e.y * e.y * 4);
            if (far < least) { least = far; foot = q; along = s + (q - a).magnitude; }
            s += len;
        }
        off = (p - foot).magnitude;
        total = s;
    }

    Vector3 On(float s)
    {
        var way = goals[index].way;
        for (int i = 0; i + 1 < way.Length; i++)
        {
            float len = (way[i + 1] - way[i]).magnitude;
            if (s <= len) return Vector3.Lerp(way[i], way[i + 1], len < .01f ? 1 : s / len);
            s -= len;
        }
        return way[^1];
    }

    void Seek()
    {
        if (goals[index].way.Length < 2) { Lit = false; return; }
        Locate();
        float left = total - along + off;
        if (left < best - 3) { best = left; idle = 0; }
        else idle += Time.deltaTime;
        if (!Lit && idle > patience && left > Near) { Lit = true; litFrom = left; }
        if (Lit && (left < litFrom - Follow || left < Near)) { Lit = false; idle = 0; best = left; }
    }

    void Flow()
    {
        if (glow <= 0 || index < 0 || goals[index].way.Length < 2) { foreach (var l in lights) if (l.localScale.x > 0) l.localScale = Vector3.zero; return; }
        var p = player.transform.position;
        float run = Mathf.Repeat(Time.time * 1.6f, Gap), end = lights.Length * Gap;
        for (int i = 0; i < lights.Length; i++)
        {
            float d = 2.4f + i * Gap + run;
            Vector3 at;
            if (d < off)
            {   // 道から外れているあいだは、道まで導く
                at = Vector3.Lerp(p, foot, d / off);
                if (at.y > -3 && Physics.Raycast(at + Vector3.up * 8, Vector3.down, out var hit, 16, 1, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
            }
            else at = On(Mathf.Min(along + d - off, total));
            at.y = Mathf.Max(at.y, at.y > -3 ? chapter.water.Surface(at) : -50) + 1 + .12f * Mathf.Sin(Time.time * 2 + i);
            lights[i].position = at;
            float edge = Mathf.Clamp01((d - 2.4f) / 1.5f) * Mathf.Clamp01((end + 2.4f - d) / 2.5f);
            lights[i].localScale = Vector3.one * (glow * edge);
        }
    }

    // ---- 仕掛けの前のひとこと ----
    void Tell(string name, bool again = false)
    {
        int i = Array.FindIndex(tips, t => t.name == name);
        if (again ? Time.time - toldAt[i] < Again : heard[i]) return;
        if (tip >= 0 && tip != i && tipTime < 2.5f) return;   // 読み始めたばかりの文は、消さない
        heard[i] = true;
        toldAt[i] = Time.time;
        tip = i;
        tipTime = 0;
    }

    void Teach()
    {
        if (tip >= 0 && (tipTime += Time.deltaTime) > Show) tip = -1;
        var p = player.transform.position;
        bool image = false;
        foreach (var m in player.Combat.Mirror.images) image |= m.Alive;
        stay += Time.deltaTime;
        switch (Now)
        {
            case "shutter":
                if (ByDoor(8) && Beyond < 0) Tell("door");
                if (stay > Show && (shutter.Pulls > 0 && !shutter.Moving || stay > 40) && (ByDoor(9) || shutter.pull.Within(p) >= 0)) Tell("door_keys", true);
                break;
            case "cloister":
                if (At("marsh")) Tell("stones");
                break;
            case "bridge":
                if (Deck(p)) { if (!image) { if (stay > 45) Tell("deck_keys", true); Tell("deck"); } }
                else if (Court(p)) Tell(image ? "court" : "court_lost");
                break;
            case "shrine":
            case "view":
                if (Court(p) && image) Tell("back", true);
                break;
        }
    }
    static bool Deck(Vector3 p) => p.y > 5 && p.y < 7 && p.x > 92.5f && p.x < 97.6f && p.z > 4 && p.z < 15.4f;
    static bool Court(Vector3 p) => p.y < 2.5f && p.x > 98.4f && p.x < 104.4f && p.z > 4 && p.z < 11;
}
