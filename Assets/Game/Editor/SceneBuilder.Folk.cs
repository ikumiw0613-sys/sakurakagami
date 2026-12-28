// 第一章: 桜に住む妖怪たち・桜の封の縄・討伐のあとの開花を置く
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SceneBuilder
{
    static void Folks(PlayerController pc, SakuraWorld world, Layout lay)
    {
        var duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        var story = duel.story;
        var folk = new GameObject("Folk").AddComponent<Folk>();
        var seal = new GameObject("Seal").AddComponent<Seal>();
        var bloom = new GameObject("FullBloom").AddComponent<FullBloom>();

        // 社の広場の桜。いちばん大きな木(sakura2)が、妖怪たちのすみか
        var trees = lay.items.Where(i => i.name.StartsWith("sakura")).SelectMany(i => Enumerable.Range(0, i.p.Length / 5).Select(q => (kind: i.name, at: new Vector3(i.p[q * 5], i.p[q * 5 + 1], i.p[q * 5 + 2]), turn: i.p[q * 5 + 3], s: i.p[q * 5 + 4])))
            .Where(t => t.at.y < 1).OrderBy(t => (t.at - new Vector3(-12.2f, 0, -1.2f)).sqrMagnitude).ToArray();
        var tree = trees[0].at;
        folk.tree = new Vector3(tree.x, 0, tree.z);

        // 縄は幹の太さに合わせる
        seal.view = pc.GetComponent<PlayerCamera>().cam.transform;
        seal.ropes = trees.Select(t =>
        {
            var g = Put("seal_rope", t.at, t.turn + 40, 1, seal.transform, false);
            var (mid, r) = Trunk(t.kind, 1.45f / t.s);
            g.transform.position = t.at + Quaternion.Euler(0, t.turn, 0) * mid * t.s;
            g.transform.localScale = new Vector3(r * t.s * 1.02f, Mathf.Max(.75f, r * t.s), r * t.s * 1.02f);
            return g.transform;
        }).ToArray();

        Kodama Make(string model, string name, Vector3 at, float turn, float size, bool solid)
        {
            var (g, bones, skin) = Skinned("kodama_" + model, name, new Bounds(new Vector3(0, .6f, 0), new Vector3(1.6f, 1.8f, 1.6f)));
            g.transform.SetParent(folk.transform, true);
            g.transform.SetPositionAndRotation(new Vector3(at.x, 0, at.z), Quaternion.Euler(0, turn, 0));
            var k = g.AddComponent<Kodama>();
            k.bones = bones;
            k.size = size;
            if (!solid) return k;
            g.layer = Layers.Unseen;   // つぐみは通り抜けないが、カメラは邪魔されない
            var c = g.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0, .5f, 0);
            c.radius = .34f;
            c.height = 1.1f;
            return k;
        }
        folk.mame = Make("mame", "マメ", tree + new Vector3(1.55f, 0, -.95f), 100, .56f, true);
        folk.mino = Make("mino", "ミノ", tree + new Vector3(2.15f, 0, -.25f), 205, .66f, true);
        folk.uro = Make("uro", "ウロ", tree + new Vector3(1.85f, 0, -2.15f), 80, .80f, true);
        folk.stand = tree + new Vector3(3.9f, 0, -1.15f);
        folk.stand.y = 0;
        folk.shore = new Vector3(-5.9f, 0, 1.05f);
        folk.shoreCamera = new Vector3(-5.2f, .95f, 5.7f);
        folk.lantern = new Vector3(1.3f, 0, 17.5f);
        folk.hide = new Vector3(1.3f, 0, 17.5f) + new Vector3(-.72f, 0, .55f);
        // 名のない仲間。大きな桜の根もとと、広場のほかの桜の下で眠っている
        var rest = new List<Kodama>();
        var kinds = new[] { "mino", "mame", "uro", "mame" };
        foreach (var (at, turn, i) in new[] { (tree + new Vector3(1.30f, 0, .85f), 62f, 1), (tree + new Vector3(.95f, 0, 1.45f), 28f, 0), (tree + new Vector3(.70f, 0, -1.75f), 150f, 3) }) rest.Add(Make(kinds[i], "眠る子", at, turn, .5f + .05f * i, false));
        foreach (var t in trees.Skip(1).Where(t => (t.at - new Vector3(3, 0, 2)).magnitude < 26).Take(3))
            for (int i = 0; i < 2; i++)
            {
                var d = Quaternion.Euler(0, i * 62 - 31, 0) * (new Vector3(0, 0, 2) - new Vector3(t.at.x, 0, t.at.z)).normalized;
                rest.Add(Make(kinds[i], "眠る子", t.at + d * (Trunk(t.kind, .4f).r * t.s + .42f), Quaternion.LookRotation(d).eulerAngles.y, .52f + .06f * i, false));
            }
        folk.others = rest.ToArray();
        // 顔が隠れないよう、根もとの草を分ける
        foreach (var grass in UnityEngine.Object.FindObjectsByType<Scatter>(FindObjectsSortMode.None).SelectMany(x => x.sets).Where(x => x.mesh && x.mesh.name.Contains("grass")))
            grass.m = grass.m.Where(q => new Vector2(q.m03 - tree.x - 2.1f, q.m23 - tree.z + .7f).magnitude > 2.2f).ToArray();

        folk.player = bloom.player = pc;
        folk.story = bloom.story = story;
        folk.hud = duel.hud;
        folk.atori = story.atori;
        folk.seal = bloom.seal = duel.seal = seal;
        bloom.fox = duel.fox;
        bloom.folk = duel.folk = story.folk = folk;
        duel.bloom = story.bloom = bloom;
        duel.fox.spirit = Mat("spirit", "Ghost", ("_Color", C(.50f, .38f, .52f)), ("_Rim", C(2.6f, 2.0f, 2.3f)), ("_Petal", C(2.6f, 1.0f, 1.5f)), ("_Body", .50f));
        Debug.Log($"SAKURA 桜の封 {seal.ropes.Length} 本、眠る子 {rest.Count} 体");
    }

    // 高さ h での幹の中心と太さ(モデルの中の寸法)
    static (Vector3 mid, float r) Trunk(string kind, float h)
    {
        var info = Info(kind);
        var d = MeshData(M + kind + ".smsh");
        var ring = d.t[Array.IndexOf(info.materials, "bark")].Select(i => d.p[i]).Where(p => Mathf.Abs(p.y - h) < .22f && new Vector2(p.x, p.z).magnitude < 1.3f).ToArray();
        if (ring.Length < 6) return (new Vector3(0, h, 0), .5f);
        var mid = ring.Aggregate(Vector3.zero, (a, b) => a + b) / ring.Length;
        mid.y = h;
        var far = ring.Select(p => new Vector2(p.x - mid.x, p.z - mid.z).magnitude).OrderBy(x => x).ToArray();
        return (mid, far[far.Length * 9 / 10]);
    }
}
