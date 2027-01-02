// 第二章の物語を、幕ごとに自動で遊ぶ。tale_River のように幕の名前をつけるとその幕だけ、tale だけなら初めから終わりまで通す。
// -snap をつけると、会話の行と演出を Shots/t_幕_番号.jpg に撮る。-through 3 なら、そこから3幕続ける
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SuikyoTest
{
    static Action Each; static Func<bool> Busy; static SuikyoStory tale; static int shots, spoken; static float filmed; static readonly HashSet<string> heard = new HashSet<string>();
    static bool Snaps => Environment.GetCommandLineArgs().Contains("-snap");
    static MirrorSelf Ghosts => p.Combat.Mirror;
    static float Off(Vector3 a) => (F(a) - F(P)).magnitude;

    static void Pump()
    {
        if (!tale) return;
        var s = tale.story;
        if (s.Talking)
        {
            string key = s.Scene + s.Index;
            if (heard.Add(key)) spoken++;
            if (s.LineTime > .75f && snapped != key) { snapped = key; Snap(s.Scene + (s.Index + 1)); }
            if (s.LineTime > .85f && Time.frameCount % 10 == 0) s.Press = true;
        }
        else if (tale.Filming && ch.hud.Fade < .5f) { filmed += Time.deltaTime; if (filmed > .75f) { filmed = 0; Snap("film"); } }
        else filmed = .5f;
    }
    static string snapped;
    static void Snap(string n)
    {
        if (!Snaps) return;
        var cam = p.View.cam; var refl = UnityEngine.Object.FindFirstObjectByType<PlanarReflection>(); const int w = 640, h = 360;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = cam.targetTexture; cam.targetTexture = rt; SakuraWorld.I.Push(); refl.Refresh(); foreach (var sc in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None)) sc.Draw(cam); refl.mirror.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes($"Shots/t_{(int)tale.Now:00}{tale.Now}_{shots++:000}_{n}.jpg", t.EncodeToJPG(85)); cam.targetTexture = old; RenderTexture.active = null; rt.Release(); UnityEngine.Object.Destroy(t);
    }

    static IEnumerator<int> Tale(string act)
    {
        tale = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); Each = Pump; Busy = () => tale.Filming || tale.story.Talking; shots = spoken = 0; heard.Clear();
        var from = act == "" ? SuikyoStory.Maku.Road : (SuikyoStory.Maku)Enum.Parse(typeof(SuikyoStory.Maku), act); int more = act == "" ? 99 : int.Parse(Arg("-through", "1"));
        if (GameProgress.I) Check("テストはメモリ上の保存を使う", !GameProgress.I.State.HasFlag("ch2.act.Thirst"), "");
        if (act != "") { tale.Jump(act); yield return 5; }
        float start = clock;
        for (var a = from; a < SuikyoStory.Maku.Done && more-- > 0; a++)
        {
            float t = clock; Check($"{a} が始まる", tale.Now == a, $"{tale.Now} {tale.Beat}"); int retries = tale.Retries;
            yield return Do(Play(a));
            Release(); yield return Do(Wait(() => tale.Now != a, 90));
            Check($"{a} が終わる", tale.Now == a + 1 && tale.Retries == retries, $"{clock - t:F1}秒 いま {tale.Now} やり直し {tale.Retries - retries} しくじり {tale.Misses} 合格 {tale.Passes} 目的 {tale.Goal} 会話 {tale.story.Scene}{tale.story.Index}"); Time_("幕 " + a, clock - t);
            if (tale.Now != a + 1) yield break;
            yield return 2;
        }
        if (from == SuikyoStory.Maku.Road && act == "")
        {
            Time_("第二章の物語、通し", clock - start);
            var lines = tale.story.script.lines; var missing = lines.Select(l => l.scene).Distinct().Where(s => !s.StartsWith("npc_") && !s.StartsWith("note_") && !lines.Where(l => l.scene == s).Select((l, i) => s + i).All(heard.Contains)).ToArray();
            Check("すべての会話が、最後の行まで出た", missing.Length == 0, string.Join(",", missing)); Check("決められた敗北は1度だけ", tale.Defeats == 1, $"{tale.Defeats}");
        }
        if (tale.Now == SuikyoStory.Maku.Done) { yield return 30; Check("章の終わりが保存される", GameProgress.I.State.HasFlag("story.ch2.done") && !GameProgress.I.State.HasFlag("ch2.act.Depart"), ""); Check("水位は戻らない", ch.water.Flooded, ""); Check("澪がついてくる", tale.mio.Shown, ""); if (!HyakkiStory.Linked) { yield return Do(Walk(new[] { V(-2, -70) })); Check("終わったあとも歩ける", walked && !p.Controls.Muted, why); } }   // 第三章へ続けるときは、歩いているあいだにシーンが替わる
        Debug.Log($"SAKURA 台詞 {spoken}行 撮影 {shots}枚"); Each = null; Busy = null;
    }

    /// <summary>第一章の自動プレイから、そのまま第二章の終わりまで続ける。1つ進めるたびに1コマ</summary>
    public static IEnumerable<int> Onward(Action<int> done)
    {
        plan = JsonUtility.FromJson<Plan>(File.ReadAllText("Assets/Game/Models/suikyo.json")); p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); ch = UnityEngine.Object.FindFirstObjectByType<Suikyo>(); fails = 0; p.Controls.scripted = true;
        stack.Clear(); stack.Push(Tale("")); int rest = 0;
        while (stack.Count > 0)
        {
            clock += 1 / 60f; Each?.Invoke();
            if (--rest <= 0) while (stack.Count > 0) { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } rest = stack.Peek().Current; if (next != null) { stack.Push(next); next = null; continue; } break; }
            yield return 1;
        }
        done(fails);
    }

    // ---- 手の動き ----
    static void Release() { p.Controls.script.move = Vector2.zero; p.Controls.script.dash = p.Controls.script.slow = p.Controls.script.guardHeld = p.Controls.script.finishHeld = false; }
    /// <summary>世界の向きへ動く。視点が相手を追っていても、向きがずれない</summary>
    static void Push(Vector3 way, bool dash = false) { way.y = 0; var w = Quaternion.Euler(0, -p.View.Heading, 0) * way.normalized; p.Controls.script.move = new Vector2(w.x, w.z); p.Controls.script.dash = dash; }
    static IEnumerator<int> Near(Vector3 at, float r, float most = 12, bool dash = false) { float t = clock; while (Off(at) > r && clock - t < most) { if (!Busy()) Push(at - P, dash); else Release(); yield return 1; } Release(); }
    static int beat;
    static void Strike(Vector3 at, float reach) { if (Off(at) > reach) Push(at - P); else { Push((at - P) * .2f); if (Off(at) < reach * .6f) p.Controls.script.move = Vector2.zero; if (++beat % 16 == 0) p.Controls.script.attack = true; } }
    static void Step(Vector3 way) { Push(way); p.Controls.script.step = true; }

    static IEnumerator<int> Play(SuikyoStory.Maku a) => a switch
    {
        SuikyoStory.Maku.Road => Road_(), SuikyoStory.Maku.Thirst => Thirst_(), SuikyoStory.Maku.Thieves => Thieves_(), SuikyoStory.Maku.River => River_(), SuikyoStory.Maku.Intake => Intake_(),
        SuikyoStory.Maku.Lesson1 => L1(), SuikyoStory.Maku.Lesson2 => L2(), SuikyoStory.Maku.Lesson3 => L3(), SuikyoStory.Maku.Lesson4 => L4(), SuikyoStory.Maku.Lesson5 => L5(), SuikyoStory.Maku.Lesson6 => L6(),
        SuikyoStory.Maku.Maze => Maze_(), SuikyoStory.Maku.Torii => Torii_(), SuikyoStory.Maku.Under => Under_(), SuikyoStory.Maku.Gate => Gate_(), SuikyoStory.Maku.Weir => Weir_(), SuikyoStory.Maku.Heart => Heart_(),
        SuikyoStory.Maku.Flood => Flood_(), SuikyoStory.Maku.Feast => Feast_(), SuikyoStory.Maku.Calm => Calm_(), _ => Idle_(),
    };
    static IEnumerator<int> Idle_() { yield return 1; }

    static IEnumerator<int> Road_()
    {
        var sh = tale.shutter; var toRope = new[] { V(-6.2f, -104), V(-7.5f, -109) }.Concat(Path("under")).ToArray();
        yield return Do(Route("参道", new[] { V(-6, -110), V(-6, -104), DoorS }, 1, .4f)); Check("地蔵の前の会話", !tale.story.Pending("lost"), "");
        p.Controls.script.anchor = true; yield return 40; yield return Do(Walk(toRope)); yield return Do(Press(sh.pull, "縄")); yield return 24; p.Controls.script.flip = true; yield return 60;
        yield return Do(Walk(new[] { DoorN }, 1)); Check("戸をくぐる", walked, why); yield return Do(Walk(new[] { V(-4.6f, -92.6f) }, 1, .4f)); yield return Do(Press(sh.unbar, "閂")); yield return Do(Route("丘へ", new[] { V(-3.6f, -87), V(-3.3f, -79), At("hill") }));
    }
    static IEnumerator<int> Thirst_()
    {
        var board = GameObject.Find("板"); Check("板が道をふさいでいる", board && board.activeInHierarchy, ""); yield return Do(Route("里へ", Path("west").Append(V(-108, 6)).Append(V(-108, 16)))); int c = tale.Chats; var f = tale.folk[2]; yield return Do(Walk(new[] { F(f.hook.transform.position) }, 1, 1.3f)); yield return 5; Check("里の河童に話しかけられる", ch.Near == f.hook, ch.Near ? ch.Near.name : "なし"); p.Controls.script.finish = true; yield return 90; Check("里の河童が答える", tale.Chats == c + 1, ""); Snap("chat");
        yield return Do(Walk(new[] { V(-107, 17), V(-104.6f, 17.4f) }, 1, .6f));
    }
    static IEnumerator<int> Brawl_(Koyo foe)
    {
        float t = clock;
        while (tale.Now == SuikyoStory.Maku.Thieves && !Busy() && clock - t < 60) { if (foe.Attacking && Off(foe.transform.position) < 3 && foe.ActTime > .3f) { p.Controls.script.move = Vector2.zero; if (Time.frameCount % 12 == 0) p.Controls.script.guard = true; } else Strike(foe.transform.position, 2.0f); yield return 1; }
        Release(); Check("手下をひとり相手にする", clock - t < 60, $"{clock - t:F1}秒 残り {foe.Health}");
    }
    static IEnumerator<int> Thieves_() { yield return Do(Walk(Path("down"))); yield return Do(Wait(() => Busy() || Foe.AnyFighting, 8)); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 60)); yield return Do(Brawl_(tale.thieves.members[0])); yield return Do(Wait(() => !tale.story.Pending("mio") && !Busy(), 60)); }
    static IEnumerator<int> River_() { yield return Do(Walk(new[] { V(-65, -9), V(-63.4f, -7) }, 1, .6f)); }
    static IEnumerator<int> Intake_()
    {
        yield return Do(Walk(new[] { V(-60, 0), V(-55, 5) }, 1)); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 90)); var o = tale.orochi; float t = clock; int hurt = 0, dodged = 0; float hp = p.Combat.Health.Current; void Got(HitResult r) { if (r == HitResult.Hit) hurt++; else if (r == HitResult.Dodged) dodged++; } p.Combat.Received += Got;
        while (tale.Beat == "柱" && clock - t < 90)
        {
            if (Snaps && (int)((clock - t) * 60) % 150 == 0) Snap("fight");
            if (o.Now == Orochi.Act.Rear && o.ActTime > .86f && o.ActTime < .92f) { Step(Quaternion.Euler(0, 90, 0) * (P - o.body.Head.position)); yield return 2; continue; }
            if (o.Coil.Live) Strike(o.Coil.transform.position, 2.0f); else if (o.Gem.Live) Strike(o.gem.position, 2.0f); else { var stand = Vector3.Lerp(o.Neck, new Vector3(-54, 0, 6), .62f); if (Off(stand) > 1) Push(stand - P); else p.Controls.script.move = Vector2.zero; }
            yield return 1;
        }
        p.Combat.Received -= Got; Release(); Check("柱を守りきる", tale.Beat == "敗北" && tale.Strain < 1, $"{clock - t:F1}秒 柱の傷み {tale.Strain:P0} 噛みつき {o.Bites} 当たった {hurt} かわした {dodged}"); yield return Do(Wait(() => tale.Now != SuikyoStory.Maku.Intake, 80));
    }
    static IEnumerator<int> L1()
    {
        yield return Do(Wait(() => !tale.story.Pending("pupil") && !Busy(), 40)); var b = GameObject.Find("竹").transform; Check("木刀を持っている", tale.Wooden, "");
        int m = tale.Misses; yield return Do(Near(b.position, .75f, 5)); p.Controls.script.attack = true; yield return 80; Check("近すぎると叱られる", tale.Misses > m, $"距離 {Off(b.position):F2}"); int pass = tale.Passes; float t = clock;
        while (tale.Passes == pass && clock - t < 30) { float d = Off(b.position); if (d < 1.75f) Push(P - b.position); else if (d > 2.0f) Push(b.position - P); else { Push(b.position - P); yield return 2; p.Controls.script.move = Vector2.zero; p.Controls.script.attack = true; yield return 50; } yield return 1; }
        Check("間合いを覚える", tale.Passes > pass, $"{clock - t:F1}秒 距離 {Off(b.position):F2}");
    }
    static IEnumerator<int> L2()
    {
        float t = clock; int pass = tale.Passes; bool snap = false;
        while (tale.Now == SuikyoStory.Maku.Lesson2 && clock - t < 70) { if (tale.Passes >= pass + 2) break; if (tale.spar.Now == MioFighter.Act.Wind && tale.spar.ActTime > .3f && !snap) { snap = true; Snap("spar"); } if (tale.spar.Now == MioFighter.Act.Swing && tale.spar.ActTime < .03f) p.Controls.script.guard = true; yield return 1; }
        Check("弾きと完全弾き", tale.Passes >= pass + 2, $"{clock - t:F1}秒 {tale.Passes - pass} しくじり {tale.Misses} 最後 {tale.spar.Last}");
    }
    static IEnumerator<int> L3()
    {
        yield return 40; float t = clock; var logs = new[] { "丸太1", "丸太2" }.Select(n => tale.props.First(q => q.name == n).at).ToArray(); int m = tale.Misses, i = 1; Vector2[] way = { V(-71.6f, 2.2f), V(-74.8f, 7.8f), V(-79, 13.6f), V(-84, 16.8f), V(-91, 18.4f) }; int pass = tale.Passes; float cool = 0; bool snap = false;
        while (tale.Passes == pass && clock - t < 60)
        {
            var d = way[i] - F(P); if (d.magnitude < .8f && i < way.Length - 1) i++; Push(new Vector3(d.x, 0, d.y)); cool -= 1 / 60f;
            var log = logs.Where(l => l.gameObject.activeSelf).OrderBy(l => Off(l.position)).FirstOrDefault(); if (log && Off(log.position) < 4 && !snap) { snap = true; Snap("logs"); }
            if (log && cool <= 0 && Off(log.position) < 2.0f && Vector2.Dot(F(log.position) - F(P), d) > 0) { cool = .5f; p.Controls.script.step = true; }
            yield return 1;
        }
        Check("丸太をかわして登る", tale.Passes > pass, $"{clock - t:F1}秒 当たった {tale.Misses - m} {P}");
    }
    static IEnumerator<int> L4()
    {
        yield return 30; float t = clock; int pass = tale.Passes; var bell = tale.props.First(q => q.name == "鈴").at;
        // 1度目は、わざと早く戻る
        for (int round = 0; round < 4 && tale.Passes == pass; round++)
        {
            yield return Do(Wait(() => tale.spar.Now == MioFighter.Act.Idle, 8)); yield return Do(Walk(new[] { V(8.9f, -34.1f) }, 1, .4f)); p.Controls.script.anchor = true; yield return 40; int m = tale.Misses; yield return Do(Walk(new[] { V(16, -33.2f) }, 2)); yield return Do(Wait(() => tale.spar.Now == MioFighter.Act.Wind, 10)); if (round == 0) { yield return 30; Snap("lure"); p.Controls.script.flip = true; yield return 100; Check("早く戻るとやり直し", tale.Misses > m, ""); yield return 60; continue; }
            yield return Do(Wait(() => tale.spar.Now == MioFighter.Act.Recover, 10)); p.Controls.script.flip = true; yield return 14; float u = clock; while (tale.Passes == pass && clock - u < 9) { Strike(bell.position, 1.5f); yield return 1; } Release();
        }
        Check("穂先を見送ってから戻る", tale.Passes > pass, $"{clock - t:F1}秒 {P}");
    }
    static IEnumerator<int> L5()
    {
        yield return 30; float t = clock; int pass = tale.Passes; var c = new Vector3(101, 6.4f, -47); var on = Enumerable.Range(1, 3).Select(i => (pole: tale.props.First(q => q.name == "竿" + i).at, cloth: tale.props.First(q => q.name == "布" + i).at)).ToArray(); bool snap = false;
        while (tale.Passes == pass && !Busy() && clock - t < 60)
        {
            // 伸びてくる穂先を横へかわして、布を打つ
            var live = on.Where(q => q.cloth.localPosition.magnitude < .05f).Select(q => q.pole).ToArray(); if (live.Length == 0) { Release(); yield return 1; continue; }
            var near = live.OrderBy(q => Off(q.position + q.forward * 2.42f)).First(); var tip = near.position + near.forward * 2.42f; if (!snap && clock - t > 1.5f) { snap = true; Snap("poles"); } Strike(tip, 1.5f); yield return 1;
        }
        Release(); yield return Do(Wait(() => !tale.story.Pending("bamboo") && !Busy(), 40)); Check("三枚の布を落とす", tale.Passes > pass, $"{clock - t:F1}秒 しくじり {tale.Misses}");
    }
    static IEnumerator<int> L6()
    {
        yield return 60; float t = clock; int pass = tale.Passes;
        for (int round = 0; round < 6 && tale.Passes == pass; round++)
        {
            var c = new Vector3(101, 6.4f, -47); p.Controls.script.anchor = true; yield return 30; var away = P + (Off(c + Vector3.forward * 4) > 3.6f ? c + Vector3.forward * 4 - P : c - Vector3.forward * 4 - P).normalized * 5; yield return Do(Near(away, .7f, 3, true)); yield return Do(Wait(() => tale.spar.Now == MioFighter.Act.Recover, 7)); if (round == 0) Snap("bout"); p.Controls.script.flip = true; yield return 12;
            float u = clock; while (tale.Passes == pass && clock - u < 2.4f) { Strike(tale.mio.transform.position, 1.8f); yield return 1; } Release(); yield return 80;
        }
        Check("最後の一本", tale.Passes > pass, $"{clock - t:F1}秒 しくじり {tale.Misses}");
    }
    static IEnumerator<int> Maze_()
    {
        yield return Do(Wait(() => !tale.story.Pending("plan") && !Busy() && tale.Goal == "marsh2", 60)); Check("父の刀が戻る", !tale.Wooden, ""); Check("板は外れている", !tale.props.First(q => q.name == "板").at.gameObject.activeSelf, "");
        yield return Do(Route("迷宮へ", new[] { V(-103, 18.5f) }.Concat(Path("down")).Concat(Path("bed", false, 1)).Append(At("marsh")))); yield return Do(Wait(() => !tale.story.Pending("legs") && !Busy(), 40)); yield return 60; yield return Do(Route("飛び石", Hops().Append(V(77, -7)).Append(At("cloister")), 1, .55f, true)); yield return Do(Solve(false));
    }
    static IEnumerator<int> Torii_()
    {
        yield return Do(Walk(new[] { V(84.5f, 13.5f), V(79, 12) }, 1)); yield return Do(Wait(() => tale.Goal == "align" && !Busy(), 30)); yield return Do(Walk(new[] { V(79, 11.5f) }, 0, .3f)); yield return 60; Check("合わないうちは開かない", tale.Goal == "align", ""); float t = clock; while (tale.Goal == "align" && !Busy() && clock - t < 20) { float z = 9.9f - P.z; p.View.yaw = Mathf.Atan2(-1.3f - P.x, 22.7f - P.z) * Mathf.Rad2Deg; if (Mathf.Abs(z) > .06f) { Push(new Vector3(0, 0, z)); p.Controls.script.slow = true; } else p.Controls.script.move = Vector2.zero; yield return 1; } Snap("align"); Release();
        yield return Do(Wait(() => tale.Goal == "shrine", 12)); Check("鳥居と社が重なる", tale.Goal == "shrine", $"{P}"); yield return Do(Route("湖心へ", new[] { V(79, 14) }.Concat(Path("shore")).Concat(Path("causeway")).Append(V(8, 9.6f))));
    }
    // ---- やり直しの決まりごと (-parts tale_afresh) ----
    const System.Reflection.BindingFlags Inner = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
    /// <summary>大蛇の知らせを、いくつが聞いているか</summary>
    static int Ears(string name) { var heardBy = (Delegate)typeof(Orochi).GetField(name, Inner).GetValue(tale.orochi); return heardBy == null ? 0 : heardBy.GetInvocationList().Length; }
    static bool Staring => typeof(Orochi).GetField("stare", Inner).GetValue(tale.orochi) != null;
    static SuikyoStory.Maku Resumed() => (SuikyoStory.Maku)typeof(SuikyoStory).GetMethod("Saved", Inner).Invoke(null, null);
    static IEnumerator<int> Afresh()
    {
        // 起動画面で待っているあいだのことなので、自動操作を始める前のシーンで確かめる
        p = null; ch = null; UnityEngine.SceneManagement.SceneManager.LoadScene("Suikyo"); yield return 30;
        tale = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); ch = UnityEngine.Object.FindFirstObjectByType<Suikyo>(); GameProgress.I.UseMemoryStore(); var save = GameProgress.I.State; var start = P; var gears = new[] { "跳ね橋", "戻りの梯子段", "下ろす桟橋" };
        Check("正常な開始: 参道に立ち、仕掛けは閉じている", tale.Now == SuikyoStory.Maku.Road && !tale.shutter.Unbarred && gears.All(n => !S(n).Moved), $"{tale.Now}");
        foreach (var act in new[] { "Weir", "Feast" })
        {
            tale.Jump(act); yield return 150; Check($"{act} の保存で待つと、その幕の姿になる", tale.Now.ToString() == act && Off(start) > 50 && tale.shutter.Unbarred && gears.All(n => S(n).Moved), $"{tale.Now}");
            tale.Restart(); yield return 10; Check($"{act} の保存から「初めから」で参道へ戻る", tale.Now == SuikyoStory.Maku.Road && Off(start) < 1 && Mathf.Abs(P.y - start.y) < .5f, $"{tale.Now} 始まりから {Off(start):F2}m"); Check($"{act} の保存から「初めから」で仕掛けが閉じる", !tale.shutter.Unbarred && !tale.shutter.Passable && gears.All(n => !S(n).Moved && !S(n).Done && S(n).bar.enabled) && !ch.water.Flooded, "");
        }
        save.SetFlag("story.ch2.done"); Check("クリア後、進みがなければ初めから", Resumed() == SuikyoStory.Maku.Road, $"{Resumed()}");
        save.SetFlag("ch2.act.Thirst"); save.SetFlag("ch2.act.Gate"); Check("二周目も、途中から続けられる", Resumed() == SuikyoStory.Maku.Gate, $"{Resumed()}");
        tale.Restart(); Check("「初めから」を選んでも、クリアの印は残る", Resumed() == SuikyoStory.Maku.Road && save.HasFlag("story.ch2.done"), $"{Resumed()}");
        Each = Pump; Busy = () => tale.Filming || tale.story.Talking; heard.Clear(); p.Controls.scripted = true; yield return 30; Check("「初めから」で第一幕が始まる", tale.Now == SuikyoStory.Maku.Road && tale.Goal == "sando", $"{tale.Now} {tale.Goal}");
        // 蟹のあとで傘海月に触れても、体力の下限を次の幕へ持ち越さない
        tale.Jump("Under"); yield return 5; yield return Do(Under_(true)); yield return Do(Wait(() => tale.Now != SuikyoStory.Maku.Under, 40)); yield return 5; Check("地下水路を出ると、体力の下限が消える", tale.Now == SuikyoStory.Maku.Gate && p.Combat.Health.floor == 0, $"{tale.Now} 下限 {p.Combat.Health.floor}");
        // 何度やり直しても、大蛇の知らせは一つずつ。まなざしも残らない
        foreach (var act in new[] { "Intake", "Heart" })
        {
            var names = act == "Intake" ? new[] { "GemCut" } : new[] { "GemCut", "Aimed", "Swept", "Missed" }; tale.Jump(act);
            for (int round = 1; round <= 3; round++)
            {
                yield return 5; if (act == "Intake") yield return Do(Walk(new[] { V(-60, 0), V(-55, 5) }, 1)); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 90)); yield return 10; Check($"{act} {round}度目: 知らせを一つずつ聞く", Foe.AnyFighting && names.All(n => Ears(n) == 1), string.Join(" ", names.Select(n => n + Ears(n))));
                tale.orochi.Stare(P + Vector3.up * 9); tale.Retry(); Check($"{act} {round}度目: やり直すと、知らせもまなざしも残らない", names.All(n => Ears(n) == 0) && !Staring, string.Join(" ", names.Select(n => n + Ears(n))) + $" まなざし {Staring}");
            }
        }
        // 決戦では、ふつうに倒れて、同じ幕からやり直せる
        yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 90)); var hp = p.Combat.Health; yield return Do(Wait(() => !hp.invulnerable, 5)); int tries = tale.Retries; hp.TakeDamage(new Damage { amount = 999, point = P, direction = Vector3.forward, source = ch.gameObject }); Check("決戦で倒れる", hp.Dead, $"体力 {hp.Current} 下限 {hp.floor}"); yield return 330; Check("倒れると、決戦の初めからやり直す", tale.Now == SuikyoStory.Maku.Heart && tale.Retries == tries + 1 && !hp.Dead, $"{tale.Now} やり直し {tale.Retries - tries}");
        yield return Do(Wait(() => Ears("Missed") > 0, 60)); int listening = Ears("Missed"); tale.enabled = false; Check("進行役を止めると、知らせを聞くのもやめる", listening == 1 && new[] { "GemCut", "Aimed", "Swept", "Missed" }.All(n => Ears(n) == 0), $"止める前 {listening}"); Each = null; Busy = null;
    }
    // 蟹が済んで下限が外れたあと、傘海月に触れて、元の場所へ戻る
    static IEnumerator<int> Sting()
    {
        var hp = p.Combat.Health; yield return Do(Wait(() => hp.floor == 0, 8)); Check("蟹が済むと、体力の下限が外れる", hp.floor == 0, $"{hp.floor}"); var back = P;
        for (int i = 0; i < 240 && hp.floor == 0; i++) { p.Motor.Warp(tale.kasa.transform.position + Vector3.up * .1f); yield return 1; }
        Check("そのあと傘海月に触れると、下限が付く", hp.floor == 20, $"{hp.floor}"); p.Motor.Warp(back + Vector3.up * .05f); yield return 60;
    }
    static IEnumerator<int> Under_(bool sting = false)
    {
        yield return Do(Wait(() => !tale.story.Pending("stairs") && !Busy(), 40)); bool snap = false; Each += () => { if (!snap && Off(tale.kasa.transform.position) < 6) { snap = true; Snap("kasa"); } };
        yield return Do(Route("地下水路", Deep.TakeWhile(v => v.x > 10 || v.y < 58).Append(V(12, 60)), 1)); var crab = tale.crab; float t = clock; yield return Do(Wait(() => tale.Charges > 0, 12)); Snap("crab"); int n = tale.Charges; Check("蟹が突進する", n > 0, ""); yield return Do(Wait(() => Off(crab.transform.position) < 2.6f, 2)); Step(Vector3.back + Vector3.left); yield return 40;
        // 蟹の横を抜けて、板の前へ
        yield return Do(Walk(new[] { V(4, 58), V(-4, 57.6f), V(-10.5f, 57.8f) }, 2, .7f)); var broken = tale.props.First(q => q.name == "点検板").at.gameObject; for (int i = 0; i < 4 && broken.activeSelf; i++) { int c = tale.Charges; yield return Do(Wait(() => tale.Charges > c, 8)); yield return Do(Wait(() => Off(crab.transform.position) < 2.6f, 2)); Step(Vector3.back); yield return 70; }
        Check("蟹に板を割らせる", !broken.activeSelf, $"突進 {tale.Charges} {clock - t:F1}秒 {P}"); yield return 60; Snap("board"); if (sting) yield return Do(Sting()); yield return Do(Route("大水門前へ", new[] { V(-12, 57), V(-19, 55.5f), V(-25, 55), V(-25, 58), V(-25, 71) }.Concat(new[] { At("gate") }), 1));
    }
    static IEnumerator<int> Gate_()
    {
        yield return Do(Wait(() => tale.Goal == "pier", 40)); yield return Do(Walk(Path("pier", true).Append(V(-62.7f, 67.8f)))); yield return Do(Work("桟橋の縄", "下ろす桟橋")); yield return 5; yield return Do(Route("脇の水路へ", Path("pier").Append(At("gate")).Concat(Path("gate", false, 2).TakeWhile(v => v.x < 16)).Append(V(17, 80.4f)), 2, .8f)); yield return Do(Press(tale.side, "脇の水路の戸")); yield return Do(Wait(() => tale.Goal == "pool" && !Busy(), 60)); yield return Do(Route("淵へ", Path("gate").Where(v => v.x > 18).Append(V(64, 88))));
    }
    static IEnumerator<int> Weir_()
    {
        yield return Do(Wait(() => !tale.story.Pending("lair") && !Busy(), 60)); yield return Do(Walk(new[] { V(68, 84.2f) }, 1, .5f)); p.Controls.script.anchor = true; yield return 40; yield return Do(Walk(new[] { V(70.8f, 80.6f), V(76.4f, 75.4f) }, 1, .6f)); Snap("weir"); var r1 = tale.props.First(q => q.name == "留め綱1").at; float t = clock; while (r1.gameObject.activeSelf && clock - t < 10) { Strike(r1.position, 1.6f); yield return 1; } Check("向こう端の綱を斬る", !r1.gameObject.activeSelf, $"{P}"); Release(); yield return 40; Snap("tilt"); p.Controls.script.flip = true; yield return 20; Check("鏡転で岸へ戻る", Off(new Vector3(68, 0, 84.2f)) < 1.6f, $"{P}");
        var r2 = tale.props.First(q => q.name == "留め綱2").at; t = clock; while (r2.gameObject.activeSelf && clock - t < 10) { Strike(r2.position, 1.6f); yield return 1; } Check("手前の綱を斬る", !r2.gameObject.activeSelf, $"{P}"); Release();
    }
    static IEnumerator<int> Heart_()
    {
        yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 60)); var o = tale.orochi; float t = clock; int hurt = 0; void Got(HitResult r) { if (r == HitResult.Hit) hurt++; } p.Combat.Received += Got; Vector3 bait = new Vector3(71.6f, 8, 90), safe = new Vector3(64.6f, 8, 87.6f); bool placed = false; int snap = 0;
        while (tale.Beat != "決着" && clock - t < 90)
        {
            if (Snaps && (o.Now != seen || snap++ % 90 == 0)) { seen = o.Now; Snap("heart" + o.Now); }
            var g = Ghosts.Latest; placed = g && Off2(g.transform.position, bait) < 2.5f;
            if (o.Now == Orochi.Act.Rear && o.ActTime > .86f && o.ActTime < .92f) { Step(Quaternion.Euler(0, 90, 0) * (P - o.body.Head.position)); yield return 2; continue; }
            if (o.Now == Orochi.Act.Open) { if (Off(o.gem.position) > 3.2f && o.ActTime > .15f) { p.Controls.script.flip = true; yield return 6; } else Strike(o.gem.position, 2.2f); }
            else if (!placed) { if (Off(bait) > .8f) Push(bait - P); else { p.Controls.script.anchor = true; yield return 25; } }
            else if (Off(safe) > .8f) Push(safe - P, true); else p.Controls.script.move = Vector2.zero;
            yield return 1;
        }
        p.Combat.Received -= Got; Release(); Check("首もとの石を斬る", tale.Beat == "決着", $"{clock - t:F1}秒 鏡影 {Ghosts.Count} {(Ghosts.Latest ? Ghosts.Latest.transform.position.ToString() : "なし")} 石 {o.gem.position} {o.Now} 機会 {tale.Chances} 噛みつき {o.Bites} 当たった {hurt}");
    }
    static Orochi.Act seen; static float Off2(Vector3 a, Vector3 b) => (F(a) - F(b)).magnitude;
    static IEnumerator<int> Flood_()
    {
        yield return Do(Wait(() => tale.Goal == "home2" && !Busy(), 80)); Check("水が里まで巡る", ch.water.Flooded, ""); yield return Do(Route("水の流れに沿って里へ", Path("gate", true).Concat(Path("pier", true)).Append(V(-66, 65.6f)).Append(V(-74, 60.5f)).Concat(Path("home", true)).Append(At("village")))); Check("澪がついてくる", Off(tale.mio.transform.position) < 8, $"{Off(tale.mio.transform.position):F1}m"); yield return Do(Meet(V(-101, 16.4f)));
    }
    /// <summary>場面が始まるまで近づく。始まったら、終わったあとに歩き続けない</summary>
    static IEnumerator<int> Meet(Vector2 at) { float t = clock; while (!Busy() && clock - t < 20) { Push(new Vector3(at.x, 0, at.y) - P); yield return 1; } Release(); }
    static IEnumerator<int> Feast_() { yield return 30; Snap("night"); var f = tale.folk[1]; yield return Do(Walk(new[] { F(f.hook.transform.position) }, 1, 1.3f)); int c = tale.Chats; yield return 5; p.Controls.script.finish = true; yield return 60; Check("宴の客に話しかけられる", tale.Chats == c + 1, ch.Near ? ch.Near.name : "なし"); yield return Do(Meet(V(-101, 17))); }
    static IEnumerator<int> Calm_()
    {
        yield return 20; yield return Do(Walk(new[] { V(-78, 29), V(-73, 29) }, 1, .6f)); yield return Do(Boat("里の舟1", "舟で湖心へ")); yield return Do(Walk(new[] { V(4, 13) }, 1, .5f)); yield return Do(Wait(() => tale.Asking, 60)); Check("鏡を鎮める案内が出る", ch.hud.PromptAt.HasValue, ""); Release(); p.View.yaw = 0; yield return 12; Snap("quell"); p.Controls.script.finishHeld = true; yield return 60; p.Controls.script.finishHeld = false; float c = tale.Calmed; yield return 20; Check("離すと少し戻る", tale.Calmed < c && c > .1f, $"{c:F2}→{tale.Calmed:F2}"); p.Controls.script.finishHeld = true; yield return Do(Wait(() => !tale.Asking, 8)); Check("鏡が鎮まる", !tale.Asking, $"{tale.Calmed:F2}"); Release();
    }
}
