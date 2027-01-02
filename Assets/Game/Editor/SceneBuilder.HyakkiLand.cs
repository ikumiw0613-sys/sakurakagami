// 第三章の地形と草木。道の折れ線と高さ、川の線、地域の中心から、高さの地図を作る。道を直すときは Roads を、地域の色を直すときは Lands を変える
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
using Random = UnityEngine.Random; using Map = HyakkiMap;
public static partial class SceneBuilder
{
    class Lane { public string name; public float half; public Vector3[] p; public bool bare = true; }
    class Land { public string name; public Vector3 at; public float reach; public Color turf; public float litter; }
    const float LandHalf = 300, LandStep = 2.5f;
    static Vector3 P3(float x, float y, float z) => new Vector3(x, y, z);

    static readonly Lane[] Roads =
    {
        new Lane { name = "下の道", half = 3.2f, p = new[] { P3(246, 44.5f, -278), P3(236, 45, -267), Map.Start, P3(226, 45.7f, -251), Map.StairFoot } },
        new Lane { name = "石段", half = 2.6f, p = new[] { Map.StairFoot, Map.StairTop } },
        new Lane { name = "峠道", half = 3.2f, p = new[] { Map.StairTop, Map.Top, P3(190, 66, -207), Map.Branch, P3(168, 66, -190), Map.Tea } },
        new Lane { name = "並木", half = 3.6f, p = new[] { Map.Tea, Map.View, P3(134, 61.5f, -162), P3(116, 55, -144), P3(106, 50.4f, -134), Map.White, P3(91, 48.6f, -117), P3(83, 45, -107), P3(74, 40, -90), P3(67, 34, -72), P3(60, 28, -50), P3(54, 25.2f, -40), Map.Gate } },
        new Lane { name = "崩れ道", half = 2.5f, p = new[] { Map.Tea, P3(168, 66, -170), P3(177, 65.5f, -154), Map.Dosojin, P3(181, 63, -124), Map.CliffTop } },
        new Lane { name = "足場への道", half = 1.7f, p = new[] { Map.Dosojin, P3(194, 62, -130), P3(201, 58, -118), P3(200, 54, -107), Map.Ledge } },
        new Lane { name = "橇の坂", half = 7.5f, bare = false, p = new[] { Map.CliffTop + P3(-2, 0, 2), Map.Slide[0], Map.Slide[1], Map.Slide[2], Map.Slide[3], Map.Slide[4], Map.Below } },
        new Lane { name = "里への道", half = 3.2f, p = new[] { Map.Below, P3(75, 28.8f, -46), P3(65, 26.6f, -41), P3(55, 24.7f, -35), Map.Gate } },
        new Lane { name = "里の大通り", half = 3.6f, p = new[] { Map.Gate, P3(28, 24.2f, -18), Map.Plaza } },
        new Lane { name = "屋敷への坂", half = 2.6f, p = new[] { Map.Plaza, P3(-4, 24.5f, 14), P3(-7, 29.6f, 28), P3(-8, 30, 33) } },
        new Lane { name = "西の道", half = 3, p = new[] { Map.Plaza, P3(-30, 23.8f, -8), P3(-58, 16, -20), P3(-80, 8, -30), P3(-94, 5.4f, -36) } },
        new Lane { name = "平原の道", half = 2.6f, p = new[] { P3(-126, 5.4f, -48), P3(-150, 5, -56), Map.Plain, P3(-216, 5.5f, -84), P3(-244, 8, -70) } },
        new Lane { name = "平原の脇道", half = 1.8f, p = new[] { P3(-190, 5, -70), P3(-182, 5, -44), P3(-204, 6, -22), P3(-226, 8, -34), P3(-244, 8, -70) } },
        new Lane { name = "北の道", half = 2.6f, p = new[] { P3(4, 24, 8), P3(18, 24.5f, 28), P3(14, 29, 54), P3(6, 36, 88), P3(22, 46, 130), P3(21, 55.4f, 157), Map.Mine } },
        new Lane { name = "鉱山の奥", half = 2.6f, p = new[] { Map.Mine, P3(23, 56.3f, 178), P3(31, 63.6f, 195), Map.Crater } },
        new Lane { name = "東の道", half = 2.6f, p = new[] { Map.Plaza, P3(38, 24, 8), P3(60, 23.5f, 14), P3(92, 22, 28), P3(132, 20, 44), P3(164, 20.5f, 54), Map.Bamboo } },
        new Lane { name = "竹林の奥", half = 1.9f, p = new[] { Map.Bamboo, P3(208, 22, 74), Map.Clearing, P3(198, 23, 108), P3(172, 22, 96), P3(164, 20.5f, 54) } },
        new Lane { name = "南の道", half = 2.5f, p = new[] { P3(6, 24, -8), P3(8, 23.8f, -46), P3(-3, 26, -90), P3(-13, 28, -128), Map.Gorge } },
        new Lane { name = "峡の南", half = 2.4f, p = new[] { Map.GorgeSouth, P3(-22, 29, -244), P3(-6, 32, -262) } },
        new Lane { name = "棚道", half = 1.8f, p = new[] { Map.Gorge, P3(-36, 23.5f, -152), P3(-53, 16.5f, -145), P3(-66, 9, -138), P3(-74, 2.4f, -130) } },
        new Lane { name = "城への道", half = 3.4f, p = new[] { P3(-30, 23.8f, -8), P3(-52, 21, 8), P3(-74, 17, 30), P3(-88, 16, 66), P3(-92, 16, 104), Map.BridgeEast } },
        new Lane { name = "大手道", half = 3.4f, p = new[] { P3(-146, 16, 130), Map.CastleGate, P3(-186, 22.5f, 118), P3(-208, 28, 126), P3(-214, 35.6f, 146), Map.Castle } },
        new Lane { name = "上の宮の道", half = 2.4f, p = new[] { Map.Castle, P3(-206, 36.4f, 190), P3(-196, 42, 204), P3(-206, 49, 218), P3(-222, 56, 222), P3(-230, 59.6f, 226), Map.Shrine } },
    };
    /// <summary>確認用: 道の名前と、その折れ線</summary>
    public static IEnumerable<string> RoadNames => Roads.Select(r => r.name);
    public static Vector3[] RoadLine(string name) => Roads.First(r => r.name == name).p;
    // 平らに広げる所 (中心、半径)
    static readonly (Vector3 at, float r)[] Flats = { (Map.Tea, 11), (Map.View, 5), (Map.White, 7), (Map.CliffTop, 4), (Map.Ledge, 3), (Map.Below, 10), (Map.Gate, 9), (Map.Plaza, 14), (Map.Hall, 12), (Map.Plain, 40), (P3(-218, 5.5f, -96), 26), (Map.Mine, 10), (Map.Crater, 12), (Map.Clearing, 11), (Map.Bamboo, 9), (Map.Gorge, 7), (Map.GorgeSouth, 7), (P3(-6, 32, -262), 6), (Map.BridgeEast, 7), (Map.CastleGate, 8), (Map.Castle, 24), (Map.Shrine, 10), (Map.Start, 5) };
    // 川の線。水面は y=0
    static readonly Vector2[] River = { new Vector2(-70, 320), new Vector2(-92, 220), new Vector2(-118, 130), new Vector2(-114, 40), new Vector2(-110, -42), new Vector2(-106, -110), new Vector2(-78, -165), new Vector2(-26, -188), new Vector2(50, -192), new Vector2(66, -215), new Vector2(74, -320) };
    static readonly Land[] Lands =
    {
        new Land { name = "pass", at = P3(140, 0, -170), reach = 100, turf = C(.62f, .50f, .24f), litter = .62f },
        new Land { name = "village", at = P3(0, 0, 0), reach = 62, turf = C(.66f, .62f, .30f), litter = .34f },
        new Land { name = "plain", at = P3(-195, 0, -60), reach = 72, turf = C(1.00f, .74f, .24f), litter = 0 },
        new Land { name = "bamboo", at = P3(190, 0, 70), reach = 74, turf = C(.50f, .40f, .28f), litter = .50f },
        new Land { name = "mine", at = P3(20, 0, 180), reach = 66, turf = C(.34f, .33f, .33f), litter = 0 },
        new Land { name = "gorge", at = P3(-20, 0, -185), reach = 72, turf = C(.44f, .52f, .32f), litter = .08f },
        new Land { name = "castle", at = P3(-180, 0, 140), reach = 66, turf = C(.60f, .46f, .26f), litter = .72f },
        new Land { name = "shrine", at = P3(-240, 0, 226), reach = 40, turf = C(.90f, .76f, .32f), litter = .80f },
    };

