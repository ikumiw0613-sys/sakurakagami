// 第三章の自動テスト: bash Tools/unity.sh HyakkiTest.Run -parts tale,walk,save,retry,stairs,fight,miss,link,views [-snap]
//   tale … 03-01〜03-31 を初めから通す(tale_Cliff なら、その幕だけ)  walk … すべての道と橋を歩く  save … 途中の保存と再開
//   relay … 第三章の保存を残して、第二章を「初めから」最後まで遊び、保存した幕へ移る(長い)
//   opening … 祭りまでの日数、台本とシーンの一致、初戦後に刀を見る一拍(読む・飛ばす・保存から)  meeting … 情報屋から太鼓の家の手前までの、会話の間(読む・カットだけ飛ばす)
//   eve … 前夜からの再開で、ふだんの保存のうち第三章の進み具合だけが戻ること。読めない前夜の保存では、何も変わらないこと
//   fest …祭りの寄り道の順番、もらった物、池と百段の鏡影、章の終わりの保存
//   retry … 倒れたときのやり直し  stairs … 石段へ、歩いて・鏡影を失って・鏡転で戻る  fight … 勝てない立ち合いを、受け続け・避け続け・触れない の3通り  miss … 橇と太鼓のしくじり  link … 第二章の終わりからの移動  views … 各地の眺めを撮る
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
using Map = HyakkiMap; using Maku = HyakkiStory.Maku;
public static partial class HyakkiTest
{
    static readonly Stack<IEnumerator<int>> stack = new Stack<IEnumerator<int>>(); static IEnumerator<int> next; static int wait, fails, last = -1, shots, spoken; static float clock; static PlayerController p; static Hyakki ch; static HyakkiStory o; static string why = "", snapped; static bool walked, pump, caught; static readonly HashSet<string> heard = new HashSet<string>();
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    static bool Snaps => Environment.GetCommandLineArgs().Contains("-snap");
    static void Check(string n, bool ok, string v = "") { if (!ok) fails++; Debug.Log($"SAKURA {(ok ? "OK  " : "FAIL")} {n}: {v}{(ok || !p ? "" : $" ／位置 {P} 幕 {(o ? o.Now + " " + o.Beat + " 目的 " + o.Goal + " 会話 " + o.story.Scene + o.story.Index : "")} 近く {(ch && ch.Near ? ch.Near.name : "なし")} 引き上げ {(ch ? ch.Rescues : 0)}")}"); }
    static Vector3 P => p.transform.position; static Vector2 F(Vector3 v) => new Vector2(v.x, v.z); static float Off(Vector3 a) => (F(a) - F(P)).magnitude; static int Do(IEnumerator<int> e) { next = e; return 0; } static bool Busy => o && (o.Filming || o.story.Talking);

