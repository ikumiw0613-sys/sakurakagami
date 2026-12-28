// 序章の舞台「灯野の里」を組み立てる。形と配置は Tools/blender/village.py と village_plan.py が決める
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;
public static partial class SceneBuilder
{
    /// <summary>里の原点(木橋の中心)。社から遠く離し、互いに見えないようにする</summary>
    static readonly Vector3 Sato = new Vector3(1500, 0, 0);
    [Serializable] class Road { public string name; public float w; public float[] p; } [Serializable] class Plan { public Item[] items, points; public Road[] paths; public float[] bound; }

    const float Drop = .55f;   // village_plan.py の DROP と同じ

    static void VillageMaterials()
    {
        const string E = "Environment", F = "Foliage"; Color cool = C(.66f, .68f, .88f), warm = C(.72f, .62f, .74f);
        void Add(string n, Material m) => mats[n] = m;
        Add("wood", Mat("wood", E, ("_MainTex", Tex("wood")), ("_Tint", C(1.20f, 1.14f, 1.08f)), ("_Rim", .22f), ("_Soft", .12f), ("_Shade", warm)));
        Add("thatch", Mat("thatch", E, ("_MainTex", Tex("thatch")), ("_Tint", C(1.10f, 1.10f, 1.16f)), ("_Rim", .3f), ("_Soft", .3f), ("_Shade", C(.74f, .64f, .70f))));
        Add("rock2", Mat("rock2", E, ("_Stone", .8f), ("_Moss", .55f), ("_Rim", .3f), ("_Soft", .14f), ("_Wet", .25f), ("_Shade", cool)));
        Add("stair2", Mat("stair2", E, ("_Stone", .8f), ("_Moss", .30f), ("_Rim", .2f), ("_Soft", .1f), ("_Shade", cool)));
        Add("bark2", Mat("bark2", E, ("_Grain", 1f), ("_Stone", .5f), ("_Moss", .55f), ("_Rim", .35f), ("_Soft", .16f), ("_Shade", C(.70f, .60f, .80f))));
        Add("mount2", Mat("mount2", E, ("_Stone", .35f), ("_Soft", .5f), ("_Rim", 0f), ("_Scale", .30f), ("_Shade", C(.62f, .74f, 1f))));
        Add("bowl", Mat("bowl", E, ("_Spec", 1.6f), ("_Rim", 1f), ("_Shade", cool)));
        Add("cloth2", Mat("cloth2", E, ("_Rim", .5f), ("_Soft", .14f), ("_Shade", C(.7f, .7f, .95f))));
        Add("field", Mat("field", "Field", ("_Turf", Tex("turf")), ("_Dirt", Tex("dirt")), ("_Litter", Tex("litter"))));
        Add("springleaf", Mat("springleaf", F, ("_MainTex", Tex("spring")), ("_Tint", C(.92f, .86f, .92f)), ("_ShadeCol", C(.50f, .64f, .68f)), ("_Edge", .35f), ("_Wind", .10f), ("_Trans", .8f), ("_Lit", 1.0f)));
        Add("springgrass", Mat("springgrass", F, ("_MainTex", Tex("spring")), ("_Tint", C(.95f, .84f, .90f)), ("_Ground", 1f), ("_Edge", 0f), ("_ShadeCol", C(.55f, .72f, .60f)), ("_Wind", .3f), ("_Trans", .8f)));
        Add("flowers", Mat("flowers", F, ("_MainTex", Tex("flowers")), ("_Ground", 1f), ("_Edge", 0f), ("_ShadeCol", C(.68f, .74f, .78f)), ("_Wind", .22f), ("_Trans", .5f)));
        Add("blossom_day", Mat("blossom_day", F, ("_MainTex", Tex("blossom")), ("_Tint", C(1.05f, 1.19f, 1.13f)), ("_ShadeCol", C(.96f, .82f, .90f)), ("_Wind", .08f), ("_Trans", .6f), ("_Lit", .95f)));
        Add("paint_old", Mat("paint_old", E, ("_Chip", 1f), ("_Grain", 1f), ("_Moss", .2f), ("_Tint", C(.76f, 1.35f, 1.5f)), ("_Spec", .05f), ("_Rim", .25f), ("_Shade", C(.72f, .52f, .66f))));
        Add("leaf_day", Mat("leaf_day", F, ("_MainTex", Tex("leaves")), ("_Tint", C(1.12f, .98f, .66f)), ("_ShadeCol", C(.50f, .62f, .74f)), ("_Edge", .35f), ("_Wind", .06f), ("_Trans", .5f)));
        Add("tiles_old", Mat("tiles_old", E, ("_Tiles", 1f), ("_Moss", .35f), ("_Tint", C(2.4f, 1.55f, .95f)), ("_Spec", .1f), ("_Rim", .3f), ("_Shade", C(.66f, .66f, .84f)), ("_Cull", 0f)));
        Add("timber", Mat("timber", E, ("_Tint", C(.36f, .95f, 1.0f)), ("_Grain", 1f), ("_Rim", .25f), ("_Soft", .1f), ("_Shade", warm)));
        Add("gilt_old", Mat("gilt_old", E, ("_Tint", C(.32f, .34f, .5f)), ("_Shade", warm)));
        Add("brass", Mat("brass", E, ("_Tint", C(1.2f, 1.08f, .86f)), ("_Spec", 1.4f), ("_Rim", 1.2f), ("_Emit", .12f), ("_Shade", warm)));
        Add("cap_old", Mat("cap_old", E, ("_Tint", C(2.1f, 1.45f, .72f)), ("_Moss", .35f), ("_Rim", .25f), ("_Shade", cool)));
        Add("river", Mat("river", "Water", ("_Normal", Tex("water_normal")), ("_Deep", C(.045f, .17f, .27f)), ("_Shallow", C(.50f, .82f, .88f)), ("_Absorb", 1.5f), ("_Wave", .30f), ("_Refl", .72f), ("_Flow", new Vector4(.85f, 0, Sato.x + 9.5f, -1.2f)), ("_Foam", .8f)));
    }

