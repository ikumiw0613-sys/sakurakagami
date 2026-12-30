// 第二章「水鏡の迷宮」のシーンを組み立てる。形と配置は Tools/blender/suikyo.py と suikyo_plan.py が決める。メニュー: 桜鏡 → 第二章のシーンを作り直す
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;
public static partial class SceneBuilder
{
    [Serializable] class SuikyoPlan { public Item[] items, points; public Road[] paths; public float[] stones, steady, tunnel; }

    [MenuItem("桜鏡/第二章のシーンを作り直す")]
    public static void BuildSuikyo()
    {
        AssetDatabase.Refresh(); Random.InitState(22); Textures(); Materials(); VillageMaterials();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("水鏡の迷宮").transform;
        var plan = JsonUtility.FromJson<SuikyoPlan>(File.ReadAllText(M + "suikyo.json"));
        Vector3 At(string n) { var p = plan.points.First(q => q.name == n).p; return new Vector3(p[0], p[1], p[2]); }
        var world = new GameObject("World").AddComponent<SakuraWorld>();
        SuikyoMaterials();

        // ---- 地形と、動かない大きな物 ----
        GameObject Add(string model, Vector3 p, float yaw = 0, float s = 1, Transform par = null, bool shadow = true) { var g = Put(model, p, yaw, s, par, shadow); g.GetComponent<MeshRenderer>().sharedMaterials = Wet(model); return g; }
        void Touch(string name, string mesh, int layer = 0) { var g = Node(name); g.layer = layer; g.AddComponent<MeshCollider>().sharedMesh = Me(mesh); }
        GameObject Wall(string n, Vector3 p, float yaw, Vector3 size, Transform par = null) { var w = Node(n, par); w.layer = Layers.Unseen; w.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Box(w, Vector3.zero, size); return w; }
        var land = Node("地形").transform;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 3; b++) { var n = $"mizu_ground_{a}{b}"; Add(n, Vector3.zero, par: land, shadow: true).AddComponent<MeshCollider>().sharedMesh = Me(n); }
        Add("sato_mount", new Vector3(0, -2, 0), 0, 1.45f, land, false);
        Touch("歩ける範囲の縁", "mizu_bounds", Layers.Unseen);
        Add("mizu_cloister", Vector3.zero); Touch("回廊の当たり", "mizu_cloister_walk");
        Add("mizu_tunnel", Vector3.zero, shadow: false); Touch("地下水路の当たり", "mizu_tunnel_walk");
        Add("mizu_weir", Vector3.zero); Touch("堰の当たり", "mizu_weir_walk");
        var gate = Add("mizu_gate", new Vector3(-25.5f, 3.4f, 83.4f)); Box(gate, new Vector3(0, 10, .4f), new Vector3(31, 21, 3));

        // ---- 水 ----
        var waters = Node("水").transform;
        Transform Sheet(string model, Material m, int layer = WaterL) { var g = MeshObj(model, Me(model), m, layer); g.transform.SetParent(waters, true); return g.transform; }
        var water = new GameObject("SuikyoWater").AddComponent<SuikyoWater>();
        water.lake = Sheet("mizu_lake", mats["mizu"]); water.marsh = Sheet("mizu_marsh", mats["mizu"]); water.inlet = Sheet("mizu_inlet", mats["mizu"]);
        water.west = Sheet("mizu_west", mats["mizu_west"]); water.pond = Sheet("mizu_pond", mats["mizu_own"]); water.intake = Sheet("mizu_intake", mats["mizu_own"]); water.stream = Sheet("mizu_stream", mats["mizu_stream"]);
        Sheet("mizu_under", mats["mizu_dark"]); Sheet("mizu_falls", Mat("mizu_fall", "Fx", ("_Mode", 2f), ("_Dst", 10f), ("_Color", C(.30f, .46f, .58f)), ("_Core", C(.66f, .78f, .84f)), ("_Speed", 1f)), NoReflect);
        var lotus = Add("mizu_lotus", Vector3.zero, shadow: false); water.lotus = lotus.transform;
        water.sluice = Add("mizu_sluice", Vector3.zero).transform;
        Add("mizu_frame", new Vector3(-93.5f, 5, 7)); water.wheel = Add("mizu_wheel", new Vector3(-93.5f, 5, 7)).transform;
        Wall("水車の当たり", new Vector3(-93.5f, 2.2f, 7), 0, new Vector3(9, 9, 5));
        water.zones = AssetDatabase.LoadAssetAtPath<TextAsset>(M + "suikyo_zones.bytes"); water.zoneRect = new Vector4(-240, -60, 372, 180);

