using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 戦いの道具: 百鬼衆の群れ、仲間、四天王、斬る目印、討伐の記録、寄り道の拠点。どの幕で誰と戦うかは、幕ごとのファイルが決める
public partial class HyakkiStory
{
    /// <summary>寄り道の拠点。落とさなくても話は進む</summary>
    [Serializable]
    public class Camp3
    {
        public string id;
        public Transform flag;
        [Tooltip("湧く所")] public Vector3[] gates;
        public int total = 16, atOnce = 8;
        [Tooltip("いつから出ているか")] public Maku from = Maku.Market;
    }

    [Header("第三幕からの戦い")] public Horde horde;
    public MirrorWill will;
    public AllyFighter[] allies;
    public SnakeBoss snake;
    public SpiderBoss spider;
    public OxBoss ox;
    public CrowBoss crow;
    public Camp3[] camps;

    Part knot;
    bool sliced;
    Camp3 raid3;
    /// <summary>いま斬る目印の場所。なければ null(テストと、案内に使う)</summary>
    public Vector3? Slice => knot && knot.Live ? knot.transform.position : (Vector3?)null;
    /// <summary>いま押せばよい瞬間か(拍や振れを合わせる遊び)</summary>
    public bool Cue { get; private set; }
    /// <summary>戦っている四天王</summary>
    public Boss Rival => snake.Fighting ? snake : spider.Fighting ? spider : ox.Fighting ? ox : crow.Fighting ? crow : king.Fighting ? (Boss)king : null;

    void Enlist()
    {
        horde.Slain += (by, officer) => Save?.Wars.Add(by, officer);
        will.Count = () => Save?.Wars.Sum().Total ?? 0;
        foreach (var b in Bosses()) { b.Cry = Cry; }
    }
    IEnumerable<Boss> Bosses() { yield return snake; yield return spider; yield return ox; yield return crow; yield return king; }

    void Wipe() { if (Save == null) return; Save.Wars.Clear(); Save.ClearFlags(Flag); Save.ClearFlags(Fest); Save.Save(); }

    /// <summary>幕の終わり・やり直しで、戦いを片づける</summary>
    void Disband()
    {
        Break3();
        horde.Settle();
        Down3();
        foreach (var a in allies) a.Fight(false);
        foreach (var b in Bosses()) b.On(false);
        hud.Face(null, null, null);
        if (knot) knot.Live = false;
        Cue = false;
        any.Clear();
        player.Combat.Mirror.LeaveCombat();
    }

    AllyFighter Ally(PuppetActor who) { foreach (var a in allies) if (a.actor == who) return a; throw new ArgumentException("戦える仲間ではない: " + who.id); }
    void Together(params PuppetActor[] who) { foreach (var w in who) Ally(w).Fight(true); }

    /// <summary>total 人の群れを、退けるまで</summary>
    IEnumerator Battle(string goal, int total, int atOnce, int captains = 0, Vector3? at = null, params Vector3[] gates)
    {
        Beat = "戦い";
        Aim(goal, at);
        horde.Call(total, atOnce, captains, gates);
        yield return Pause(.6f);
        player.Combat.LockOn();
        yield return Until(() => horde.Done);
        horde.Settle();
        yield return Pause(.8f);
        player.Combat.Mirror.LeaveCombat();
    }

    /// <summary>目印が斬られるまで待つ。seconds を過ぎたら false のまま終わる(sliced で見分ける)</summary>
    IEnumerator Slash(string goal, Transform at, float radius = .8f, float seconds = 0, string tip = null)
    {
        if (!knot) { knot = Part.On(transform, 1, _ => { sliced = true; return true; }); }
        sliced = false;
        knot.transform.position = at.position;
        knot.GetComponent<SphereCollider>().radius = radius;
        knot.Live = true;
        Aim(goal, at.position, tip);
        float t = 0;
        while (!sliced && (seconds <= 0 || t < seconds)) { knot.transform.position = at.position; t += Time.deltaTime; yield return null; }
        knot.Live = false;
        if (sliced) { CombatFx.Hit(at.position, Vector3.up, false); CombatFx.Petals(at.position, Vector3.up, 20, 3); CombatSound.Play("crack", .7f); }
    }

    /// <summary>旗を斬って、拠点を落とす</summary>
    IEnumerator Banner(string goal, Transform flag)
    {
        Beat = "旗";
        flag.gameObject.SetActive(true);
        yield return Slash(goal, flag, 1.5f);
        yield return Topple(flag);
    }
    IEnumerator Topple(Transform flag)
    {
        CombatSound.Play("garden_wood", .9f);
        player.View.Shake(.08f);
        var q = flag.rotation;
        for (float t = 0; t < 1; t += Time.deltaTime * 1.6f) { flag.rotation = q * Quaternion.Euler(84 * t * t, 0, 0); yield return null; }
        CombatFx.Petals(flag.position + Vector3.up, Vector3.up, 60, 4);
        flag.gameObject.SetActive(false);
        flag.rotation = q;
        player.Combat.Health.Heal(50);
    }

    /// <summary>四天王のひとりと戦う。倒すまで</summary>
    IEnumerator Duel(Boss b, string goal, string tip)
    {
        Beat = "一騎打ち";
        Aim(goal, null, tip, 12);
        atori.Follow();
        b.On(true);
        hud.Face(b, b.title, () => b.Health / b.maxHealth);
        yield return Until(() => b.Done);
        hud.Face(null, null, null);
        Save?.Wars.Add(b.Slain, true);
        Save?.SetFlag(Flag + "foe." + b.id);   // 第二章の大蛇とは別の印
        foreach (var a in allies) a.actor.Idle();
        player.Combat.Mirror.LeaveCombat();
        CombatSound.Play("break", .8f);
        CombatTime.Slow(.6f, .3f);
        b.actor.Stay(P);
        b.actor.Play("Hurt", .1f, .05f);
        Beat = "決着";
        yield return Pause(1.1f);
        CombatTime.Slow(0, 1);
    }

