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

    /// <summary>場面・構図・文字数が違う行と、どちらかにしかない行を、全部挙げる。同じなら空</summary>
    static List<string> Differs(List<(string scene, string view, int letters)> scene, List<(string scene, string view, int letters)> text)
    {
        var all = new List<string>(); string Row(List<(string, string, int)> l, int i) => i < l.Count ? l[i].ToString() : "なし";
        for (int i = 0; i < Math.Max(scene.Count, text.Count); i++) if (i >= scene.Count || i >= text.Count || scene[i] != text[i]) all.Add($"{i + 1}行目 シーン {Row(scene, i)} 台本 {Row(text, i)}");
        return all;
    }

    static IEnumerator<int> Opening()
    {
        // 峠越えが1日目、緋竹林が3日目、総攻めが6日目、祭りが7日目
        var one = Script("story3"); bool Says(string file, string scene, string text) => Script(file).Any(l => (scene == "" || l.scene == scene) && l.text.Contains(text));
        Check("1日目の六郎は、今日も入れてあと七日と言う", Says("story3", "c3_promise", "今日も入れて、あと七日") && !Says("story3", "", "八日"));
        Check("3日目の「四日後」と、6日目の「明日」も、7日目を指す", Says("story3b", "", "四日後の祭りまでに") && Says("story3c", "", "わたし、あした、お祭りに行きたい"));
        var text = one.Select(l => (l.scene, l.view, letters: l.text.Length)).ToList(); var mine = o.story.script.lines.Where(l => l.page == 0).Select(l => (l.scene, l.view, l.letters)).ToList();
        var off = Differs(mine, text); Check("シーンの台本が、story3.txt と同じ", text.Count > 0 && off.Count == 0, $"{mine.Count}/{text.Count}行 {string.Join(" ／ ", off.Take(5))}");
        // 比べ方そのものの確かめ。控えに誤りを入れて、必ず見つかること(シーンと台本には触れない)
        int end = mine.Count - 1; foreach (var (name, row, spoil) in new (string, int, Action<List<(string scene, string view, int letters)>>)[]
        {
            ("先頭行の構図だけ", 0, l => l[0] = (l[0].scene, l[0].view + "違", l[0].letters)), ("先頭行の文字数だけ", 0, l => l[0] = (l[0].scene, l[0].view, l[0].letters + 1)), ("先頭行の場面だけ", 0, l => l[0] = (l[0].scene + "違", l[0].view, l[0].letters)),
            ("最後の行の構図だけ", end, l => l[end] = (l[end].scene, l[end].view + "違", l[end].letters)), ("最後の行の抜け", end, l => l.RemoveAt(end)), ("余分な行", end + 1, l => l.Add(l[0])),
        }) { var bad = mine.ToList(); spoil(bad); var found = Differs(bad, text); Check($"{name}の違いを見つけられる", found.Count == 1 && found[0].StartsWith($"{row + 1}行目"), string.Join(" ／ ", found)); }

        // 初戦のあと、刀へ目を落とす一拍。読んで進む → 保存から続ける → 飛ばして進む
        pump = true; heard.Clear(); Listen(); o.Jump("Avenue"); yield return 10; yield return Do(Avenue()); yield return Do(Parted(false));
        string json = GameProgress.I.State.Export().ToJson(); yield return Do(Reload(json, null)); Check("保存を読み直すと、獣を運ぶ幕から", o.Now == Maku.Letters && o.Bowed == 0 && !p.Controls.Muted, $"{o.Now}"); yield return Do(Carried());
        GameProgress.I.State.ClearFlags("ch3.act."); GameProgress.I.State.SetFlag("ch3.act.Avenue"); json = GameProgress.I.State.Export().ToJson();
        yield return Do(Reload(json, null)); Listen(); Check("並木の保存から始まる", o.Now == Maku.Avenue, $"{o.Now}"); yield return Do(Avenue()); pump = false; yield return Do(Parted(true)); pump = true; yield return Do(Carried());

    }

    /// <summary>毎フレーム呼ぶ。手の動きと並べて、画面の様子を測る</summary>
    static Action watch;
    /// <summary>会話の前の、短いカットの計測。gap は秒数、away はカットのあいだに視線が離れた角度、back は次の会話が始まって1秒後に残っている角度</summary>
    struct Glance { public float gap, away, back; public override string ToString() => $"{gap:F2}秒 視線 {away:F0}度→{back:F0}度"; }
    /// <summary>カットとして足りない所。なければ空</summary>
    static string Lacks(Glance g, float least, float most) => (g.gap >= least && g.gap <= most ? "" : "間 ") + (g.away > 15 ? "" : "視線が動かない ") + (g.back >= 0 && g.back < 10 ? "" : "視線が戻らない ");
    /// <summary>
    /// from になった所から、会話 next の始まりまでを測る。angle は、いつもの向きからの視線のずれ(0度以上)。
    /// last なら、途中の最大ではなくカットの終わりの角度を採る(直前の動作の姿勢が混ざる人物に使う)。cut なら、そのカットだけを飛ばす
    /// </summary>
    static Action Watch(Func<bool> from, string next, Func<float> angle, bool last, bool cut, Action<Glance> tell)
    {
        float t = -1; var g = new Glance { gap = -1, back = -1 };
        return () =>
        {
            if (t < 0) { if (!from()) return; t = clock; }
            float turn = angle();
            if (!began.ContainsKey(next)) { g.away = last ? turn : Mathf.Max(g.away, turn); if (cut && o.Filming) o.PressSkip = true; }
            else { g.gap = began[next] - t; if (g.back < 0 && clock - began[next] >= 1) g.back = turn; }
            tell(g);
        };
    }
    static readonly string[] parcels = { "c3_pinch", "c3_card", "c3_hand", "c3_hurt", "c3_brave" }, gates = { "c3_gate", "c3_gate2", "c3_gate3", "c3_gate4" };

    /// <summary>情報屋から、手形、門、太鼓の家の手前まで。初めは全部見て、次は手形と門の短いカットだけを飛ばす</summary>
    static IEnumerator<int> Meeting()
    {
        pump = true; Listen(); int gate = 0, drum = 0; o.Began += a => { if (a == Maku.Gate) gate++; if (a == Maku.Drum) drum++; }; var heap = o.props.First(x => x.name == "散った荷").at; var head = p.Anim.animator.GetBoneTransform(HumanBodyBones.Head);
        foreach (bool cut in new[] { false, true })
        {
            string how = cut ? "カットだけ飛ばす" : "見る"; foreach (var s in parcels.Concat(gates)) o.story.Forget(s); heard.Clear(); order.Clear(); began.Clear(); ended.Clear();
            var hand = new Glance(); var turn = new Glance(); o.Jump("Broker"); gate = drum = 0; yield return 20;
            // 立ち姿の顔の正面を覚え、そこから下を向いた角度を測る。最後の荷が消えた所(拾った直後)からなので、荷拾いの時間は入らない
            var face = Quaternion.Inverse(head.rotation) * p.transform.forward;
            watch = Watch(() => o.Beat == "荷" && Enumerable.Range(0, heap.childCount).All(i => !heap.GetChild(i).gameObject.activeSelf), "c3_hand", () => Mathf.Max(0, -Mathf.Asin(Mathf.Clamp((head.rotation * face).y, -1, 1)) * Mathf.Rad2Deg), true, cut, g => hand = g);
            yield return Do(Broker()); yield return Do(Until(() => o.Now == Maku.Gate, 60)); yield return 20; watch = null;
            Check($"拾った布に目を落とし、手形の話で顔を上げる({how})", cut ? hand.gap >= 0 && Lacks(hand, .9f, 1.6f).Contains("間") && hand.back < 10 :Lacks(hand, .9f, 1.6f) == "", $"{hand} {Lacks(hand, .9f, 1.6f)}");
            Check($"手形のあと、会話も幕も一度ずつ進む({how})", o.Now == Maku.Gate && gate == 1 && order.SequenceEqual(parcels) && parcels.All(Whole), $"{gate}回 {string.Join(">", order)}");
            Check($"手形のあと、操作が戻る({how})", !o.Busy && !p.Controls.Muted && !p.Controls.Rooted && o.Goal == "gate" && o.Bowed == 0, $"{o.Goal} {o.Beat}"); yield return Do(Steps3("手形", how));

            order.Clear(); watch = Watch(() => ended.ContainsKey("c3_gate2"), "c3_gate3", () => Vector2.Angle(F(o.sangoku.transform.forward), F(P - o.sangoku.transform.position)), false, cut, g => turn = g);
            yield return Do(Gate()); yield return Do(Until(() => o.Now == Maku.Drum, 120)); yield return 20; watch = null;
            Check($"山獄が門を振り返り、向き直ってから話す({how})", cut ? turn.gap >= 0 && Lacks(turn, .8f, 2).Contains("間") && turn.back < 10 :Lacks(turn, .8f, 2) == "", $"{turn} {Lacks(turn, .8f, 2)}");
            Check($"門のあと、会話も幕も一度ずつ進む({how})", o.Now == Maku.Drum && gate == 1 && drum == 1 && order.SequenceEqual(gates) && gates.All(Whole), $"{gate}回 {drum}回 {string.Join(">", order)}");
            Check($"門のあと、操作が戻る({how})", !o.Busy && !p.Controls.Muted && !p.Controls.Rooted && o.Goal == "drum" && o.Bowed == 0, $"{o.Goal} {o.Beat}"); yield return Do(Steps3("門", how));
            if (cut) continue;
            // 測り方そのものの確かめ。控えからカット・視線・復帰を抜くと、必ず見つかること。カットを抜いた実際の動きは、次の「カットだけ飛ばす」で見る
            foreach (var (name, g, least, most) in new[] { ("手形", hand, .9f, 1.6f), ("門", turn, .8f, 2f) })
            {
                var none = g; none.gap = .05f; var still = g; still.away = 0; var stuck = g; stuck.back = g.away;
                Check($"{name}のカットが抜けたら見つけられる", Lacks(none, least, most) == "間 "); Check($"{name}で視線が動かなければ見つけられる", Lacks(still, least, most) == "視線が動かない "); Check($"{name}で視線が戻らなければ見つけられる", Lacks(stuck, least, most) == "視線が戻らない ");
            }
        }
    }
    /// <summary>押せば歩けるか</summary>
    static IEnumerator<int> Steps3(string n, string how) { var at = P; for (int i = 0; i < 30; i++) { Push((o.Target ?? HyakkiMap.Plaza) - P, false); yield return 1; } Release(); Check($"{n}のあと、すぐに歩ける({how})", Off(at) > .5f, $"{Off(at):F1}m"); }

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
        yield return 60; Check($"一拍のあと、姿勢と操作が戻る({how})", !o.Busy && !p.Controls.Muted && o.Bowed == 0 && p.Anim.State == PlayerAnimation.Locomotion && o.Goal == "fallen", $"{p.Anim.State} 傾き {o.Bowed:F2} {o.Goal}");
    }
    static IEnumerator<int> Carried() { yield return Do(Use("獣")); yield return 10; Check("獣を抱えて歩き出せる", o.Beat == "運ぶ" && o.Goal == "beast" && !p.Controls.Muted, $"{o.Beat} {o.Goal}"); }
}
