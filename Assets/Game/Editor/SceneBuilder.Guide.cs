using System; using System.Collections.Generic; using System.Linq; using UnityEngine;

public static partial class SceneBuilder
{
    // 第二章の案内。道は地形と同じ suikyo.json から取り、足りない所だけ点を足す
    static Guide Lead(Suikyo ch, Shutter shutter, Swing bridge, SuikyoPlan plan, Func<string, Vector3> at, Func<float, float, float> ground)
    {
        Vector3 G3(float x, float z) => new Vector3(x, ground(x, z), z);
        Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        Vector3[] Raw(float[] w) => Enumerable.Range(0, w.Length / 3).Select(i => new Vector3(w[i * 3], w[i * 3 + 1], w[i * 3 + 2])).ToArray();
        Vector3[] Road(string n, bool back = false) { var w = Raw(plan.paths.First(q => q.name == n).p); return back ? w.Reverse().ToArray() : w; }
        Vector3[] Join(params IEnumerable<Vector3>[] parts) => parts.SelectMany(q => q).ToArray();
        Vector3[] One(params Vector3[] p) => p;
        var none = new Vector3[0]; var stones = new List<Vector3>();
        for (int i = 0; i + 1 < plan.stones.Length; i += 2) stones.Add(P(plan.stones[i], 2.2f, plan.stones[i + 1]));
        for (int i = 0; i + 1 < plan.steady.Length; i += 2) stones.Add(P(plan.steady[i], 2.4f, plan.steady[i + 1]));
        var hop = stones.OrderBy(v => v.x * .83f + v.z * .56f);
        var hill = at("p02"); var village = at("p03"); var marsh = at("p05"); var cloister = at("p06"); var shrine = at("p07"); var gate = at("p09"); var door = shutter.transform.position;
        var upper = P(95, 5.4f, 12.6f); var cross = One(upper, P(92.4f, 5.6f, 13.35f), P(84.5f, 6.2f, 13.5f), P(78, 6.2f, 12));
        var climb = One(P(86, 2.8f, 1), P(90, 2.8f, .9f), P(95, .95f, .9f), P(109.7f, .95f, .9f), P(109.7f, .95f, 13.3f), P(104.5f, .95f, 13.35f), P(96.6f, 5.4f, 13.35f), upper);
        var home = Join(One(P(70.8f, 8.1f, 80.4f), P(68, 8.1f, 84)), Road("gate", true), Road("pier", true), One(P(-62.7f, 4, 67.8f), P(-74, 4.2f, 60.5f)), Road("home", true), One(village, G3(-109.6f, 26.5f)));
        var lake = One(P(-73, 3, 29), P(-60, 2.4f, 27), P(-34, 2.4f, 14), P(-12, 2.4f, 6), P(2.6f, 3, 9.6f));

        var all = new (string name, Vector3[] way)[]
        {
            ("sando", Join(Road("sando").Where(p => p.z < -98), One(P(-5.15f, door.y, -96.6f)))),
            ("shutter", Join(One(P(-5.15f, door.y, -96.6f), G3(-6.2f, -104), G3(-7.5f, -109)), Road("under"))),
            ("hill", Join(One(P(-4.3f, door.y, -91)), Road("sando").Where(p => p.z > -90), One(hill))),
            ("village", Join(One(hill), Road("west"), One(P(-108, 5.7f, 6), G3(-108, 16), village))),
            ("bed", Join(One(village), Road("down"))),
            ("intake", Join(Road("intake"), One(ch.pack.arena))),
            ("marsh", Join(One(ch.pack.arena), Road("intake", true), Road("bed"), One(marsh))),
            ("cloister", Join(One(marsh), hop, One(G3(77, -7)), One(cloister))),
            ("bridge", Join(climb, One(P(96.6f, 5.4f, 9.4f), P(98.4f, 3.3f, 9.4f), P(102.6f, .95f, 8.2f)))),
            ("shrine", Join(One(P(102.6f, .95f, 8.2f), P(99, .95f, 5.3f), P(95.6f, .95f, 5.3f), P(95.5f, .95f, 1)), climb.Skip(3), cross.Skip(1), Road("shore"), Road("causeway"), One(shrine))),
            ("gate", Join(One(shrine), Raw(plan.tunnel), One(gate))),
            ("sluice", Join(One(gate), Road("gate").Where(p => p.x > gate.x), One(P(68, 8.1f, 84), P(70.8f, 8.1f, 80.4f)))),
            ("feast", home),
            ("calm", Join(One(village, G3(-103, 24)), Road("dock"), lake, One(G3(3.4f, 13.6f)))),
            ("back", Join(One(G3(3.4f, 13.6f)), lake.Reverse(), Road("dock", true), One(G3(-101, 27), G3(-108, 16), P(-108, 5.7f, 6), P(-108, 5.7f, -6), G3(-106, -22)), Road("bank", true), One(G3(-18, -75), hill))),
            ("end", none),
            // ここから下は、物語の進行(SuikyoStory)が名前で選ぶ目的
            ("mill", One(village, G3(-103, 18))),
            ("thieves", none),
            ("river", One(G3(-66, -13), G3(-62.6f, -6.4f))),
            ("intake2", Join(One(G3(-64, -8)), Road("intake"), One(P(-50, .95f, 9)))),
            ("tail", none), ("gem", none), ("lesson", none), ("stake", none), ("bamboo", none), ("bout", none), ("align", none), ("rope2", none), ("heart", none), ("party", none), ("quell", none),
            ("slope", One(G3(-71.6f, 2.2f), G3(-74.8f, 7.8f), G3(-79, 13.6f), G3(-84, 16.8f), G3(-91.5f, 18.6f))),
            ("marsh2", Join(One(G3(-103, 18)), Road("down"), Road("bed"), One(marsh))),
            ("view", Join(One(P(102.6f, .95f, 8.2f), P(99, .95f, 5.3f), P(95.6f, .95f, 5.3f), P(95.5f, .95f, 1)), climb.Skip(3), cross.Skip(1))),
            ("pier", Join(One(gate), Road("pier", true), One(P(-61.4f, 4.0f, 68.6f)))),
            ("side", Join(One(P(-61.4f, 4.0f, 68.6f)), Road("pier"), One(gate), Road("gate").Where(p => p.x > gate.x && p.x < 16), One(G3(17, 80.6f)))),
            ("pool", Join(One(G3(17, 80.6f)), Road("gate").Where(p => p.x > 18), One(G3(64, 88)))),
            ("rope", One(G3(64, 88), P(68, 8.1f, 84), P(69.5f, 8, 81.5f), P(77, 8, 75))),
            ("home2", Join(home.Take(home.Length - 1), One(G3(-103, 18)))),
            ("boat", Join(One(G3(-88, 27.6f)), Road("dock"), lake, One(G3(4.0f, 13.9f)))),
        };
        var g = new GameObject("案内").AddComponent<Guide>();
        g.chapter = ch; g.shutter = shutter; g.bridge = bridge;
        g.goals = all.Select(q => new Guide.Goal { name = q.name, text = Tex("ui_goal_" + (q.name == "marsh2" ? "marsh" : q.name)), way = q.way }).ToArray();
        g.tips = new[] { "door", "door_keys", "stones", "deck", "deck_keys", "court", "court_lost", "back" }.Select(n => new Guide.Tip { name = n, text = Tex("ui_tip_" + n) }).ToArray();
        // 導きの灯り: 敵の青い狐火と取り違えないよう、桜色にする
        var mat = Mat("guide_light", "Fx", ("_Mode", 0f), ("_Color", C(1.9f, .42f, .95f)), ("_Core", C(2.2f, 1.6f, 1.5f)), ("_Speed", .7f));
        g.lights = Enumerable.Range(0, 5).Select(i => MeshObj("導きの灯り", Save(Cards(new[] { (Vector3.zero, new Vector2(.62f, .86f), i * .19f, 1f) }), "guide_light" + i), mat, NoReflect).transform).ToArray();
        foreach (var l in g.lights) l.SetParent(g.transform, false);
        return g;
    }
}
