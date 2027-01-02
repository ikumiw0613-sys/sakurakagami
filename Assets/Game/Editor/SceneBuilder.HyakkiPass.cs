// 第三章の峠(入口〜石段〜茶屋)だけの作り込み。
//   入口は岩と斜面と枝で狭く、石段の上で開け、木の間に茶屋の屋根と暖簾が見える。明るい踏み跡と暗い路肩で、色相に頼らず道を読ませる
//   ほかの地域の草木と乱数の並びを変えないよう、全体を植え終えてから、この一帯の地面と草木だけを作り直す。乱数は dice だけを使う
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
using Map = HyakkiMap;
public static partial class SceneBuilder
{
    static System.Random dice; static float[,] landH;
    static float Roll(float a, float b) => a + (float)dice.NextDouble() * (b - a);
    static float Fuzz(Vector2 p, float s, float o) => Mathf.PerlinNoise(p.x * s + o, p.y * s + o * 1.7f);

    static readonly string[] PassRoads = { "下の道", "石段", "峠道" };
    static readonly Vector3 TeaHouse = Map.Tea + new Vector3(-.4f, 0, 12.4f), TeaStore = Map.Tea + new Vector3(-2, 0, 21.5f);
    static float LaneAway(Vector2 p, bool pass) { float best = 1e9f; foreach (var r in Roads) if (PassRoads.Contains(r.name) == pass) for (int i = 0; i + 1 < r.p.Length; i++) best = Mathf.Min(best, Segment(p, V2(r.p[i]), V2(r.p[i + 1]), out _) - (pass ? 0 : r.half)); return best; }
    /// <summary>石段から見た位置。x は右へ、y は上り口から奥へ (m)</summary>
    static Vector2 OnStairs(Vector2 p) { var d = (V2(Map.StairTop) - V2(Map.StairFoot)).normalized; var q = p - V2(Map.StairFoot); return new Vector2(q.x * d.y - q.y * d.x, Vector2.Dot(q, d)); }
    static Vector3 ByStairs(float right, float along) { var d = (V2(Map.StairTop) - V2(Map.StairFoot)).normalized; return Map.StairFoot + new Vector3(d.y * right + d.x * along, 0, -d.x * right + d.y * along); }
    static bool InPass(Vector2 p) { float a = LaneAway(p, true); return a < 46 && a < LaneAway(p, false) + 3; }

    /// <summary>この一帯だけの、地面の上げ下げ。道と広場の高さは動かさない</summary>
    static float PassRise(Vector2 p)
    {
        var s = OnStairs(p); float side = Mathf.Abs(s.x), rough = .7f + .6f * Fuzz(p, .16f, 3.3f), road = LaneAway(p, true), rise = 0;
        rise += S01(3.8f, 8.5f, side) * S01(25, 12, side) * S01(1.5f, 7, s.y) * S01(27, 17, s.y) * 3.8f * rough;    // 石段の下半分は、両側が切り立つ
        rise += S01(6, 11, road) * S01(28, 14, road) * S01(4, -3, s.y) * 2.6f * rough;                               // 入口の両脇
        var d = (V2(Map.Tea) - V2(Map.Top)).normalized; var q = p - V2(Map.Top); float along = Vector2.Dot(q, d), right = q.x * d.y - q.y * d.x;
        rise += S01(-5, -11, right) * S01(-28, -14, right) * S01(4, 12, along) * S01(44, 32, along) * 1.5f * rough;   // 峠道は左だけ山側、右は開ける
        float edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (LandHalf - 24); rise += (Fuzz(p, .034f, 8.1f) - .5f) * 24 * S01(2, 18, edge);   // 遠くの稜線を、一枚の壁に見せない
        return rise * S01(150, 158, p.x) * S01(-150, -158, p.y);
    }