    /// <summary>戦いの中の掛け声。台本にある言葉だけを、決まった所で出す</summary>
    void Cry(string what)
    {
        switch (what)
        {
            case string s when s.StartsWith("k."): King(s.Substring(2)); break;   // 羅刹
            case "left": if (story.Pending("c3_left")) story.Note("c3_left", 2.4f); atori.Ring(.6f); break;
            case "right": atori.Ring(.6f); break;
            case "covers": CombatSound.Play("mirror", .6f); break;
            case "watch": Side(Calls(.9f, "c3_beat1", "c3_beat2")); break;
            case "count": Side(Calls(.1f, "c3_beat3", "c3_beat4")); break;
            case "now": story.Forget("c3_nowgo"); story.Note("c3_nowgo", 1.6f); break;
            case "half": Side(Halfway()); break;
            case "name": story.Forget("c3_name"); story.Note("c3_name", 2); break;
            case "second": story.Note("c3_second", 2.4f); break;
            case "third": story.Note("c3_third", 2.4f); break;
            case "fist": momiji.Place(G(crow.transform.position + Flat(momiji.transform.position - crow.transform.position).normalized * 1.3f), crow.transform.position); momiji.Play("Slash5", .05f); Echo(crow.transform.position, 1.6f); break;
        }
    }
    IEnumerator Calls(float first, params string[] scenes) { yield return Pause(first); foreach (var s in scenes) { story.Forget(s); story.Note(s, 1.5f); yield return Pause(1.5f); } }

    /// <summary>もう一人の影が、その場に現れて見せる(話の上での一度きり。G の数や場所には関わらない)</summary>
    void Echo(Vector3 near, float away)
    {
        if (Mirror.Latest) return;
        var d = Quaternion.Euler(0, 110, 0) * Flat(P - near).normalized;
        var at = G(near + d * away);
        Mirror.images[0].Appear(at, Quaternion.LookRotation(Flat(near - at)), null, null, Mirror, Mirror.Solid);
    }

    // ---- いくつかの仕掛けを、好きな順に ----
    readonly HashSet<string> any = new HashSet<string>();
    string used;
    /// <summary>いま使える仕掛けの名前(テスト用)</summary>
    public IEnumerable<string> Wanted { get { if (want != null) yield return want; foreach (var a in any) yield return a; } }
    IEnumerator Any(params string[] hooks3) { used = null; any.Clear(); foreach (var h in hooks3) any.Add(h); while (used == null) yield return null; any.Clear(); }

    /// <summary>その場で押すのを待つ。歩けない所でも使える</summary>
    IEnumerator Touch(string key, Func<Vector3> at)
    {
        yield return null;
        AskKey = Key(key);
        do { AskAt = at(); yield return null; } while (!player.Controls.Touched || player.Controls.Muted);
        AskAt = null;
    }
    public HyakkiGuide.Note[] keys;
    Texture2D Key(string n) { foreach (var k in keys) if (k.name == n) return k.text; throw new ArgumentException("第三章にない操作の案内: " + n); }

    // ---- 寄り道の拠点 ----
    bool Taken(Camp3 c) => Save != null && Save.HasFlag(Flag + "camp." + c.id);
    bool Roaming => Now >= Maku.Market && (Now <= Maku.Eve || Now == Maku.Edge) && !Busy && !horde.Active && Rival == null && run != null;
    /// <summary>幕の目的と関わりなく、近づくと始まる。落とした拠点は、幕の途中で倒れても、そのまま残る</summary>
    void Camps()
    {
        foreach (var c in camps)
        {
            bool there = Now >= c.from && Now <= Maku.Edge && !Taken(c);   // 城の戦いが終われば、旗は下りる
            if (c.flag.gameObject.activeSelf != there && raid3 != c) c.flag.gameObject.SetActive(there);
            if (there && raid3 == null && Roaming && Far(P, c.flag.position) < 17 && Mathf.Abs(P.y - c.flag.position.y) < 8) { raid3 = c; main3 = Save?.Wars.Open; storm = Side(Storm(c)); }
        }
        if (raid3 != null && horde.Active && Far(P, raid3.flag.position) > 46) Break3();   // 離れれば、追ってこない
    }
    WarRow main3;
    Coroutine storm;
    /// <summary>落としかけの拠点から離れる。数えかけは捨て、幕のほうの控えへ戻す</summary>
    void Break3()
    {
        if (raid3 == null) return;
        if (storm != null) StopCoroutine(storm);
        horde.Settle();
        raid3.flag.rotation = flat3;
        raid3 = null;
        Save?.Wars.Resume(main3);   // 幕の控えが無ければ、拠点の控えも残さない
        Aim(goal3, target3);
    }
    Quaternion flat3;
    string goal3;
    Vector3? target3;
    IEnumerator Storm(Camp3 c)
    {
        (goal3, target3, flat3) = (Goal, Target, c.flag.rotation);
        var beat3 = Beat;
        Save?.Wars.Begin(Flag + "camp." + c.id);   // 拠点の討伐は、幕とは別の場として数える
        horde.Call(c.total, c.atOnce, 1, c.gates);
        yield return Until(() => horde.Done);
        horde.Settle();
        yield return Banner("banner", c.flag);
        Save?.CommitWar();
        Save?.SetFlag(Flag + "camp." + c.id);
        Save?.Wars.Resume(main3);
        raid3 = null;
        player.Combat.Mirror.LeaveCombat();
        Aim(goal3, target3);
        Beat = beat3;
    }
}
