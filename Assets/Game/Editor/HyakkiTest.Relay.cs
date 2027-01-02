// 第三章の保存を残したまま、第二章を「初めから」遊びきって、第三章の保存した幕へ移る: bash Tools/unity.sh HyakkiTest.Run -parts relay [-at Gate]
//   幕の飛ばし(Jump)は使わない。起動画面のボタンと同じ呼び出しで始め、第二章は SuikyoTest の通しの手で、会話・戦い・仕掛けを順に遊ぶ
//   保存は、製品の PlayerPrefs と同じ働きをするメモリ上の一つの保存先。シーンが替わるたびに、実際に保存された文字だけを読み直す
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
using Maku = HyakkiStory.Maku;
public static partial class HyakkiTest
{
    static string[] Flags3(SaveData d) => d.flags.Where(f => f.StartsWith("ch3.")).OrderBy(f => f, StringComparer.Ordinal).ToArray();
    /// <summary>第三章の印と討伐の記録を、比べられる文字にする</summary>
    static string Book3(SaveData d) => string.Join(",", Flags3(d)) + new SaveData { wars = d.wars }.ToJson();
    /// <summary>起動画面(HTML)と同じ呼び出し</summary>
    static void Tell(string who, string what) { var g = GameObject.Find(who); if (!g) throw new Exception("呼び出す相手がいません: " + who); g.SendMessage(what, SendMessageOptions.RequireReceiver); }