        // 水面にだけ映る社。湖と一緒に上下する
        var torii = Add("torii", new Vector3(-1.3f, -1.4f, 22.7f), 125, .8f); Solid(torii, "torii");
        var shrine = Add("shrine", new Vector3(-22, 4.4f, 26), -38, .60f, water.lake, false);
        foreach (var t in shrine.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.MirrorOnly;

        // ---- 置き物と草木 ----
        var props = Node("置き物").transform; var sets = new List<Scatter.Set>(); var floats = new List<Transform>();
        foreach (var it in plan.items)
        {
            var L = new List<(Vector3 p, float r, float s)>(); for (int i = 0; i < it.p.Length; i += 5) L.Add((new Vector3(it.p[i], it.p[i + 1], it.p[i + 2]), it.p[i + 3], it.p[i + 4]));
            bool grass = it.name is "sato_grass0" or "sato_grass1" or "mizu_reed", rock = it.name.StartsWith("boulder"), shrub = it.name is "sato_azalea" or "sato_bush", cedar = it.name.StartsWith("cedar") || it.name.StartsWith("sato_cedar"), bamboo = it.name.StartsWith("mizu_bamboo"), slab = it.name == "mizu_slab";
            if (grass || rock || shrub || cedar || bamboo || slab)
            {
                sets.Add(new Scatter.Set { mesh = Me(it.name), mats = cedar ? Info(it.name).materials.Select(x => mats[x.StartsWith("bark") ? "bark2" : "leaf_day"]).ToArray() : Wet(it.name), m = L.Select(q => Matrix4x4.TRS(q.p, Quaternion.Euler(0, q.r, 0), Vector3.one * q.s)).ToArray(), maxDist = it.name == "sato_grass1" ? 32 : it.name == "mizu_reed" ? 80 : grass ? 46 : slab ? 60 : rock ? 130 : shrub ? 110 : bamboo ? 130 : 600, cell = grass ? 14 : rock || slab ? 20 : bamboo ? 16 : 44, shadow = shrub || rock || bamboo, layer = grass ? NoReflect : 0 });
                if (rock) foreach (var q in L.Where(q => q.s > .5f)) { var c = Node("岩の当たり", props); c.layer = Layers.Unseen; c.transform.position = q.p; c.AddComponent<SphereCollider>().radius = .72f * q.s; }
                if (bamboo) foreach (var q in L) { var c = Node("竹の当たり", props); c.layer = Layers.Unseen; c.transform.position = q.p; Cap(c, new Vector3(0, 1.5f, 0), .1f, 4); }
                continue;
            }
            foreach (var q in L)
            {
                var g = Add(it.name, q.p, q.r, q.s, props);
                if (it.name.StartsWith("rock")) g.AddComponent<MeshCollider>().sharedMesh = Me(it.name);
                if (it.name.StartsWith("sakura")) { g.GetComponent<MeshFilter>().sharedMesh = LodMesh(it.name, 2, 1.38f); Cap(g, new Vector3(0, 1.5f, 0), .5f, 5); }
                if (it.name == "mizu_boat") { floats.Add(g.transform); Box(g, new Vector3(0, .25f, 0), new Vector3(1.2f, .5f, 4.6f)); }
                Solid(g, it.name);
            }
        }
        water.boats = floats.ToArray();
        var scat = Node("草木").AddComponent<Scatter>(); scat.sets = sets.ToArray();

        // ---- 光と空 ----
        var toSun = new Vector3(.62f, .52f, -.42f).normalized;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.LookRotation(-toSun); sun.color = C(1f, .91f, .76f); sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .82f;
        RenderSettings.sun = sun; RenderSettings.skybox = Mat("suikyo_sky", "Sky", ("_Night", 0f), ("_Cover", .03f), ("_Top", C(.16f, .34f, .70f)), ("_Mid", C(.38f, .58f, .86f)), ("_Low", C(.90f, .90f, .88f)), ("_Glow", C(.34f, .24f, .12f)), ("_CloudLit", C(1.12f, 1.06f, .98f)), ("_CloudDark", C(.74f, .82f, .92f)));
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = C(.50f, .58f, .72f); RenderSettings.ambientEquatorColor = C(.42f, .44f, .46f); RenderSettings.ambientGroundColor = C(.30f, .30f, .26f); RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        var lamp = new GameObject("LampLight").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 7; lamp.color = C(1f, .62f, .30f); lamp.intensity = 2.6f; lamp.transform.position = new Vector3(8, -30, 25);

        // ---- 主人公と剣戟 ----
        var start = At("start");
        var lampsAt = new[] { new Vector3(9.35f, -6.6f, 26.2f), new Vector3(8.8f, -6.6f, 33.6f), new Vector3(18.4f, -6.6f, 42.5f), new Vector3(28.6f, -6.6f, 53.6f), new Vector3(13.6f, -6.7f, 58.6f), new Vector3(2.0f, -6.75f, 60.9f), new Vector3(-14.0f, -6.8f, 58.6f), new Vector3(-23.7f, -6.8f, 54.2f) };
        var lampT = new List<Transform>();
        foreach (var p in lampsAt) { var g = Add("lantern", p, 0, .46f, props, false); g.name = "地下の灯り"; g.GetComponent<MeshRenderer>().sharedMaterials = Info("lantern").materials.Select(x => x == "glow" ? mats["glow"] : mats["rock2"]).ToArray(); Solid(g, "lantern"); lampT.Add(g.transform); }
        var (pc, an, wardrobe) = Hero(start + Vector3.up * .05f, 2, lamp, lampT.ToArray());
        var view = pc.GetComponent<PlayerCamera>(); pc.GetComponent<PlayerMotor>().fallLimit = -14; pc.GetComponent<PlayerMotor>().steep = .64f;
        var (cam, mirror, refl) = Eyes(view, start + new Vector3(1.6f, 1.2f, -3.4f), start + new Vector3(-.6f, 2.2f, 8));
        pc.GetComponent<PlayerEffects>().splash = Splash();
        var trail = Arms(pc, an); Fit(wardrobe);
        var flame = Mat("foxfire", "Fx", ("_Mode", 0f), ("_Color", C(.05f, 1.15f, 1.7f)), ("_Core", C(.9f, 1.7f, 1.8f)), ("_Speed", 1f));
        cam.cullingMask &= ~(1 << Layers.MirrorOnly);
        var pack = new GameObject("KoyoPack").AddComponent<KoyoPack>(); pack.player = pc; pack.arena = new Vector3(-50, .9f, 9); pack.arenaRadius = 6.0f;
        pack.members = new[] { Imp(pc, new Vector3(-48.5f, .9f, 10), "取水口の小妖(仮)", Mat("none", "None"), Shot(flame)) };
        Effects(view, trail); Sounds();
        var hud = Hud(pc); hud.pack = pack;
        world.noise = Tex("noise"); world.lampMap = Tex("lampmap"); world.lampRect = new Vector4(9000, 9000, .01f, .01f); world.fires = new Transform[0]; world.firePower = new float[0]; world.player = pc.transform; world.moon = sun; world.lampLight = lamp;
        water.player = pc; water.reflection = refl;

        // ---- 仕掛け ----
        var hooks = new List<Hook>();
        Hook Hang(string n, string key, Vector3 at, Transform par = null, float reach = 2.1f, float rise = 1.3f, Vector3 side = default) { var h = Node(n, par).AddComponent<Hook>(); h.transform.position = at; h.key = Tex("ui_key_" + key); h.reach = reach; h.rise = rise; h.side = side; hooks.Add(h); return h; }

        // 参道の板戸と、坂下の縄
        float along = 10; var doorAt = At("door"); var ahead = Quaternion.Euler(0, along, 0) * Vector3.forward;
        var door = Add("mizu_door", doorAt, along); foreach (int s in new[] { -1, 1 }) Box(door, new Vector3(s * 4.05f, 2, .1f), new Vector3(4.5f, 9, 1.1f)); Box(door, new Vector3(0, 4.9f, 0), new Vector3(8, 1.5f, .9f));
        var board = Add("mizu_shutter", doorAt, along, 1, door.transform); Box(board, new Vector3(0, 1.75f, 0), new Vector3(3.6f, 3.5f, .3f)); board.transform.localPosition = new Vector3(0, .02f, 0);
        var ropeAt = At("rope") + new Vector3(-.3f, 0, .6f); var rack = Add("mizu_rack", ropeAt, 60); Cap(rack, new Vector3(.9f, 1.5f, 0), .14f, 3.4f); Cap(rack, new Vector3(-.9f, 1.5f, 0), .14f, 3.4f);
        var cord = Add("mizu_rope", ropeAt + Vector3.up * 2.95f, 60, 1, rack.transform);
        var shutter = door.AddComponent<Shutter>(); shutter.board = board.transform; shutter.rope = cord.transform; shutter.player = pc; shutter.pull = Hang("縄", "pull", ropeAt, null, 2.0f, 1.5f); shutter.unbar = Hang("閂", "unbar", doorAt + ahead * .5f, null, 2.2f, 1.3f, ahead);

        // 沈む飛び石と、沈まない足場、浮き板
        for (int i = 0; i + 1 < plan.stones.Length; i += 2) { var g = Add("mizu_sink", new Vector3(plan.stones[i], 1.8f, plan.stones[i + 1]), i * 47 % 360, 1.12f); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = Me("mizu_sink"); mc.convex = true; g.AddComponent<SinkStone>(); }
        var posts = new List<Vector3> { new Vector3(21.4f, 0, -32.9f) };
        for (int i = 0; i + 1 < plan.steady.Length; i += 2) { var p = new Vector3(plan.steady[i], 2.4f, plan.steady[i + 1]); posts.Add(p); Add("mizu_steady", p, i * 61 % 360).AddComponent<MeshCollider>().sharedMesh = Me("mizu_steady"); }
        posts.Add(new Vector3(73.0f, 0, -10.5f));
        foreach (var p in new[] { new Vector3(19.7f, 2.06f, -33.0f), new Vector3(74.6f, 2.10f, -9.2f) }) Add("mizu_steady", p, 30, .7f).AddComponent<MeshCollider>().sharedMesh = Me("mizu_steady");   // 岸から浮き板へ上がる段
        var rafts = new List<Transform>(); List<Vector3> dryAt = new List<Vector3>(), wetAt = new List<Vector3>(); List<float> dryTurn = new List<float>(), wetTurn = new List<float>();
        var berth = new[] { new Vector3(28.5f, 0, -37.5f), new Vector3(39.5f, 0, -36.2f), new Vector3(50.5f, 0, -33.5f), new Vector3(58, 0, -30.5f), new Vector3(66, 0, -24) };
        for (int i = 0; i + 1 < posts.Count; i++)
        {
            var d = posts[i + 1] - posts[i]; d.y = 0; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var mid = (posts[i] + posts[i + 1]) / 2; float long_ = i == 0 ? 1.08f : i == 4 ? 1.45f : 1; if (i == 0) mid += d.normalized * -1.1f; if (i == 4) mid += d.normalized * 1.76f; mid.y = 0;
            var g = Add("mizu_raft", mid); Box(g, new Vector3(0, -.05f, 0), new Vector3(1.8f, .24f, 8.4f)); g.transform.localScale = new Vector3(1, 1, long_); rafts.Add(g.transform); wetAt.Add(mid); wetTurn.Add(yaw); dryAt.Add(berth[i]); dryTurn.Add(yaw + 14);
        }
        water.rafts = rafts.ToArray(); water.raftDry = dryAt.ToArray(); water.raftWet = wetAt.ToArray(); water.raftDryTurn = dryTurn.ToArray(); water.raftWetTurn = wetTurn.ToArray();

        // 水没回廊: 中庭の小島(下段)のてこで、上段の跳ね橋が下りる。小島へは上段から飛び降りるだけで、上段へは鏡転で戻る。
        // 鏡影がなければ、小島の側からだけ開く戸を出て、下段の回廊をひと回りして石段を上る
        const float Upper = 5.4f, Deck = 2.82f, Lower = .95f; var leverAt = new Vector3(103.2f, Lower, 8.6f);   // 上段に立ったまま、床のふち越しに見える所
        Swing Hinge(string n, string model, Vector3 at, Quaternion rest, Vector3 raised, float seconds, params Hook[] by) { var g = Add(model, at); g.name = n; g.transform.rotation = rest; var s = g.AddComponent<Swing>(); s.raised = raised; s.seconds = seconds; s.hooks = by; return s; }
        Add("mizu_lever", leverAt, 90); var pull = Hang("てこ", "lever", leverAt, null, 2.0f, 1.5f);
        var bridge = Hinge("跳ね橋", "mizu_draw", new Vector3(92.7f, Upper, 13.35f), Quaternion.Euler(0, 180, 0) * Quaternion.Euler(0, 0, 8.4f), new Vector3(0, 0, 70), 1.7f, pull);
        Box(bridge.gameObject, new Vector3(2.8f, -.12f, 0), new Vector3(5.7f, .24f, 2.3f)); foreach (int s in new[] { -1, 1 }) Box(bridge.gameObject, new Vector3(2.7f, .8f, s * 1.2f), new Vector3(5.6f, 1.7f, .14f));
        bridge.bar = Wall("跳ね橋の前", new Vector3(90.2f, 6.9f, 13.35f), 0, new Vector3(4.8f, 3.6f, 4.4f)).GetComponent<Collider>();
        var ladder = Hinge("戻りの梯子段", "mizu_ladder", new Vector3(92.8f, Upper, 5.85f), Quaternion.identity, new Vector3(0, 0, -66), 1.7f, Hang("梯子段の留め", "ladder", new Vector3(94.2f, Upper, 5.85f), null, 1.9f, 1.3f)); ladder.after = bridge;
        { float run = 3.4f, drop = Upper - Deck; var ramp = Node("梯子段の当たり", ladder.transform); ramp.transform.localPosition = new Vector3(-run / 2, -drop / 2 - .1f, 0); ramp.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(drop, run) * Mathf.Rad2Deg); Box(ramp, Vector3.zero, new Vector3(Mathf.Sqrt(run * run + drop * drop) + .2f, .2f, 1.7f)); foreach (int s in new[] { -1, 1 }) Box(ramp, new Vector3(0, .9f, s * .92f), new Vector3(4.2f, 1.8f, .12f)); }
        ladder.bar = Wall("梯子段の前", new Vector3(91.6f, 5.6f, 5.75f), 0, new Vector3(2.3f, 5.4f, 3.3f)).GetComponent<Collider>();
        Wall("上段の端", new Vector3(92.6f, 6.4f, 4.55f), 0, new Vector3(.2f, 2, .9f)); Wall("上段の端", new Vector3(92.6f, 6.4f, 7.2f), 0, new Vector3(.2f, 2, .9f));
        foreach (int s in new[] { -1, 1 }) Wall("橋のわき", new Vector3(92.6f, 6.4f, 13.35f + s * 1.6f), 0, new Vector3(.3f, 2, .7f));
        var rod = Add("mizu_handle", leverAt + Vector3.up * .75f, 90); var tilt = rod.AddComponent<Swing>(); tilt.raised = new Vector3(0, 0, 70); rod.transform.rotation = Quaternion.Euler(0, 90, -35); tilt.seconds = .5f; tilt.hooks = new Hook[0]; bridge.also = tilt;
        { var hinge = Node("中庭の戸"); hinge.transform.position = new Vector3(94.6f, Lower, 2.8f); hinge.transform.rotation = Quaternion.Euler(0, -95, 0); var g = Add("mizu_bamboo_gate", Vector3.zero, 0, .5f, hinge.transform); g.transform.localPosition = new Vector3(.92f, 0, 0); g.transform.localRotation = Quaternion.identity;
          var s = hinge.AddComponent<Swing>(); s.raised = new Vector3(0, 95, 0); s.seconds = .9f; s.hooks = new[] { Hang("中庭の戸の閂", "unbar", new Vector3(95.5f, Lower, 2.9f), null, 1.9f, 1.3f, Vector3.forward) }; s.bar = Wall("中庭の戸の当たり", new Vector3(95.5f, 2.6f, 2.8f), 0, new Vector3(2.1f, 3.6f, .3f)).GetComponent<Collider>(); }