    public static void Run()
    {
        SceneBuilder.WakeModels(); string first = Arg("-parts", "tale").Split(',')[0]; EditorSceneManager.OpenScene(first is "link" or "relay" ? SceneBuilder.SuikyoPath : SceneBuilder.HyakkiPath); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; HyakkiStory.Silent = first is "walk" or "views" or "pass"; HyakkiStory.StartAt = null; HyakkiStory.Onward = HyakkiStory.Linked = false;
        stack.Push(Steps()); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception && !st.Contains("UnityEditor.Search.") || t == LogType.Error && (st.Contains("Assets/Game") || m.Contains("Assets/Game"))) fails++; }; EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return; Time.captureFramerate = 60; if (Time.frameCount == last) return; last = Time.frameCount; clock += 1 / 60f; if (pump && o) Pump(); if (o) watch?.Invoke(); if (--wait > 0) return;
        try { while (stack.Count > 0) { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } wait = stack.Peek().Current; if (next != null) { stack.Push(next); next = null; continue; } return; } } catch (Exception e) { Debug.LogException(e); fails++; }
        EditorApplication.update -= Tick; Bind(); Debug.Log($"SAKURA test finished, fails {fails} 台詞 {spoken} 撮影 {shots}"); EditorApplication.Exit(fails == 0 ? 0 : 1);
    }
    static void Pump()
    {
        if (p.Anim.State == "StepBack") caught = true; var s = o.story; if (s.Talking) { string key = s.Scene + s.Index; if (heard.Add(key)) spoken++; if (s.LineTime > .7f && snapped != key) { snapped = key; Present(); if (s.Index % 3 == 0 || s.script.lines.Any(l => l.scene == s.Scene && l.view.StartsWith("@手") || l.scene == s.Scene && l.view == "@名札")) Snap(s.Scene + "_" + (s.Index + 1)); } if (s.LineTime > .8f && Time.frameCount % 8 == 0) s.Press = true; }
        else if (o.Filming && ch.hud.Fade < .5f) { film += 1 / 60f; if (film > .7f) { film = 0; Snap("film"); } } else film = .4f;
    }
    static float film;
    static void Snap(string n, Vector3? from = null, Vector3? to = null, float fov = 0)
    {
        if (!Snaps) return; var cam = p.View.cam; var t0 = cam.transform; var (q, r, v) = (t0.position, t0.rotation, cam.fieldOfView); if (from.HasValue) { t0.SetPositionAndRotation(from.Value, Quaternion.LookRotation(to.Value - from.Value)); if (fov > 0) cam.fieldOfView = fov; }
        const int w = 800, h = 450; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = cam.targetTexture; cam.targetTexture = rt; SakuraWorld.I.Push(); foreach (var sc in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None)) sc.Draw(cam); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes($"Shots/h_{(from.HasValue ? "view" : o.Now.ToString())}_{shots++:000}_{n}.jpg", t.EncodeToJPG(86)); Sheet(rt); cam.targetTexture = old; RenderTexture.active = null; rt.Release(); UnityEngine.Object.Destroy(t); if (from.HasValue) { t0.SetPositionAndRotation(q, r); cam.fieldOfView = v; }
    }

    static IEnumerator<int> Steps()
    {
        var parts = Arg("-parts", "tale").Split(','); yield return 30;
        for (int i = 0; i < parts.Length; i++)
        {
            Debug.Log("SAKURA --- " + parts[i]); pump = false; o = null; HyakkiStory.Silent = parts[i] is "walk" or "views" or "pass"; if (i > 0) { if (GameProgress.I) GameProgress.I.State.ClearFlags("ch3.act."); p = null; SceneManager.LoadScene(parts[i] is "link" or "relay" ? "Suikyo" : "Hyakki"); yield return 30; }
            if (parts[i] == "relay") { yield return Do(Relay()); continue; }
            if (parts[i] == "link") { yield return Do(Link()); continue; }
            Find(); yield return 20; yield return Do(parts[i] switch { "walk" => Roads(), "views" => Views(), "pass" => PassLook(), "save" => Save(), "retry" => Retry(), "stairs" => Return(), "fight" => Fight(), "miss" => Miss(), "each" => Each(), "ledger" => Ledger(), "record" => Record(), "camp" => Camps3(), "crowd" => Crowd(), "bank" => Bank(),"hurry" => Hurry(), "corner" => Corner(), "words" => Words(), "siege" => Siege9(), "king" => King9(), "fest" => Fest12(), "opening" => Opening(), "meeting" => Meeting(), "eve" => Eve3(), var t when t.StartsWith("tale") => Tale(t.Substring(4).TrimStart('_')), _ => throw new Exception(parts[i]) });
        }
    }
    static void Find() { p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); ch = UnityEngine.Object.FindFirstObjectByType<Hyakki>(); o = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); p.Controls.scripted = true; }

    // ---- 手の動き ----
    static void Release() { p.Controls.script.move = Vector2.zero; p.Controls.script.dash = p.Controls.script.slow = p.Controls.script.guardHeld = p.Controls.script.finishHeld = false; }
    static void Push(Vector3 way, bool dash) { way.y = 0; var w = Quaternion.Euler(0, -p.View.Heading, 0) * way.normalized; p.Controls.script.move = new Vector2(w.x, w.z); p.Controls.script.dash = dash; }
    /// <summary>点をたどる。会話や演出のあいだは待つ</summary>
    static IEnumerator<int> Walk(IEnumerable<Vector3> way, float near = 1.1f, Func<bool> until = null, bool dash = true)
    {
        walked = false; why = ""; int r = ch.Rescues;
        foreach (var t in way) { float best = 1e9f; int still = 0; while (true) { if (until != null && until()) { Release(); walked = true; yield break; } if (Busy) { Release(); still = 0; yield return 1; continue; } float d = Off(t); if (d < near) break; if (ch.Rescues != r) { why = "引き上げられた"; Release(); yield break; } if (d < best - .05f) { best = d; still = 0; } else if (++still > 120) { why = $"{P} で止まった(次は {t})"; Release(); yield break; } if (o == null || !o.Filming) p.View.yaw = Mathf.Atan2(t.x - P.x, t.z - P.z) * Mathf.Rad2Deg; Push(t - P, dash); yield return 1; } }
        Release(); walked = true;
    }
    static IEnumerator<int> Until(Func<bool> on, float most) { for (float t = clock; !on() && clock - t < most;) yield return 1; }
    static Hook H(string n) => ch.hooks.First(h => h.name == n);
    static IEnumerator<int> Use(string n, float most = 20)
    {
        yield return Do(Until(() => !Busy && H(n).Ready(), most)); Check(n + " を使えるようになる", H(n).Ready()); yield return Do(Walk(new[] { H(n).transform.position }, 1.3f)); yield return 4; bool near = ch.Near == H(n); Check(n + " の案内が出る", near, why); for (int i = 0; i < 60 && H(n).Ready(); i++) { p.Controls.script.finish = i % 8 == 0; yield return 1; } p.Controls.script.finish = false; Check(n + " を使える", !H(n).Ready() || o.Beat != "");
    }
    static IEnumerable<Vector3> Road(string n, bool back = false) => back ? SceneBuilder.RoadLine(n).Reverse() : SceneBuilder.RoadLine(n);
    static IEnumerable<Vector3> From(IEnumerable<Vector3> way) { var l = way.ToList(); int k = Enumerable.Range(0, l.Count).OrderBy(i => Off(l[i])).First(); return l.Skip(k + 1); }

    // ---- 幕ごとの遊び方 ----
    static IEnumerator<int> Play(Maku a) => a switch { Maku.Stairs => Stairs(), Maku.Tea => Tea(), Maku.Avenue => Avenue(), Maku.Letters => Letters(), Maku.Cliff => Cliff(), Maku.Slide => Slide(), Maku.Brawl => Brawl(), Maku.Broker => Broker(), Maku.Gate => Gate(), Maku.Drum => Drum(), _ => Drive(a) };
    static IEnumerator<int> Stairs() { yield return Do(Fetch()); yield return Do(Flip()); }
    static IEnumerator<int> Flip() { for (int i = 0; i < 60 && P.y < 60; i++) { p.Controls.script.flip = i % 20 == 0; yield return 1; } Check("鏡転で石段の上へ", P.y > 60); }
    /// <summary>石段の上に鏡影を残し、下で手拭いを取るまで</summary>
    static IEnumerator<int> Fetch()
    {
        yield return Do(Walk(new[] { Map.StairFoot, Map.StairTop, Map.Top })); Check("石段を上りきる", walked && P.y > Map.Top.y - 2, why); yield return Do(Until(() => o.Goal == "anchor" && !Busy, 60)); p.Controls.script.anchor = true; yield return 10; yield return Do(Until(() => o.Goal == "towel" && !Busy, 30)); Check("石段の上に鏡影を残せる", p.Combat.Mirror.Count == 1, p.Combat.Mirror.Count.ToString());
        yield return Do(Walk(new[] { Map.StairTop, Map.StairFoot })); yield return Do(Use("手拭い")); yield return Do(Until(() => o.Goal == "return" && !Busy, 60)); Check("下りても鏡影が残る", p.Combat.Mirror.Count == 1, p.Combat.Mirror.Count.ToString());
    }
    static IEnumerator<int> Tea() { yield return Do(Walk(Road("峠道").Take(4).Skip(1), 1.1f)); yield return Do(Use("枝の鯉")); yield return Do(Until(() => o.Goal == "rokuro" && !Busy, 60)); yield return Do(Walk(Road("峠道").Skip(4))); yield return Do(Use("六郎")); yield return Do(Until(() => o.Goal == "skewer" && !Busy, 150)); yield return Do(Use("六郎")); }
    static IEnumerator<int> Avenue() { yield return Do(Walk(From(Road("並木")), 1.5f, () => o.Beat != "")); Check("獣のところへ着く", o.Beat != "", why); yield return Do(Until(() => o.Beat == "立ち合い" && !Busy, 120)); Check("立ち合いが始まる", o.Beat == "立ち合い"); yield return Do(Until(() => o.Beat is "届いた" or "しのいだ", 60)); Check("立ち合いが、倒れずに終わる", !p.Combat.Health.Dead && o.Retries == 0, $"{o.Beat} 体力 {p.Combat.Health.Current}"); }
    static IEnumerator<int> Letters() { yield return Do(Use("獣")); yield return 20; yield return Do(Walk(Road("並木", true).SkipWhile(v => v.y < 50), 1.4f)); yield return Do(Use("六郎")); }
    static IEnumerator<int> Cliff()
    {
        yield return Do(Walk(Road("崩れ道").Skip(1))); Check("崖の上に着く", walked, why); yield return Do(Until(() => o.Goal == "cliff" && !Busy, 60)); p.Controls.script.anchor = true; yield return 20; yield return Do(Walk(Road("崩れ道", true).Skip(1).Take(2).Concat(Road("足場への道").Skip(1)))); Check("足場へ下りる", walked, why); yield return Do(Until(() => H("千鳥").Ready(), 40)); yield return Do(Use("千鳥"));
        yield return 20; if (Snaps) Snap("掴んだ"); for (int i = 0; i < 60 && P.y < 58; i++) { p.Controls.script.flip = i % 20 == 0; yield return 1; } Check("鏡転で、千鳥ごと崖の上へ", P.y > 58);
    }
    static IEnumerator<int> Slide(bool miss = false)
    {
        yield return Do(Walk(new[] { Map.SledTop + new Vector3(1, 0, -1) }, 1.5f)); if (o.Beat != "滑走") yield return Do(Use("橇の板")); yield return Do(Until(() => o.sled.Now == SledRun.Step.Ride, 40)); int k = 0;
        while (o.sled.Now is SledRun.Step.Ride or SledRun.Step.Cut) { p.Controls.script.move = new Vector2(miss ? 1 : -1, 0); p.Controls.script.finish = !miss && o.sled.Near && k % 6 == 0; if (k++ % 45 == 20) Snap("sled"); yield return 1; }
        Release(); Check(miss ? "寄せなければ、斬れない" : "太鼓の台を斬れる", o.sled.Won != miss, $"左右 {o.sled.Side:F1}");
    }
    static IEnumerator<int> Brawl()
    {
        yield return Do(Until(() => o.band.Fighting, 20)); Check("百鬼衆と戦いになる", o.band.Fighting); float t = clock; int k = 0;
        while (!o.band.Done && clock - t < 120) { var foe = o.band.members.Where(m => m.isActiveAndEnabled && !m.Health0()).OrderBy(m => Off(m.transform.position)).FirstOrDefault(); if (foe) { float d = Off(foe.transform.position); if (d > 1.7f) Push(foe.transform.position - P, false); else { Push((foe.transform.position - P) * .2f, false); if (++k % 14 == 0) p.Controls.script.attack = true; } p.Controls.script.guardHeld = false; } if (Snaps && (int)((clock - t) * 60) % 150 == 60) Snap("fight"); yield return 1; }
        Release(); Check("三人とも退ける", o.band.Done, $"{clock - t:F1}秒 残り {o.band.Left}");
    }
    static bool Health0(this Koyo k) => !k.Lockable;
    static IEnumerator<int> Broker()
    {
        for (int i = 0; i < 3; i++) yield return Do(Use("荷", 60)); yield return Do(Until(() => o.Goal == "hand" && !Busy, 60)); Check("手を握り返せる", o.Goal == "hand"); for (int i = 0; i < 240 && o.Goal == "hand" && !Busy; i++) { p.Controls.script.finishHeld = true; yield return 1; } Release();
    }
    static IEnumerator<int> Gate() { yield return Do(Walk(From(Road("里への道")), 1.2f, () => o.Beat == "門")); Check("門の前に着く", o.Beat == "門", why); yield return Do(Use("楔", 60)); }
    static IEnumerator<int> Drum() => Drum(false);
    static IEnumerator<int> Drum(bool miss)
    {
        if (o.Beat == "") { yield return Do(Walk(From(Road("里の大通り")))); yield return Do(Use("桶")); } float t = clock; int hits = 0;
        while (o.Now == Maku.Drum && o.Beat is "桶" or "" && clock - t < 200) { var d = o.drum; if (d.Now == DrumBeat.Step.Play) { if (Snaps && hits % 3 == 1) Snap("drum"); if (!miss && d.Left < .02f) { d.Press = DrumBeat.Right[d.Next] ? 1 : -1; hits++; yield return 3; } else if (miss && d.Left < .02f) { d.Press = DrumBeat.Right[d.Next] ? -1 : 1; hits++; yield return 6; } } yield return 1; }
        Check(miss ? "しくじっても、実演で先へ進む" : "拍を打てる", o.Beat == (miss ? "実演" : "合奏") || !miss && o.Beat == "右手", $"{o.Beat} {hits}打");
    }

    /// <summary>次に来る幕。前の段階の終わり(Camp・Edge)は、いまは通らない</summary>
    static Maku After(Maku a) => Resumed(a + 1);
    /// <summary>その幕の保存を読み直したとき、始まる幕</summary>
    static Maku Resumed(Maku a) => a switch { Maku.Camp => Maku.Rematch, Maku.Edge => Maku.Home, _ => a };
    static IEnumerator<int> Tale(string act)
    {
        pump = true; shots = 0; heard.Clear(); var from = act == "" ? Maku.Stairs : (Maku)Enum.Parse(typeof(Maku), act); int more = act == "" ? 99 : int.Parse(Arg("-through", "1")); if (act != "") { o.Jump(act); yield return 5; }
        for (var a = from; a < Maku.End && more-- > 0; a = After(a)) { float t = clock; Check($"{a} が始まる", o.Now == a); int r = o.Retries; yield return Do(Play(a)); Release(); yield return Do(Until(() => o.Now != a, a < Maku.Free ? 150 : 1)); Check($"{a} が終わる", o.Now == After(a) && o.Retries <= r + (a < Maku.Free ? 0 : 1), $"{clock - t:F1}秒{(a < Maku.Free ? "" : $" 最低体力 {lowest:F0} 倒れた {o.Retries - r}")}"); if (o.Now != After(a)) yield break; yield return 2; }
        if (act == "") { var lines = o.story.script.lines; var missing = lines.Select(l => l.scene).Distinct().Where(s => !lines.Where(l => l.scene == s).Select((l, i) => s + i).All(heard.Contains)).ToArray(); Debug.Log("SAKURA 会話としては出なかった場面(下りながらの掛け合いなど、歩きながら出る字幕を含む): " + string.Join(",", missing)); }
        if (o.Now is Maku.Camp or Maku.Edge or Maku.End) { bool end = o.Now == Maku.End; yield return Do(Until(() => !o.Busy && o.Goal == "free", 60)); yield return 30; Check("終わったあとも歩ける", !p.Controls.Muted && !o.Busy); Snap("free"); int g = o.Greetings; var post = o.posts[0]; if (end) { yield return Do(Walk(new[] { Map.UpTop, Map.UpB, Map.UpA, Map.UpFoot }, 1.6f)); Check("終わったあと、百段を下りて戻れる", walked, why); yield return Do(Go(post.at + (Map.Plaza - post.at).normalized * 4)); }   /* 上の宮から里までは遠いので、石段の下からは移して確かめる */ yield return Do(Walk(new[] { post.at }, 1.6f)); yield return 4; for (int i = 0; i < 20; i++) { p.Controls.script.finish = i == 4; yield return 1; } Check("里の者に話しかけられる", o.Greetings == g + 1, why); Snap("villager"); yield return 60; }
    }

    // ---- 立ち合い・やり直し・保存・つながり ----
    static IEnumerator<int> Fight()
    {
        pump = true;
        foreach (var how in new[] { "触れない", "受け続ける", "避け続ける", "攻め続ける" })
        {
            o.Jump("Avenue"); yield return 10; yield return Do(Walk(From(Road("並木")), 1.5f, () => o.Beat != "")); yield return Do(Until(() => o.Beat == "立ち合い" && !Busy, 120)); float t = clock, low = 100; int k = 0; bool shot = false;
            while (o.Beat == "立ち合い" && clock - t < 60) { k++; low = Mathf.Min(low, p.Combat.Health.Current); var away = P - o.white.transform.position; if (how == "受け続ける") p.Controls.script.guardHeld = true; if (how == "避け続ける") { Push(away + Vector3.Cross(Vector3.up, away) * .6f, true); p.Controls.script.step = k % 40 == 0; } if (how == "攻め続ける") { Push(-away, false); p.Controls.script.attack = k % 14 == 0; } if (!shot && o.executioner.Swings > 0) { shot = true; Snap("duel"); } yield return 1; }
            Release(); Check($"立ち合い({how})が、敗北扱いにならず終わる", o.Beat != "立ち合い" && !p.Combat.Health.Dead && o.Retries == 0 && low >= 29, $"{clock - t:F1}秒 {o.Beat} 振り {o.executioner.Swings} 最低体力 {low}"); yield return Do(Until(() => o.Now == Maku.Letters, 150)); Check("次の幕へ進む", o.Now == Maku.Letters);
        }
    }
    static void Fell() => p.Combat.Health.TakeDamage(new Damage { amount = 999, point = P, direction = Vector3.forward, source = ch.gameObject });
    /// <summary>石段の上へ戻る三通り。受け止める演出は、鏡転で戻ったときだけ</summary>
    static IEnumerator<int> Return()
    {
        pump = true; int teas = 0; o.Began += a => { if (a == Maku.Tea) teas++; }; Listen();
        foreach (var how in new[] { "歩いて", "鏡影を失って歩いて", "倒れてやり直し、鏡転で" })
        {
            bool flip = how.EndsWith("鏡転で"); foreach (var s in new[] { "c3_back", "c3_afoot", "c3_fish" }) { o.story.Forget(s); heard.RemoveWhere(k => k.StartsWith(s)); } order.Clear();   // 会話は一度きりなので、道ごとに忘れさせる
            o.Jump("Stairs"); yield return 10; teas = 0; yield return Do(Fetch());
            if (how.StartsWith("鏡影"))
            {
                p.Combat.Mirror.Clear(false); yield return 2; for (int i = 0; i < 60; i++) { p.Controls.script.flip = i % 20 == 0; yield return 1; } Check("鏡影を失うと、鏡転しても下のまま", P.y < 55 && o.Goal == "return" && p.Combat.Mirror.Count == 0);
                // 下で置き直した鏡影へ鏡転しても、上へ戻ったことにはならない
                p.Controls.script.anchor = true; yield return 20; Check("下で鏡影を置き直せる", p.Combat.Mirror.Count == 1); yield return Do(Walk(new[] { Map.StairFoot })); var far = P; p.Controls.script.flip = true; yield return 40; Check("下の鏡影へ鏡転しても、進まない", Off(far) > 2 && P.y < 55 && o.Goal == "return", $"{Off(far):F1}m");
            }
            if (flip)
            {
                int r = o.Retries; Fell(); yield return Do(Until(() => o.Retries == r + 1 && !p.Combat.Health.Dead, 15)); yield return Do(Until(() => !ch.Rescuing, 5)); Check("倒れると、石段の下から", o.Now == Maku.Stairs && o.Beat == "" && Off(Map.Start) < 2 && p.Combat.Mirror.Count == 0); yield return Do(Fetch());
            }
            caught = false; if (flip) yield return Do(Flip());
            else { yield return Do(Walk(new[] { Map.StairFoot, Map.StairTop, Map.Top }, 1.1f, () => o.Beat == "戻り")); Check(how + "石段の上へ戻れる", walked && o.Beat == "戻り", why); }
            yield return Do(Until(() => o.Now == Maku.Tea, 150)); yield return 60; Check(how + "戻ると、次の幕へ一度だけ進む", o.Now == Maku.Tea && teas == 1, $"{teas}回"); Check(how + (flip ? "戻ると、着地の演出が出る" : "戻ると、着地の演出は出ない"), caught == flip);
            string mine = flip ? "c3_back" : "c3_afoot", other = flip ? "c3_afoot" : "c3_back"; Check($"{how}戻ると、{mine} のあとに c3_fish へ続く", Whole(mine) && Whole("c3_fish") && order.IndexOf(mine) >= 0 && order.IndexOf("c3_fish") == order.IndexOf(mine) + 1, string.Join(">", order)); Check($"{how}戻ると、{other} は出ない", !order.Contains(other) && !heard.Any(k => k.StartsWith(other)));
        }
    }
    /// <summary>勝ちの知らせを待っている者の数</summary>
    static int Ears() => (typeof(KoyoPack).GetField("Cleared", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(o.band) as Delegate)?.GetInvocationList().Length ?? 0;
    static IEnumerator<int> Retry()
    {
        pump = true; int ears = Ears(), next = 0; o.Began += a => { if (a == Maku.Broker) next++; }; o.Jump("Brawl"); yield return 10;
        for (int n = 1; n <= 3; n++)
        {
            yield return Do(Until(() => o.band.Fighting, 20)); yield return 120; Fell(); bool fell = p.Combat.Health.Dead; yield return Do(Until(() => o.Retries == n && !p.Combat.Health.Dead, 15)); yield return 2; float back = p.Combat.Health.Current; yield return 200;   // 戻った直後の体力を見る(待つあいだに、また斬られるので)
            Check($"倒れると、その幕の初めから({n}度目)", fell && o.Retries == n && o.Now == Maku.Brawl && !p.Combat.Health.Dead && back > 99, $"体力 {back}"); Check($"やり直しても、勝ちの購読が増えない({n}度目)", Ears() == ears, $"{ears}→{Ears()}");
        }
        yield return Do(Brawl()); yield return Do(Until(() => o.Now == Maku.Broker, 60)); yield return 120; Check("三度倒れたあとに勝っても、一度だけ進む", o.Now == Maku.Broker && next == 1 && o.Retries >= 3 && Ears() == ears, $"{next}回 購読 {Ears()} 倒れた {o.Retries}");   // 自動の手が、戦いの途中でもう一度倒れることはある
        o.Jump("Cliff"); yield return 10; yield return Do(Walk(Road("崩れ道").Skip(1))); yield return Do(Until(() => o.Goal == "cliff" && !Busy, 60)); p.Controls.script.anchor = true; yield return 20; yield return Do(Walk(Road("崩れ道", true).Skip(1).Take(2).Concat(Road("足場への道").Skip(1)))); yield return Do(Until(() => H("千鳥").Ready(), 40)); yield return Do(Use("千鳥")); yield return 420; Check("鏡転しなければ、崖の上からやり直し", P.y > 58 && o.Now == Maku.Cliff && o.Goal == "cliff"); Release();
    }
    static IEnumerator<int> Miss() { pump = true; o.Jump("Slide"); yield return 10; yield return Do(Slide(true)); yield return Do(Until(() => o.sled.Now == SledRun.Step.Ride, 20)); yield return Do(Slide()); yield return Do(Until(() => o.Now == Maku.Brawl, 30)); Check("二度目で斬って進む", o.Now == Maku.Brawl); o.Jump("Drum"); yield return 10; yield return Do(Drum(true)); yield return Do(Until(() => o.Now == Maku.Free, 120)); Check("太鼓をしくじっても終わりまで進む", o.Now == Maku.Free); }
    static IEnumerator<int> Save()
    {
        pump = true; Check("保存なしなら、初めから", o.Now == Maku.Stairs); foreach (var a in Arg("-acts", "Tea,Letters,Gate,Free,Supper,Raid,Market,Serpent,Spider,Ox,Crow,Rematch,Mud,Eve,Courier,Lunch,Keep2,Table,Club,Fists,Beat,Edge,Home,Offday,Street,Wall,Pin,Dance,Hill,Mats,Fee,Crane,Upper,Steps,End").Split(',').Select(n => (Maku)Enum.Parse(typeof(Maku), n)))
        {
            o.Jump(a.ToString()); yield return 30; Check($"{a} の始まりが保存される", GameProgress.I.State.HasFlag("ch3.act." + a)); var json = GameProgress.I.State.Export().ToJson(); Check("保存データに書き出される", json.Contains("ch3.act." + a), json.Length + "字");
            // バッチでは保存先がメモリだけなので、書き出した文字を、次のシーンの Awake のあと(Start の前)に読み込ませる
            void Restore(Scene s, LoadSceneMode m) { var store = new MemoryStore(); store.Save(json); GameProgress.I.Bind(GameProgress.I.Fresh(store), load: true); }
            pump = false; o = null; SceneManager.sceneLoaded += Restore; SceneManager.LoadScene("Hyakki"); yield return 30; SceneManager.sceneLoaded -= Restore; Find(); yield return 20; pump = true;
            Check($"{a} の保存を読み直すと {Resumed(a)} から", o.Now == Resumed(a), $"{o.Now} {P}"); Check("立つ所も、その幕の初め", ch.Rescues == 0 && p.Motor.OnGround);
        }
    }
    static IEnumerator<int> Link()
    {
        HyakkiStory.Linked = true; var s = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); p.Controls.scripted = true; yield return 30; s.Jump("Depart"); float t = clock; while (SceneManager.GetActiveScene().name != "Hyakki" && clock - t < 240) { if (s && s.story.Talking && s.story.LineTime > .5f && Time.frameCount % 8 == 0) s.story.Press = true; yield return 1; }
        Check("第二章の旅立ちのあと、第三章のシーンへ移る", SceneManager.GetActiveScene().name == "Hyakki", $"{clock - t:F1}秒"); if (SceneManager.GetActiveScene().name != "Hyakki") yield break; yield return 30; Find(); pump = true; yield return 200; Check("石段の下から、操作できる状態で始まる", o.Now == Maku.Stairs && Off(Map.Start) < 2 && ch.hud.Fade < .05f && !p.Controls.Muted, $"暗さ {ch.hud.Fade:F2}"); Snap("arrive");
        // 第三章を門まで進めた保存で、第二章を遊び直して終える。バッチの保存先はシーンごとなので、直前の中身を次のシーンへ渡す
        pump = false; o = null; var keep = GameProgress.I.State; foreach (var a in new[] { Maku.Tea, Maku.Broker, Maku.Gate }) keep.SetFlag("ch3.act." + a); string json = keep.Export().ToJson(); void Restore(Scene _, LoadSceneMode m) { var store = new MemoryStore(); store.Save(json); GameProgress.I.Bind(GameProgress.I.Fresh(store), load: true); }
        SceneManager.sceneLoaded += Restore; SceneManager.LoadScene("Suikyo"); yield return 30; s = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); p.Controls.scripted = true; yield return 30; s.Jump("Depart"); t = clock;
        while (SceneManager.GetActiveScene().name != "Hyakki" && clock - t < 240) { if (GameProgress.I) json = GameProgress.I.State.Export().ToJson(); if (s && s.story.Talking && s.story.LineTime > .5f && Time.frameCount % 8 == 0) s.story.Press = true; yield return 1; }
        bool came = SceneManager.GetActiveScene().name == "Hyakki"; Check("第二章を遊び直しても、第三章へ移る", came, $"{clock - t:F1}秒"); if (came) { yield return 30; Find(); pump = true; yield return 200; Check("第三章は、保存した門の幕から続く", o.Now == Maku.Gate && GameProgress.I.State.HasFlag("ch3.act.Gate") && Off(Map.Below + new Vector3(-6, 0, 3)) < 2 && ch.hud.Fade < .05f, $"{o.Now} 暗さ {ch.hud.Fade:F2}"); }
        // 起動画面で待っているあいだの「初めから」だけが、第三章の保存を消す
        pump = false; o = null; GameProgress.I.State.SetFlag("ch2.act.Boat"); json = GameProgress.I.State.Export().ToJson(); SceneManager.LoadScene("Hyakki"); yield return 30; SceneManager.sceneLoaded -= Restore; o = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); Check("始める前は、門の幕で待つ", o.Now == Maku.Gate); o.Restart(); var after = GameProgress.I.State;
        Check("「初めから」で、第三章の進行だけが消える", o.Now == Maku.Stairs && !after.HasFlag("ch3.act.Gate") && !after.HasFlag("ch3.act.Tea") && after.HasFlag("ch2.act.Boat")); Find(); yield return 20; Check("石段の下から始まる", o.Now == Maku.Stairs && Off(Map.Start) < 2); HyakkiStory.Linked = false;
    }

    /// <summary>角の家の戸口で八方を向き、カメラが髪に寄りすぎないか。市の幕(今までの動き)と、手伝いの幕(肩の横へ逃がす)で比べる</summary>
    static IEnumerator<int> Corner()
    {
        pump = true; var door = GameObject.Find("角の家の戸"); var at = door ? door.transform.position : SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "角の家の戸").position;
        foreach (var a in new[] { "Market", "Chores" })
        {
            o.Jump(a); yield return 60; yield return Do(Until(() => !Busy, 30)); float worst = 9;
            for (int i = 0; i < 8; i++)
            {
                yield return Do(Go(at)); p.View.yaw = i * 45; yield return 70; var cam = p.View.cam.transform; var head = P + Vector3.up * 1.3f - cam.position; float side = Vector3.Cross(cam.forward, head).magnitude, d = head.magnitude; if (d < 1.7f) worst = Mathf.Min(worst, side);
                Debug.Log($"SAKURA 角の家 {a} 向き {i * 45} 頭まで {d:F2}m 画面の中心からのずれ {side:F2}m"); if (d < 1.7f) Snap("corner" + i * 45);
            }
            if (a == "Chores") Check("壁を背にしても、髪が画面の中央を覆わない", worst > .35f, $"{worst:F2}m");
        }
    }

    // ---- 地形 ----
    static IEnumerator<int> Go(Vector3 at) { Release(); while (ch.Rescuing) yield return 1; ch.Move(Actor.Snap(at), 0); yield return 25; }
    static IEnumerator<int> Roads()
    {
        string only = Arg("-roads", ""); foreach (var n in SceneBuilder.RoadNames.Where(q => only == "" || only.Split(',').Contains(q))) foreach (bool back in new[] { false, true }) { if (n == "橇の坂" && back) continue; var way = Road(n, back).ToArray(); yield return Do(Go(way[0])); float t = clock; yield return Do(Walk(way.Skip(1), 1.3f)); Check($"{n}{(back ? "(戻り)" : "")} を歩ける", walked, $"{clock - t:F1}秒 {why}"); }
        foreach (var (n, a, b) in new[] { ("西の橋", new Vector3(-90, 5.4f, -34.5f), new Vector3(-130, 5.4f, -49.5f)), ("大橋", new Vector3(-91, 16, 130), new Vector3(-150, 16, 130)), ("吊り橋", new Vector3(-20.5f, 27, -155), new Vector3(-29.8f, 27, -223.5f)) }) foreach (bool back in new[] { false, true }) { yield return Do(Go(back ? b : a)); yield return Do(Walk(new[] { Vector3.Lerp(a, b, .5f), back ? a : b }, 1.3f)); Check($"{n}{(back ? "(戻り)" : "")} を渡れる", walked, why); }
        foreach (var n in ch.areas) { yield return Do(Go(n.at)); Check($"地域 {n.name} に立てる", p.Motor.OnGround && ch.Here == n, $"{P} {(ch.Here == null ? "なし" : ch.Here.name)}"); }
        int r = ch.Rescues; yield return Do(Go(Map.BridgeEast)); yield return 40; p.Motor.Warp(new Vector3(-118, 1, 120)); yield return 200; Check("川に落ちても岸へ戻される", ch.Rescues > r && P.y > .5f, $"{P}");
    }
    /// <summary>峠を、遊ぶときのカメラのまま撮る。入口 → 石段 → 開けた所 → 枝 → 茶屋 → 振り返り</summary>
    static IEnumerator<int> PassLook()
    {
        foreach (var (n, at, to) in new[] { ("入口", Map.Start, Map.StairFoot), ("石段の下", new Vector3(222.5f, 46, -246.9f), Map.StairTop), ("石段の途中", new Vector3(212.4f, 57, -231), Map.StairTop), ("石段の上", new Vector3(205.6f, 64, -220.7f), new Vector3(190, 66, -207)), ("峠道", new Vector3(191, 66, -206.5f), Map.Branch), ("枝", new Vector3(179.4f, 66.5f, -198.2f), new Vector3(168, 66, -190)), ("茶屋の前", new Vector3(167.9f, 66, -190.8f), Map.Tea + new Vector3(-.4f, 0, 9)), ("店先", new Vector3(159.6f, 66, -182.2f), Map.Tea + new Vector3(0, 0, -9)), ("振り返り", new Vector3(191, 66, -206.5f), Map.StairTop) })
        { yield return Do(Go(at)); p.View.yaw = Mathf.Atan2(to.x - at.x, to.z - at.z) * Mathf.Rad2Deg; yield return 70; Check($"{n} に立てる", p.Motor.OnGround && Off(at) < .6f, $"{P}"); Snap("pass_" + n); yield return 2; }
    }
    static IEnumerator<int> Views()
    {
        yield return Do(Go(Map.Start)); foreach (var (n, stand, from, to, fov) in new (string, Vector3, Vector3, Vector3, float)[]
        {
            ("石段", Map.Start, Map.Start + new Vector3(6, 2, -9), Map.StairTop, 50), ("茶屋", Map.Tea, Map.Tea + new Vector3(4, 3, -9), Map.Tea + new Vector3(-1, 1.5f, 9), 55), ("茶屋から城", Map.View, Map.View + new Vector3(2, 2.4f, -2), Map.Castle + Vector3.up * 14, 40), ("並木", Map.White, Map.White + new Vector3(14, 6, -14), Map.White + new Vector3(-8, 0, 8), 55), ("崖", Map.CliffTop, Map.CliffTop + new Vector3(-4, 3, -6), Map.Ledge, 60), ("橇の坂", Map.SledTop, Map.SledTop + new Vector3(8, 5, -3), Map.SledEnd, 55), ("里の門", Map.Gate, Map.Gate + new Vector3(17, 5, -9), Map.Gate + Vector3.up * 3, 55), ("里", Map.Plaza, new Vector3(30, 40, -26), new Vector3(-6, 27, 8), 55), ("里の広場", Map.Plaza, new Vector3(6, 26, -8), new Vector3(-8, 28, 20), 60), ("屋敷", Map.Hall, new Vector3(-2, 30, 16), Map.Hall + new Vector3(0, 6, 4), 60),
            ("平原", Map.Plain, Map.Plain + new Vector3(30, 9, 12), Map.Plain + new Vector3(-20, 0, -8), 60), ("西の橋", new Vector3(-90, 5.4f, -35), new Vector3(-84, 12, -24), new Vector3(-120, 3, -48), 60), ("緋竹林", Map.Bamboo, Map.Bamboo + new Vector3(-9, 3, -6), Map.Clearing, 60), ("黒鉄山", Map.Mine, Map.Mine + new Vector3(-2, 7, -17), Map.Mine + new Vector3(2, 3, 12), 60), ("火口", Map.Crater, Map.Crater + new Vector3(-6, 6, -14), Map.Crater + new Vector3(2, 1, 4), 60), ("天風峡", Map.Gorge, Map.Gorge + new Vector3(13, 8, 2), Map.GorgeSouth, 60), ("大橋", Map.BridgeEast, Map.BridgeEast + new Vector3(9, 9, -16), Map.CastleGate + Vector3.up * 8, 55), ("紅葉城", Map.Castle, Map.Castle + new Vector3(-14, 6, -19), Map.Castle + new Vector3(4, 15, 4), 62), ("上の宮", Map.Shrine, Map.Shrine + new Vector3(16, 5, -4), Map.Shrine + new Vector3(-6, 4, 3), 60), ("全景", Map.Plaza, new Vector3(210, 190, -250), new Vector3(-30, 0, 10), 55), ("全景の西", Map.Plaza, new Vector3(-280, 170, -220), new Vector3(-60, 0, 60), 60),
        }) { yield return Do(Go(stand)); yield return 110; Snap(n, from, to, fov); yield return 2; }
    }
}