    static IEnumerator<int> Relay()
    {
        var at = (Maku)Enum.Parse(typeof(Maku), Arg("-at", "Market")); var store = new MemoryStore(); string left = null; bool leaving = false;
        // GameProgress の Awake のあと、ほかの部品の Start の前。製品では、ここで PlayerPrefs から読んでいる
        void Carry(Scene s, LoadSceneMode _) { if (leaving && s.name == "Hyakki") left = store.Raw; GameProgress.I.Bind(GameProgress.I.Fresh(store), load: true); }
        pump = false; p = null; o = null; ch = null; SuikyoStory.Silent = SuikyoStory.Onward = HyakkiStory.Onward = false; HyakkiStory.StartAt = null; SceneManager.sceneLoaded += Carry;
        try
        {
            // ---- 保存を用意する: 二周目の第三章の途中と、第二章の途中 ----
            var seed = GameProgress.I.Fresh(store); foreach (Maku a in Enum.GetValues(typeof(Maku))) if (a > Maku.Stairs && a <= at) seed.SetFlag("ch3.act." + a);
            foreach (var f in new[] { "ch3.gift.pin", "ch3.gift.map", "ch3.fest.soba", "ch3.mirror", HyakkiStory.Done, "ch2.act.Thirst", "ch2.act.Weir" }) seed.SetFlag(f);
            seed.Wars.Begin("ch3.act.Brawl"); for (int i = 0; i < 3; i++) seed.Wars.Add(Slayer.Self, false); seed.CommitWar(); seed.Wars.Begin("ch3.act.Sortie"); foreach (Slayer s in Enum.GetValues(typeof(Slayer))) { seed.Wars.Add(s, false); seed.Wars.Add(s, s == Slayer.Echo); } seed.CommitWar();
            string book = Book3(SaveData.FromJson(store.Raw)); Check("用意した保存に、第三章の印と討伐の記録がある", book.Contains("ch3.act." + at) && SaveData.FromJson(store.Raw).wars.Length == 2, book);

            // ---- この保存から、じかに第三章を開いたときの立ち位置を控える(始めはしない) ----
            string before = store.Raw; SceneManager.LoadScene("Hyakki"); yield return 30; var tale3 = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); var spot = UnityEngine.Object.FindFirstObjectByType<PlayerController>().transform.position; Check($"起動画面の第三章は、{at} で待つ", tale3.Now == at && store.Raw == before, $"{tale3.Now} {spot}");

            // ---- 第二章の起動画面で「初めから」を選び、始める ----
            SceneManager.LoadScene("Suikyo"); yield return 30; var s2 = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); var who = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); Check("起動画面の第二章は、途中の幕で待つ", s2.Now == SuikyoStory.Maku.Weir && !who.Session.Started, $"{s2.Now}");
            var seen = new List<SuikyoStory.Maku>(); s2.Began += a => seen.Add(a); Tell("SuikyoStory", "Restart"); yield return 10; var disk = SaveData.FromJson(store.Raw); Check("第二章の「初めから」は、第二章の進みだけを消す", s2.Now == SuikyoStory.Maku.Road && !disk.flags.Any(f => f.StartsWith("ch2.act.")) && Book3(disk) == book, $"{s2.Now}");
            Tell("Tsugumi", "Begin"); HyakkiStory.Linked = true; who.Controls.scripted = true; yield return 30; Check("第一幕から始まる", who.Session.Playing && s2.Now == SuikyoStory.Maku.Road && s2.Goal == "sando" && seen.SequenceEqual(new[] { SuikyoStory.Maku.Road }), $"{s2.Now} {s2.Goal}");

            // ---- 第二章を、終わりまで遊ぶ ----
            leaving = true; float t = clock; int missed = -1; foreach (var _ in SuikyoTest.Onward(n => missed = n)) yield return 1;
            fails += Mathf.Max(0, missed); var all = Enumerable.Range((int)SuikyoStory.Maku.Road, SuikyoStory.Maku.Done - SuikyoStory.Maku.Road).Select(i => (SuikyoStory.Maku)i); Check("第二章の全部の幕を、順に一度ずつ通った", missed == 0 && seen.SequenceEqual(all), $"{clock - t:F0}秒 失敗 {missed} {string.Join("→", seen)}"); if (!seen.Contains(SuikyoStory.Maku.Depart)) yield break;
            yield return Do(Until(() => SceneManager.GetActiveScene().name == "Hyakki", 30)); leaving = false; bool came = SceneManager.GetActiveScene().name == "Hyakki" && left != null; Check("旅立ちのあと、第三章のシーンへ移る", came, SceneManager.GetActiveScene().name); if (!came) yield break;
            disk = SaveData.FromJson(left); Check("移る時点の保存に、第二章のクリアと、第三章の元の記録がある", disk.flags.Contains("story.ch2.done") && !disk.flags.Any(f => f.StartsWith("ch2.act.")) && Book3(disk) == book, Book3(disk));

            // ---- 第三章。まだ自動操作にしていないので、ここまでは製品と同じ始まり方 ----
            yield return 10; tale3 = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); who = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); yield return Do(Until(() => who.Session.Playing && tale3.Now == at, 5)); Check("起動画面を挟まずに続く", who.Session.Playing && !who.Controls.scripted);
            Find(); pump = true; Check($"第三章は、保存した {at} から続く", o.Now == at, o.Now.ToString()); Check("立つ所も、保存から開いたときと同じ", Off(spot) < 1.5f && Mathf.Abs(P.y - spot.y) < .6f, $"{P} 控え {spot}");
            Check("第三章の印と討伐の記録は、元のまま", Book3(GameProgress.I.State.Export()) == book && Book3(SaveData.FromJson(store.Raw)) == book, Book3(GameProgress.I.State.Export()));
            yield return Do(Until(() => !Busy && !p.Controls.Muted && !p.Controls.Rooted && p.Motor.OnGround && ch.hud.Fade < .05f, 120)); bool free = !Busy && !p.Controls.Muted && !p.Controls.Rooted && p.Motor.OnGround && ch.hud.Fade < .05f; float went = 0;
            for (int turn = 0; free && turn < 360 && went < 1.5f; turn += 45) { var from = P; for (int i = 0; i < 60 && went < 1.5f && !Busy; i++) { Push(Quaternion.Euler(0, turn, 0) * Vector3.forward, false); yield return 1; went = Off(from); } Release(); }   // 物や人でふさがれた向きは、次の向きを試す
            yield return 20; Check("入力で歩けて、地面に立っている", free && went >= 1.5f && p.Motor.OnGround && o.Now == at && o.Retries == 0 && ch.Rescues == 0, $"動いた {went:F1}m 暗さ {ch.hud.Fade:F2} 止め {p.Controls.Muted}/{p.Controls.Rooted}"); Snap("relay");

            // ---- このあとの選び方に、影響が残らない ----
            pump = false; HyakkiStory.Linked = false; GameProgress.I.State.SetFlag("ch2.act.Gate"); book = Book3(SaveData.FromJson(store.Raw)); p = null; o = null; ch = null;
            SceneManager.LoadScene("Suikyo"); yield return 30; s2 = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); Check("クリア後の第二章も、途中から再開できる", s2.Now == SuikyoStory.Maku.Gate, $"{s2.Now}"); Tell("SuikyoStory", "Restart"); yield return 10; disk = SaveData.FromJson(store.Raw); Check("もう一度「初めから」でも、第三章とクリアの印は残る", s2.Now == SuikyoStory.Maku.Road && disk.flags.Contains("story.ch2.done") && Book3(disk) == book, $"{s2.Now}");
            SceneManager.LoadScene("Hyakki"); yield return 30; tale3 = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); Check("第三章を開き直しても、同じ幕で待つ", tale3.Now == at, $"{tale3.Now}"); Tell("HyakkiStory", "Restart"); yield return 10; disk = SaveData.FromJson(store.Raw);
            Check("第三章の「初めから」は、第三章の進みと討伐だけを消す", tale3.Now == Maku.Stairs && !disk.flags.Any(f => f.StartsWith("ch3.act.") || f.StartsWith("ch3.fest.")) && disk.wars.Length == 0 && new[] { "ch3.gift.pin", "ch3.gift.map", "ch3.mirror", HyakkiStory.Done, "story.ch2.done" }.All(disk.flags.Contains), string.Join(",", disk.flags));
        }
        finally { SceneManager.sceneLoaded -= Carry; HyakkiStory.Linked = false; pump = false; }
    }
}
