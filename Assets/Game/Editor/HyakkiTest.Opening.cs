using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine;
using Maku = HyakkiStory.Maku;

// 第三章の序盤の短いテスト: bash Tools/unity.sh HyakkiTest.Run -parts opening,meeting
public static partial class HyakkiTest
{
    static readonly List<string> order = new List<string>();   // 終わった会話の順
    static readonly Dictionary<string, float> began = new Dictionary<string, float>(), ended = new Dictionary<string, float>();

    /// <summary>会話の始まりと終わりを控える。シーンを開き直したら、もう一度呼ぶ</summary>
    static void Listen()
    {
        order.Clear(); began.Clear(); ended.Clear();
        o.story.LineShown += (s, i) => { if (i == 0) began[s] = clock; };
        o.story.SceneFinished += s => { order.Add(s); ended[s] = clock; };
    }
    /// <summary>その場面の台詞が、全部出たか</summary>
    static bool Whole(string scene) { int n = o.story.script.lines.Count(l => l.scene == scene); return n > 0 && Enumerable.Range(0, n).All(i => heard.Contains(scene + i)); }
    /// <summary>二つの会話のあいだの秒数。どちらかが無ければ -1</summary>
    static float Gap(string a, string b) => ended.ContainsKey(a) && began.ContainsKey(b) ? began[b] - ended[a] : -1;

    static List<(string scene, string view, string text)> Script(string file)
    {
        var all = new List<(string, string, string)>(); string scene = "";
        foreach (var raw in File.ReadAllLines($"Assets/Game/Story/{file}.txt")) { var s = raw.Trim(); if (s == "" || s[0] == '#') continue; if (s[0] == '[') { scene = s.Trim('[', ']'); continue; } var f = s.Split('|').Select(x => x.Trim()).ToArray(); all.Add((scene, f[2], f[3])); }
        return all;
    }

    static IEnumerator<int> Opening()
    {
        // 峠越えが1日目、緋竹林が3日目、総攻めが6日目、祭りが7日目
        var one = Script("story3"); bool Says(string file, string scene, string text) => Script(file).Any(l => (scene == "" || l.scene == scene) && l.text.Contains(text));
        Check("1日目の六郎は、今日も入れてあと七日と言う", Says("story3", "c3_promise", "今日も入れて、あと七日") && !Says("story3", "", "八日"));
        Check("3日目の「四日後」と、6日目の「明日」も、7日目を指す", Says("story3b", "", "四日後の祭りまでに") && Says("story3c", "", "わたし、あした、お祭りに行きたい"));
        var mine = o.story.script.lines.Where(l => l.page == 0).ToArray(); int off = Enumerable.Range(0, Math.Min(mine.Length, one.Count)).FirstOrDefault(i => mine[i].scene != one[i].scene || mine[i].view != one[i].view || mine[i].letters != one[i].text.Length);
        Check("シーンの台本が、story3.txt と同じ", mine.Length == one.Count && off == 0 && mine[0].scene == one[0].scene, $"{mine.Length}/{one.Count} 違う行 {off}");

        // 初戦のあと、刀へ目を落とす一拍。読んで進む → 保存から続ける → 飛ばして進む
        pump = true; heard.Clear(); Listen(); o.Jump("Avenue"); yield return 10; yield return Do(Avenue()); yield return Do(Parted(false));
        string json = GameProgress.I.State.Export().ToJson(); yield return Do(Reload(json, null)); Check("保存を読み直すと、獣を運ぶ幕から", o.Now == Maku.Letters && o.Bowed == 0 && !p.Controls.Muted, $"{o.Now}"); yield return Do(Carried());
        GameProgress.I.State.ClearFlags("ch3.act."); GameProgress.I.State.SetFlag("ch3.act.Avenue"); json = GameProgress.I.State.Export().ToJson();
        yield return Do(Reload(json, null)); Listen(); Check("並木の保存から始まる", o.Now == Maku.Avenue, $"{o.Now}"); yield return Do(Avenue()); pump = false; yield return Do(Parted(true)); pump = true; yield return Do(Carried());

    }

    /// <summary>情報屋から、手形、門、太鼓の家の手前まで</summary>
    static IEnumerator<int> Meeting()
    {
        pump = true; heard.Clear(); Listen(); o.Jump("Broker"); yield return 10; yield return Do(Broker()); yield return Do(Until(() => o.Now == Maku.Gate, 60)); float g = Gap("c3_card", "c3_hand"); Check("荷を拾ってから、手形の話になる", o.Now == Maku.Gate && Whole("c3_card") && Whole("c3_hand") && g > 1, $"{g:F1}秒");
        yield return Do(Gate()); yield return Do(Until(() => o.Now == Maku.Drum, 120)); g = Gap("c3_gate2", "c3_gate3"); Check("紅葉と山獄の話のあいだに、短い間がある", o.Now == Maku.Drum && Whole("c3_gate2") && Whole("c3_gate3") && g > .8f && g < 2, $"{g:F2}秒");
        yield return 20; Check("門のあとは、すぐに歩ける", !o.Busy && !p.Controls.Muted && o.Goal == "drum" && o.Bowed == 0, $"{o.Goal} {o.Beat}");
    }

    /// <summary>立ち合いが終わってから、次の幕まで</summary>
    static IEnumerator<int> Parted(bool skip)
    {
        string how = skip ? "飛ばす" : "読む"; float most = 0, t = clock;
        while (o.Now == Maku.Avenue && clock - t < 150)
        {
            if (skip) { if (o.story.Talking) o.story.PressSkip = true; else if (o.Filming) o.PressSkip = true; }
            if (ended.ContainsKey("c3_exec") && !began.ContainsKey("c3_perch")) most = Mathf.Max(most, o.Bowed);
            yield return 1;
        }
        float g = Gap("c3_exec", "c3_perch"); Check($"初戦のあとの一拍({how})", o.Now == Maku.Letters && (skip ? g >= 0 && g < 1 : g > 1 && g < 2.5f && most > .95f), $"{g:F2}秒 傾き {most:F2}");
        yield return 60; Check($"一拍のあと、姿勢と操作が戻る({how})", !o.Busy && !p.Controls.Muted && o.Bowed == 0 && p.Anim.State == PlayerAnimation.Locomotion && o.Goal == "beast", $"{p.Anim.State} 傾き {o.Bowed:F2} {o.Goal}");
    }
    static IEnumerator<int> Carried() { yield return Do(Use("獣")); yield return 10; Check("獣を抱えて歩き出せる", o.Beat == "運ぶ" && !p.Controls.Muted, o.Beat); }
}
