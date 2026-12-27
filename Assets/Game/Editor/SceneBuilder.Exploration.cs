// 西の水庭「忘れられた参道」を組み立てる。寸法は Tools/blender/garden_plan.py → Models/garden.json
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.Rendering;
using Random = UnityEngine.Random;
public static partial class SceneBuilder
{
    [Serializable] class GardenPlan
    {
        [Serializable] public class BridgeP { public float[] a, b; public float width, top; }
        [Serializable] public class GateP { public float[] at; public float turn; public int petals; }
        [Serializable] public class ShrineP { public float[] at, front; public float turn, scale; }
        [Serializable] public class DoorP { public float[] at; public float width, high, thick, wall, slide; }
        public BridgeP bridge; public GateP[] gates; public float gateHalf, crestHigh, crestSize, terrace; public int answer; public ShrineP shrine; public DoorP door; public float[] path, branchLit, branchDark, far, mound;
    }

    static void Garden(PlayerController pc, SakuraWorld world, Scatter scatter, MeshCollider walk)
    {
        var keep = Random.state;   // ほかの桜や花びらの並びを変えないよう、専用の乱数を使って元へ戻す
        Random.InitState(9041);
        try { MakeGarden(pc, world, scatter, walk); } finally { Random.state = keep; }
    }

    static void MakeGarden(PlayerController pc, SakuraWorld world, Scatter scatter, MeshCollider walk)
    {
        var plan = JsonUtility.FromJson<GardenPlan>(File.ReadAllText(M + "garden.json"));
        Vector3 At(float[] p, float y = 0) => new Vector3(p[0], y, p[1]);
        var home = Node("水庭").transform;
        var g = home.gameObject.AddComponent<Garden>();
        GameObject Child(string n, Transform par = null) { var c = Node(n, par ? par : home); return c; }

        // 水にだけ映る材質。橋の裏は月の光が届かないので、自分でうっすら光る
        mats["g_paint"] = Mat("garden_paint", "Environment", ("_Chip", .30f), ("_Grain", .35f), ("_Spec", .22f), ("_Rim", .5f), ("_Emit", .30f), ("_Shade", C(.78f, .46f, .62f)));
        mats["g_wood"] = Mat("garden_wood", "Environment", ("_Grain", .8f), ("_Rim", .3f), ("_Emit", .42f), ("_Shade", C(.7f, .5f, .7f)));
        mats["g_gold"] = Mat("garden_gold", "Environment", ("_Rim", 1.2f), ("_Spec", 1.4f), ("_Emit", .80f), ("_Shade", C(.85f, .6f, .55f)));
        mats["g_cord"] = Mat("garden_cord", "Environment", ("_Grain", .6f), ("_Rim", .6f), ("_Emit", .22f), ("_Shade", C(.7f, .5f, .75f)));

        // ---- 橋: 映り込みだけの姿と、触れられるだけの床。同じ始点・終点・幅から作る
        Vector3 a = At(plan.bridge.a, plan.bridge.top), b = At(plan.bridge.b, plan.bridge.top);
        float length = (b - a).magnitude;
        var along = Quaternion.LookRotation(b - a);
        var ghost = Put("garden_bridge", At(plan.bridge.a), along.eulerAngles.y, 1, home, false);
        ghost.layer = Layers.MirrorOnly;
        ghost.GetComponent<MeshRenderer>().receiveShadows = false;
        var floor = Child("幻の橋の床");
        floor.layer = Layers.Unseen;
        floor.transform.SetPositionAndRotation(a, along);
        const float Thick = .5f;
        Box(floor, new Vector3(0, -Thick / 2, length / 2), new Vector3(plan.bridge.width, Thick, length + .3f));
        g.floor = floor.GetComponent<BoxCollider>();
        g.bridgeA = a;
        g.bridgeB = b;
        g.bridgeWidth = plan.bridge.width;

        // ---- 石組みと、当たり
        Put("garden_stone", Vector3.zero, 0, 1, home);
        Put("garden_holy", Vector3.zero, 0, 1, home);
        Put("garden_mound", Vector3.zero, 0, 1, home).AddComponent<MeshCollider>().sharedMesh = Me("garden_mound");
        Child("水庭の当たり").AddComponent<MeshCollider>().sharedMesh = Me("garden_hit");

        // ---- 三つの鳥居。姿は同じで、紋だけが水に映る
        var quad = Save(Quad(), "garden_quad");
        var crest = Mat("garden_crest", "Crest", ("_Mode", 0f), ("_Color", C(1.8f, 1.35f, 1.2f)), ("_Back", .85f), ("_Lost", .32f));
        GameObject Sign(string n, Vector3 p, Quaternion q, float size, Material m, int layer)
        {
            var s = MeshObj(n, quad, m, layer);
            s.transform.SetParent(home);
            s.transform.SetPositionAndRotation(p, q);
            s.transform.localScale = Vector3.one * size;
            return s;
        }
        g.gates = plan.gates.Select((q, i) =>
        {
            var at = At(q.at);
            var turn = Quaternion.Euler(0, q.turn, 0);
            var body = Put("garden_gate", at, q.turn, 1, home);
            foreach (int side in new[] { -1, 1 }) Cap(body, new Vector3(side * (plan.gateHalf + .13f), 1.4f, 0), .19f, 3.4f);
            var s = Sign("水に映る紋" + (i + 1), at + turn * new Vector3(0, plan.crestHigh, -.02f), turn, plan.crestSize, crest, Layers.MirrorOnly);
            return new Garden.Gate { at = at, turn = q.turn, petals = q.petals, crest = s.GetComponent<Renderer>() };
        }).ToArray();
        g.answer = plan.answer;
        g.gateHalf = plan.gateHalf;
        g.crestHigh = plan.crestHigh;
        if (g.gates.Count(q => q.petals == 31) != 1 || g.gates[g.answer].petals != 31) throw new Exception("五弁そろった紋が、正しい鳥居に1つだけあること");

        // ---- 祠、古鏡の紋、石戸
        var hokora = Put("hokora", At(plan.shrine.at, plan.terrace - .02f), plan.shrine.turn, plan.shrine.scale, home);
        Box(hokora, new Vector3(0, 3, 0), new Vector3(5, 7, 5));
        g.shrineFront = At(plan.shrine.front, plan.terrace);
        var face = Quaternion.Euler(0, plan.shrine.turn, 0);
        g.shrineCrest = Sign("古鏡の紋", At(plan.shrine.front, plan.terrace + .84f) + new Vector3(-.955f, 0, 0), face, .56f, Mat("garden_seal", "Crest", ("_Mode", 0f), ("_Color", C(1.9f, 1.5f, 1.2f)), ("_Back", .25f)), 0).GetComponent<Renderer>();
        var frame = Child("石戸の枠");
        frame.transform.position = At(plan.door.at, plan.terrace);
        GameObject Part(string model) { var o = Put(model, frame.transform.position, 0, 1, frame.transform); return o; }
        var door = Part("garden_door");
        Box(door, new Vector3(0, plan.door.high / 2, 0), new Vector3(plan.door.width + .1f, plan.door.high, plan.door.thick));
        g.door = door.transform;
        g.cord = Part("garden_cord").transform;
        g.doorSlide = new Vector3(plan.door.slide, 0, 0);

        // ---- 灯籠: はじめは消えている
        Garden.Lamp Lantern(Vector3 p, float turn, float size, int group, float delay)
        {
            var o = Put("lantern", p, turn, size, home);
            Box(o, new Vector3(0, 1.4f, 0), new Vector3(.95f, 3.2f, .95f));
            return new Garden.Lamp { at = o.transform, look = o.GetComponent<Renderer>(), group = group, delay = delay };
        }
        var far = new List<Garden.Lamp>();
        for (int i = 0; i * 2 < plan.far.Length; i++) far.Add(Lantern(new Vector3(plan.far[i * 2], -.05f, plan.far[i * 2 + 1]), i * 7 - 9, i < 2 ? .92f : .74f, i < 2 ? 0 : 1, .25f + i * .55f));
        g.far = far.ToArray();
        g.branch = Lantern(At(plan.branchDark, -.05f), 4, 1, 3, .5f);
        world.lampMapB = LampMapB(new[] { far.Where(l => l.group == 0).Select(l => l.at.position).ToArray(), far.Where(l => l.group == 1).Select(l => l.at.position).ToArray(), new[] { g.shrineFront }, new[] { g.branch.at.position } });

        // ---- よく映る水: 橋のまわりと、鳥居の手前
        world.calmLine = new[] { new Vector4(a.x, a.z + .8f, b.x, b.z - 1), new Vector4(plan.gates[0].at[0] + 1.6f, 18.6f, plan.gates[2].at[0] - 1.2f, 18.6f) };
        world.calmPower = new[] { new Vector4(2.9f, 2.4f, .80f, 0), new Vector4(2.6f, 2.4f, .74f, 0) };

        // ---- 足もとの演出
        var fx = new GameObject("GardenFx").AddComponent<GardenFx>();
        fx.transform.SetParent(home);
        fx.quad = quad;
        fx.crest = Mat("garden_foot", "Crest", ("_Mode", 0f), ("_Color", C(1.05f, .78f, .86f, .25f)), ("_Lost", 0f));
        fx.plank = Mat("garden_plank", "Crest", ("_Mode", 1f), ("_Color", C(1.55f, .62f, .46f, .3f)));
        fx.petals = Particles("garden_petals", fx.transform, Mat("garden_petals", "Petals", ("_MainTex", Tex("petal")), ("_Float", 2f), ("_Tint", C(1.25f, 1.42f, 1.36f))), 420, .012f, .10f, 0);
        fx.glow = Particles("garden_glow", fx.transform, Mat("garden_glow", "Fx", ("_Mode", 7f), ("_Color", C(1.6f, 1.6f, 1.6f))), 420, 0, 0, 0);
        g.fx = fx;

        // ---- 境内からの、白い花びらの細い道
        var line = new[] { new Vector3(-5.4f, 0, -1.9f), new Vector3(-7.6f, 0, .2f), new Vector3(-10.0f, 0, 1.45f), new Vector3(-13.4f, 0, 1.45f), new Vector3(-16.6f, 0, 1.6f) };
        g.trail = line;
        float High(Vector3 p) { return walk.Raycast(new Ray(p + Vector3.up * 3, Vector3.down), out var h, 6) ? Mathf.Max(0, h.point.y) : 0; }
        MeshObj("petals_path", Save(Petals(620, _ =>
        {
            int i = Random.Range(0, line.Length - 1);
            var p = Vector3.Lerp(line[i], line[i + 1], Random.value) + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (Mathf.Abs(Random.value + Random.value - 1) * .62f);
            p.y = High(p) + .014f;
            return (p, Random.Range(.05f, .095f));
        }), "petals_path"), Mat("petals_path", "Petals", ("_MainTex", Tex("petal")), ("_Float", 1f), ("_Tint", C(1.2f, 1.36f, 1.30f))), NoReflect).transform.SetParent(home);
        Thin(a, b);

        // ---- 岸の草と岩。歩く線は空けておく
        var rocks = new[] { (-21.6f, 2.2f, 2, .42f), (-22.6f, 3.9f, 0, .5f), (-13.9f, 3.0f, 2, .36f), (-22.4f, 13.2f, 0, .75f), (-14.0f, 12.3f, 2, .4f), (-27.0f, 20.4f, 0, .7f), (-27.9f, 13.5f, 2, .6f), (-28.3f, 17.4f, 0, .6f), (-25.6f, 4.4f, 2, .4f), (-33.0f, 3.0f, 0, .9f) };
        foreach (var (x, z, kind, size) in rocks) { var o = Put("rock" + kind, new Vector3(x, -.12f, z), Random.value * 360, size, home); o.AddComponent<MeshCollider>().sharedMesh = Me("rock" + kind); }
        var tufts = new List<Matrix4x4>();
        void Tuft(float x, float z, float spread, int n) { for (int i = 0; i < n; i++) { var p = new Vector3(x, 0, z) + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (Mathf.Sqrt(Random.value) * spread); tufts.Add(Matrix4x4.TRS(p + Vector3.down * .10f, Quaternion.Euler(0, Random.value * 360, 0), Vector3.one * Random.Range(.8f, 1.5f))); } }
        foreach (var (x, z, _, size) in rocks) Tuft(x, z, size * 1.7f, 9);
        foreach (var l in far.Append(g.branch)) Tuft(l.at.position.x, l.at.position.z, .95f, 11);
        foreach (var (x, z) in new[] { (-21.4f, .9f), (-13.9f, 2.6f), (-29.2f, 6.9f), (-29.2f, 11.2f), (-29.1f, 15.0f), (-28.9f, 19.2f), (-25.6f, 21.6f), (-27.6f, 21.4f), (-25.8f, 23.8f), (-25.7f, 27.4f), (-26.8f, 4.1f), (-26.6f, .6f) }) Tuft(x, z, .7f, 13);
        var bushes = new List<Matrix4x4>();
        for (int i = 0; i * 4 < plan.mound.Length; i++)
        {
            float mx = plan.mound[i * 4], mz = plan.mound[i * 4 + 1], mr = plan.mound[i * 4 + 2], mh = plan.mound[i * 4 + 3];
            for (int k = 0; k < (i == 0 ? 15 : 8); k++) { var q = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (Mathf.Sqrt(Random.value) * mr * .72f); float r = q.magnitude / mr; bushes.Add(Matrix4x4.TRS(new Vector3(mx + q.x, mh * (1 - r * r * (3 - 2 * r)) - .22f, mz + q.z), Quaternion.Euler(0, Random.value * 360, 0), Vector3.one * Random.Range(.55f, 1.0f))); }
            Tuft(mx, mz, mr * 1.05f, 0);
        }
        var bushMats = For("bush");
        scatter.sets = scatter.sets.Concat(new[]
        {
            new Scatter.Set { mesh = Me("grass"), mats = new[] { mats["grass"] }, m = tufts.ToArray(), maxDist = 42, cell = 14, layer = NoReflect },
            new Scatter.Set { mesh = Me("bush"), mats = bushMats, m = bushes.ToArray(), maxDist = 80, cell = 26, layer = 0 }
        }).ToArray();

        g.player = pc;
        g.world = world;
        g.duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        g.story = UnityEngine.Object.FindFirstObjectByType<Story>();
        if (!g.duel || !g.story) throw new Exception("水庭は、剣戟と物語を作ったあとに組み立てる");
        foreach (var r in home.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer == Layers.MirrorOnly && r.shadowCastingMode != ShadowCastingMode.Off) throw new Exception("映り込みだけの物が影を落とす: " + r.name);
        if ((pc.GetComponent<PlayerCamera>().cam.cullingMask & 1 << Layers.MirrorOnly) != 0) throw new Exception("映り込みだけの物が、ふつうのカメラに映る");
    }