        // 竹林の獣道の戸: 獣道の側からだけ開く
        { var at = new Vector3(93, 4.15f, -12); float yaw = 138; var turn = Quaternion.Euler(0, yaw, 0); var hinge = Node("竹の戸"); hinge.transform.SetPositionAndRotation(at + turn * new Vector3(-1.85f, 0, 0), turn * Quaternion.Euler(0, 100, 0)); var g = Add("mizu_bamboo_gate", Vector3.zero, 0, 1, hinge.transform); g.transform.localPosition = new Vector3(1.85f, 0, 0); g.transform.localRotation = Quaternion.identity;
          var s = hinge.AddComponent<Swing>(); s.raised = new Vector3(0, -100, 0); s.seconds = .9f; s.hooks = new[] { Hang("竹の戸の閂", "unbar", at, null, 2.3f, 1.3f, turn * Vector3.forward) }; s.bar = Wall("竹の戸の当たり", at + Vector3.up * 1.6f, yaw, new Vector3(4.2f, 5, .4f)).GetComponent<Collider>();
          foreach (int k in new[] { -1, 1 }) { var r = Add("rock" + (k + 1), at + turn * new Vector3(k * 3.2f, -.2f, 0), 40 * k, 1.35f, props); r.AddComponent<MeshCollider>().sharedMesh = Me("rock" + (k + 1)); Wall("戸のわき", at + turn * new Vector3(k * 3.4f, 1.6f, 0), yaw, new Vector3(2.8f, 5, .8f)); } }

