// 第三章の自動テスト(第十二幕・第十三幕): bash Tools/unity.sh HyakkiTest.Run -parts fest
//   寄り道の順番、もらった物が二重にならないこと、池と百段の鏡影、前の段階の保存からの続き、章を終えた印
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
using Map = HyakkiMap; using Maku = HyakkiStory.Maku;
public static partial class HyakkiTest
{
    static string[] Gifts() => GameProgress.I.State.Export().flags.Where(f => f.StartsWith(HyakkiStory.Gift)).OrderBy(f => f, StringComparer.Ordinal).ToArray();
    static bool Went(string n) => GameProgress.I.State.HasFlag("ch3.fest." + n);

    /// <summary>屋台を、この順に回って、石垣で終える。used には、実際に使った順が入る</summary>
    static IEnumerator<int> Stalls(string[] order, List<string> went)
    {
        int k = 0; var all = order.Append("石垣で休む").ToArray();
        yield return Do(Acting(() => false, 240, () =>
        {
            if (o.Busy || p.Controls.Muted || o.AskAt.HasValue || !o.Wanted.Any()) return false;
            while (k < all.Length && !o.Wanted.Contains(all[k])) went.Add(all[k++]);   // 使い終えた所は、選べなくなる
            if (k >= all.Length) return false;
            var h = H(all[k]); if (Off(h.transform.position) > 1) Steer(h.transform.position); if (ch.Near == h) p.Controls.script.finish = tick % 8 == 0; return true;
        }));
    }

    static IEnumerator<int> Fest12()
    {
        pump = true; var save = GameProgress.I.State;

        // 寄り道: 一つも寄らない・逆の順に全部
        save.ClearFlags("ch3.fest."); o.Jump("Street"); yield return 5; yield return Do(Stalls(new string[0], new List<string>()));
        Check("屋台に寄らなくても、石垣へ進める", o.Now == Maku.Wall && !Went("dango") && !Went("soba") && !Went("goldfish"), o.Now.ToString());
        o.Jump("Street"); yield return 5; var went = new List<string>(); var order = new[] { "金魚", "蕎麦", "団子" }; yield return Do(Stalls(order, went));
        Check("屋台は、好きな順に回れる", o.Now == Maku.Wall && went.Take(3).SequenceEqual(order) && Went("dango") && Went("soba") && Went("goldfish"), $"{o.Now} {string.Join("→", went)}");

        // もらった物: 同じ幕をもう一度遊んでも、読み直しても、増えない
        save.ClearFlags(HyakkiStory.Gift); foreach (int n in new[] { 1, 2 }) { o.Jump("Pin"); yield return 5; yield return Do(Acting(() => false, 200)); Check($"髪飾りは、一つだけ({n}度目)", o.Now == Maku.Dance && Gifts().SequenceEqual(new[] { HyakkiStory.Gift + "pin" }), $"{o.Now} {string.Join(",", Gifts())}"); }
        var had = Gifts(); yield return Do(Reload(save.Export().ToJson(), null)); save = GameProgress.I.State; Check("読み直しても、もらった物は同じ", Gifts().SequenceEqual(had) && !save.SetFlag(HyakkiStory.Gift + "pin"), string.Join(",", Gifts()));

        // 池: 影を失うと、縁に置く所へ戻る。倒れた扱いにはしない
        o.Jump("Hill"); yield return 5; int r = o.Retries; yield return Do(Acting(() => o.Goal == "flipPond", 120)); Check("影を残して離れると、鏡転を待つ", o.Goal == "flipPond" && p.Combat.Mirror.Count == 1, $"{o.Goal} 影 {p.Combat.Mirror.Count}");
        p.Combat.Mirror.Clear(false); yield return Do(Until(() => o.Goal == "anchorPond", 5)); Check("影を失うと、置き直す所へ戻る", o.Goal == "anchorPond" && o.Now == Maku.Hill && o.Retries == r, o.Goal); yield return Do(Acting(() => false, 200)); Check("置き直せば、先へ進む", o.Now == Maku.Mats && o.Retries == r, o.Now.ToString());

        // 百段: 下りるあいだに影が消えても、松のそばへ戻る
        o.Jump("Steps"); yield return 5; yield return Do(Acting(() => o.Goal == "down" && P.y < Map.UpTop.y - 3, 200)); bool going = o.Goal == "down"; p.Combat.Mirror.Clear(false); yield return 10; var m = p.Combat.Mirror.Latest;
        Check("下りる途中で影が消えても、松のそばに戻る", going && m && (F(m.transform.position) - F(Map.UpPine)).magnitude < 4.6f && p.Combat.Mirror.Count == 1, $"{o.Goal} 影 {p.Combat.Mirror.Count}");
        yield return Do(Acting(() => o.Goal == "flipTop", 200)); Check("百段を下りても、影が上に残る", o.Goal == "flipTop" && p.Combat.Mirror.Count == 1 && P.y < Map.UpFoot.y + 4, $"{o.Goal} {P}"); yield return Do(Acting(() => false, 200));
        Check("章の終わりまで進み、印が残る", o.Now == Maku.End && save.HasFlag(HyakkiStory.Done), $"{o.Now}"); yield return Do(Until(() => o.Goal == "free" && !Busy && !p.Controls.Muted && !p.Controls.Rooted && p.Motor.OnGround, 20));   // Muted は、最後に止めた次のフレームまで残る
        bool free = !p.Controls.Muted && !p.Controls.Rooted; var from = P; float walkedFor = 0; int ground = 0, frames = 0;
        for (float t = clock; clock - t < 3 && walkedFor < 2;) { Push(Map.UpTop - P, false); yield return 1; frames++; if (p.Motor.OnGround) ground++; walkedFor = Off(from); } Release(); yield return 20;
        Check("次の章がないあいだは、そのまま歩ける", free && walkedFor >= 2 && ground > frames * .8f && p.Motor.OnGround && o.Now == Maku.End && !HyakkiStory.HasNext && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Hyakki", $"動いた {walkedFor:F1}m 接地 {ground}/{frames} 止め {p.Controls.Muted}/{p.Controls.Rooted}");

        // 「初めから」: 進行と寄り道は消え、終えた印ともらった物は残る
        save.SetFlag("ch3.fest.soba"); had = Gifts(); string json = save.Export().ToJson(); yield return Do(Reload(json, null)); save = GameProgress.I.State; Check("終えたあとの保存を読み直せる", o.Now == Maku.End && save.HasFlag(HyakkiStory.Done) && p.Motor.OnGround, $"{o.Now} {P}");
        yield return Do(Reload(json, () => o.Restart())); save = GameProgress.I.State; Check("「初めから」でも、終えた印ともらった物は残る", o.Now == Maku.Stairs && !Flagged("End") && !Went("soba") && save.HasFlag(HyakkiStory.Done) && Gifts().SequenceEqual(had), $"{o.Now} {string.Join(",", Gifts())}");

        // 前の段階の終わり(Edge)まで進めた保存は、台所の朝から続く
        save.ClearFlags("ch3.act."); foreach (Maku a in Enum.GetValues(typeof(Maku))) if (a <= Maku.Edge) save.SetFlag("ch3.act." + a);
        yield return Do(Reload(save.Export().ToJson(), null)); Check("前の段階の終わりの保存は、城の台所から続く", o.Now == Maku.Home && p.Motor.OnGround && ch.Rescues == 0, $"{o.Now} {P}");
    }
}