    static Mesh Quad()
    {
        var m = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        m.RecalculateBounds();
        return m;
    }

    // 橋と紋が読めるように、その水面に浮く花びらだけを間引く。残りの花びらの位置は変えない
    static void Thin(Vector3 a, Vector3 b)
    {
        var m = GameObject.Find("petals_float").GetComponent<MeshFilter>().sharedMesh;
        var v = m.vertices;
        var t = m.triangles;
        var keep = new List<int>(t.Length);
        var d = new Vector2(b.x - a.x, b.z - a.z);
        for (int i = 0; i < t.Length; i += 6)
        {
            var p = v[t[i]];
            var q = new Vector2(p.x - a.x, p.z - a.z);
            float off = (q - d * Mathf.Clamp01(Vector2.Dot(q, d) / d.sqrMagnitude)).magnitude;
            float stay = off < 2.6f ? .10f : off < 3.8f ? .4f : 1;
            if (p.x > -26 && p.x < -12.5f && p.z > 15 && p.z < 22) stay = Mathf.Min(stay, .22f);
            if (p.x < -26 && p.z > 21.8f || p.x < -30 && p.z > 5) stay = 0;   // 壇と石道の下
            if (Random.value < stay) for (int k = 0; k < 6; k++) keep.Add(t[i + k]);
        }
        var bounds = m.bounds;
        m.SetTriangles(keep, 0, false);
        m.bounds = bounds;
        UnityEditor.EditorUtility.SetDirty(m);
    }