        // 里と大水門前をつなぐ桟橋: 中ほどは大水門前から下ろす
        Swing pier;
        { Vector3 a = new Vector3(-74, 4.22f, 60.5f), b = new Vector3(-58, 3.95f, 70.8f); var d = b - a; float len = d.magnitude / 10; var turn = Quaternion.LookRotation(d); Vector3 On(float t) => Vector3.Lerp(a, b, t / 10);
          GameObject Deck_(Transform par, Vector3 p, Quaternion r) { var g = Add("mizu_deck", p, 0, 1, par); g.transform.rotation = r; g.transform.localScale = new Vector3(1, 1, len / 2); Box(g, new Vector3(0, -.12f, 1), new Vector3(2.7f, .24f, 2.02f)); return g; }
          for (int i = 0; i < 10; i++) if (i < 3 || i > 5) Deck_(props, On(i), turn);
          foreach (var t in new[] { 0f, 1.5f, 2.95f, 6.05f, 8f, 10f }) { var g = Add("mizu_leg", On(t), 0, 1, props); g.transform.rotation = Quaternion.Euler(0, turn.eulerAngles.y, 0); }
          var hinge = Node("下ろす桟橋"); hinge.transform.SetPositionAndRotation(On(6), Quaternion.LookRotation(-d)); for (int i = 0; i < 3; i++) Deck_(hinge.transform, hinge.transform.position - d.normalized * len * i, hinge.transform.rotation);
          var s = pier = hinge.AddComponent<Swing>(); s.raised = new Vector3(-72, 0, 0); s.seconds = 2; s.hooks = new[] { Hang("桟橋の縄", "pier", On(7.0f), null, 2.4f, 1.4f) }; s.bar = Wall("桟橋の切れ目", On(4.5f) + Vector3.up * 1.6f, turn.eulerAngles.y, new Vector3(3.4f, 4, len * 3 + .2f)).GetComponent<Collider>();
          foreach (int k in new[] { -1, 1 }) Wall("桟橋の縁", On(5) + turn * Vector3.right * (k * 1.42f) + Vector3.up * 1.2f, turn.eulerAngles.y, new Vector3(.14f, 3.2f, len * 10 - .8f)); }

