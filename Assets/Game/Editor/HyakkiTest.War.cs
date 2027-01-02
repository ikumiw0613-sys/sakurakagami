// 第三章の自動テスト(第三幕〜第八幕)。目的・印・使える仕掛け・敵を見て、遊ぶ人と同じ操作だけで進む
//   tale_Supper など … その幕を遊ぶ(-through 5 で続けて5幕)  record … 討伐の記録と、影の成長  camp … 寄り道の拠点  crowd … 群れの数と重さ
//   words -script 原稿 … 台本が原稿と一字も違わないか(原稿はリポジトリの外のものを読むだけ)
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.RegularExpressions; using UnityEngine; using UnityEngine.SceneManagement;
using Map = HyakkiMap; using Maku = HyakkiStory.Maku;
public static partial class HyakkiTest
{
    static int tick, lean, leanFor, stuck, odd; static float lowest; static Vector3 from3; static string stuckAt = "";
    static readonly HashSet<string> absent = new HashSet<string>();

    static IEnumerator<int> Drive(Maku a, float most = 420)
    {
        float t = clock; lowest = 100; stuckAt = ""; from3 = P; stuck = 0; up3 = 0; string told = ""; float hp = 100;
        while (o.Now == a && clock - t < most && stuck < 14)   // 何度も行き詰まれば、時間を待たずに打ち切る
        {
            tick++; if (!p.Combat.Health.Dead) lowest = Mathf.Min(lowest, p.Combat.Health.Current);
            if (o.Rival is RasetsuBoss && p.Combat.Health.Current < hp - .5f) Debug.Log($"SAKURA   被弾 {clock - t:F1}秒 {hp:F0}→{p.Combat.Health.Current:F0} {o.Rival.Doing} 防ぎ {p.Controls.script.guardHeld} 影 {p.Combat.Mirror.Count} 相手の体力 {o.Rival.Health:F0} {P - Map.Top5}"); hp = p.Combat.Health.Current;
            string now = $"{o.Beat}/{o.Goal}{(o.Rival ? "/" + o.Rival.id : "")}"; if (now != told) { told = now; stuck = 0; Debug.Log($"SAKURA   {clock - t:F0}秒 {now} {P} 体力 {p.Combat.Health.Current:F0}"); }
            Release(); p.Controls.script.finish = false; Act(); yield return 1;
        }
        if (a == Maku.Vanguard) Check("屋根の弓兵へ、坂を歩いて着く", up3 > 19, $"高さ {up3:F1}");
        Release(); p.Controls.script.finish = false; if (o.Now == a) Debug.Log($"SAKURA   進まない: {told} 印 {o.Target} 位置 {P} 会話 {o.story.Talking} 撮影 {o.Filming}/{o.Playing} 群れ {o.horde.Left} 欲しい {string.Join(",", o.Wanted)} 行き詰まり {stuckAt}");
    }
    /// <summary>幕ごとに初めから遊ぶ。詰まっても、次の幕へ移って続ける(-from 幕 -to 幕)</summary>
    static IEnumerator<int> Each()
    {
        pump = true; heard.Clear(); var (a, z) = ((Maku)Enum.Parse(typeof(Maku), Arg("-from", "Supper")), (Maku)Enum.Parse(typeof(Maku), Arg("-to", "Tiles")));
        for (; a <= z; a = After(a)) { Debug.Log("SAKURA == " + a); if (o.Now != a) o.Jump(a.ToString()); yield return 5; float t = clock; int r = o.Retries; stuck = 0; yield return Do(Drive(a, 300)); Check($"{a} を終えられる", o.Now == After(a), $"{clock - t:F0}秒 最低体力 {lowest:F0} 倒れた {o.Retries - r}"); yield return 2; }
    }
    static void Act()
    {
        var c = p.Controls; string goal = o.Goal ?? "";
        if (goal is "rope" or "swing" && o.Playing) { c.script.finish = o.Cue && tick % 4 == 0; return; }
        if (o.AskAt.HasValue) { c.script.finishHeld = true; c.script.finish = tick % 8 == 0; return; }
        if (o.Busy || c.Muted) { from3 = P; stuck = 0; return; }
        if (o.Rival) { Duel(o.Rival); if (Snaps && tick % 200 == 60) Snap("duel"); return; }
        if (o.horde.Active && o.horde.Left > 0) { Mob(); if (Snaps && tick % 260 == 120) Snap("war"); return; }
        if (o.Slice.HasValue) { Chop(o.Slice.Value, goal != "wheel" || o.Cue); return; }
        if (Snaps && tick % 420 == 200) Snap("walk");
        var want = o.Wanted.ToArray(); if (want.Length > 0) { var h = want.Select(H).OrderBy(x => Off(x.transform.position)).First(); if (Off(h.transform.position) > 1.0f) Steer(h.transform.position); if (ch.Near == h) c.script.finish = tick % 8 == 0; return; }
        if (goal is "flipSleeve" or "flipFist") { c.script.flip = o.Cue && tick % 24 == 0; return; }   // 合図のあいだだけ
        if (!o.Target.HasValue) { if (goal.StartsWith("flip")) c.script.flip = tick % 24 == 0; return; }
        var at = o.Target.Value; float d = Off(at);
        if (goal == "wheel") { Chop(at, o.Cue); return; }
        if (goal == "anchorLunch" && d > .9f) { Steer(at, d > 4); return; }
        if (goal == "catchKarasu" || goal == "flipFlask" && d > 9) { c.script.flip = tick % 24 == 0; return; }
        if (goal.StartsWith("anchor") && d < 2.2f) { c.script.anchor = tick % 30 == 0; return; }
        if (d > (goal == "catch" ? .35f : .8f)) Steer(at, d > 4);
    }
    /// <summary>目の前の地形を見て、歩ける向きへ進む。詰まれば、しばらく横へずれる</summary>
    static void Steer(Vector3 to, bool dash = true)
    {
        var d = to - P; d.y = 0; float far = d.magnitude; d /= Mathf.Max(far, .01f);
        if (tick % 70 == 0) { if ((P - from3).magnitude < .6f && far > 1.2f) { stuck++; lean = stuck % 2 == 0 ? 70 : -70; leanFor = 50; stuckAt = $"{P}→{to}"; if (stuck % 3 == 0) p.Controls.script.jump = true; } from3 = P; }
        if (leanFor > 0) { leanFor--; d = Quaternion.Euler(0, lean, 0) * d; }
        foreach (int turn in new[] { 0, 25, -25, 50, -50, 75, -75, 100, -100, 130, -130 })
        {
            var w = Quaternion.Euler(0, turn, 0) * d; float reach = Mathf.Min(1.7f, far);
            if (Physics.SphereCast(P + Vector3.up * 1.0f, .32f, w, out var hit, reach, 1, QueryTriggerInteraction.Ignore) && hit.normal.y < .6f) continue;
            if (!Physics.Raycast(P + w * Mathf.Min(1.2f, far) + Vector3.up * 1.6f, Vector3.down, out var floor, 4.2f, 1, QueryTriggerInteraction.Ignore) || floor.point.y < -.7f) continue;
            d = w; break;
        }
        p.View.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; Push(d, dash);
    }
    static void Chop(Vector3 at, bool now) { float d = Off(at); if (d > 1.25f) { Steer(at, d > 4); return; } Push((at - P) * .2f, false); if (now && tick % 14 == 0) p.Controls.script.attack = true; }
    static void Blade(Vector3 at, float near = 1.7f) { if (Off(at) > near) { Push(at - P, Off(at) > 5); return; } Push((at - P) * .2f, false); if (tick % 13 == 0) p.Controls.script.attack = true; }
    static readonly Vector3 Ramp = new Vector3(-84.4f, 0, 105.2f); static bool foot2; static float up3;   // 城下の屋根へ上がる坂。up3 は、坂を歩いて着いた高さ
    static void Mob()
    {
        var foe = o.horde.pool.Where(g => g.Alive).OrderBy(g => Off(g.transform.position) + (g.kind == Grunt.Kind.Bow ? 2 : 0)).FirstOrDefault(); if (!foe) return; float d = Off(foe.transform.position); if (d > 12 && o.Target.HasValue && Off(o.Target.Value) > 20) { Steer(o.Target.Value); return; }   // 敵が遠ければ、目的地へ戻る
        if (o.Goal == "roofbows" && foot2 && P.y > 20.2f) { up3 = P.y; foot2 = false; }
        if (o.Goal == "roofbows" && (foot2 || foe.transform.position.y - P.y > 1.4f))
        {
            if (Off(Ramp) < .5f) foot2 = true; if (P.y < 16.6f && Off(Ramp) > 4) foot2 = false;
            if (foot2) Push(new Vector3(Ramp.x, 0, 117.5f) - P, false); else if (P.z > 106.5f && P.x > -87) Steer(new Vector3(-88.5f, 0, P.z)); else if (P.z > 105.5f) Steer(new Vector3(-88.5f, 0, 103.5f)); else if (Off(Ramp) > 1.5f) Steer(Ramp); else Push(Ramp - P, false); return;
        }   // 坂の下へ回って、上がる
        foot2 = false;
        bool risk = o.horde.pool.Any(g => g.Alive && g.Turn && Off(g.transform.position) < 2.6f && g.Doing.EndsWith("Wind") && g.ActTime > .35f); if (risk && tick % 3 != 0) { p.Controls.script.guardHeld = true; return; }   // 三度に一度は、防がずに斬る
        if (d > 1.7f) Steer(foe.transform.position, d > 6); else Blade(foe.transform.position); if (p.Combat.Mirror.Count == 0 && tick % 90 == 0 && d < 4) p.Controls.script.anchor = true;
    }
    static void Duel(Boss b)
    {
        var c = p.Controls; var at = b.transform.position; var away = P - at; away.y = 0; bool wind = b.Doing.EndsWith("振りかぶり");
        if (b.Open) { Blade(at); return; }
        if (b is RasetsuBoss ras) { Ogre(ras, away); return; }
        if (b is SnakeBoss s)
        {
            if (s.shade.gameObject.activeSelf) { if (s.Misty && p.Combat.Mirror.Count > 0 && tick % 24 == 0) c.script.flip = true; Push(P - s.shade.position, true); return; }
            if (s.Misty && p.Combat.Mirror.Count == 0 && tick % 30 == 0) { c.script.anchor = true; return; }
        }
        if (b is SpiderBoss w && w.threads[0].gameObject.activeSelf) { Push(w.threads[0].rotation * Quaternion.Euler(0, 90f / w.threads.Length, 0) * Vector3.forward, true); return; }
        if (b is OxBoss x && x.Doing.EndsWith("突進")) { Push(Vector3.Cross(Vector3.up, away), true); c.script.step = tick % 20 == 0; return; }
        if (b is OxBoss && b.Doing.EndsWith("角を下げる")) return;
        if (b is CrowBoss k)
        {
            if (k.trail[0].gameObject.activeSelf) { var line = k.trail[0].forward; var side = Vector3.Cross(Vector3.up, line); float bent = Vector3.Dot(k.trail[k.trail.Length - 1].position - k.trail[0].position, side); Push(side * (bent > 0 ? -1 : 1), true); return; }
            if (k.Bout == 1 && k.Pinned < 2 && !wind) for (int i = 0; i < 2; i++) if (k.knives[i].gameObject.activeSelf) { var q = k.knives[i].position; if (Off(q) > 1.2f) Push(q - P, Off(q) > 4); else if (k.breeze[i].gameObject.activeSelf) Chop(q, true); return; }
        }
        if (b.Danger) { Push(away, true); c.script.step = tick % 30 == 0; return; }
        if (wind) { c.script.guardHeld = true; return; }
        if (away.magnitude > 4) Push(-away, false); else if (away.magnitude < 2.6f) Blade(at);
    }

