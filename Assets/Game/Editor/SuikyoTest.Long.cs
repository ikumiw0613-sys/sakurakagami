// 白蛇と澪の龍形態。見えている形と、戦いの判定・石・尾の位置が合っているかを、二度目の戦いを自動で遊びながら測る。やり直しで体が増えないか、毎フレームの確保も見る
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.Profiling; 
public static partial class SuikyoTest
{
    static readonly Dictionary<string, List<float>> gauge = new Dictionary<string, List<float>>(); static Mesh baked; static Orochi.Act phase; static readonly List<Vector3> skinAt = new List<Vector3>();
    static void Note(string n, float v) { if (!gauge.TryGetValue(n, out var L)) gauge[n] = L = new List<float>(); L.Add(v); }
    /// <summary>いま描かれている面のうち、at にいちばん近い点までの距離</summary>
    static float Near(SkinnedMeshRenderer s, Vector3 at) { baked ??= new Mesh(); s.BakeMesh(baked, true); baked.GetVertices(skinAt); var q = s.transform.InverseTransformPoint(at); return Mathf.Sqrt(skinAt.Min(v => (v - q).sqrMagnitude)); }
    static void Measure()
    {
        var o = tale.orochi; if (!o.body.Shown || ch.hud.Fade > .5f) { phase = o.Now; return; }
        var was = phase; phase = o.Now;
        var snake = o.body.rig.skin; var r = (DragonRig)tale.ryu.rig;
        if (was != phase && phase is Orochi.Act.Low or Orochi.Act.Reel && was == Orochi.Act.Bite) Note("噛みついた瞬間: 口の判定と顔", Near(snake, o.Mouth));
        if (Time.frameCount % 9 == 0)
        {
            Note("首の石と首の面", Near(snake, o.gem.position)); Note("水の石と、とぐろの中心", Off2(o.waterGem.position, o.Seat)); Note("狙いの点と石か頭", Mathf.Min((o.LockPoint - o.gem.position).magnitude, (o.LockPoint - o.body.Head.position).magnitude));
            if (o.Now == Orochi.Act.Sweep && o.ActTime > .3f) Note("尾の攻撃: 判定の点と尾", Near(o.tail.skin, TailAt(o)));
        }
        if (tale.ryu.Shown)
        {
            if (tale.mio.Shown) Note("龍と澪が同時に見えたコマ", 1); Note("龍 " + r.Doing, 1);
            for (int i = 3; i < 17; i++) { var a = r.bones.First(b => b.name == Spine[i - 1]); var c = r.bones.First(b => b.name == Spine[i]); if (i < 16) Note("龍の骨の折れ(度)", Vector3.Angle(a.position - c.position, c.position - r.bones.First(b => b.name == Spine[i + 1]).position)); float turn = i < 16 ? gauge["龍の骨の折れ(度)"].Last() : 0; if (turn > worst) { worst = turn; where = $"{c.name} {tale.Now} {tale.Beat} {r.Doing} 頭 {tale.ryu.Head.position}"; } if (float.IsNaN(c.position.x)) Note("壊れた骨", 1); }
            if (o.Now == Orochi.Act.Watch && tale.Now == SuikyoStory.Maku.Heart && !Busy() && o.ActTime > 1 && (bool)typeof(SuikyoStory).GetField("pressed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(tale) && Time.frameCount % 9 == 0) { hold = " " + string.Join(" ", new[] { "FrontL", "FrontLPaw", "FrontR", "FrontRPaw", "Chest", "Head" }.Select(n => n + (r.bones.First(b => b.name == n).position - o.Seat))); Note("組みつく龍の手と白蛇", new[] { "FrontLPaw", "FrontRPaw" }.Min(n => Near(snake, r.bones.First(b => b.name == n).position))); }
        }
    }
    static readonly string[] Spine = { "Head", "Neck", "Chest", "Spine01", "Spine02", "Spine03", "Spine04", "Spine05", "Spine06", "Spine07", "Spine08", "Spine09", "Spine10", "Tail0", "Tail1", "Tail2", "Tail3" };
    static float worst; static string where = "", hold = "";
    static Vector3 TailAt(Orochi o) => (Vector3)typeof(Orochi).GetField("tailAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(o);
    static string Say(string n) => gauge.TryGetValue(n, out var L) ? $"平均 {L.Average():F2} 最大 {L.Max():F2} ({L.Count}回)" : "測っていない";
    static float Top(string n) => gauge.TryGetValue(n, out var L) ? L.Max() : float.PositiveInfinity;
    static string Bodies() => string.Join(" ", new[] { "shirohebi", "hebi_tail", "mio_dragon" }.Select(n => n + UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(s => s.sharedMesh && s.sharedMesh.name.Contains(n))));

    // 柱の戦いの途中と、二度目の戦いの途中で、倒れてやり直す
    static IEnumerator<int> LongRetry(string first)
    {
        var o = tale.orochi;
        tale.Jump("Intake"); yield return 5; yield return Do(Walk(new[] { V(-60, 0), V(-55, 5) }, 1)); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 60)); yield return 90; tale.Retry(); yield return 30; yield return Do(Walk(new[] { V(-60, 0), V(-55, 5) }, 1)); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 60)); Check("柱の戦いをやり直せる", o.body.Shown && o.coil.Shown && !o.tail.Shown && !tale.ryu.Shown, $"{Bodies()} 体 {o.body.Shown} 胴 {o.coil.Shown} 尾 {o.tail.Shown} 龍 {tale.ryu.Shown} {tale.Now} {tale.Beat} 道 {o.Trail.Length}");
        tale.Jump("Heart"); yield return Do(Wait(() => Foe.AnyFighting && !Busy(), 60)); yield return 120; tale.Retry(); yield return 5; Check("二度目の戦いをやり直せる", o.body.Shown && tale.ryu.Shown && !tale.mio.Shown && Bodies() == first, Bodies());
    }
    static IEnumerator<int> Long(bool retry)
    {
        tale = UnityEngine.Object.FindFirstObjectByType<SuikyoStory>(); Each = () => { Pump(); Measure(); }; Busy = () => tale.Filming || tale.story.Talking; heard.Clear(); gauge.Clear(); var o = tale.orochi; string first = Bodies();
        Check("絵と骨がそろっている", new[] { o.body.rig.skin, o.tail.skin, o.coil.skin, tale.ryu.rig.skin }.All(s => s.sharedMaterials.All(m => m && m.mainTexture | m.name == "yokai" | m.name == "hebi_mouth") && s.bones.All(b => b)), first);
        if (retry) { yield return Do(LongRetry(first)); Each = null; Busy = null; yield break; }
        tale.Jump("Weir"); yield return 5; yield return Do(Weir_()); yield return Do(Wait(() => tale.Now == SuikyoStory.Maku.Heart, 60)); if (tale.Now != SuikyoStory.Maku.Heart) yield break; yield return Do(Heart_()); yield return Do(Wait(() => tale.Now == SuikyoStory.Maku.Flood, 40)); yield return 30; Check("決着のあと、大蛇は残らない", !o.body.Shown && !o.tail.Shown && !o.coil.Shown && !o.mound.enabled, "");
        foreach (var n in gauge.Keys.OrderBy(k => k)) Debug.Log($"SAKURA {n}: {Say(n)}");
        Check("噛みつきは、見えている口で当たる", Top("噛みついた瞬間: 口の判定と顔") < .6f, Say("噛みついた瞬間: 口の判定と顔")); Check("石は首の面にある", Top("首の石と首の面") < .5f, Say("首の石と首の面")); Check("水の石は、とぐろに隠れない", gauge["水の石と、とぐろの中心"].Min() > 3, ""); Check("尾の攻撃は、見えている尾で当たる", Top("尾の攻撃: 判定の点と尾") < 1.0f, Say("尾の攻撃: 判定の点と尾")); Check("ロックオンは石か頭を狙う", Top("狙いの点と石か頭") < 1.0f, Say("狙いの点と石か頭"));
        Check("龍と澪は、同時に見えない", !gauge.ContainsKey("龍と澪が同時に見えたコマ"), Say("龍と澪が同時に見えたコマ")); Check("龍の骨が折れない", Top("龍の骨の折れ(度)") < 75 && !gauge.ContainsKey("壊れた骨"), Say("龍の骨の折れ(度)") + " " + where); Check("龍は、突進・泳ぐ・漂うを使い分ける", new[] { "Dash", "Swim", "Idle" }.All(n => gauge.ContainsKey("龍 " + n)), ""); Check("龍の爪が、白蛇に届いている", gauge["組みつく龍の手と白蛇"].Average() < .8f, Say("組みつく龍の手と白蛇") + hold);
        // 毎フレームの確保: 姿勢を1コマに 1000 回作り、そのコマの確保の回数を、何もしないコマと比べる
        Each = null; Time.timeScale = 1; var pts = new List<Vector3>(); for (int i = 0; i < 7; i++) pts.Add(new Vector3(i * 3, Mathf.Sin(i), 0));
        o.Appear(true); tale.ryu.Lay(pts, Vector3.left); var rec = Recorder.Get("GC.Alloc"); rec.enabled = true; yield return 3; int plain = rec.sampleBlockCount; var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++) { o.SendMessage("Update"); tale.ryu.Lay(pts, Vector3.left); }
        double ms = watch.Elapsed.TotalMilliseconds / 1000; int most = 0; for (int i = 0; i < 3; i++) { yield return 1; most = Mathf.Max(most, rec.sampleBlockCount); }
        rec.enabled = false; Check("姿勢を作るとき、毎フレームの確保はない", most - plain < 500, $"いつもの確保 {plain} 回、1000 回ぶん足したコマ {most} 回、1回 {ms:F3} ms"); Busy = null;
    }
}