    /// <summary>粗い地面の三角形の上の高さ。先に置いた建物が浮かないよう、同じ面をたどる</summary>
    static float Coarse(float x, float z)
    {
        float fx = (x + LandHalf) / LandStep + 1, fz = (z + LandHalf) / LandStep + 1; int i = Mathf.Clamp(Mathf.FloorToInt(fx + 1e-4f), 0, landH.GetLength(0) - 2), j = Mathf.Clamp(Mathf.FloorToInt(fz + 1e-4f), 0, landH.GetLength(1) - 2); float u = fx - i, v = fz - j;
        float a = landH[i, j], b = landH[i + 1, j], c = landH[i, j + 1], d = landH[i + 1, j + 1];
        if (Mathf.Abs(a - d) > Mathf.Abs(b - c)) return u + v < 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v);
        return u > v ? a + (b - a) * u + (d - b) * v : a + (c - a) * v + (d - c) * u;
    }

    /// <summary>峠の4枚の地面を、倍の細かさで作り直す。踏み跡は細く明るく、落ち葉は路肩へ寄せる</summary>
    static void PassGround()
    {
        const int Fine = 2; float step = LandStep / Fine; int part = Mathf.RoundToInt(LandHalf * 2 / LandStep) / 8 * Fine; float High(float x, float z) => Coarse(x, z) + PassRise(new Vector2(x, z));
        foreach (int a in new[] { 6, 7 }) foreach (int b in new[] { 0, 1 })
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var K = new List<Color>(); var U = new List<Vector2>(); var T = new List<int>(); float x0 = -LandHalf + a * part * step, z0 = -LandHalf + b * part * step;
            for (int j = 0; j <= part; j++) for (int i = 0; i <= part; i++)
            {
                float x = x0 + i * step, z = z0 + j * step, y = High(x, z); var p = new Vector2(x, z);
                // 隣の粗い地面とのすき間をふさぐ
                if ((i == 0 || i == part) && j % Fine != 0) y = (High(x, z - step) + High(x, z + step)) / 2; else if ((j == 0 || j == part) && i % Fine != 0) y = (High(x - step, z) + High(x + step, z)) / 2;
                V.Add(new Vector3(x, y, z)); N.Add(new Vector3(High(x - LandStep, z) - High(x + LandStep, z), LandStep * 2, High(x, z - LandStep) - High(x, z + LandStep)).normalized);
                var w = Blend(p); var c = Color.black; float litter = 0; for (int k = 0; k < w.Length; k++) { c += Lands[k].turf * w[k]; litter += Lands[k].litter * w[k]; }
                float patch = Mathf.PerlinNoise(x * .06f + 31, z * .06f + 5), old = Mathf.Max(S01(.9f, -.9f, RoadAt(p).bare) * .95f, S01(.62f, .8f, patch) * .35f), fall = litter * (.55f + .9f * Mathf.PerlinNoise(x * .09f, z * .09f + 40)); c *= .86f + .28f * patch;
                float mine = S01(46, 36, LaneAway(p, true)) * S01(150, 154, x) * S01(-150, -154, z), other = LaneAway(p, false), lane = LaneAway(p, true), wide = 1.5f + 1.1f * Fuzz(p, .19f, 6.2f);
                float yard = (p - V2(Map.Tea + new Vector3(-1, 0, 3))).magnitude - 6.2f - 2 * Fuzz(p, .22f, 1.4f), trod = Mathf.Min(Mathf.Min(lane - wide, yard), other);
                float dirt = S01(1.0f, -.9f, trod), shoulder = S01(-.5f, .6f, trod) * S01(4.2f, 1.2f, trod), damp = Fuzz(p, .085f, 12.5f);
                var soil = Color.Lerp(C(.44f, .40f, .22f), C(.30f, .33f, .19f), S01(.35f, .68f, damp)); soil = Color.Lerp(soil, C(.60f, .50f, .27f), S01(40, 18, (p - V2(Map.Tea)).magnitude) * .7f);   // 山道は苔まじりで暗く、茶屋へ近づくほど明るい
                c = Color.Lerp(c, soil, mine); float drift = Mathf.Clamp01(shoulder * (.45f + .8f * Fuzz(p, .31f, 4.8f)) + S01(.52f, .8f, Fuzz(p, .11f, 9.9f)) * .6f * S01(0, 2, trod));
                K.Add(new Color(c.r, c.g, c.b, 1)); U.Add(new Vector2(Mathf.Lerp(old, dirt, mine), Mathf.Lerp(fall, drift, mine)));
                if (i < part && j < part) { int q = V.Count - 1, r = q + part + 1; T.AddRange(new[] { q, r, r + 1, q, r + 1, q + 1 }); }
            }
            // 三角形の向きは、段差の小さい対角線に合わせる
            for (int t = 0; t < T.Count; t += 6) { int q = T[t], r = T[t + 1]; if (Mathf.Abs(V[q].y - V[r + 1].y) > Mathf.Abs(V[q + 1].y - V[r].y)) { T[t + 2] = q + 1; T[t + 3] = q + 1; T[t + 4] = r; T[t + 5] = r + 1; } }
            var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetColors(K); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds(); var g = GameObject.Find($"hyakki_ground_{a}{b}"); m = Save(m, g.name); var hit = g.GetComponent<MeshCollider>(); hit.sharedMesh = null; hit.sharedMesh = m;
        }
        Physics.SyncTransforms();
    }

    /// <summary>この一帯の草木を、いったん抜いて植え直す</summary>
    static void PassPlants(Dictionary<string, List<(Vector3, float, float)>> seeds, Func<Vector3, bool> blocks)
    {
        dice = new System.Random(3701); int gone = 0; foreach (var l in seeds.Values) gone += l.RemoveAll(s => InPass(V2(s.Item1)) || (V2(s.Item1) - V2(TeaStore)).magnitude < 7); PassGround(); int added = 0, bare = 0; var trees = new List<(Vector2 at, float gap)>();
        void Plant(string kind, Vector3 p, float s) { if (!seeds.TryGetValue(kind, out var l)) seeds[kind] = l = new List<(Vector3, float, float)>(); l.Add((p, Roll(0, 360), s)); added++; }
        bool Near(Vector2 p, Vector3 c, float r) => (p - V2(c)).magnitude < r;
        // 開けた眺め。石段の上の空と、茶屋までの見通しには、木を植えない
        bool Open(Vector2 p) { var q = p - V2(Map.Top); float turn = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg; return q.magnitude < 21 && turn > -70 && turn < 18 || Segment(p, V2(Map.Top), V2(TeaHouse), out _) < 5 || Segment(p, V2(Map.Branch), V2(Map.Tea), out _) < 7; }
        for (int n = 0; n < 9000; n++)   // 2600 より後は、遠景の稜線だけを埋める
        {
            var p = new Vector2(Roll(140, 299), Roll(-299, -150)); var s = OnStairs(p); float lane = LaneAway(p, true), edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (LandHalf - 24); bool ridge = edge > 1 && lane > 12;
            if (!ridge && (n > 2600 || !InPass(p)) || lane < 5.2f || LaneAway(p, false) < 3 || Mathf.Abs(s.x) < 6 && s.y > -2 && s.y < 30 || s.x > 0 && s.x < 17 && s.y > 9 && s.y < 34 /* 石段を見下ろすカメラの前 */ || Open(p) || Near(p, Map.Tea, 13) || Near(p, TeaHouse, 10) || Near(p, TeaStore, 6) || Near(p, Map.Branch, 8) || Near(p, Map.Pine, 6)) continue;
            if (!Ground3(p.x, p.y, out var h) || h.normal.y < (ridge ? .12f : .5f) || blocks(h.point)) continue;
            bool low = s.y < 20, tea = Near(p, Map.Tea, 38); if (!ridge && Fuzz(p, .07f, 21.4f) < (low ? .36f : tea ? .50f : .46f)) continue;   // 群れと、抜け
            float pick = Roll(0, 1); string kind = ridge ? pick < .8f ? "杉" : "橙" : low ? pick < .46f ? "杉" : pick < .9f ? "紅葉" : "橙" : tea ? pick < .55f ? "黄葉" : pick < .9f ? "橙" : "杉" : pick < .4f ? "橙" : pick < .72f ? "紅葉" : pick < .86f ? "黄葉" : "杉";
            float size = (pick * 7 % 1 < .3f ? Roll(.5f, .7f) : Roll(.78f, 1.26f)) * (kind == "杉" ? .9f : 1), gap = (ridge ? 5.5f : kind == "杉" ? 3 : 4.4f) * Mathf.Lerp(.7f, 1.2f, size); if (trees.Any(t => (t.at - p).magnitude < (t.gap + gap) / 2)) continue; trees.Add((p, gap));
            // 遠景の木は、裾の緩い斜面と、空を背にする稜線だけに立てる。切り立った面は岩肌のまま。乱数は同じだけ使い、手前の草木と岩の位置を動かさない
            bool stands = !ridge || h.normal.y >= .62f; if (!stands && edge > 20.5f) { var top = p * ((LandHalf - .4f) / (edge + LandHalf - 24)); stands = Ground3(top.x, top.y, out h) && h.normal.y >= .25f; }   // 稜線の木は、根元が岩肌に残らないよう尾根の上へ寄せる
            if (!stands) { Roll(0, 360); bare++; } else Plant(kind, h.point - Vector3.up * .15f, size);
        }
        // 草は路肩と石の根元へ、かたまりで。踏み跡には生やさない
        for (int n = 0; n < 9000; n++)
        {
            var p = new Vector2(Roll(146, 268), Roll(-284, -160)); float lane = LaneAway(p, true); if (!InPass(p) || lane < 2.9f || lane > 26 || LaneAway(p, false) < .5f || Near(p, Map.Tea + new Vector3(-1, 0, 3), 8.4f) || Near(p, TeaHouse, 5.5f)) continue;
            float clump = Fuzz(p, .24f, 17.2f), want = lane < 6 ? S01(.36f, .56f, clump) : S01(.55f, .75f, clump) * .6f; if (Roll(0, 1) > want || !Ground3(p.x, p.y, out var h) || h.normal.y < .6f) continue; Plant(Fuzz(p, .085f, 12.5f) > .55f ? "草" : "秋草", h.point, Roll(.55f, 1.25f));
        }
        for (int n = 0; n < 420; n++)
        {
            var p = new Vector2(Roll(146, 268), Roll(-284, -160)); float lane = LaneAway(p, true); if (!InPass(p) || lane < 3.3f || lane > 20 || LaneAway(p, false) < 1.5f || Near(p, Map.Tea, 9.5f) || Near(p, TeaHouse, 8) || Near(p, TeaStore, 5) || Near(p, Map.Branch, 4) || Near(p, Map.Pine, 4) || !Ground3(p.x, p.y, out var h)) continue;
            if (Roll(0, 1) < .6f) Plant("岩" + dice.Next(2), h.point - Vector3.up * .12f, lane < 5 ? Roll(.14f, .34f) : Roll(.3f, 1.1f)); else if (lane > 5 && !(Open(p) && Near(p, Map.Top, 12))) Plant("低木", h.point, Roll(.5f, 1.05f));
        }
        Debug.Log($"SAKURA 峠の草木: {gone} → {added} (木 {trees.Count - bare}、崖面で見送り {bare})");
    }

    /// <summary>近景の要。岩肌、道へかぶさる木、石段の縁と落ち葉、踏み石</summary>
    static void PassDress(Material red, Material orange, Material yellow)
    {
        var all = Node("峠の近景", town).transform;
        void Rock(float right, float along, Vector3 size, float yaw, float sink = .3f) => Crag(ByStairs(right, along), size, yaw, sink);
        void Crag(Vector3 at, Vector3 size, float yaw, float sink) { string model = "boulder" + dice.Next(3); var b = Me(model).bounds; var g = Put(model, OnLand(at, -size.y * sink), yaw, 1, all); g.GetComponent<MeshRenderer>().sharedMaterials = Wet(model); g.transform.localScale = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = Me(model); c.convex = true; }
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Rock(s * Roll(5.6f, 6.6f), 2.5f + i * 2.9f + (s > 0 ? 1.1f : 0), new Vector3(Roll(2.4f, 3.6f), Roll(2.6f, 4.6f) * (1 - i * .09f), Roll(2.6f, 3.8f)), Roll(0, 360));
        Rock(-7.4f, -3.5f, new Vector3(4.2f, 5.2f, 3.8f), 30); Rock(-9.5f, -7.5f, new Vector3(3.6f, 3.2f, 3.4f), 110); Rock(8.2f, -1.5f, new Vector3(3.8f, 4.0f, 3.6f), 200); Rock(9.6f, -6, new Vector3(3.2f, 2.4f, 3.2f), 70);

        void Lean(Vector3 at, string model, Material leaf, float tall, float stout, float yaw, Vector3 to, float tilt)
        {
            var mesh = Thin(model); var g = MeshObj("峠の木", mesh, null).transform; g.SetParent(all, true); var d = V2(to - at).normalized; g.SetPositionAndRotation(OnLand(at, -.25f), Quaternion.AngleAxis(tilt, new Vector3(d.y, 0, -d.x)) * Quaternion.Euler(0, yaw, 0)); float k = tall / mesh.bounds.size.y; g.localScale = new Vector3(k * stout, k, k * stout);
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterials = Info(model).materials.Select(x => x == "blossom" ? leaf : mats["bark2"]).ToArray(); r.shadowCastingMode = ShadowCastingMode.On; var hit = Node("幹の当たり", all); hit.layer = Layers.Unseen; hit.transform.position = g.position; Cap(hit, new Vector3(0, 1.6f, 0), .42f * k * stout, 4.5f);
        }
        Lean(ByStairs(-7.6f, 5), "sakura0", red, 9.5f, .95f, 40, ByStairs(0, 5), 11); Lean(ByStairs(8.8f, 3.5f), "sakura1", red, 8, .9f, 200, ByStairs(0, 3), 9); Lean(ByStairs(-8.8f, 15), "sakura1", orange, 7.5f, 1.05f, 120, ByStairs(0, 15), 6);
        Lean(new Vector3(193.5f, 0, -220.5f), "sakura0", orange, 8.6f, 1.05f, 75, new Vector3(199, 0, -212), 8); Lean(new Vector3(183.5f, 0, -211), "sakura1", red, 6.6f, 1.1f, 10, new Vector3(186, 0, -204), 5);
        Lean(TeaHouse + new Vector3(4.5f, 0, 9), "sakura1", yellow, 11, 1.0f, 160, TeaHouse, 4);   // 茶屋の裏の大木。明るい葉が、暗い茅の屋根を浮かせる

        // 石段の両隅: 欠けた縁石と、吹き寄せられた落ち葉。段の高さは Town の石段と同じ
        Vector3 a = OnLand(Map.StairFoot), b2 = OnLand(Map.StairTop); float len = V2(b2 - a).magnitude, high = b2.y - a.y; const int N = 100; var turn = Quaternion.LookRotation(new Vector3(b2.x - a.x, 0, b2.z - a.z));
        Color[] leaves = { C(.52f, .13f, .07f), C(.80f, .36f, .11f), C(.86f, .64f, .24f), C(.34f, .15f, .09f) };
        void Leaf(MeshForge f, Vector3 p, float r) { var q = Quaternion.Euler(Roll(-14, 14), Roll(0, 360), Roll(-14, 14)); f.Quad(p + q * new Vector3(-r, 0, 0), p + q * new Vector3(0, 0, r * .7f), p + q * new Vector3(r, 0, 0), p + q * new Vector3(0, 0, -r * .7f), leaves[dice.Next(4)]); }
        var drift = new MeshForge(); var curb = new MeshForge();
        for (int i = 0; i < N; i++) foreach (int s in new[] { -1, 1 })
        {
            float y = high / N * (i + 1) + .05f, z = len * (i + .5f) / N; int pile = Mathf.RoundToInt(13 * S01(.34f, .72f, Mathf.PerlinNoise(i * .17f + s * 9, 2.2f)));
            for (int k = 0; k < pile; k++) Leaf(drift, new Vector3(s * (2.2f - Mathf.Pow(Roll(0, 1), 2) * 1.1f), y + Roll(.02f, .05f), z + Roll(-.12f, .12f)), Roll(.05f, .1f));
            if (i % 3 != (s > 0 ? 0 : 1) && Mathf.PerlinNoise(i * .31f, s * 3 + 5) > .36f) curb.Ball(new Vector3(s * Roll(2.42f, 2.75f), y - .14f, z), new Vector3(Roll(.2f, .36f), Roll(.2f, .34f), Roll(.3f, .62f)), Color.Lerp(C(.50f, .49f, .45f), C(.30f, .33f, .25f), Roll(0, 1)), 7, Quaternion.Euler(Roll(-10, 10) - 30, Roll(-20, 20), Roll(-14, 14)));
        }
        GameObject Lay(string n, MeshForge f, string mat, Vector3 p, Quaternion r) { var g = MeshObj(n, Save(f.Make(), "hyakki_" + n), mats[mat]); g.transform.SetParent(all, true); g.transform.SetPositionAndRotation(p, r); return g; }
        Lay("石段の落葉", drift, "hyakki_plain", a + Vector3.up * .05f, turn); Lay("石段の縁石", curb, "hyakki_stone", a + Vector3.up * .05f, turn).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;

        // 茶屋の前の踏み石。明るい飛び石が、道から暖簾の下へ続く
        var steps = new MeshForge(); var way = new[] { new Vector3(163.6f, 0, -187.2f),new Vector3(161.4f, 0, -184.2f), new Vector3(160, 0, -180.6f), new Vector3(159.5f, 0, -177.4f) };
        for (int i = 0; i + 1 < way.Length; i++) { float l = (way[i + 1] - way[i]).magnitude; for (float t = .4f; t < l; t += .8f) { var p = OnLand(Vector3.Lerp(way[i], way[i + 1], t / l) + new Vector3(Roll(-.2f, .2f), 0, Roll(-.2f, .2f))); float r = Roll(.24f, .36f); steps.Pole(p - Vector3.up * .1f, p + Vector3.up * .035f, r * 1.05f, r, C(.66f, .64f, .58f), 7); } }
        Lay("茶屋の踏み石", steps, "hyakki_stone", Vector3.zero, Quaternion.identity);
    }

    static void PassForms()
    {
        // 茶の幟: 白地に濃い湯呑み。遠目にも、明暗だけで読める
        Shape("茶の幟", f => { f.Pole(new Vector3(0, -.6f, 0), new Vector3(0, 4.6f, 0), .05f, .04f, Wood, 6); f.Box(new Vector3(.36f, 4.4f, 0), new Vector3(.8f, .05f, .05f), Wood); f.Box(new Vector3(.40f, 3.05f, 0), new Vector3(.66f, 2.6f, .025f), White); foreach (float y in new[] { 1.95f, 4.15f }) f.Box(new Vector3(.40f, y, 0), new Vector3(.665f, .16f, .03f), Cloth); f.Frustum(new Vector3(.40f, 2.95f, 0), new Vector2(.24f, .034f), new Vector2(.36f, .034f), .38f, Dark); foreach (float x in new[] { .32f, .48f }) f.Box(new Vector3(x, 3.55f, 0), new Vector3(.035f, .2f, .034f), Dark); });
        // 軒の東の端の暖簾。道から来ると正面に見え、店先の人とカメラの前には垂れない
        Shape("軒の暖簾", f => { f.Pole(new Vector3(-1.3f, 2.5f, 0), new Vector3(1.3f, 2.5f, 0), .035f, .035f, Wood, 6); for (int i = 0; i < 4; i++) { f.Box(new Vector3(-.93f + i * .62f, 2.02f, .02f * (i % 2)), new Vector3(.58f, .92f, .025f), Cloth); f.Box(new Vector3(-.93f + i * .62f, 2.05f, .02f * (i % 2)), new Vector3(.26f, .26f, .04f), White, Quaternion.Euler(0, 0, 45)); } });
        // 裏手の薪棚: 割り木を積み、板屋根と斧
        Shape("薪棚", f => { foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(s * 1.5f, .9f, -.3f), new Vector3(.12f, 1.9f, .12f), Wood); f.Box(new Vector3(s * 1.5f, .8f, .3f), new Vector3(.12f, 1.7f, .12f), Wood); } f.Box(new Vector3(0, 1.85f, 0), new Vector3(3.6f, .08f, 1.2f), Thatch, Quaternion.Euler(9, 0, 0)); for (int r = 0; r < 6; r++) for (int i = 0; i < 12 - r % 2; i++) f.Pole(new Vector3(-1.32f + i * .24f + r % 2 * .12f, .16f + r * .21f, -.34f), new Vector3(-1.32f + i * .24f + r % 2 * .12f, .16f + r * .21f, .34f + .05f * (i * 7 % 3)), .115f, .115f, i * 5 % 3 == 0 ? Wood : Old, 6, C(.74f, .58f, .36f)); f.Pole(new Vector3(2.2f, 0, .5f), new Vector3(2.2f, .42f, .5f), .28f, .26f, Wood, 9, C(.74f, .58f, .36f)); f.Box(new Vector3(2.2f, .62f, .5f), new Vector3(.05f, .6f, .05f), Old, Quaternion.Euler(0, 0, 28)); f.Box(new Vector3(2.23f, .46f, .5f), new Vector3(.06f, .18f, .22f), Iron, Quaternion.Euler(0, 0, 28)); }, (new Vector3(0, .9f, 0), new Vector3(3.3f, 2, .9f)));
        // 水場: 桶と手桶、柄杓。茶を点てる水
        Shape("水場", f => { f.Pole(new Vector3(0, 0, 0), new Vector3(0, .62f, 0), .44f, .5f, Old, 12, C(.20f, .30f, .34f)); foreach (float y in new[] { .14f, .48f }) f.Pole(new Vector3(0, y, 0), new Vector3(0, y + .05f, 0), .49f, .5f, Wood, 12, C(.20f, .30f, .34f)); f.Box(new Vector3(0, .68f, 0), new Vector3(.05f, .03f, 1.0f), C(.74f, .58f, .36f)); f.Pole(new Vector3(0, .66f, .3f), new Vector3(0, .78f, .3f), .07f, .08f, C(.74f, .58f, .36f), 8); f.Pole(new Vector3(.82f, 0, .2f), new Vector3(.82f, .34f, .2f), .2f, .24f, Old, 10, Dark); f.Box(new Vector3(.82f, .56f, .2f), new Vector3(.44f, .04f, .05f), Wood); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(.82f + s * .21f, .44f, .2f), new Vector3(.04f, .26f, .05f), Wood); }, (new Vector3(0, .35f, 0), new Vector3(.9f, .7f, .9f)));
        // 軒に吊るした干し柿
        Shape("干し柿", f => { f.Pole(new Vector3(-1.1f, 2.45f, 0), new Vector3(1.1f, 2.45f, 0), .03f, .03f, Wood, 6); for (int i = 0; i < 6; i++) { float x = -.95f + i * .38f; f.Box(new Vector3(x, 2.05f, 0), new Vector3(.012f, .8f, .012f), White); for (int k = 0; k < 4; k++) f.Ball(new Vector3(x, 2.28f - k * .2f, 0), new Vector3(.07f, .08f, .07f), k % 2 == 0 ? C(.88f, .42f, .12f) : C(.66f, .26f, .09f), 7); } });
    }

    /// <summary>茶屋のまわりの、使い道のある物。六郎の歩く筋(東の道から席まで)と、崩れ道・並木への出口は空ける</summary>
    static void PassTea()
    {
        var front = Map.Tea + new Vector3(-1.8f, 0, 0) - TeaHouse; front.y = 0; var q = Quaternion.LookRotation(front); Vector3 At(float x, float z) => TeaHouse + q * new Vector3(x, 0, z);
        Raise("軒の暖簾", At(-4.45f, 4.0f), At(-9, 4.0f)); Raise("干し柿", At(3.0f, 2.95f), At(3.0f, 9)); Raise("水場", At(-5.9f, 1.9f), At(-5.9f, 9)); Raise("薪棚", At(-1.5f, -4.4f), At(-1.5f, -9)); Old3("sato_barrel", At(2.6f, -3.9f)); Old3("sato_baskets", At(-5.6f, -.6f), 30, .9f);
        Raise("茶の幟", new Vector3(170.2f, 0, -184.6f), Map.Top); Raise("茶の幟", new Vector3(166.8f, 0, -182.2f), Map.Top); Raise("茶の幟", new Vector3(162, 0, -191.6f), new Vector3(190, 0, -207), 1.35f); Old3("sato_laundry", new Vector3(173.5f, 0, -179.5f), 40); Raise("道しるべ", new Vector3(196.6f, 0, -216.4f), Map.Top + new Vector3(4, 0, -2)); Old3("jizo", new Vector3(199.2f, 0, -220.6f), 50, .7f);
    }
}