    // 社のために作った物を、昼の里に置くときの材質
    static readonly Dictionary<string, string> Daylight = new Dictionary<string, string> { ["paint"] = "paint_old", ["stone"] = "rock2", ["glow"] = "paper", ["steel"] = "brass", ["blossom"] = "blossom_day", ["bark"] = "bark2", ["leaf"] = "leaf", ["gold"] = "plain" };
    static Material[] Day(string model) => Info(model).materials.Select(x => mats[Daylight.TryGetValue(x, out var d) ? d : mats.ContainsKey(x) ? x : "rock2"]).ToArray();

    // 小さな社は、朱と金をやめて古びた白木に
    static Material[] Plain(string model) => Info(model).materials.Select(x => mats[x switch { "paint" => "timber", "gold" => "gilt_old", "roof" => "tiles_old", "roof2" or "roofcap" => "cap_old", "lacquer" => "timber", "stone" => "rock2", "glow" => "paper", _ => x }]).ToArray();

    static Village Village(SakuraWorld world, Renderer fall)
    {
        VillageMaterials();
        var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(M + "village.json"));
        var keep = root;
        var v = new GameObject("灯野の里").AddComponent<Village>();
        root = v.transform;
        root.position = Sato;
        GameObject Add(string model, Vector3 p, float r = 0, float s = 1, Transform par = null, bool shadow = true) { var g = Put(model, Sato + p, r, s, par, shadow); g.GetComponent<MeshRenderer>().sharedMaterials = Day(model); return g; }
        void Wall(string n, Vector3 p, float yaw, Vector3 size, Transform par, int layer = Layers.Unseen) { var w = Node(n, par); w.layer = layer; w.transform.SetPositionAndRotation(Sato + p, Quaternion.Euler(0, yaw, 0)); Box(w, Vector3.zero, size); }

