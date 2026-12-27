// 着せ替えのテスト: 体の一致、着替え、分身、背中の花びら、止めている間の着替え
using System.Collections.Generic; using System.Linq; using UnityEngine; using UniVRM10;
public static partial class PlayCombat
{
    static IEnumerator<int> Clothes()
    {
        yield return 60; Find(); var w = p.GetComponent<Wardrobe>(); var an = p.Anim.animator; if (!p.Session.Playing) p.Session.Begin(); yield return 30;
        float Off() { float m = 0; foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.RightIndexDistal }) { w.Now.TryGetBoneTransform(b, out var t); m = Mathf.Max(m, (t.position - an.GetBoneTransform(b).position).magnitude); } return m; }
        int Seen(int i) => w.looks[i].GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.enabled && r.gameObject.activeInHierarchy);
        float Swing() { float m = 0; foreach (var t in w.Now.GetComponentsInChildren<Transform>()) m = float.IsNaN(t.position.x) ? 99 : Mathf.Max(m, (t.position - p.transform.position).magnitude); return m; }
        Check("最初は和装", w.worn == 1 && Seen(1) == 2 && Seen(0) == 0 && !w.looks[0].enabled, $"{w.worn} {Seen(0)}/{Seen(1)}");
        var view = p.View; void Look(float yaw, float dist) { view.yaw = p.transform.eulerAngles.y + yaw; }
        Look(180, 3); yield return 50; Shot("w_front"); Look(0, 3); yield return 50; Shot("w_back");
        // 動きながら、体の位置が本体とずれないか
        float worst = 0, far = 0; p.Controls.script.move = Vector2.up; for (int i = 0; i < 90; i++) { p.Controls.script.dash = i > 45; yield return 1; worst = Mathf.Max(worst, Off()); far = Mathf.Max(far, Swing()); if (i == 40) Shot("w_walk"); if (i == 85) Shot("w_dash"); }
        p.Controls.script.move = Vector2.zero; p.Controls.script.dash = false; yield return 30;
        for (int c = 0; c < 4; c++) { p.Controls.script.attack = true; yield return 1; p.Controls.script.attack = false; for (int i = 0; i < 22; i++) { yield return 1; worst = Mathf.Max(worst, Off()); far = Mathf.Max(far, Swing()); if (i == 8) Shot("w_slash" + c); } }
        Check("体が本体と一致", worst < .001f, $"最大 {worst * 1000:F2}mm"); Check("髪と袖が飛ばない", far < 2.6f, $"最大 {far:F2}m");
        // 背中の花びらは紋の数だけ灯る
        var key = ExpressionKey.CreateCustom("gauge"); p.Combat.Gain(3); yield return 90; float g = w.Now.Runtime.Expression.GetWeight(key); Check("花びらが3枚灯る", Mathf.Abs(g - p.Combat.Crest / 5) < .01f && g >= .6f, $"{g:F2} 紋 {p.Combat.Crest:F1}"); Look(0, 2); yield return 30; Shot("w_petal3");
        IEnumerable<int> Near(string n, float side, float dist, float high) { for (int i = 0; i < 25; i++) { var o = p.transform; view.Stage(o.position + Quaternion.Euler(0, side, 0) * o.forward * dist + Vector3.up * high, o.position + Vector3.up * high * .92f, 34, 99); yield return 1; } Shot(n); }
        foreach (var x in Near("x_petal3", 180, 1.6f, 1.1f)) yield return x; foreach (var x in Near("x_left", -90, 2.6f, 1f)) yield return x; foreach (var x in Near("x_front", 0, 2.8f, 1f)) yield return x; foreach (var x in Near("x_quarter", -140, 2.6f, 1f)) yield return x;
        p.Combat.Gain(5); yield return 90; Check("満開", w.Now.Runtime.Expression.GetWeight(key) == 1, $"{w.Now.Runtime.Expression.GetWeight(key):F2}"); Shot("w_petal5"); foreach (var x in Near("x_petal5", 180, 1.6f, 1.1f)) yield return x;
        // 分身も同じ服か。着替えても残るか
        var m = p.Combat.Mirror.images[0]; m.Appear(p.transform.position + p.transform.right * 1.3f, p.transform.rotation, new List<(Cut, float)>(), null, p.Combat.Mirror, 0); yield return 25; int On(int i) => m.outfits[i].skins.Count(r => r.enabled); Check("分身も和装", On(1) == 2 && On(0) == 0, $"{On(0)}/{On(1)}"); Shot("w_image");
        w.SetOutfit(0); yield return 1; Check("着替えた", Seen(0) == 2 && Seen(1) == 0 && w.looks[0].enabled && Off() < .001f, $"{Seen(0)}/{Seen(1)}"); Check("分身も着替える", On(0) == 2 && On(1) == 0, $"{On(0)}/{On(1)}"); yield return 25; Shot("w_old"); m.Scatter(true); w.SetOutfit(1); Check("消えた分身は現れない", On(0) + On(1) == 0, $"{On(0)}/{On(1)}");
        // 奥義の大勢も、着替えたら写し直す
        int V(int i) { w.SetOutfit(i); var s = m.Capture("ArmedMove", 0); int n = s.vertexCount; UnityEngine.Object.Destroy(s); return n; } int v0 = V(0), v1 = V(1); Check("奥義の姿も服ごと", v0 != v1 && v0 > 10000 && v1 > 10000, $"{v0} / {v1}");
        // 止めている間に着替える
        p.Session.Pause(); yield return 5; w.SetOutfit(0); yield return 5; Check("止めたまま着替える", Seen(0) == 2 && !w.looks[0].enabled && Off() < .001f, $"{w.looks[0].enabled}"); w.SetOutfit(1); yield return 5; Check("止めたまま戻す", Seen(1) == 2 && !w.looks[1].enabled && Off() < .001f, $"{Off() * 1000:F2}mm"); p.Session.Begin(); far = 0; for (int i = 0; i < 60; i++) { yield return 1; far = Mathf.Max(far, Swing()); } Check("再開後も髪が飛ばない", w.looks[1].enabled && far < 2.6f, $"{far:F2}m");
        // 何度も替える
        for (int i = 0; i < 40; i++) { w.SetOutfit(i % 2); yield return 1; } yield return 20; Check("くり返し着替えても破綻しない", w.worn == 1 && Swing() < 2.6f && Off() < .001f, $"{Swing():F2}m");
        foreach (var bad in new[] { -3, 9 }) w.SetOutfit(bad); Check("範囲外の番号", w.worn == 1, $"{w.worn}"); Check("合図の受け手は1つ", p.GetComponents<MonoBehaviour>().Count(c => c.GetType().GetMethod("SetOutfit") != null) == 1, "SetOutfit");
        // 水の中のつぐみ
        Check("水の中のつぐみも和装", w.twin[1].skins.All(r => r.enabled) && !w.twin[0].skins.Any(r => r.enabled), "");
        // 近くの顔
        view.Stage(p.transform.position + p.transform.forward * 1.1f + Vector3.up * 1.42f, p.transform.position + Vector3.up * 1.38f, 34, 99); for (int i = 0; i < 40; i++) { view.Stage(p.transform.position + p.transform.forward * 1.1f + Vector3.up * 1.42f, p.transform.position + Vector3.up * 1.38f, 34, 99); yield return 1; } Shot("w_face");
    }
}