    static float Segment(Vector2 p, Vector2 a, Vector2 b, out float t) { var d = b - a; t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return (p - a - d * t).magnitude; }
    static float S01(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
    static float RiverAway(Vector2 p) { float best = 1e9f; for (int i = 0; i + 1 < River.Length; i++) best = Mathf.Min(best, Segment(p, River[i], River[i + 1], out _)); return best; }
    /// <summary>いちばん近い道(平らな所を含む)までの、縁からの距離と、その高さ。bare は土の見える道だけを数える</summary>
    static (float away, float high, float bare) RoadAt(Vector2 p)
    {
        float away = 1e9f, bare = 1e9f, sum = 0, all = 0;
        void Take(float d, float y, float firm = .6f) { float w = 1 / Mathf.Pow(Mathf.Max(d, 0) + firm, 4); sum += y * w; all += w; away = Mathf.Min(away, d); }
        foreach (var r in Roads) for (int i = 0; i + 1 < r.p.Length; i++) { float d = Segment(p, V2(r.p[i]), V2(r.p[i + 1]), out var t) - r.half; Take(d, Mathf.Lerp(r.p[i].y, r.p[i + 1].y, t)); if (r.bare) bare = Mathf.Min(bare, d); }
        foreach (var (at, r) in Flats) Take((p - V2(at)).magnitude - r, at.y, .35f);
        return (away, sum / all, bare);
    }
    static Vector2 V2(Vector3 v) => new Vector2(v.x, v.z);
    static float Hills(Vector2 p) => (Mathf.PerlinNoise(p.x * .017f + 7.3f, p.y * .017f + 2.1f) - .36f) * 22 + (Mathf.PerlinNoise(p.x * .052f + 1.7f, p.y * .052f + 9.4f) - .5f) * 5;

    static float Height(float x, float z)
    {
        var p = new Vector2(x, z); var (away, high, _) = RoadAt(p);
        float wild = S01(1.5f, 34, away), h = high + Hills(p) * wild * Mathf.Lerp(.22f, 1, S01(44, 70, p.magnitude));   // 里の中は、家を建てられるくらい穏やか
        h += (Mathf.PerlinNoise(x * .21f, z * .21f) - .5f) * .5f * S01(.5f, 4, away);   // 道の外の、小さなでこぼこ
        float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - (LandHalf - 24);           // 端は、越えられない山
        if (edge > 0) h += Mathf.Pow(edge / 24, 1.4f) * 46 * S01(0, 10, away);
        float river = RiverAway(p); bool gorge = z < -120; float bank = Mathf.Lerp(3.5f, gorge ? 9 : Mathf.Lerp(20, 30, S01(-20, 40, z)), S01(0, 10, away));   // 道の際では、岸が切り立つ
        if (river < 11 + bank) h = Mathf.Lerp(-3.2f, Mathf.Max(h, 1.4f), gorge ? S01(8, 11 + bank, river) : Mathf.Pow(Mathf.InverseLerp(8, 11 + bank, river), 1.25f));
        // 垂れた吊り橋の下だけ、崖のふちを削る
        if (Segment(p, new Vector2(-20.9f, -158.6f), new Vector2(-29.2f, -219.5f), out var s) < 5 && s > 0 && s < 1) h = Mathf.Min(h, 27 - 12.8f * s * (1 - s) - 1.3f * S01(0, .05f, Mathf.Min(s, 1 - s)));
        return h;
    }

    static float[] Blend(Vector2 p) { var w = Lands.Select(l => Mathf.Exp(-(p - V2(l.at)).sqrMagnitude / (l.reach * l.reach)) + 1e-6f).ToArray(); float s = w.Sum(); for (int i = 0; i < w.Length; i++) w[i] /= s; return w; }
    static string LandAt(Vector2 p) { var w = Blend(p); return Lands[Array.IndexOf(w, w.Max())].name; }

    /// <summary>地面。8x8 に分け、名前を hyakki_ground で始める(滑る崖の判定に使う)</summary>
    static void HyakkiGround(Transform par)
    {
        int n = Mathf.RoundToInt(LandHalf * 2 / LandStep), part = n / 8; var H = new float[n + 3, n + 3];        for (int j = 0; j < n + 3; j++) for (int i = 0; i < n + 3; i++) H[i, j] = Height(-LandHalf + (i - 1) * LandStep, -LandHalf + (j - 1) * LandStep);
        // 道と広場の継ぎ目の角を、ならす
        for (int k = 0; k < 2; k++) { var S = (float[,])H.Clone(); for (int j = 1; j < n + 2; j++) for (int i = 1; i < n + 2; i++) H[i, j] = S[i, j] * .4f + (S[i - 1, j] + S[i + 1, j] + S[i, j - 1] + S[i, j + 1]) * .15f; }
        landH = H;   // 峠の作り直し(HyakkiPass)でも使う
        for (int a = 0; a < 8; a++) for (int b = 0; b < 8; b++)
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var K = new List<Color>(); var U = new List<Vector2>(); var T = new List<int>();
            for (int j = 0; j <= part; j++) for (int i = 0; i <= part; i++)
            {
                int gi = a * part + i + 1, gj = b * part + j + 1; float x = -LandHalf + (gi - 1) * LandStep, z = -LandHalf + (gj - 1) * LandStep; var p = new Vector2(x, z);
                V.Add(new Vector3(x, H[gi, gj], z)); N.Add(new Vector3(H[gi - 1, gj] - H[gi + 1, gj], LandStep * 2, H[gi, gj - 1] - H[gi, gj + 1]).normalized);
                var w = Blend(p); var c = Color.black; float litter = 0; for (int k = 0; k < w.Length; k++) { c += Lands[k].turf * w[k]; litter += Lands[k].litter * w[k]; }
                var (_, _, bare) = RoadAt(p); float patch = Mathf.PerlinNoise(x * .06f + 31, z * .06f + 5), dirt = Mathf.Max(S01(.9f, -.9f, bare) * .95f, w[4] * .30f, S01(.62f, .8f, patch) * .35f);
                // 里の広場は踏み固めた土。平原の奥は、水を落とした田のあぜ
                dirt = Mathf.Max(dirt, S01(17, 9, (p - V2(Map.Plaza)).magnitude) * .9f); c.a = 1; K.Add(c * (.86f + .28f * patch)); K[^1] = new Color(K[^1].r, K[^1].g, K[^1].b, 1); U.Add(new Vector2(dirt, litter * (.55f + .9f * Mathf.PerlinNoise(x * .09f, z * .09f + 40))));
                if (i < part && j < part) { int q = V.Count - 1, r = q + part + 1; bool turn = Mathf.Abs(H[gi, gj] - H[gi + 1, gj + 1]) > Mathf.Abs(H[gi + 1, gj] - H[gi, gj + 1]); T.AddRange(turn ? new[] { q, r, q + 1, q + 1, r, r + 1 } : new[] { q, r, r + 1, q, r + 1, q + 1 }); }
            }
            var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetColors(K); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds(); var name = $"hyakki_ground_{a}{b}"; m = Save(m, name); var g = MeshObj(name, m, mats["hyakki_field"]); g.transform.SetParent(par, true); g.AddComponent<MeshCollider>().sharedMesh = m; g.isStatic = true;
        }
    }