        // 西の川の橋: 里の木橋を、川幅に合わせて長くする
        { const float K = 1.36f, Half = 7.3f * K, Wide = 1.62f; var c = new Vector3(-108, 4.86f, 4.9f); var g = Add("sato_bridge", c); g.transform.localScale = new Vector3(1, 1, K); float Arc(float z) => .87f + .16f * (1 - z / Half * (z / Half));
          var V = new List<Vector3>(); var T = new List<int>(); for (int i = 0; i <= 16; i++) { float z = Mathf.Lerp(-Half - .9f, Half + .9f, i / 16f), y = i is 0 or 16 ? .60f : Arc(Mathf.Clamp(z, -Half, Half)); V.Add(new Vector3(-Wide, y, z)); V.Add(new Vector3(Wide, y, z)); if (i < 16) { int b = i * 2; T.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); } }
          var m = new Mesh(); m.SetVertices(V); m.SetTriangles(T, 0); m.RecalculateBounds(); var floor = Node("橋の床"); floor.transform.position = c; floor.AddComponent<MeshCollider>().sharedMesh = Save(m, "suikyo_bridge_floor"); foreach (int k in new[] { -1, 1 }) Wall("欄干", c + new Vector3(k * (Wide + .02f), 1.2f, 0), 0, new Vector3(.26f, 2.6f, Half * 2 + .2f)); }

        // 舟着きと、通水後の仮の舟
        for (int i = 0; i < 4; i++) { var g = Add("mizu_deck", new Vector3(-79.2f + i * 2, 3.02f, 29), 90, 1, props); Box(g, new Vector3(0, -.12f, 1), new Vector3(2.7f, .24f, 2.02f)); if (i > 0) Add("mizu_leg", new Vector3(-79.2f + i * 2, 3.02f, 29), 90, 1, props); }
        foreach (int k in new[] { -1, 1 }) Wall("舟着きの縁", new Vector3(-74.6f, 4, 29 + k * 1.42f), 0, new Vector3(6.4f, 2.4f, .14f)); Wall("舟着きの先", new Vector3(-71.2f, 4, 29), 0, new Vector3(.14f, 2.4f, 2.9f));
        Physics.SyncTransforms(); float Ground(float x, float z) => Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 90, 1) ? h.point.y : 0;
        Ferry Boat(string n, Vector2[] way, Vector2 from, Vector2 to)
        {
            var g = Add("mizu_boat", Vector3.zero, 0, 1.15f); g.name = n; var f = g.AddComponent<Ferry>(); f.player = pc; f.water = water; f.way = way.Select(p => new Vector3(p.x, Ground(p.x, p.y) + .02f, p.y)).ToArray(); f.land = new[] { from, to }.Select(p => new Vector3(p.x, Ground(p.x, p.y) + .05f, p.y)).ToArray();
            var o = Add("mizu_oar", Vector3.zero, 0, 1, g.transform); o.transform.localPosition = new Vector3(.62f, .55f, -1.2f); f.oar = o.transform; f.hooks = f.land.Select((p, i) => Hang(n + (i + 1), "boat", p, null, 2.4f, 1.4f)).ToArray(); return f;
        }
        var ferries = new[] { Boat("里の舟", new[] { new Vector2(-69.6f, 29), new Vector2(-60, 27), new Vector2(-34, 14), new Vector2(-12, 6), new Vector2(-2.4f, 7) }, new Vector2(-72.6f, 29), new Vector2(2.6f, 9.6f)), Boat("東岸の舟", new[] { new Vector2(18.8f, 13.4f), new Vector2(34, 14), new Vector2(52, 18), new Vector2(63.6f, 21) }, new Vector2(13.0f, 13), new Vector2(69.6f, 21.5f)) };
        foreach (var f in ferries) { f.transform.position = f.way[0]; var d = f.way[1] - f.way[0]; d.y = 0; f.transform.rotation = Quaternion.LookRotation(d); }

        // 堰と、里の宴(仮)と、湖心の社での鏡鎮め(仮)
        var sluice = Hang("堰", "sluice", new Vector3(71.2f, 8.1f, 80.0f), null, 2.6f, 1.4f); Vector3 On3(float x, float z) => new Vector3(x, Ground(x, z), z); var feast = Hang("宴", "feast", On3(-110.5f, 27.5f), null, 2.6f, 1.2f); var calm = Hang("鏡鎮め", "calm", On3(4.0f, 15.2f), null, 2.2f, 1.2f);
        Add("mizu_slab", On3(4.0f, 15.2f) + Vector3.up * .06f, 35, 1.1f); foreach (int k in new[] { -1, 1 }) Add("lantern", On3(4.0f + k * 1.3f, 15.2f + k * .9f), 0, .5f, props);

        // ---- 音と霧 ----
        AudioSource Sound(string n, string clip, Vector3 at, float near, float far, float volume) { var a = Node(n).AddComponent<AudioSource>(); a.transform.position = at; a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(G + "Audio/" + clip + ".wav"); a.loop = true; a.playOnAwake = true; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = near; a.maxDistance = far; a.volume = volume; return a; }
        water.falls = Sound("滝の音", "river", new Vector3(96, 9, 98), 10, 75, .8f); water.flow = Sound("堰の流れの音", "river", new Vector3(66, 5, 66), 6, 45, 0);
        var fog = new List<(Vector3, Vector2, float, float)>(); for (int i = 0; i < 26; i++) { float a = Random.value * 6.28f, r = Random.Range(18f, 74f); fog.Add((new Vector3(Mathf.Cos(a) * r - 4, Random.Range(-1.0f, 1.4f), 10 + Mathf.Sin(a) * r * .62f), new Vector2(Random.Range(26, 46), Random.Range(5, 9)), Random.value, .42f)); }
        for (int i = 0; i < 12; i++) fog.Add((new Vector3(96 + Random.Range(-10f, 10f), Random.Range(5f, 9f), 98 + Random.Range(-5f, 3f)), new Vector2(Random.Range(12, 20), Random.Range(8, 16)), Random.value, .95f));
        for (int i = 0; i < 14; i++) { float a = Random.value * 6.28f; fog.Add((new Vector3(Mathf.Cos(a) * 150, Random.Range(14f, 30f), Mathf.Sin(a) * 128), new Vector2(70, 18), Random.value, .55f)); }
        var mist = MeshObj("suikyo_mist", Save(Cards(fog), "suikyo_mist"), Mat("suikyo_mist", "Fx", ("_Mode", 3f), ("_Dst", 10f), ("_Color", C(1, 1, 1, .50f)), ("_Speed", 1f)), NoReflect); mist.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 600);

        // ---- 進行 ----
        var ch = new GameObject("Suikyo").AddComponent<Suikyo>(); ch.player = pc; ch.hud = hud; ch.world = world; ch.water = water; ch.pack = pack; ch.ferries = ferries; ch.sluice = sluice; ch.feast = feast; ch.calm = calm; ch.afloat = new[] { bridge, ladder }; ch.hooks = hooks.ToArray(); ch.lamps = lampsAt.Select(p => p + Vector3.up * .8f).ToArray();
        Suikyo.Place Spot(string n, Vector3 at, float r) => new Suikyo.Place { name = n, at = at, radius = r, title = Tex("ui_place_" + n) };
        ch.places = new[] { Spot("sando", start, 8), Spot("hill", At("p02"), 8), Spot("village", At("p03"), 13), Spot("bed", At("p04"), 9), Spot("intake", At("intake"), 5), Spot("marsh", At("p05"), 6), Spot("cloister", At("p06") + Vector3.up * .06f, 6), Spot("shrine", At("p07"), 6), Spot("under", new Vector3(26.8f, -6.6f, 51), 9), Spot("gate", At("p09"), 12), Spot("pool", At("p10"), 11), Spot("terrace", At("a"), 8), Spot("grove", At("b"), 8), Spot("ruin", At("c"), 12) };
        ch.day = new SakuraWorld.Mood { fogAway = C(.58f, .72f, .88f), fogToward = C(.94f, .90f, .82f), sky = C(.52f, .60f, .74f), ground = C(.38f, .37f, .31f), fill = C(.10f, .10f, .09f), sun = C(1f, .91f, .76f), density = .0010f, low = .9f, height = .06f, start = 24 };
        ch.cave = new SakuraWorld.Mood { fogAway = C(.010f, .018f, .030f), fogToward = C(.010f, .018f, .030f), sky = C(.16f, .20f, .28f), ground = C(.09f, .10f, .12f), fill = C(.05f, .06f, .08f), sun = Color.black, fire = C(1.0f, .50f, .20f), density = .020f, low = 0, height = .05f, start = 6, people = 3.2f };
        ch.shotAt = new[] { new Vector3(60, 14, 74), new Vector3(66, 14, 40), new Vector3(-3, 24, -66), new Vector3(-80, 7.5f, -8) }; ch.shotLook = new[] { new Vector3(75, 6, 79), new Vector3(66, 3, 64), new Vector3(0, 0, 14), new Vector3(-93, 4, 8) }; ch.shotFrom = new[] { 0f, 2.6f, 5.6f, 12.2f };

        var tale = Tale(ch, pc, hud, sun, bridge, ladder, pier, shutter, shrine, At, (n, key, at, reach) => Hang(n, key, at, null, reach, 1.3f)); ch.hooks = hooks.ToArray();
        tale.guide = Lead(ch, shutter, bridge, plan, At, Ground);

        var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = DayPost();
        var qg = new GameObject("Quality").AddComponent<Quality>(); qg.reflection = refl; qg.scatter = scat; qg.others = new Scatter[0]; qg.cam = cam; qg.mirror = mirror; qg.highOnly = new[] { mist }; qg.player = pc; cam.farClipPlane = mirror.farClipPlane = 900;
        EditorSceneManager.SaveScene(scene, SuikyoPath); BuildList(); AssetDatabase.SaveAssets(); Debug.Log("SAKURA 第二章 built: renderers " + UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length);
    }

    static void SuikyoMaterials()
    {
        mats["field"] = Mat("field_mizu", "Field", ("_Turf", Tex("turf")), ("_Dirt", Tex("dirt")), ("_Litter", Tex("litter")), ("_Dried", 1f), ("_Earth", C(.36f, .35f, .32f)));
        mats["bamboo"] = Mat("bamboo", "Foliage", ("_MainTex", Tex("leaves")), ("_Tint", C(1.10f, 1.12f, .78f)), ("_ShadeCol", C(.50f, .64f, .62f)), ("_Edge", .3f), ("_Wind", .16f), ("_Trans", .7f));
        Material Pool(string n, Color deep, Color shallow, float absorb, float wave, float refl, Vector4 flow, float foam, float own, Color sky) => mats[n] = Mat(n, "Water", ("_Normal", Tex("water_normal")), ("_Deep", deep), ("_Shallow", shallow), ("_Absorb", absorb), ("_Wave", wave), ("_Refl", refl), ("_Flow", flow), ("_Foam", foam), ("_Own", own), ("_OwnSky", sky));
        Color deep = C(.035f, .13f, .18f), clear = C(.42f, .66f, .66f), sky = C(.66f, .76f, .84f);
        Pool("mizu", deep, clear, 1.3f, .07f, .92f, Vector4.zero, 0, 0, sky);
        Pool("mizu_own", deep, clear, 1.3f, .14f, .70f, new Vector4(-.10f, -.12f, 0, 0), .15f, 1, sky);
        Pool("mizu_west", deep, clear, 1.3f, .20f, .60f, new Vector4(-.55f, 0, 0, 0), .3f, 1, sky);
        Pool("mizu_stream", deep, C(.60f, .80f, .82f), 1.6f, .42f, .50f, new Vector4(-.8f, -1.3f, 0, 0), 1.2f, 1, sky);
        Pool("mizu_dark", C(.01f, .03f, .05f), C(.10f, .20f, .24f), 3f, .10f, .55f, new Vector4(0, .2f, 0, 0), 0, 1, C(.05f, .08f, .11f));
    }

    // 里と同じ昼の材質。瓦と金具だけは、名前のまま使う
    static Material[] Wet(string model) => Info(model).materials.Select(x => mats[x is "gold" ? "brass" : x is "rock" or "ground" ? "rock2" : Daylight.TryGetValue(x, out var d) ? d : mats.ContainsKey(x) ? x : "rock2"]).ToArray();

    // 置き物の当たり
    static void Solid(GameObject g, string name)
    {
        switch (name)
        {
            case "sato_house0": Box(g, new Vector3(0, 2, 0), new Vector3(7.5f, 5, 6.3f)); Box(g, new Vector3(0, 5, 0), new Vector3(8.4f, 3, 7)); break;
            case "sato_house1": Box(g, new Vector3(0, 2, 0), new Vector3(9.1f, 5, 7.1f)); Box(g, new Vector3(0, .25f, 4.1f), new Vector3(8.5f, .6f, 1.25f)); Box(g, new Vector3(0, 5, 0), new Vector3(10, 3, 8)); break;
            case "sato_house2": Box(g, new Vector3(0, 2, 0), new Vector3(6.3f, 5, 5.1f)); Box(g, new Vector3(0, .25f, 2.9f), new Vector3(5.9f, .6f, 1)); break;
            case "torii": Cap(g, new Vector3(-4.85f, 4, 0), 1.0f, 10); Cap(g, new Vector3(4.85f, 4, 0), 1.0f, 10); break;
            case "lantern": Box(g, new Vector3(0, 1.4f, 0), new Vector3(1.1f, 3.2f, 1.1f)); break;
            case "sato_barrel": Cap(g, new Vector3(0, .5f, 0), .38f, 1.4f); break;
            case "sato_firewood": Box(g, new Vector3(0, .6f, 0), new Vector3(1.8f, 1.6f, .7f)); break;
            case "mizu_pillar": Box(g, new Vector3(0, 1.8f, 0), new Vector3(1.05f, 5, 1.05f)); break;
            case "mizu_stake": Cap(g, new Vector3(0, 1.2f, 0), .16f, 3.4f); break;
            case "sato_keyaki0": case "sato_keyaki1": Cap(g, new Vector3(0, 1.5f, 0), .42f, 5); break;
        }
    }
}
