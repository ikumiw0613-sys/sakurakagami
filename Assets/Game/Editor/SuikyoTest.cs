// 第二章の歩行テスト: 自動操作で道をたどり、かかった時間と、進めなくならないかを確かめる (-parts door,west,…)
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SuikyoTest
{
    [Serializable] class Way { public string name; public float w; public float[] p; } [Serializable] class Plan { public Way[] paths; public float[] stones, steady, tunnel; }
    static IEnumerator<int> run; static int wait, fails, last = -1; static float clock; static Plan plan; static PlayerController p; static Suikyo ch; static string why; static string walkName;
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    static void Check(string n, bool ok, string v) { if (!ok) fails++; Debug.Log($"SAKURA {(ok ? "OK  " : "FAIL")} {n}: {v}"); }
    static void Time_(string n, float s) => Debug.Log($"SAKURA TIME {n}: {s:F1}秒");
    public static void Run() { EditorSceneManager.OpenScene(SceneBuilder.SuikyoPath); plan = JsonUtility.FromJson<Plan>(File.ReadAllText("Assets/Game/Models/suikyo.json")); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; run = Steps(); wait = 0; fails = 0; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error && (st.Contains("Assets/Game") || m.Contains("Assets/Game"))) fails++; }; EditorApplication.update += Tick; EditorApplication.EnterPlaymode(); }
    static readonly Stack<IEnumerator<int>> stack = new Stack<IEnumerator<int>>(); static IEnumerator<int> next;
    static int Do(IEnumerator<int> e) { next = e; return 0; }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; Time.captureFramerate = 60; if (Time.frameCount == last) return; last = Time.frameCount; clock += 1 / 60f; if (--wait > 0) return;
        try
        {
            if (stack.Count == 0) stack.Push(run);
            while (stack.Count > 0) { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } wait = stack.Peek().Current; if (next != null) { stack.Push(next); next = null; continue; } return; }
        }
        catch (Exception e) { Debug.LogException(e); fails++; }
        EditorApplication.update -= Tick; Debug.Log($"SAKURA test finished, fails {fails}"); EditorApplication.Exit(fails == 0 ? 0 : 1);
    }
    static Vector3 P => p.transform.position;
    static Vector2 F(Vector3 v) => new Vector2(v.x, v.z);
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static Vector2[] Path(string n, bool back = false, int from = 0, int skip = 0) { var w = plan.paths.First(q => q.name == n).p; var L = Enumerable.Range(0, w.Length / 3).Select(i => V(w[i * 3], w[i * 3 + 2])).ToArray(); L = L.Where((_, i) => i % 3 == 0 || i == L.Length - 1).ToArray(); if (back) L = L.Reverse().ToArray(); return L.Skip(from).Take(L.Length - from - skip).ToArray(); }
    static bool walked;
    /// <summary>道をたどる。walked に、着いたか。pace 0 歩き 1 小走り 2 ダッシュ</summary>
    static IEnumerator<int> Walk(IEnumerable<Vector2> way, int pace = 2, float near = .7f, bool hop = false)
    {
        walked = false; why = ""; int before = ch.Rescues;
        foreach (var t in way)
        {
            float best = 1e9f; int still = 0;
            while (true)
            {
                var d = t - F(P); if (d.magnitude < near) break; if (ch.Rescues != before) { why = "引き上げられた"; p.Controls.script.move = Vector2.zero; yield break; }
                if (d.magnitude < best - .05f) { best = d.magnitude; still = 0; } else if (++still > 110) { why = $"{P} で止まった (次は {t})"; p.Controls.script.move = Vector2.zero; yield break; }
                p.View.yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; p.Controls.script.move = Vector2.up; p.Controls.script.dash = pace == 2; p.Controls.script.slow = pace == 0; if (hop && still > 25 && p.Motor.OnGround) p.Controls.script.jump = true; if (hop && p.Motor.OnGround && d.magnitude < 2.4f && d.magnitude > 1.5f) p.Controls.script.jump = true; yield return 1;
            }
        }
        p.Controls.script.move = Vector2.zero; walked = true;
    }
    static IEnumerator<int> Route(string n, IEnumerable<Vector2> way, int pace = 2, float near = .7f, bool hop = false) { float t = clock; int r = ch.Rescues; yield return Do(Walk(way, pace, near, hop)); Check(n, walked && ch.Rescues == r, $"{clock - t:F1}秒 {P} {why}"); if (walked) Time_(n, clock - t); }
    static IEnumerator<int> Press(Hook h, string n) { yield return 6; Check(n + "の案内", ch.Near == h, $"{(ch.Near ? ch.Near.name : "なし")} {P}"); p.Controls.script.finish = true; yield return 4; }
    static IEnumerator<int> Go(string n) { p.Controls.script.move = Vector2.zero; yield return 3; while (ch.Rescuing) yield return 1; ch.Visit(n); }
    static Hook H(string n) => ch.hooks.First(h => h.name == n);
    static void Put(Vector2 at, float y) { ch.Visit(ch.places.OrderBy(q => (F(q.at) - at).sqrMagnitude).First().name); p.Motor.Warp(new Vector3(at.x, y, at.y)); }
    static Vector2 At(string n) => F(ch.Find(n).at);

    static IEnumerator<int> Steps()
    {
        yield return 30; p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); ch = UnityEngine.Object.FindFirstObjectByType<Suikyo>(); p.Controls.scripted = true; yield return 30;
        Check("始まり", p.Motor.OnGround && Mathf.Abs(P.y - 9.2f) < .2f, $"{P}");
        foreach (var n in Arg("-parts", "door").Split(','))
        {
            Debug.Log("SAKURA --- " + n);
            yield return Do(n switch { "door" => Door(), "west" => West(), "battle" => Battle(), "marsh" => Marsh(), "hall" => Hall(), "under" => Under(), "side" => Side(), "flood" => Flood(), "fuzz" => Fuzz(), "cliff" => Cliff(), _ => throw new Exception(n) });
        }
    }
    static readonly Vector2 DoorS = V(-5.15f, -96.6f), DoorN = V(-4.3f, -91);
    static IEnumerator<int> Door()
    {
        var sh = UnityEngine.Object.FindFirstObjectByType<Shutter>(); var toRope = new[] { V(-6.2f, -104), V(-7.5f, -109) }.Concat(Path("under")).ToArray(); var back = Path("under", true).Concat(new[] { V(-6.2f, -104), DoorS }).ToArray();
        yield return Do(Route("始まりから板戸の前", new[] { V(-6, -110), V(-6, -104), DoorS })); yield return Do(Walk(new[] { DoorN })); Check("閉じた板戸は通れない", !walked && P.z < -94, $"{P}"); yield return Do(Walk(new[] { DoorS }, 1, .5f));
        // 鏡影なしで走っても間に合わない
        yield return Do(Route("板戸から縄(ダッシュ)", toRope)); yield return Do(Press(sh.pull, "縄")); float t = clock; bool shut = false; yield return 30; Check("縄で戸が上がる", sh.Passable, $"{sh.board.localPosition.y:F2}"); yield return Do(Walk(back.Append(DoorN))); shut = !walked && P.z < -94; Check("走っても間に合わない", shut, $"戻るのに {clock - t:F1}秒、開いているのは {sh.Window:F1}秒 {P}");
        // 鏡影を残して入れ替わる
        yield return Do(Walk(new[] { DoorS }, 1, .4f)); yield return 20; p.Controls.script.anchor = true; yield return 40; Check("戸の前に鏡影を残せる", p.Combat.Mirror.Count == 1, $"{p.Combat.Mirror.Count}");
        yield return Do(Walk(toRope)); Check("縄まで行っても鏡影が残る", walked && p.Combat.Mirror.Count == 1, $"{p.Combat.Mirror.Count} {why}"); yield return 60; yield return Do(Press(sh.pull, "縄")); yield return 24; p.Controls.script.flip = true; yield return 3; t = clock;
        for (int i = 0; i < 90 && (F(P) - DoorS).magnitude > 2; i++) yield return 1; Check("鏡転で戸の前へ", (F(P) - DoorS).magnitude < 2, $"{clock - t:F1}秒 {P}"); yield return Do(Walk(new[] { DoorN }, 1)); Check("戸をくぐれる", walked, $"鏡転から {clock - t:F1}秒 {P} {why}");
        yield return Do(Walk(new[] { V(-4.6f, -92.6f) }, 1, .4f)); yield return Do(Press(sh.unbar, "閂")); yield return 60; Check("閂を外すと開いたまま", sh.Passable && sh.Unbarred, ""); yield return Do(Walk(new[] { DoorS, DoorN }, 1)); Check("行き来できる", walked, why);
        yield return Do(Route("板戸から見晴らしの丘", new[] { V(-3.6f, -87), V(-3.3f, -79), At("hill") }));
        yield return Do(Walk(new[] { V(-3.6f, -40) })); Check("丘から湿地へ直接下りられない", !walked && P.y > 13, $"{P}"); yield return Do(Walk(new[] { V(-3.6f, -68), V(20, -50) })); Check("丘の東からも下りられない", !walked && P.y > 13, $"{P}");
    }
    static IEnumerator<int> West()
    {
        yield return Do(Go("hill")); yield return 30; yield return Do(Route("丘から河童の集落(通常の速さ)", Path("west").Append(V(-108, 6)).Append(V(-108, 16)).Append(At("village")), 1)); yield return Do(Go("hill")); yield return 30; yield return Do(Route("丘から河童の集落(ダッシュ)", Path("west").Append(V(-108, 6)).Append(V(-108, 16)).Append(At("village"))));
        yield return Do(Route("集落から丘(高い土手)", new[] { V(-108, 16), V(-108, 6), V(-108, -6), V(-106, -22) }.Concat(Path("bank", true)).Append(V(-18, -75)).Append(At("hill")))); yield return Do(Go("village")); yield return 30; yield return Do(Route("集落から棚田", Path("village", false, 1).Concat(Path("terrace")))); yield return Do(Route("棚田から集落", Path("terrace", true).Concat(Path("village", true, 0, 1)))); yield return Do(Route("集落から舟着き", Path("dock").Append(V(-73, 29)))); yield return Do(Route("舟着きから桟橋の手前", Path("dock", true).Append(V(-101, 31)).Concat(Path("home")).Append(V(-75, 60)))); yield return Do(Walk(new[] { V(-60, 69.5f) })); Check("桟橋が上がっているあいだは渡れない", !walked && P.x < -64, $"{P}");
        yield return Do(Go("village")); yield return 30; yield return Do(Route("集落から川底", Path("down"))); yield return Do(Route("川底から集落", Path("down", true).Append(At("village")))); yield return Do(Route("集落から取水口", Path("down", false, 0, 2).Concat(Path("intake")), 2, .9f));
    }
    static IEnumerator<int> Battle()
    {
        yield return Do(Go("bed")); yield return 30; yield return Do(Walk(Path("intake"), 1)); yield return 20; Check("取水口で仮の戦いが始まる", ch.pack.Fighting, $"{P}"); yield return 200; p.Combat.Health.TakeDamage(new Damage { amount = 999, point = P, direction = Vector3.forward, source = ch.gameObject }); yield return 330; Check("倒れると集落へ戻る", (F(P) - At("village")).magnitude < 3 && !p.Combat.Health.Dead, $"{P}"); yield return Do(Walk(Path("down", false, 0, 2).Concat(Path("intake")))); yield return 40; Check("もう一度始まる", ch.pack.Fighting, $"{P} {why}");
        for (int i = 0; i < 40 && !ch.pack.Done; i++) { ch.pack.members[0].TakeDamage(new Damage { amount = 60, point = P, direction = Vector3.forward, source = p.gameObject }); yield return 12; } yield return 60; Check("倒すと終わる", ch.pack.Done, $"残り {ch.pack.Left}"); yield return Do(Route("戦いのあと集落へ戻る", Path("intake", true).Concat(Path("down", true, 3)).Append(At("village")), 2, .9f));
    }
    static IEnumerator<int> Marsh()
    {
        yield return Do(Go("bed")); yield return 30; yield return Do(Route("川底から湿地の手前", Path("bed", false, 1).Append(At("marsh")), 1)); 
        var hop = new List<Vector2>(); for (int i = 0; i + 1 < plan.stones.Length; i += 2) hop.Add(V(plan.stones[i], plan.stones[i + 1])); for (int i = 0; i + 1 < plan.steady.Length; i += 2) hop.Add(V(plan.steady[i], plan.steady[i + 1])); hop = hop.OrderBy(v => Vector2.Dot(v, V(.83f, .56f))).ToList();
        yield return Do(Route("飛び石で湿地を渡る", hop.Append(V(77, -7)).Append(At("cloister")), 1, .55f, true));
        // 石の上に立ち止まると沈み、引き上げられる
        int r = ch.Rescues; yield return Do(Go("marsh")); yield return 40; yield return Do(Walk(hop.Take(3), 1, .3f, true)); yield return 420; Check("沈んでも、岸へ戻される", ch.Rescues == r + 1 && P.y > 1.2f && ch.water.Surface(P) - P.y < .4f, $"{ch.Rescues - r}回 {P}"); yield return 200; Check("石は浮き上がる", Physics.Raycast(new Vector3(hop[2].x, 5, hop[2].y), Vector3.down, out var h, 9, 1) && h.point.y > 1.7f, $"{h.point.y:F2}");
        yield return Do(Route("もう一度渡る", hop.Append(V(77, -7)), 1, .55f, true));
        // 沈まない足場から、来た道を戻る
        yield return Do(Route("湿地を戻る", hop.AsEnumerable().Reverse().Append(At("marsh")), 1, .55f, true)); yield return Do(Walk(new[] { V(40, -8), V(60, 4) })); Check("湖の底から東岸へは回れない", !walked, $"{P}");
    }
    static IEnumerator<int> Hall()
    {
        yield return Do(Go("cloister")); yield return 30; yield return Do(Walk(new[] { V(89, 5.8f), V(95, 5.8f) })); Check("梯子段はまだ上れない", !walked && P.y < 4, $"{P}");
        yield return Do(Route("回廊の下段から上段へ", new[] { V(89, .9f), V(95, .9f), V(109.7f, .9f), V(109.7f, 13.3f), V(104.5f, 13.35f), V(96.4f, 13.35f) })); yield return Do(Walk(new[] { V(88, 13.35f) })); Check("橋が下りるまで渡れない", !walked && P.x > 92, $"{P}"); yield return Do(Walk(new[] { V(95.6f, 13.3f) }, 1, .4f)); yield return Do(Press(H("てこ"), "てこ")); yield return 130;
        yield return Do(Route("上段から見通し台", new[] { V(95.5f, 14.4f), V(92.4f, 13.6f), V(88, 13.35f), V(84.5f, 13.5f), V(78, 12) })); yield return Do(Route("見通し台から梯子段で入り口へ", new[] { V(84.5f, 13.5f), V(88, 13.35f), V(93, 13.5f), V(94.6f, 11), V(94.8f, 6), V(92.6f, 5.85f), V(88.5f, 5.85f), At("cloister") }));
        yield return Do(Route("梯子段を上る", new[] { V(88.3f, 5.85f), V(94, 5.85f), V(94.8f, 11), V(92.6f, 13.4f), V(87, 13.35f), V(78, 12) })); yield return Do(Route("見通し台から湖心の社", Path("shore").Concat(Path("causeway")).Append(At("shrine")))); yield return Do(Route("湖心から見通し台へ戻る", Path("causeway", true).Concat(Path("shore", true))));
        int r = ch.Rescues; yield return Do(Walk(Path("shore").Concat(new[] { V(58, 17), V(50, 9), V(36, 4.5f), V(34, 14) }))); yield return 90; Check("渇水の湖に落ちても戻される", ch.Rescues > r && ch.water.Surface(P) - P.y < .4f, $"{ch.Rescues - r}回 {P}");
        yield return Do(Go("cloister")); yield return 30; r = ch.Rescues; p.Motor.Warp(new Vector3(100, 2, 8)); yield return 120; Check("回廊の水に落ちても戻される", ch.Rescues == r + 1, $"{ch.Rescues - r}回 {P}");
    }
    static IEnumerable<Vector2> Deep => Enumerable.Range(0, plan.tunnel.Length / 3).Select(i => V(plan.tunnel[i * 3], plan.tunnel[i * 3 + 2]));
    static IEnumerator<int> Under()
    {
        int r = ch.Rescues; yield return Do(Go("shrine")); yield return 30; yield return Do(Route("湖心から地下水路を抜けて大水門前", Deep.Append(At("gate")))); yield return Do(Route("地下水路を戻る", Deep.Reverse().Append(At("shrine")))); Check("地下で引き上げられない", ch.Rescues == r, $"{ch.Rescues - r}");
        yield return Do(Go("gate")); yield return 30; yield return Do(Walk(new[] { V(-25, 90) })); Check("大水門は通れない", !walked && P.z < 84, $"{P}"); yield return Do(Route("大水門前から桟橋", Path("pier", true).Append(V(-62.7f, 67.8f)))); yield return Do(Press(H("桟橋の縄"), "桟橋の縄")); yield return 140; yield return Do(Route("桟橋を渡って集落へ", new[] { V(-66, 65.6f), V(-74, 60.5f) }.Concat(Path("home", true)).Append(At("village")))); yield return Do(Route("集落から大水門前へ", new[] { V(-101, 31) }.Concat(Path("home")).Append(V(-74, 60.5f)).Append(V(-58, 70.8f)).Concat(Path("pier")).Append(At("gate"))));
        yield return Do(Route("大水門前から大蛇の淵", Path("gate", false, 3))); yield return Do(Route("淵の岸から堰を渡って向こう岸", new[] { V(68, 84), V(70.3f, 80.8f), V(77.5f, 74.5f), V(84, 71), V(92, 70) })); yield return Do(Walk(new[] { V(105, 62) })); Check("淵の向こう岸から廃村へは登れない", !walked && P.y < 12, $"{P}"); r = ch.Rescues; yield return Do(Go("pool")); yield return 30; p.Motor.Warp(new Vector3(88, 8, 91)); yield return 120; Check("淵に落ちても戻される", ch.Rescues > r && P.y > 7, $"{ch.Rescues - r}回 {P}");
    }
    static IEnumerator<int> Side()
    {
        yield return Do(Go("marsh")); yield return 30; yield return Do(Route("湿地の手前から竹林の獣道", Path("reed", false, 1))); yield return Do(Route("竹林の獣道から戸の前", Path("grove", true, 1).TakeWhile(v => v.y < -14))); var s = UnityEngine.Object.FindObjectsByType<Swing>(FindObjectsSortMode.None).First(q => q.name == "竹の戸"); yield return Do(Walk(new[] { V(94.4f, -13.6f) }, 1, .4f)); yield return Do(Press(H("竹の戸の閂"), "竹の戸")); yield return 80; yield return Do(Route("戸を開けて回廊の入り口へ", new[] { V(90, -9), V(84, -3), At("cloister") })); yield return Do(Route("回廊から竹林へ戻る", Path("grove").TakeWhile(v => v.y > -45).Append(At("grove"))));
        yield return Do(Go("cloister")); yield return 30; p.Motor.Warp(new Vector3(78, 6.3f, 12)); yield return 20; yield return Do(Route("見通し台から廃村", Path("ruin"))); yield return Do(Walk(new[] { V(104, 72) })); Check("廃村から淵へは下りられない", !walked && P.y > 12, $"{P}"); yield return Do(Route("廃村から見通し台", new[] { V(107, 44), V(111, 49) }.Concat(Path("ruin", true).Where(v => v.y < 45)).Append(V(79, 12))));
    }
    static IEnumerator<int> Flood()
    {
        // 水が来る前に、沈む場所へ鏡影を置いておく
        yield return Do(Go("bed")); yield return 40; p.Controls.script.anchor = true; yield return 30; Check("川底に鏡影", p.Combat.Mirror.Count == 1, ""); yield return Do(Go("pool")); yield return 30; yield return Do(Walk(new[] { V(68, 84), V(70.8f, 80.4f) }, 1, .4f)); yield return Do(Press(ch.sluice, "堰")); float t = clock; for (int i = 0; i < 1500 && !ch.water.Flooded; i++) yield return 1; Check("通水が済む", ch.water.Flooded && Mathf.Abs(ch.water.Lake - 2.2f) < .01f, $"{clock - t:F1}秒 湖 {ch.water.Lake:F2}"); yield return 60; Check("沈んだ鏡影は消える", p.Combat.Mirror.Count == 0, $"{p.Combat.Mirror.Count}"); Check("水車が回る", ch.water.Turning > .99f, $"{ch.water.Turning:F2}");
        yield return Do(Walk(new[] { V(68, 84), V(69, 91) }, 1, .5f)); yield return Do(Press(ch.calm, "鏡鎮め")); yield return 20; Check("鏡鎮めのあとも水位はそのまま", ch.Calmed && ch.water.Flooded, "");
        yield return Do(Route("通水後: 淵から大水門前", Path("gate", true, 0, 3))); var deck = UnityEngine.Object.FindObjectsByType<Swing>(FindObjectsSortMode.None).First(q => q.name == "下ろす桟橋"); yield return Do(Walk(Path("pier", true).Append(V(-62.7f, 67.8f)))); yield return Do(Press(H("桟橋の縄"), "桟橋の縄")); yield return 140; yield return Do(Route("通水後: 大水門前から集落", new[] { V(-66, 65.6f), V(-74, 60.5f) }.Concat(Path("home", true)).Append(At("village"))));
        int r = ch.Rescues; yield return Do(Walk(Path("down"))); yield return 90; Check("沈んだ川底へは行けず、戻される", ch.Rescues > r && P.y > 1.5f, $"{ch.Rescues - r}回 {P}");
        yield return Do(Go("village")); yield return 30; yield return Do(Walk(Path("dock").Append(V(-73, 29)), 1, .6f)); yield return Do(Press(H("里の舟1"), "里の舟")); t = clock; for (int i = 0; i < 2400 && ch.ferries.Any(f => f.Busy); i++) yield return 1; yield return 20; Time_("里の舟で湖心へ", clock - t); Check("舟で湖心へ着く", (F(P) - At("shrine")).magnitude < 8 && P.y > 2.5f && !p.Controls.Rooted, $"{P}"); yield return Do(Route("湖心の舟着きから東の舟", new[] { V(4, 11), V(8, 9.5f), V(12, 10.5f), V(13, 13) }, 1, .6f)); yield return Do(Press(H("東岸の舟1"), "東岸の舟")); t = clock; for (int i = 0; i < 2400 && ch.ferries.Any(f => f.Busy); i++) yield return 1; yield return 20; Time_("東岸の舟", clock - t); Check("舟で東岸へ着く", P.x > 66 && P.y > 2.2f, $"{P}"); yield return Do(Route("東岸から見通し台", Path("shore", true, 2).Append(V(79, 12))));
        yield return Do(Walk(Path("shore", false, 0, 3).Append(V(69.6f, 21.5f)), 1, .6f)); yield return Do(Press(H("東岸の舟2"), "東岸から呼ぶ舟")); for (int i = 0; i < 2400 && ch.ferries.Any(f => f.Busy); i++) yield return 1; yield return 20; yield return Do(Route("通水後の地下水路", new[] { V(8, 10) }.Concat(Deep).Append(At("gate"))));
        // 浮き板で湿地を渡る
        yield return Do(Go("cloister")); yield return 30; var st = Enumerable.Range(0, plan.steady.Length / 2).Select(i => V(plan.steady[i * 2], plan.steady[i * 2 + 1])).Reverse(); yield return Do(Route("通水後: 浮き板で湿地を戻る", new[] { V(79, -5), V(74.6f, -9.2f) }.Concat(st).Append(V(19.7f, -33)).Append(At("marsh")), 1, .6f)); yield return Do(Route("通水後: 浮き板で東へ", st.Reverse().Prepend(V(19.7f, -33)).Append(V(74.6f, -9.2f)).Append(At("cloister")), 1, .6f)); 
        yield return Do(Go("village")); yield return 30; yield return Do(Route("通水後: 集落から丘(高い土手)", new[] { V(-108, 16), V(-108, 6), V(-108, -6), V(-106, -22) }.Concat(Path("bank", true)).Append(V(-18, -75)).Append(At("hill")))); yield return 20; Check("丘で見届けて終わる", ch.Finished, "");
    }
    // 崖の下で跳び続けても、登れてしまわないか
    static IEnumerator<int> Cliff()
    {
        foreach (var (name, from, yaw) in new[] { ("pool", V(66.3f, 97), 0f), ("pool", V(70, 98), 20f), ("pool", V(62, 96), -40f), ("gate", V(-10, 77), 0f), ("gate", V(-40, 77), 0f), ("hill", V(-3.6f, -68), 120f), ("terrace", V(-113, 65), 0f), ("ruin", V(111, 58), 90f), ("grove", V(100, -47), 150f) })
        {
            yield return Do(Go(name)); yield return 20; p.Motor.Warp(new Vector3(from.x, ch.Find(name).at.y + 1.5f, from.y)); yield return 60; float y0 = P.y, top = y0; int before = ch.Rescues;
            for (int i = 0; i < 40; i++) { p.View.yaw = yaw + Mathf.Sin(i * .8f) * 50; p.Controls.script.move = Vector2.up; p.Controls.script.dash = i % 8 < 4; p.Controls.script.jump = true; yield return 12; top = Mathf.Max(top, P.y); }
            p.Controls.script.move = Vector2.zero; yield return 60; Physics.Raycast(P + Vector3.up * .5f, Vector3.down, out var hit, 30, ~(1 << 9)); Check($"{name} {from} の崖は登れない", P.y - y0 < (name == "terrace" ? 6 : 3.2f), $"{y0:F1} → 最高 {top:F1} 今 {P} 下は {(hit.collider ? hit.collider.name : "なし")} {hit.distance:F1}m 戻された {ch.Rescues - before}");
        }
    }
    // でたらめに歩き回り、どこにいても、抜け出せるか戻されるか
    static IEnumerator<int> Fuzz()
    {
        var rnd = new System.Random(int.Parse(Arg("-seed", "1"))); int stuck = 0, below = 0, n = int.Parse(Arg("-count", "24")); if (Arg("-wet", "0") == "1") ch.water.Set(true); foreach (var s in UnityEngine.Object.FindObjectsByType<Swing>(FindObjectsSortMode.None)) if (rnd.Next(2) == 0) s.Go();
        for (int k = 0; k < n; k++)
        {
            ch.Visit(ch.places[(k + rnd.Next(3)) % ch.places.Length].name); yield return 20; ch.pack.Settle(); float yaw = rnd.Next(360);
            for (int i = 0; i < 9; i++) { p.View.yaw = yaw += rnd.Next(-70, 70); p.Controls.script.move = Vector2.up; p.Controls.script.dash = true; for (int j = 0; j < 4; j++) { if (rnd.Next(4) == 0) p.Controls.script.jump = true; yield return 13; } }
            p.Controls.script.move = Vector2.zero; yield return 80; bool free = false; var from = P; float far = 0; int before = ch.Rescues; for (int a = 0; a < 8 && !free; a++) { p.View.yaw = a * 135; p.Controls.script.move = Vector2.up; yield return 45; far = Mathf.Max(far, (F(P) - F(from)).magnitude); free = far > 1.6f || ch.Rescues > before; } p.Controls.script.move = Vector2.zero; if (!free) { stuck++; Debug.Log($"SAKURA 動けない {from} (最大 {far:F2}m)"); }
            bool under = P.y < -7.2f || P.y > -5 && !Physics.Raycast(P + Vector3.up * .5f, Vector3.down, 6, ~(1 << 9)); if (under) { below++; Debug.Log($"SAKURA 地面の下 {P}"); } yield return 40;
        }
        Check("でたらめに歩いても閉じ込められない", stuck == 0 && below == 0, $"{n}回 動けない {stuck} 地面の下 {below}");
    }
}