        // 地形: どの時代にも共通
        var land = Node("地形").transform; land.localPosition = Vector3.zero;
        Add("sato_ground", Vector3.zero, par: land, shadow: false).AddComponent<MeshCollider>().sharedMesh = Me("sato_ground");
        Add("sato_mount", Vector3.zero, par: land, shadow: false);
        var wm = new Mesh { vertices = new[] { new Vector3(-150, 0, -14), new Vector3(150, 0, -14), new Vector3(150, 0, 14), new Vector3(-150, 0, 14) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; wm.RecalculateNormals();
        var river = MeshObj("川", Save(wm, "sato_river"), mats["river"], WaterL); river.transform.SetParent(land, false); river.transform.localPosition = Vector3.zero;
        for (int i = 0; i + 3 < plan.bound.Length; i += 2)
        {
            Vector3 a = new Vector3(plan.bound[i], 3, plan.bound[i + 1]), b = new Vector3(plan.bound[i + 2], 3, plan.bound[i + 3]), d = b - a;
            Wall("里の端", (a + b) / 2, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, new Vector3(.5f, 16, d.magnitude + .4f), land);
        }

        // この時代の建物と草木
        var era = Node("1855年の春").transform; era.localPosition = Vector3.zero;
        var sets = new List<Scatter.Set>(); var cherry = Vector3.zero;
        foreach (var it in plan.items)
        {
            var L = new List<(Vector3 p, float r, float s)>(); for (int i = 0; i < it.p.Length; i += 5) L.Add((new Vector3(it.p[i], it.p[i + 1], it.p[i + 2]), it.p[i + 3], it.p[i + 4]));
            bool grass = it.name is "sato_grass0" or "sato_grass1", flower = it.name is "sato_daisy" or "sato_rape" or "sato_pink", rock = it.name.StartsWith("boulder"), shrub = it.name is "sato_azalea" or "sato_bush" or "sato_camellia";
            if (grass || flower || rock || shrub || it.name.StartsWith("cedar"))
            {
                sets.Add(new Scatter.Set { mesh = Me(it.name), mats = it.name.StartsWith("cedar") ? new[] { mats["bark2"], mats["leaf_day"] } : Day(it.name), m = L.Select(q => Matrix4x4.TRS(Sato + q.p, Quaternion.Euler(0, q.r, 0), Vector3.one * q.s)).ToArray(), maxDist = it.name == "sato_grass1" ? 34 : grass ? 48 : flower ? 55 : rock ? 110 : shrub ? 120 : 500, cell = grass || flower ? 14 : rock ? 18 : 40, shadow = shrub || rock, layer = grass || flower ? NoReflect : 0 });
                if (rock) foreach (var q in L.Where(q => q.p.y > .2f && q.s > .5f)) { var c = Node("岩の当たり", era); c.layer = Layers.Unseen; c.transform.position = Sato + q.p; c.AddComponent<SphereCollider>().radius = .72f * q.s; }
                continue;
            }
            foreach (var q in L)
            {
                if (it.name.StartsWith("sakura")) { var far = Add(it.name, q.p, q.r, q.s, era, false); far.GetComponent<MeshFilter>().sharedMesh = LodMesh(it.name, 5, 2.05f); continue; }
                if (it.name == "sato_cherry") { cherry = q.p; Cherry(era, q.p, q.s); continue; }
                bool distant = it.name == "sato_house2" && q.p.z > 45;
                var g = Add(it.name, q.p, q.r, q.s, era, !distant);
                switch (it.name)
                {
                    case "sato_house0": Box(g, new Vector3(0, 2, 0), new Vector3(7.5f, 5, 6.3f)); Box(g, new Vector3(0, 5, 0), new Vector3(8.4f, 3, 7)); break;
                    case "sato_house1": Box(g, new Vector3(0, 2, 0), new Vector3(9.1f, 5, 7.1f)); Box(g, new Vector3(0, .25f, 4.1f), new Vector3(8.5f, .6f, 1.25f)); Box(g, new Vector3(0, 5, 0), new Vector3(10, 3, 8)); break;
                    case "sato_house2": Box(g, new Vector3(0, 2, 0), new Vector3(6.3f, 5, 5.1f)); Box(g, new Vector3(0, .25f, 2.9f), new Vector3(5.9f, .6f, 1)); break;
                    case "torii": Cap(g, new Vector3(-4.85f, 4, 0), 1.0f, 10); Cap(g, new Vector3(4.85f, 4, 0), 1.0f, 10); break;
                    case "hokora": g.GetComponent<MeshRenderer>().sharedMaterials = Plain(it.name); Box(g, new Vector3(0, 3, 0), new Vector3(5, 7, 5)); break;
                    case "lantern": Box(g, new Vector3(0, 1.4f, 0), new Vector3(1.1f, 3.2f, 1.1f)); break;
                    case "sato_barrel": Cap(g, new Vector3(0, .5f, 0), .38f, 1.4f); break;
                    case "sato_firewood": Box(g, new Vector3(0, .6f, 0), new Vector3(1.8f, 1.6f, .7f)); break;
                    case "sato_basin": Box(g, new Vector3(0, .5f, .1f), new Vector3(1.6f, 1.6f, 1.2f)); break;
                    case "sato_laundry": g.layer = 0; break;
                    case "sato_fence": Wall("柵の当たり", q.p + Vector3.up * .7f, q.r, new Vector3(2.7f * q.s, 1.8f, .3f), era); break;
                }
                if (it.name.StartsWith("sato_cedar")) Cap(g, new Vector3(0, 2, 0), .85f, 6);
                if (it.name.StartsWith("sato_keyaki")) Cap(g, new Vector3(0, 1.5f, 0), .42f, 5);
            }
        }
        // 手前の道に落ちる木漏れ日。枝は画面の外(頭の上)にあるものとして、影だけを落とす
        foreach (var (q, r) in new[] { (new Vector3(3.6f, 1, -15.4f), 0f), (new Vector3(3.2f, 1, -21.5f), 140f), (new Vector3(-2.2f, 1.4f, -27.5f), 60f), (new Vector3(5.4f, 1, 10.5f), 210f) }) { var g = Add("sato_dapple", q, r, 1, era); g.name = "木漏れ日"; g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
        var scat = Node("草木", era).AddComponent<Scatter>(); scat.sets = sets.ToArray();

        // 木橋: 床は通れる面、欄干は人だけが当たる(カメラは押されない)
        const float L_ = 7.3f, W_ = 1.62f; float Arc(float z) => 1.42f - Drop + .16f * (1 - z / L_ * (z / L_));
        Slope("橋の床", Enumerable.Range(0, 15).Select(i => { float z = -L_ - .5f + (2 * L_ + 1) * i / 14; float y = i is 0 or 14 ? 1.30f - Drop : Arc(z); return (new Vector3(-W_, y, z), new Vector3(W_, y, z)); }).ToArray(), era);
        foreach (int s in new[] { -1, 1 }) Wall("欄干", new Vector3(s * (W_ + .02f), 1.75f, 0), 0, new Vector3(.26f, 2.6f, 2 * L_ + .2f), era);
        // 石段: 見た目は段、当たりはなめらかな坂。寸法は village_plan.py の FLIGHTS と同じ
        void Flight(Vector3 a, Vector3 b, float w) { var d = b - a; d.y = 0; d.Normalize(); var s = new Vector3(d.z, 0, -d.x) * w; float up = (b.y - a.y) / (new Vector2(b.x - a.x, b.z - a.z).magnitude); var p0 = a - d * .35f; p0.y = a.y - .10f; var p3 = b + d * .5f; p3.y = b.y - .02f; Slope("石段の坂", new[] { p0, a + Vector3.up * .12f, b + Vector3.up * .02f, p3 }.Select(p => (p - s, p + s)).ToArray(), era); }
        Flight(new Vector3(-11, 1.07f, 17.4f), new Vector3(-11, 2.87f, 22.6f), 2.2f); Flight(new Vector3(-13, 2.95f, 28.4f), new Vector3(-17.2f, 5.95f, 36), 1.9f); Flight(new Vector3(3.7f, .04f, 5.9f), new Vector3(3.7f, .83f, 8.5f), .9f);

        // 花びら: 一本桜のまわりに多く、ほかはまばらに。川を下るものも
        void Fall(string n, int count, Vector4 box, Vector4 at) => MeshObj(n, Save(Petals(count, i => (new Vector3(Random.value, Random.value, Random.value), Random.Range(.045f, .085f))), n), Mat(n, "Petals", ("_MainTex", Tex("petal")), ("_Tint", C(1.02f, .92f, .94f)), ("_Box", box), ("_At", at), ("_Float", 0f)), NoReflect).transform.SetParent(era, true);
        Fall("sato_petals_cherry", 1300, new Vector4(24, 9, 22, 0), new Vector4(Sato.x + cherry.x, cherry.y + 4.3f, cherry.z, 1)); Fall("sato_petals", 420, new Vector4(34, 14, 34, 0), Vector4.zero);
        MeshObj("sato_petals_river", Save(Petals(900, i => (new Vector3(Random.Range(-40f, 40f), .012f, Random.Range(-5.2f, 5.2f)), Random.Range(.06f, .10f))), "sato_petals_river"), Mat("sato_petals_river", "Petals", ("_MainTex", Tex("petal")), ("_Box", new Vector4(80, 1, 1, .8f)), ("_At", new Vector4(Sato.x, 0, 0, -1)), ("_Float", 1f)), NoReflect).transform.SetParent(era, true);

        // 夜の社の、手水鉢の上の桜。昼は木立の奥に見えている
        { var g = Put("sakura1", Sato + new Vector3(-24.9f, 5.7f, 37.2f), 210, .78f, era, true); g.name = "手水鉢の桜"; g.GetComponent<MeshRenderer>().sharedMaterials = Day("sakura1"); Cap(g, new Vector3(0, 1.5f, 0), .4f, 5); }
        // 刻々の光と空
        v.world = world; v.era = era.gameObject; v.hide = new[] { fall };
        Village.Sky Hour(Material sky, SakuraWorld.Mood mood, Vector3 sun, float power) => new Village.Sky { sky = sky, mood = mood, sun = sun.normalized, power = power };
        var noon = Mat("sato_sky", "Sky", ("_Night", 0f), ("_Cover", .045f), ("_Top", C(.10f, .28f, .74f)), ("_Mid", C(.20f, .47f, .92f)), ("_Low", C(.70f, .86f, 1.02f)), ("_Glow", C(.10f, .10f, .08f)), ("_CloudLit", C(1.12f, 1.10f, 1.06f)), ("_CloudDark", C(.80f, .90f, 1.02f)));
        var dusk = Mat("sato_dusk", "Sky", ("_Night", 0f), ("_Cover", .03f), ("_Top", C(.16f, .22f, .52f)), ("_Mid", C(.62f, .42f, .58f)), ("_Low", C(1.05f, .62f, .38f)), ("_Glow", C(1.0f, .50f, .22f)), ("_CloudLit", C(1.25f, .74f, .48f)), ("_CloudDark", C(.52f, .36f, .56f)));
        var night = Mat("sato_night", "Sky", ("_Night", 1f), ("_Cover", .05f), ("_Top", C(.018f, .055f, .20f)), ("_Mid", C(.040f, .13f, .38f)), ("_Low", C(.17f, .29f, .56f)), ("_Glow", C(.20f, .26f, .40f)), ("_CloudLit", C(.36f, .47f, .74f)), ("_CloudDark", C(.09f, .16f, .36f)));
        var indoors = new SakuraWorld.Mood { fogAway = Color.black, fogToward = Color.black, density = 0, low = 0, height = .03f, start = 90, sky = C(.24f, .21f, .24f), ground = C(.20f, .13f, .10f), fill = C(.10f, .06f, .04f), sun = C(1f, .80f, .60f), fire = C(1.0f, .46f, .15f) };
        Vector3 inside = Sato + new Vector3(0, 0, -400), sleeping = Sato + new Vector3(0, 0, -430);
        indoors.glow = new[] { new Vector4(inside.x, inside.y + .22f, inside.z, 2.5f), new Vector4(inside.x, inside.y + 1.7f, inside.z + .3f, .9f) };
        v.hours = new[] {
            Hour(noon, new SakuraWorld.Mood { fogAway = C(.46f, .66f, .92f), fogToward = C(.80f, .86f, .92f), sky = C(.50f, .60f, .80f), ground = C(.40f, .37f, .30f), fill = C(.10f, .09f, .07f), sun = C(1f, .92f, .78f), density = .00052f, low = .45f, height = .03f, start = 26 }, new Vector3(.5f, .78f, -.38f), 1.7f),
            Hour(dusk, new SakuraWorld.Mood { fogAway = C(.58f, .42f, .52f), fogToward = C(1.05f, .64f, .40f), sky = C(.54f, .46f, .64f), ground = C(.42f, .30f, .26f), fill = C(.14f, .08f, .05f), sun = C(1f, .60f, .32f), density = .0011f, low = .7f, height = .03f, start = 22 }, new Vector3(-.86f, .27f, .30f), 1.75f),
            Hour(night, new SakuraWorld.Mood { fogAway = C(.055f, .115f, .29f), fogToward = C(.17f, .27f, .50f), sky = C(.17f, .25f, .50f), ground = C(.085f, .10f, .20f), fill = C(.10f, .12f, .19f), sun = C(.70f, .82f, 1f), density = .0019f, low = 1.0f, height = .06f, start = 16 }, new Vector3(.46f, .66f, .52f), 1.0f),
            Hour(night, indoors, new Vector3(-.15f, .55f, -.85f), .62f),
            Hour(night, new SakuraWorld.Mood { fogAway = Color.black, fogToward = Color.black, density = 0, height = .03f, start = 90, sky = C(.19f, .25f, .44f), ground = C(.09f, .10f, .18f), fill = C(.07f, .09f, .15f), sun = C(.66f, .78f, 1f) }, new Vector3(.45f, .75f, -.35f), .62f) };
        var vol = Node("昼の色", root).AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 5; vol.sharedProfile = DayPost(); v.daylight = vol.gameObject;
        // 灯野家の中。里から離れた所に置き、会話のあいだだけ出す
        GameObject Inside(string n, string model, Vector3 at, float floor) { var g = Node(n, root); g.transform.position = at; Add(model, at - Sato, 0, 1, g.transform, false); Box(g, new Vector3(0, floor - .25f, 0), new Vector3(9, .5f, 9)); return g; }
        v.hearth = Inside("囲炉裏の間", "sato_room", inside, 0); v.bed = Inside("寝間", "sato_bedroom", sleeping, -.05f);
        var blaze = MeshObj("囲炉裏の火", Save(Cards(new[] { (new Vector3(0, .02f, 0), new Vector2(.34f, .46f), .3f, 1f), (new Vector3(.08f, .0f, .05f), new Vector2(.22f, .30f), .7f, 1f), (new Vector3(-.09f, .0f, -.03f), new Vector2(.20f, .28f), .1f, 1f) }), "hearthfire"), Mat("hearthfire", "Fx", ("_Mode", 0f), ("_Color", C(1.7f, .42f, .06f)), ("_Core", C(2.0f, 1.25f, .45f)), ("_Speed", 1.1f)), NoReflect); blaze.transform.SetParent(v.hearth.transform, false); blaze.transform.localPosition = new Vector3(0, -.03f, 0);
        var warm = Node("火の照り返し", v.hearth.transform).AddComponent<Light>(); warm.type = LightType.Point; warm.transform.localPosition = new Vector3(0, .75f, 0); warm.range = 4.5f; warm.color = C(1f, .55f, .24f); warm.intensity = 1.2f; warm.shadows = LightShadows.None;
        v.spots = plan.points.Select(p => new Village.Spot { name = p.name, at = Sato + new Vector3(p.p[0], p.p[1], p.p[2]) }).ToArray();
        v.paths = plan.paths.Select(p => new Village.Path { name = p.name, half = p.w, p = Enumerable.Range(0, p.p.Length / 2).Select(i => new Vector2(p.p[i * 2], p.p[i * 2 + 1])).ToArray() }).ToArray();
        root = keep;
        v.gameObject.SetActive(false);
        return v;
    }

    // 帯の左右の点を順につないだ、歩ける面
    static void Slope(string name, (Vector3 l, Vector3 r)[] P, Transform par)
    {
        var m = new Mesh(); m.SetVertices(P.SelectMany(p => new[] { p.l, p.r }).ToList()); m.SetTriangles(Enumerable.Range(0, P.Length - 1).SelectMany(i => new[] { i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3 }).ToArray(), 0); m.RecalculateBounds();
        var g = Node(name, par); g.transform.position = Sato; g.AddComponent<MeshCollider>().sharedMesh = Save(m, "sato_slope" + slopes++);
    }
    static int slopes;

    static void Cherry(Transform par, Vector3 p, float s)
    {
        var g = Node("一本桜", par); g.transform.position = Sato + p; g.transform.localScale = Vector3.one * s; var l1 = LodMesh("sato_cherry", 2, 1.36f); var l2 = LodMesh("sato_cherry", 4, 1.85f);
        Renderer Part(string n, Mesh m, ShadowCastingMode sh) { var c = Node(n, g.transform); c.transform.localPosition = Vector3.zero; c.transform.localScale = Vector3.one; c.AddComponent<MeshFilter>().sharedMesh = m; var r = c.AddComponent<MeshRenderer>(); r.sharedMaterials = Day("sato_cherry"); r.shadowCastingMode = sh; r.lightProbeUsage = LightProbeUsage.Off; return r; }
        var a = Part("lod0", Me("sato_cherry"), ShadowCastingMode.Off); var b = Part("lod1", l1, ShadowCastingMode.Off); var d = Part("lod2", l2, ShadowCastingMode.Off); Part("shadow", l2, ShadowCastingMode.ShadowsOnly);
        var lg = g.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.55f, new[] { a }), new LOD(.22f, new[] { b }), new LOD(.01f, new[] { d }) }); lg.RecalculateBounds();
        foreach (var (c, r) in new[] { (new Vector3(.0f, .8f, 0), 1.0f), (new Vector3(.9f, 1.9f, .1f), .95f), (new Vector3(1.9f, 2.9f, 0), .8f) }) { var q = g.AddComponent<SphereCollider>(); q.center = c; q.radius = r; }
    }

    static VolumeProfile DayPost()
    {
        const string p = "Assets/Settings/SatoPost.asset"; AssetDatabase.DeleteAsset(p); var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, p); T Add<T>() where T : VolumeComponent { var c = v.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, v); c.SetAllOverridesTo(false); return c; }
        var b = Add<Bloom>(); b.threshold.Override(1.0f); b.intensity.Override(.35f); b.tint.Override(C(1f, .97f, .92f)); var c = Add<ColorAdjustments>(); c.postExposure.Override(.10f); c.contrast.Override(14); c.saturation.Override(-6); var g = Add<LiftGammaGain>(); g.lift.Override(new Vector4(1.0f, .99f, 1.02f, 0)); g.gain.Override(new Vector4(1.03f, 1.01f, .97f, 0)); var vi = Add<Vignette>(); vi.intensity.Override(.12f); EditorUtility.SetDirty(v); return v;
    }
}