    // ---- 撮った画を、12枚ずつの一覧にもまとめる(Shots/sheet_番号.jpg) ----
    static Texture2D page; static int cell, sheets;
    static void Sheet(RenderTexture from)
    {
        const int w = 480, h = 270; if (!page) { page = new Texture2D(w * 3, h * 4, TextureFormat.RGB24, false); cell = 0; }
        var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = RenderTexture.active; Graphics.Blit(from, small); RenderTexture.active = small; page.ReadPixels(new Rect(0, 0, w, h), cell % 3 * w, (3 - cell / 3) * h); RenderTexture.active = old; RenderTexture.ReleaseTemporary(small); if (++cell == 12) Bind();
    }
    static void Bind() { if (!page) return; page.Apply(); File.WriteAllBytes($"Shots/sheet_{Arg("-tag", "")}{sheets++:00}.jpg", page.EncodeToJPG(84)); UnityEngine.Object.DestroyImmediate(page); page = null; }

    /// <summary>いまの行を話す人が、その場に出ていて、つぐみの近くにいるか(空の上など、離れていてよい声もあるので、失敗にはせず書き出す)</summary>
    static void Present()
    {
        var s = o.story; var l = s.script.lines.Where(x => x.scene == s.Scene).ElementAtOrDefault(s.Index); if (l == null) return; var who = Speaking(l.who); if (who == null) return; float d = Off(who.transform.position); string key = s.Scene + "/" + who.name;
        if ((!who.Shown || d > 14) && absent.Add(key)) Debug.Log($"SAKURA 話者 {key} {(who.Shown ? $"{d:F0}m 先" : "出ていない")}");
    }
    static readonly System.Reflection.MethodInfo speaker = typeof(HyakkiStory).GetMethod("Speaker", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static Actor Speaking(int who) => speaker.Invoke(o, new object[] { who }) as Actor;

    // ---- 記録・拠点・群れ ----
    static WarRecord Wars => GameProgress.I.State.Wars;
    static IEnumerator<int> Record()
    {
        pump = true; Wars.Clear(); o.Jump("Sortie"); yield return 5; Check("はじめの討伐は0", Wars.Sum().Total == 0 && o.will.Level == 0);
        yield return Do(Fighting(Maku.Sortie, 4)); int part = Wars.Open.Total; Check("戦いのあいだ、控えに数える", part >= 4 && Wars.Export().Length == 0, $"控え {part} 本記録 {Wars.Export().Length}場");
        int r = o.Retries; Fell(); yield return Do(Until(() => o.Retries == r + 1 && !p.Combat.Health.Dead, 15)); yield return 10; Check("倒れてやり直すと、控えは捨てられる", Wars.Open.Total == 0 && Wars.Sum().Total == 0, $"控え {Wars.Open.Total}");
        yield return Do(Drive(Maku.Sortie)); yield return 10; var row = Wars.Find("ch3.act.Sortie"); int once = Wars.Sum().Total; Check("幕を終えると、本記録に入る", row != null && row.Total > 0, row == null ? "なし" : $"本人 {row.self} 影 {row.echo} 仲間 {row.ally} 幹部 {row.officers}");
        o.Jump("Sortie"); yield return 5; yield return Do(Drive(Maku.Sortie)); yield return 10; Check("同じ幕をもう一度遊んでも、重ねて数えない", Wars.Sum().Total == Wars.Find("ch3.act.Sortie").Total, $"{once}→{Wars.Sum().Total}");
        var json = GameProgress.I.State.Export().ToJson(); var store = new MemoryStore(); store.Save(json); var copy = GameProgress.I.Fresh(store); copy.Load(); copy.Load(); Check("保存して二度読んでも、同じ数", copy.Wars.Sum().Total == Wars.Sum().Total, $"{copy.Wars.Sum().Total}");
        // 影の成長。数だけを変え、同じ場で、置いた影の働きを比べる
        var real = o.will.Count; var did = new List<string>(); int prior = -1; bool grows = true;
        foreach (int n in new[] { 0, 20, 80, 200 })
        {
            o.Jump("Sortie"); yield return 5; yield return Do(Fighting(Maku.Sortie, 0)); o.will.Count = () => n; p.Combat.Mirror.Clear(true); p.Combat.Health.invulnerable = true; p.Controls.script.anchor = true; yield return 5; var born = p.Combat.Mirror.Latest; var q0 = born ? born.transform.rotation : default; var p0 = born ? born.transform.position : default; int s0 = o.will.Strikes; float turned = 0, moved = 0;
            for (float t = clock; clock - t < 14;) { if (born && born.Alive) { turned = Mathf.Max(turned, Quaternion.Angle(q0, born.transform.rotation)); moved = Mathf.Max(moved, (born.transform.position - p0).magnitude); } yield return 1; }
            int hits = o.will.Strikes - s0; did.Add($"{n}人: 段階 {o.will.Level} 向き直り {turned:F0}度 斬った {hits}回 動いた {moved:F2}m"); if (hits < prior || moved > .05f) grows = false; prior = hits; p.Combat.Health.invulnerable = false;
        }
        o.will.Count = real; Check("影は、討った数で働きが増え、置いた所からは動かない", grows && prior > 0, string.Join(" / ", did));
    }
    /// <summary>記録の規則だけを、場面なしで確かめたあと、四天王の決着を本人・影・仲間の刃で入れて、だれの手柄になるかを見る</summary>
    static readonly System.Reflection.FieldInfo limit = typeof(Boss).GetField("floor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static IEnumerator<int> Ledger()
    {
        pump = true; static string Show(WarRow r) => r == null ? "なし" : $"{r.id} 本人{r.self} 影{r.echo} 仲間{r.ally} 幹部{r.officers}(本人{r.OfficersSelf} 影{r.officersEcho} 仲間{r.officersAlly}) 雑兵{r.Grunts}";
        var w = new WarRecord(); w.Begin("幕"); foreach (Slayer s in Enum.GetValues(typeof(Slayer))) foreach (bool big in new[] { false, false, true }) w.Add(s, big); Check("確定の前は、控えだけ", w.Find("幕") == null && w.Export().Length == 0); w.Commit(); var a = w.Find("幕"); Check("雑兵と幹部を、本人・影・仲間に分けて数える", a.self == 3 && a.echo == 3 && a.ally == 3 && a.officers == 3 && a.OfficersSelf == 1 && a.officersEcho == 1 && a.officersAlly == 1 && a.Grunts == 6, Show(a));
        w.Begin("幕"); w.Add(Slayer.Self, false); Check("同じ場を遊び直しているあいだも、合計は減らず増えない", w.Sum().Total == 9); w.Commit(); Check("少ない結果では上書きしない", w.Find("幕").Total == 9 && w.Export().Length == 1); w.Begin("幕"); for (int i = 0; i < 12; i++) w.Add(Slayer.Ally, false); w.Commit(); Check("多い結果なら置き換える(足さない)", w.Sum().Total == 12, Show(w.Sum()));
        w.Begin("次"); w.Add(Slayer.Self, false); w.Begin("次"); Check("やり直しで控えを捨てる", w.Open.Total == 0 && w.Sum().Total == 12); w.Add(Slayer.Self, false); var main = w.Open; w.Begin("拠点"); w.Add(Slayer.Echo, true); w.Resume(main); w.Add(Slayer.Self, false); w.Commit(); Check("拠点を離れると拠点の控えだけ捨て、幕の続きを数える", w.Find("拠点") == null && w.Find("次").Total == 2); w.Begin("拠点"); w.Add(Slayer.Echo, true); w.Resume(null); w.Add(Slayer.Self, false); Check("幕の控えが無ければ、捨てたあとは何も数えない", w.Open == null && w.Sum().Total == 14);
        var data = new SaveData { wars = w.Export() }; var back = new WarRecord(); back.Load(SaveData.FromJson(data.ToJson()).wars); back.Load(SaveData.FromJson(data.ToJson()).wars); Check("保存して二度読んでも同じ", back.Sum().Total == 14 && back.Find("幕").ally == 12); Check("記録のない古い保存も読める", SaveData.FromJson("{\"version\":1,\"flags\":[\"ch3.act.Tea\"]}").wars.Length == 0);

        foreach (var (act, boss, end, by) in new (Maku, Boss, string, Slayer)[] { (Maku.Serpent, o.snake, "爪", Slayer.Echo), (Maku.Spider, o.spider, "石", Slayer.Ally), (Maku.Ox, o.ox, "止められた", Slayer.Echo), (Maku.Crow, o.crow, "拳", Slayer.Echo) })
        {
            Wars.Clear(); o.Jump(act.ToString()); yield return 5; stuck = 0; p.Combat.Health.invulnerable = true; bool Ready() => boss.Fighting && boss.Open && boss.Doing.EndsWith(end) && (float)limit.GetValue(boss) <= 0;   // 決着に入ると、体力の下限が0になる
 for (float t = clock; !Ready() && !boss.Done && clock - t < 300;) { tick++; Release(); p.Controls.script.finish = false; Act(); yield return 1; } Release(); p.Combat.Health.invulnerable = false; Check($"{boss.id} の決着の隙まで来る", Ready()); if (!Ready()) continue;
            Damage Blow(Slayer s) => new Damage { amount = 60, point = boss.LockPoint, direction = Vector3.forward, source = s == Slayer.Ally ? ch.gameObject : p.gameObject, echo = s == Slayer.Echo }; bool free = boss is CrowBoss; boss.TakeDamage(Blow(by)); Check($"{boss.id} は、{by} の刃で{(free ? "決まる" : "は決まらず、本人の一太刀を待つ")}", boss.Health <= 0 == free, $"残り {boss.Health}"); if (!free) boss.TakeDamage(Blow(Slayer.Self));
            yield return Do(Until(() => boss.Done && Wars.Open != null && Wars.Open.officers > 0, 10)); var r = Wars.Open; Check($"{boss.id} の幹部討伐が、実際に討った者に付く", r != null && r.officers == 1 && (free ? r.officersEcho == 1 : r.OfficersSelf == 1), Show(r)); yield return Do(Until(() => o.Now != act, 90)); Check($"{act} の記録が確定する", Wars.Find("ch3.act." + act)?.officers == 1, Show(Wars.Find("ch3.act." + act)));
        }
    }
    static IEnumerator<int> Fighting(Maku a, int felled) { for (float t = clock; o.Now == a && clock - t < 200 && !(o.horde.Active && o.horde.Felled >= felled && o.horde.Standing > 1);) { tick++; Release(); p.Controls.script.finish = false; Act(); yield return 1; } Release(); }
    static IEnumerator<int> Camps3()
    {
        pump = true; o.Jump("Camp"); yield return 60; Wars.Clear(); var c0 = o.camps[0]; int before = Wars.Sum().Total;
        ch.Move(Actor.Snap(c0.flag.position + new Vector3(5, 0, 5)), 0); yield return Do(Until(() => o.horde.Active, 10)); Check("拠点に近づくと、戦いになる", o.horde.Active); for (float t = clock; o.horde.Felled < 3 && clock - t < 60;) { tick++; Release(); Mob(); yield return 1; }
        ch.Move(Actor.Snap(Map.Plaza), 0); yield return 60; Check("離れれば、やめられて、数えない", !o.horde.Active && Wars.Sum().Total == before, $"{Wars.Sum().Total}");
        foreach (var c in o.camps)
        {
            ch.Move(Actor.Snap(c.flag.position + new Vector3(5, 0, 5)), 0); yield return Do(Until(() => o.horde.Active, 10)); float t = clock; while (!GameProgress.I.State.HasFlag("ch3.act.camp." + c.id) && clock - t < 200) { tick++; Release(); Act(); yield return 1; } Release();
            var row = Wars.Find("ch3.act.camp." + c.id); Check($"拠点 {c.id} を落とせる", row != null && !c.flag.gameObject.activeSelf, $"{clock - t:F0}秒 {(row == null ? "" : $"計 {row.Total} 幹部 {row.officers}")} 体力 {p.Combat.Health.Current:F0}"); yield return 60;
        }
        // 幕の途中で寄り道したとき: 幕の控えを挟んで、中断・倒れる の両方
        GameProgress.I.State.ClearFlags("ch3.act.camp."); Wars.Clear(); o.Jump("Camp"); yield return 60; Wars.Add(Slayer.Self, false); string mine = Wars.Open.id; var near = Actor.Snap(c0.flag.position + new Vector3(5, 0, 5)); ch.Move(near, 0); yield return Do(Until(() => o.horde.Active, 10)); Wars.Add(Slayer.Echo, false); Check("拠点のあいだは、別の場に数える", Wars.Open.id != mine && Wars.Open.echo == 1, Wars.Open.id); ch.Move(Actor.Snap(Map.Plaza), 0); yield return 60; Check("中断すると、幕の控えへ戻る", Wars.Open.id == mine && Wars.Open.Total == 1 && Wars.Sum().Total == 1);
        ch.Move(near, 0); yield return Do(Until(() => o.horde.Active, 10)); Check("もう一度近づくと、初めから", Wars.Open.id != mine && Wars.Open.Total == 0); Wars.Add(Slayer.Self, true); int fell = o.Retries; Fell(); yield return Do(Until(() => o.Retries == fell + 1 && !p.Combat.Health.Dead, 15)); yield return 30; Check("拠点で倒れると、どちらの控えも捨てる", Wars.Open.id == mine && Wars.Sum().Total == 0 && !o.horde.Active, $"{Wars.Sum().Total}"); foreach (var c in o.camps) GameProgress.I.State.SetFlag("ch3.act.camp." + c.id);
        int all = Wars.Sum().Total; ch.Move(Actor.Snap(c0.flag.position), 0); yield return 120; Check("落とした拠点は、もう始まらない", !o.horde.Active && Wars.Sum().Total == all);
    }
    /// <summary>上限まで出したときの、1フレームの処理時間(描画を除く。画面のないエディターでの値)</summary>
    /// <summary>瓢箪の幕で、急な川岸へ滑り落ちても、戻されて続けられる</summary>
    static IEnumerator<int> Bank()
    {
        pump = true; o.Jump("Flasks"); yield return 5; yield return Do(Acting(() => o.Beat == "瓢箪1", 120)); float top = P.y; p.Motor.Warp(new Vector3(-96.4f, 1.3f, -29.4f)); yield return 20; Check("川岸へ落ちている", top - P.y > 3, $"{P}");
        yield return Do(Until(() => P.y > top - 2, 20)); Check("瓢箪のそばへ戻される", P.y > top - 2 && o.Retries == 0, $"{P}"); yield return Do(Acting(() => false, 120)); Check("そのまま終えられる", o.Now == After(Maku.Flasks), $"{o.Now}");
    }
    static IEnumerator<int> Crowd()
    {
        pump = true; o.Jump("Camp"); yield return 60; ch.Move(Actor.Snap(Map.Plain), 0); yield return 30; double Mean(List<double> l) => l.OrderBy(x => x).Skip(l.Count / 10).Take(l.Count * 8 / 10).Average(); var w = new System.Diagnostics.Stopwatch(); int made = o.horde.pool.Length, objects = UnityEngine.Object.FindObjectsByType<Grunt>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        foreach (int n in new[] { 0, 8, 14, 99 })
        {
            if (n > 0) { p.Combat.Health.invulnerable = true; o.horde.Call(200, n, 2); } for (int i = 0; i < 300; i++) yield return 1; var l = new List<double>(); int most = 0; for (int i = 0; i < 200; i++) { w.Restart(); yield return 1; l.Add(w.Elapsed.TotalMilliseconds); most = Mathf.Max(most, o.horde.Standing); } Debug.Log($"SAKURA 群れ {n} 体の上限: 出た数 {most} 1フレーム {Mean(l):F2} ms"); if (n > 0) Check($"上限 {n} を超えない", most <= Mathf.Min(n, o.horde.most) && most > 0, most.ToString()); o.horde.Settle(); yield return 30;
        }
        Check("体は使い回しで、増えない", UnityEngine.Object.FindObjectsByType<Grunt>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == objects && o.horde.pool.Length == made, $"{objects}体"); p.Combat.Health.invulnerable = false;
    }
    /// <summary>会話を長押しで飛ばし、演出も飛ばして、最後まで行けるか</summary>
    static IEnumerator<int> Hurry()
    {
        pump = false; foreach (var a in Arg("-acts", "Supper,Castle,Chores,Reply,Wings,Rematch,Mud,Pretend,Hearth,Eve,Fan,Courier,Lunch,Dragon,Keep3,Table,Fists,Beat,Home,Offday,Street,Wall,Pin,Dance,Hill,Mats,Fee,Crane,Upper,Steps").Split(',').Select(n => (Maku)Enum.Parse(typeof(Maku), n)))
        {
            o.Jump(a.ToString()); yield return 5; float t = clock; while (o.Now == a && clock - t < 200) { tick++; Release(); p.Controls.script.finish = false; if (o.story.Talking) o.story.PressSkip = true; else if (o.Filming) o.PressSkip = true; Act(); yield return 1; } Release(); Check($"{a} を、飛ばしながら終えられる", o.Now == After(a), $"{clock - t:F0}秒"); yield return 60; Check("飛ばしたあとも操作できる", o.Busy || !p.Controls.Muted);
        }
    }

    // ---- 原稿との照合 ----
    static IEnumerator<int> Words()
    {
        var names = new List<string>(); var mine = new List<(string who, string text)>(); foreach (var raw in File.ReadAllLines($"Assets/Game/Story/{Arg("-story", "story3b")}.txt")) { var line = raw.Trim(); if (line == "" || line[0] is '#' or '[') continue; var f = line.Split('|').Select(x => x.Trim()).ToArray(); if (f.Length < 4) continue; mine.Add((f[0], f[3])); if (!names.Contains(f[0])) names.Add(f[0]); }
        static string Bare(string s) => Regex.Replace(s, "[\\s　]", ""); var told = mine.GroupBy(m => m.who).ToDictionary(g => g.Key, g => string.Concat(g.Select(m => Bare(m.text)))); var at = names.ToDictionary(n => n, n => 0); int found = 0, total = 0, n0 = 0; var skipped = new List<string>();
        foreach (var raw in File.ReadAllLines(Arg("-script", "")))
        {
            n0++; var line = raw.Trim(); if (line == "") continue; if (line.StartsWith("執行者")) line = "白衣の女" + line.Substring(3); /* 名は、まだ明かさない */ var who = names.Where(n => line.StartsWith(n)).OrderByDescending(n => n.Length).FirstOrDefault(); if (who == null) { skipped.Add(n0 + ":" + line.Substring(0, Math.Min(10, line.Length))); continue; } total++; var text = Bare(line.Substring(who.Length)); int i = told[who].IndexOf(text, at[who], StringComparison.Ordinal);
            if (i < 0) Debug.Log($"SAKURA 原稿 {n0} 行目({who})が、そのままの形では見つからない{(told[who].Contains(text) ? "(順番が違う)" : "")}"); else { if (i > at[who]) Debug.Log($"SAKURA 原稿 {n0} 行目({who})の前に、原稿にない {i - at[who]} 字"); found++; at[who] = i + text.Length; }
        }
        foreach (var n in names) if (at[n] < told[n].Length) Debug.Log($"SAKURA {n} の終わりに、原稿にない {told[n].Length - at[n]} 字"); Check("原稿の発話が、すべて一字一句そのまま、順番どおりにある", found == total && total > 0, $"{found}/{total}"); Debug.Log("SAKURA 発話と見なさなかった行 " + skipped.Count + ": " + string.Join(" / ", skipped.Where(s => !Regex.IsMatch(s, "演技|カメラ|間|効果|環境|／")))); yield break;
    }
}