    /// <summary>川。流れに沿った帯を水面に敷く</summary>
    static void HyakkiRiver(Transform par)
    {
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>(); var line = new List<Vector2>();
        for (int i = 0; i + 1 < River.Length; i++) for (float t = 0; t < 1; t += .1f) line.Add(Spline(River, i, t)); line.Add(River[^1]);
        float run = 0; for (int i = 0; i < line.Count; i++) { var d = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized; var s = new Vector2(d.y, -d.x) * 24; if (i > 0) run += (line[i] - line[i - 1]).magnitude; foreach (int k in new[] { -1, 1 }) { V.Add(new Vector3(line[i].x + s.x * k, 0, line[i].y + s.y * k)); N.Add(Vector3.up); U.Add(new Vector2(k * .5f + .5f, run / 24)); } if (i > 0) { int q = V.Count - 4; T.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 }); } }
        var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); if (Vector3.Cross(V[T[1]] - V[T[0]], V[T[2]] - V[T[0]]).y < 0) { T.Reverse(); m.SetTriangles(T, 0); } m.RecalculateBounds(); MeshObj("川の水", Save(m, "hyakki_river"), mats["hyakki_water"], WaterL).transform.SetParent(par, true);
    }
    static Vector2 Spline(Vector2[] L, int i, float t) { Vector2 a = L[Mathf.Max(0, i - 1)], b = L[i], c = L[i + 1], d = L[Mathf.Min(L.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }

    // ---- 草木 ----
    /// <summary>地面の点。道や建物から離れた、急でない所だけを返す</summary>
    static bool Ground3(float x, float z, out RaycastHit hit) => Physics.Raycast(new Vector3(x, 220, z), Vector3.down, out hit, 300, 1, QueryTriggerInteraction.Ignore) && hit.collider.name.StartsWith("hyakki_ground");

    static Scatter HyakkiPlants()
    {
        var seeds = new Dictionary<string, List<(Vector3, float, float)>>(); void Plant(string kind, Vector3 p, float s) { if (!seeds.TryGetValue(kind, out var l)) seeds[kind] = l = new List<(Vector3, float, float)>(); l.Add((p, Random.value * 360, s)); }
        bool Keep(Vector3 p, float gap) { var q = V2(p); foreach (var (at, r) in new[] { (Map.White, 13f), (Map.Ledge, 5f), (Map.CliffTop, 6f), (Map.Crater, 20f), (Map.Castle, 27f), (Map.Shrine, 15f), (Map.Hall, 14f), (Map.Below, 13f) }) if ((q - V2(at)).magnitude < r + gap) return false; return true; }
        // 茶屋の見晴らしから城までの眺めを、木でふさがない
        bool Blocks(Vector3 p) { Vector3 eye = Map.View + Vector3.up * 2, far = Map.Castle + Vector3.up * 6; float d = Segment(V2(p), V2(eye), V2(far), out var t); return d < 11 + t * 60 && p.y + 13 > Mathf.Lerp(eye.y, far.y, t); }
        // 木。地域ごとに、木の種類と混み具合を変える
        for (int n = 0; n < 5200; n++)
        {
            float x = Random.Range(-292f, 292f), z = Random.Range(-292f, 292f); var p = new Vector2(x, z); var (away, _, _) = RoadAt(p); string land = LandAt(p); float thick = Mathf.PerlinNoise(x * .03f + 3, z * .03f + 11);
            float gap = land == "bamboo" ? 1.0f : 2.6f; if (away < gap || RiverAway(p) < 21 || !Ground3(x, z, out var h) || h.normal.y < .62f || !Keep(h.point, 1) || Blocks(h.point)) continue;
            float want = land switch { "pass" => .62f, "village" => .38f, "plain" => away < 30 ? .03f : .22f, "bamboo" => 0, "mine" => .10f, "gorge" => .42f, "castle" => .58f, _ => .70f }; if (Random.value > want * (.45f + thick)) continue;
            string kind = land switch { "pass" => Random.value < .56f ? "紅葉" : Random.value < .6f ? "杉" : "橙", "village" => Random.value < .5f ? "黄葉" : "橙", "plain" => "黄葉", "bamboo" => "紅葉", "mine" => "枯杉", "gorge" => Random.value < .8f ? "杉" : "橙", "castle" => Random.value < .75f ? "紅葉" : "杉", _ => "銀杏" };
            Plant(kind, h.point - Vector3.up * .15f, Random.Range(.72f, 1.18f) * (kind is "杉" or "枯杉" ? .85f : 1));
        }
        // 楓の並木: 道の両側に、そろえすぎずに並べる
        var avenue = Roads.First(r => r.name == "並木").p; for (int i = 1; i < avenue.Length - 2; i++) for (float t = 0; t < 1; t += .23f) foreach (int s in new[] { -1, 1 }) { var a = Vector3.Lerp(avenue[i], avenue[i + 1], t); var d = (avenue[i + 1] - avenue[i]).normalized; var q = a + Vector3.Cross(Vector3.up, d) * s * (6.2f + Random.value * 1.8f) + d * Random.Range(-1.5f, 1.5f); if (Ground3(q.x, q.z, out var h) && Keep(h.point, 0) && !Blocks(h.point)) Plant(Random.value < .8f ? "紅葉" : "橙", h.point - Vector3.up * .15f, Random.Range(.9f, 1.25f)); }
        // 緋竹林
        for (int n = 0; n < 2600; n++) { float a = Random.value * 6.283f, r = Mathf.Sqrt(Random.value) * 76; float x = Map.Bamboo.x + Mathf.Cos(a) * r, z = Map.Bamboo.z + 8 + Mathf.Sin(a) * r * .86f; var p = new Vector2(x, z); var (away, _, _) = RoadAt(p); if (away < .9f || Mathf.PerlinNoise(x * .07f, z * .07f) < .36f || !Ground3(x, z, out var h) || h.normal.y < .7f) continue; Plant(Random.value < .5f ? "緋竹" : "緋竹2", h.point - Vector3.up * .1f, Random.Range(.8f, 1.25f)); }
        // 草、低木、岩
        for (int n = 0; n < 30000; n++)
        {
            float x = Random.Range(-280f, 280f), z = Random.Range(-280f, 280f); var p = new Vector2(x, z); var (away, _, bare) = RoadAt(p); if (bare < .3f || away > 46 || RiverAway(p) < 17) continue; string land = LandAt(p);
            float want = land switch { "plain" => 1, "mine" => .05f, "bamboo" => .22f, "village" => bare < 2 ? .5f : .28f, "castle" => .4f, _ => .55f }; if (Random.value > want || (p - V2(Map.Plaza)).magnitude < 20 || !Ground3(x, z, out var h) || h.normal.y < .72f) continue;
            Plant(land == "plain" ? "黄金草" : land is "gorge" ? "草" : "秋草", h.point, Random.Range(.8f, 1.35f) * (land == "plain" ? 1.25f : 1));
        }
        // 平原は、道の両側に穂を密に
        for (int n = 0; n < 9000; n++) { float a = Random.value * 6.283f, r = Mathf.Sqrt(Random.value) * 64; float x = Map.Plain.x - 6 + Mathf.Cos(a) * r, z = Map.Plain.z + Mathf.Sin(a) * r; var p = new Vector2(x, z); if (RoadAt(p).bare < .5f || RiverAway(p) < 18 || Mathf.PerlinNoise(x * .05f + 9, z * .05f) < .30f || !Ground3(x, z, out var h) || h.normal.y < .8f) continue; Plant("黄金草", h.point, Random.Range(1.0f, 1.8f)); }
        for (int n = 0; n < 1500; n++)
        {
            float x = Random.Range(-284f, 284f), z = Random.Range(-284f, 284f); var p = new Vector2(x, z); var (away, _, _) = RoadAt(p); if (away < 1.2f || !Ground3(x, z, out var h) || !Keep(h.point, 0)) continue; string land = LandAt(p); float river = RiverAway(p);
            bool stone = h.normal.y < .8f || river < 24 || land == "mine" || Random.value < .12f; if (!stone && (land == "plain" || Random.value < .4f)) continue;
            if (stone) Plant("岩" + Random.Range(0, 2), h.point - Vector3.up * .2f, Random.Range(.6f, land == "mine" || river < 26 ? 2.6f : 1.5f)); else Plant("低木", h.point, Random.Range(.7f, 1.2f));
        }

        PassPlants(seeds, Blocks);

        // 材質と形。桜の枝ぶりを、色を替えて楓や銀杏に使う
        Material Leafy(string n, Color tint, Color shade) => Mat("hyakki_" + n, "Foliage", ("_MainTex", Tex("leaves")), ("_Tint", tint), ("_ShadeCol", shade), ("_Edge", .3f), ("_Wind", .10f), ("_Trans", .75f), ("_Lit", 1.05f));
        Material Petal(string n, Color tint, Color shade) => Mat("hyakki_" + n, "Foliage", ("_MainTex", Tex("blossom")), ("_Tint", tint), ("_ShadeCol", shade), ("_Wind", .09f), ("_Trans", .7f), ("_Lit", 1.0f));
        var bark = mats["bark2"]; var red = Petal("maple", C(.86f, .33f, .22f), C(.66f, .40f, .54f)); var orange = Petal("amber", C(1.06f, .60f, .28f), C(.74f, .50f, .50f)); var gold = Petal("ginkgo", C(1.25f, 1.02f, .30f), C(.84f, .68f, .44f)); var yellow = Petal("keyaki", C(1.12f, .84f, .34f), C(.74f, .58f, .44f));
        PassDress(red, orange, yellow);
        Material[] Tree(string model, Material leaf) => Info(model).materials.Select(x => x == "blossom" ? leaf : x.StartsWith("bark") ? bark : leaf).ToArray();
        var kinds = new List<Meadow.Kind>(); Directory.CreateDirectory(G + "Meshes");
        void Kind(string name, string model, Mesh mesh, Material[] m, float most, float cell, bool shadow, float solid, bool round = false, int layer = 0)
        {
            if (!seeds.TryGetValue(name, out var l)) return; l = l.Where(q => !InCastleTown(q.Item1) && !InFest(q.Item1)).ToList(); string file = G + "Meshes/hyakki_" + model + "_" + kinds.Count + ".bytes"; using (var w = new BinaryWriter(File.Create(file))) foreach (var (p, r, s) in l) Meadow.Pack(w, p, r, s); AssetDatabase.ImportAsset(file);
            kinds.Add(new Meadow.Kind { name = name, mesh = mesh, mats = m, data = AssetDatabase.LoadAssetAtPath<TextAsset>(file), maxDist = most, cell = cell, shadow = shadow, solid = solid, round = round, layer = layer }); Debug.Log($"SAKURA 第三章の草木 {name}: {l.Count} 本、1本 {mesh.triangles.Length / 3} 面");
        }
        Mesh thin0 = Thin("sakura0"), thin1 = Thin("sakura1");
        Kind("紅葉", "maple", thin0, Tree("sakura0", red), 330, 40, true, .42f); Kind("橙", "amber", thin1, Tree("sakura1", orange), 330, 40, true, .42f); Kind("黄葉", "yellow", thin1, Tree("sakura1", yellow), 330, 40, true, .42f); Kind("銀杏", "ginkgo", thin0, Tree("sakura0", gold), 330, 40, true, .42f);
        Material[] Cedar(string model, Material leaf) => Info(model).materials.Select(x => x.StartsWith("bark") ? bark : leaf).ToArray();
        Kind("杉", "cedar", Me("cedar0"), Cedar("cedar0", mats["leaf_day"]), 420, 44, false, .40f); Kind("枯杉", "dead", Me("cedar1"), Cedar("cedar1", Leafy("dead", C(.62f, .46f, .34f), C(.44f, .38f, .44f))), 360, 44, false, .36f);
        var crimson = Mat("hyakki_bamboo", "Foliage", ("_MainTex", Tex("leaves")), ("_Tint", C(1.75f, .42f, .30f)), ("_ShadeCol", C(.66f, .32f, .42f)), ("_Edge", .3f), ("_Wind", .16f), ("_Trans", .7f));
        Material[] Cane(string model) => Info(model).materials.Select(x => x == "bamboo" || x.StartsWith("leaf") ? crimson : mats["hyakki_cane"]).ToArray();
        Kind("緋竹", "cane", Me("mizu_bamboo0"), Cane("mizu_bamboo0"), 150, 18, true, .09f); Kind("緋竹2", "canes", Me("mizu_bamboo1"), Cane("mizu_bamboo1"), 150, 18, true, .09f);
        Material Blade(string n, Color tint, Color shade) => Mat("hyakki_" + n, "Foliage", ("_MainTex", Tex("leaves")), ("_Tint", tint), ("_ShadeCol", shade), ("_Edge", 0f), ("_Wind", .32f), ("_Trans", .8f));
        Material[] All(string model, Material m) => Info(model).materials.Select(_ => m).ToArray();
        Kind("黄金草", "wheat", Me("sato_grass0"), All("sato_grass0", Blade("wheat", C(2.3f, 1.35f, .34f), C(.86f, .66f, .42f))), 62, 15, false, 0, false, NoReflect); Kind("秋草", "straw", Me("sato_grass0"), All("sato_grass0", Blade("straw", C(1.55f, 1.0f, .44f), C(.70f, .58f, .50f))), 46, 15, false, 0, false, NoReflect); Kind("草", "grass", Me("sato_grass0"), All("sato_grass0", Blade("green", C(1.0f, 1.0f, .62f), C(.52f, .62f, .60f))), 46, 15, false, 0, false, NoReflect);
        Kind("低木", "bush", Me("sato_bush"), All("sato_bush", Leafy("bush", C(1.5f, .62f, .30f), C(.66f, .44f, .48f))), 110, 30, false, 0);
        Kind("岩0", "rock", Me("boulder0"), Wet("boulder0"), 170, 30, true, .72f, true); Kind("岩1", "rocks", Me("boulder1"), Wet("boulder1"), 170, 30, true, .72f, true);
        var plants = Node("草木").AddComponent<Scatter>(); plants.sets = new Scatter.Set[0]; plants.gameObject.AddComponent<Meadow>().kinds = kinds.ToArray(); return plants;
    }

    /// <summary>社の桜から、花の札を間引いた形。すでにあれば、作り直さずに使う(第一章と同じ物)</summary>
    static Mesh Thin(string model) => AssetDatabase.LoadAssetAtPath<Mesh>(G + "Meshes/" + model + "_lod5.asset") ?? LodMesh(model, 5, 2.05f);
}