    // 後から灯る灯籠の明かり。組ごとに1色ずつ、1枚の画像へ焼く(範囲は lampmap と同じ)
    static Texture2D LampMapB(Vector3[][] groups)
    {
        const int w = 256, h = 320;
        var px = new Color[w * h];
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            var p = new Vector2(-45 + (i + .5f) / w * 90, -32 + (j + .5f) / h * 130);
            var c = Color.clear;
            for (int k = 0; k < 4; k++)
            {
                float s = 0;
                foreach (var l in groups[k]) { float q = (new Vector2(l.x, l.z) - p).sqrMagnitude; s += Mathf.Max(0, 1 / (1 + q * .55f) * Mathf.Clamp01(1.25f - Mathf.Sqrt(q) / 9)); }
                c[k] = Mathf.Sqrt(Mathf.Clamp01(s));
            }
            px[j * w + i] = c;
        }
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        t.SetPixels(px);
        var path = G + "Textures/lampmap_garden.png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        UnityEditor.AssetDatabase.ImportAsset(path);
        var im = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
        im.sRGBTexture = false; im.mipmapEnabled = false; im.wrapMode = TextureWrapMode.Clamp; im.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; im.alphaIsTransparency = false;
        im.SaveAndReimport();
        return Tex("lampmap_garden");
    }
}
