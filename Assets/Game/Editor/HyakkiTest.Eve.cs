using System; using System.Collections.Generic; using System.Linq;
using Maku = HyakkiStory.Maku;

// 前夜からの再開が、ふだんの保存を壊さないか: bash Tools/unity.sh HyakkiTest.Run -parts eve
// 保存先は、ふだんの保存も前夜の保存も MemoryStore だけを使う。PlayerPrefs には触れない
public static partial class HyakkiTest
{
    /// <summary>until の幕まで進めた保存を、文字で作る</summary>
    static string Upto(Maku until, Action<ProgressState> more = null)
    {
        var s = new ProgressState(new MemoryStore()); foreach (Maku a in Enum.GetValues(typeof(Maku))) if (a > Maku.Stairs && a <= until) s.SetFlag("ch3.act." + a);
        s.SetFlag("ch2.act.Thirst"); s.Wars.Begin("ch3.act.Sortie"); s.Wars.Add(Slayer.Self, false); s.CommitWar(); more?.Invoke(s); return s.Export().ToJson();
    }
    /// <summary>前夜のあとに、第三章の先、ほかの章、贈り物、章の終わり、戦績、衣装まで進めた保存</summary>
    static string Later() => Upto(Maku.Keep2, s =>
    {
        foreach (var f in lasting.Concat(passing)) s.SetFlag(f);
        s.UnlockOutfit("outfit.test_eve"); s.CollectRelic(ProgressCatalog.RelicTorii); s.RecordVictory(50, 2); s.Wars.Begin("ch3.act.Keep2"); s.Wars.Add(Slayer.Self, false); s.CommitWar();
    });
    static readonly string[] lasting = { "ch2.act.Thirst", "ch2.act.Gate", "story.ch2.done", "story.depart", "ch3.gift.map", "ch3.gift.pin", "ch3.done", "ch3.mirror" }, passing = { "ch3.fest.soba", "ch3.act.foe.ch3_rasetsu", "ch3.act.camp.test" };

    static void Kept(string when, ProgressState s)
    {
        var lost = lasting.Where(f => !s.HasFlag(f)).ToArray(); Check($"{when}: ほかの章・贈り物・章を終えた印が残る", lost.Length == 0, string.Join(",", lost));
        Check($"{when}: 衣装と戦績が残る", s.IsOutfitUnlocked("outfit.test_eve") && s.Wins == 1 && s.BestTime == 50 && s.BestHits == 2, $"勝ち {s.Wins} {s.BestTime}秒 被弾 {s.BestHits}");
        var left = passing.Concat(new[] { "ch3.act.Keep2", "ch3.act.Courier" }).Where(s.HasFlag).ToArray(); Check($"{when}: 第三章の進み具合は、前夜の時点に戻る", left.Length == 0 && s.HasFlag("ch3.act.Eve"), string.Join(",", left));
        Check($"{when}: 討伐の記録も、前夜の時点に戻る", s.Wars.Sum().Total == 1 && s.Wars.Find("ch3.act.Keep2") == null, $"{s.Wars.Sum().Total}");
    }

    static IEnumerator<int> Eve3()
    {
        string eve = Upto(Maku.Eve), later = Later(); MemoryStore slot = new MemoryStore(), main = new MemoryStore(); HyakkiStory.UseEveStore(slot);

        // 収集物と加護は、いまのゲームでは使っていないので、定義のある状態だけで確かめる
        main.Save(later); var pure = new ProgressState(main); pure.Load(); int saves = main.Saves; pure.Rewind(SaveData.FromJson(eve), "ch3.act.", "ch3.fest."); Check("戻した内容は、一度だけ保存する", main.Saves == saves + 1, $"{main.Saves - saves}回");
        pure = new ProgressState(main); pure.Load(); Kept("状態だけ", pure); Check("状態だけ: 収集物と加護が残る", pure.HasRelic(ProgressCatalog.RelicTorii) && pure.HasBlessing(ProgressCatalog.BlessingFoxPromise));

        // 読めない前夜の保存では、ふだんの保存に一度も書かない
        main = new MemoryStore(); main.Save(later);
        yield return Do(Reopen(main, () =>
        {
            foreach (var (name, raw) in new[] { ("保存なし", null), ("空", ""), ("中身なし", "{}"), ("壊れた文字", "{壊れた"), ("途中で切れた", eve.Substring(0, eve.Length / 2)), ("前夜の印がない", Upto(Maku.Hearth)), ("前夜より先の印がある", later), ("知らない版", eve.Replace("\"version\":1", "\"version\":99")) })
            {
                slot.Save(raw); string before = main.Raw; int n = main.Saves; var at = o.Now; bool has = HyakkiStory.HasEve; o.FromEve();
                Check($"前夜の保存が「{name}」なら、ふだんの保存は変わらない", !has && main.Raw == before && main.Saves == n && o.Now == at && slot.Raw == raw, $"書き込み {main.Saves - n}回 {o.Now}");
            }
            // 起動画面でやめたときは、Unity には何も届かない(届かないことは Tools/web_menu_test.cjs で見る)
            slot.Save(eve); Check("前夜を選ばなければ、前夜の保存があっても何も変わらない", HyakkiStory.HasEve && main.Raw == later && main.Saves == 1, $"書き込み {main.Saves}回");
        }));
        Check("断られたあとは、ふだんの保存から続く", o.Now == Maku.Keep2, $"{o.Now}");
        // 前夜を残す所だけを呼ぶ(幕を遊んで残る所は siege で見る)
        void Keep() => typeof(HyakkiStory).GetMethod("KeepEve", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(o, null);
        Keep(); Check("前夜より先からは、前夜の保存を上書きしない", slot.Raw == eve);

        // 前夜から始め、そのまま少し遊び、もう一度開き直す
        main = new MemoryStore(); main.Save(later);
        yield return Do(Reopen(main, () => { int n = main.Saves; o.FromEve(); Check("前夜の保存から始める", o.Now == Maku.Eve && main.Saves == n + 1, $"{o.Now} 書き込み {main.Saves - n}回"); Kept("始める前", GameProgress.I.State); }));
        yield return 60; Check("前夜の幕が始まる", o.Now == Maku.Eve && p.Motor.OnGround && ch.Rescues == 0, $"{o.Now}"); Kept("始めたあと", GameProgress.I.State);
        string played = main.Raw; o.FromEve(); Check("遊び始めてからは、もう戻らない", main.Raw == played && o.Now == Maku.Eve);
        yield return Do(Reopen(main, null)); Check("開き直すと、前夜から続く", o.Now == Maku.Eve, $"{o.Now}"); Kept("開き直したあと", GameProgress.I.State); Check("前夜の保存は、何度でも使える", slot.Raw == eve && HyakkiStory.HasEve);
        Keep(); Check("前夜に残した保存は、そのまま前夜の保存として読める", slot.Raw == GameProgress.I.State.Export().ToJson() && HyakkiStory.HasEve);
        HyakkiStory.UseEveStore(null);
    }
}
