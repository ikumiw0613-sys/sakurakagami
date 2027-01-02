// 第三章「百鬼夜行」のシーンを組み立てる。メニュー: 桜鏡 → 第三章のシーンを作り直す
//   地形と草木 … HyakkiLand、建物と橋 … HyakkiTown、人物と小物と進行 … HyakkiCast。要の場所は Scripts/Chapter3/HyakkiMap.cs
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random; using Map = HyakkiMap;
public static partial class SceneBuilder
{
    /// <summary>まっさらな Library では、VRM の初めの取り込みが失敗していることがある。読めないものだけ、取り込み直す</summary>
    public static void WakeModels()
    {
        foreach (var f in AssetDatabase.FindAssets("", new[] { "Assets/Tsugumi", "Assets/Hiwa", "Assets/Haha" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p => p.EndsWith(".vrm")))
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(f);
            if (!g || !g.GetComponent<UniHumanoid.Humanoid>()) { Debug.Log("SAKURA 取り込み直す: " + f); AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate); }
        }
    }

    [MenuItem("桜鏡/第三章のシーンを作り直す")]
    public static void BuildHyakki()
    {
        AssetDatabase.Refresh(); WakeModels(); Random.InitState(33); Textures(); Materials(); VillageMaterials(); HyakkiMaterials();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("百鬼夜行").transform; var world = new GameObject("World").AddComponent<SakuraWorld>();
        HyakkiGround(Node("地形").transform); Physics.SyncTransforms(); HyakkiRiver(root); Town(out var roofless); Physics.SyncTransforms(); HyakkiSolids(); FestLand(); Physics.SyncTransforms(); var scat = HyakkiPlants();

        // ---- 光と空: 秋の、少し傾いた日 ----
        var toSun = new Vector3(-.52f, .56f, -.64f).normalized; var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.LookRotation(-toSun); sun.color = C(1f, .88f, .70f); sun.intensity = 1.55f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .80f;
        RenderSettings.sun = sun; RenderSettings.skybox = Mat("hyakki_sky", "Sky", ("_Night", 0f), ("_Cover", .06f), ("_Top", C(.17f, .34f, .66f)), ("_Mid", C(.46f, .62f, .84f)), ("_Low", C(.98f, .88f, .74f)), ("_Glow", C(.44f, .26f, .10f)), ("_CloudLit", C(1.14f, 1.03f, .90f)), ("_CloudDark", C(.74f, .74f, .84f)));
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = C(.50f, .56f, .70f); RenderSettings.ambientEquatorColor = C(.46f, .43f, .42f); RenderSettings.ambientGroundColor = C(.34f, .29f, .24f); RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        var lamp = new GameObject("LampLight").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 7; lamp.color = C(1f, .62f, .30f); lamp.intensity = 2.2f; lamp.transform.position = new Vector3(0, -40, 0);

        // ---- 主人公と剣戟 ----
        var start = OnLand(Map.Start, .05f); var look = Map.StairFoot - Map.Start; var (pc, an, wardrobe) = Hero(start, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, lamp, new Transform[0]); pc.GetComponent<PlayerMotor>().fallLimit = -14; pc.GetComponent<PlayerMotor>().steep = .64f;
        var back = new Vector3(look.x, 0, look.z).normalized; var (cam, mirror, refl) = Eyes(pc.GetComponent<PlayerCamera>(), start - back * 3.2f + Vector3.Cross(Vector3.up, back) * 1.3f + Vector3.up * 1.1f, start + back * 9 + Vector3.up * 4.2f); pc.GetComponent<PlayerEffects>().splash = Splash(); var trail = Arms(pc, an); Fit(wardrobe); cam.cullingMask &= ~(1 << Layers.MirrorOnly);
        refl.enabled = false; mirror.gameObject.SetActive(false);   // 第三章の水は空の色だけを映す(_Own)。映り込み用の2度目の描画をやめて、広い地形にその分を回す
        var flame = Mat("foxfire", "Fx", ("_Mode", 0f), ("_Color", C(.05f, 1.15f, 1.7f)), ("_Core", C(.9f, 1.7f, 1.8f)), ("_Speed", 1f));
        // 崖下の百鬼衆: 小妖の体と動きを借り、色を変えてある
        var band = new GameObject("崖下の百鬼衆").AddComponent<KoyoPack>(); band.player = pc; band.arena = OnLand(Map.Below); band.arenaRadius = 8.5f; var dyed = new Dictionary<Material, Material>();
        band.members = new[] { new Vector3(-3.2f, 0, -1.6f), new Vector3(-1.8f, 0, 3.0f), new Vector3(-4.6f, 0, 1.4f) }.Select((p, i) =>
        {
            var k = Imp(pc, band.arena + p, "崖下の百鬼衆" + (i + 1), Mat("none", "None"), Shot(flame)); k.maxHealth = 260; k.slashDamage = 8;
            k.skin.sharedMaterials = k.skin.sharedMaterials.Select(m => { if (dyed.TryGetValue(m, out var done)) return done; string file = MT + "hyakkishu_" + m.name + ".mat"; var c = AssetDatabase.LoadAssetAtPath<Material>(file); if (!c) { c = new Material(m); AssetDatabase.CreateAsset(c, file); } else c.CopyPropertiesFromMaterial(m); c.SetColor("_Tint", m == mats["koyo_mask"] ? C(.74f, .70f, .66f) : C(1.15f, .62f, .42f)); EditorUtility.SetDirty(c); return dyed[m] = c; }).ToArray(); return k;
        }).ToArray();
        Effects(pc.GetComponent<PlayerCamera>(), trail); Sounds(); var hud = Hud(pc); hud.pack = band;
        world.noise = Tex("noise"); world.lampMap = Tex("lampmap"); world.lampRect = new Vector4(9000, 9000, .01f, .01f); world.fires = new Transform[0]; world.firePower = new float[0]; world.player = pc.transform; world.moon = sun; world.lampLight = lamp;

        // ---- 地域 ----
        var ch = new GameObject("Hyakki").AddComponent<Hyakki>(); ch.player = pc; ch.hud = hud; ch.world = world; ch.waters = new GameObject[0];
        SakuraWorld.Mood Mood(Color away, Color toward, Color sky, Color ground, float density, float low = .5f) => new SakuraWorld.Mood { fogAway = away, fogToward = toward, sky = sky, ground = ground, fill = C(.10f, .09f, .08f), sun = C(1f, .88f, .70f), fire = C(1f, .52f, .22f), density = density, low = low, height = .05f, start = 30, people = 1 };
        Hyakki.Area Spot(string n, Vector3 at, float radius, float reach, SakuraWorld.Mood m, float light = 1.55f) => new Hyakki.Area { name = n, at = OnLand(at, .05f), radius = radius, reach = reach, title = Tex("ui_place_hyakki_" + n) ?? throw new Exception("地名の絵がありません: " + n), mood = m, sun = light };
        ch.areas = new[]
        {
            Spot("pass", Map.Start, 16, 60, Mood(C(.62f, .72f, .84f), C(1f, .86f, .66f), C(.52f, .57f, .68f), C(.40f, .34f, .27f), .0007f)), Spot("tea", Map.Tea, 16, 60, Mood(C(.64f, .74f, .86f), C(1f, .86f, .66f), C(.54f, .58f, .68f), C(.42f, .35f, .27f), .0006f)),
            Spot("village", Map.Plaza, 40, 60, Mood(C(.64f, .72f, .82f), C(1f, .84f, .62f), C(.54f, .56f, .64f), C(.42f, .36f, .28f), .0007f)), Spot("plain", Map.Plain, 52, 76, Mood(C(.78f, .78f, .76f), C(1.05f, .84f, .50f), C(.58f, .56f, .54f), C(.52f, .42f, .22f), .0009f), 1.75f),
            Spot("bamboo", Map.Bamboo, 46, 64, Mood(C(.62f, .46f, .46f), C(.96f, .58f, .40f), C(.52f, .46f, .50f), C(.44f, .28f, .23f), .0030f, .8f), 1.35f), Spot("mine", Map.Mine, 40, 60, Mood(C(.48f, .48f, .54f), C(.84f, .66f, .52f), C(.44f, .46f, .54f), C(.30f, .27f, .26f), .0022f, .8f), 1.20f),
            Spot("gorge", Map.Gorge, 40, 64, Mood(C(.66f, .76f, .84f), C(.90f, .88f, .80f), C(.50f, .58f, .68f), C(.34f, .36f, .31f), .0018f, 1.4f), 1.40f), Spot("castle", Map.Castle, 54, 64, Mood(C(.70f, .68f, .76f), C(1.05f, .72f, .46f), C(.55f, .53f, .62f), C(.46f, .32f, .24f), .0008f)),
            Spot("shrine", Map.Shrine, 24, 36, Mood(C(.80f, .80f, .78f), C(1.08f, .92f, .60f), C(.60f, .60f, .60f), C(.52f, .44f, .26f), .0012f), 1.7f),
        };
        HyakkiTale(ch, pc, hud, roofless, band); foreach (var k in band.members) k.transform.SetParent(null);

        var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = HyakkiPost();
        var qg = new GameObject("Quality").AddComponent<Quality>(); qg.reflection = refl; qg.scatter = scat; qg.others = new Scatter[0]; qg.cam = cam; qg.mirror = mirror; qg.highOnly = new GameObject[0]; qg.player = pc; cam.farClipPlane = mirror.farClipPlane = 1100;
        EditorSceneManager.SaveScene(scene, HyakkiPath); BuildList(); AssetDatabase.SaveAssets(); Debug.Log("SAKURA 第三章 built: renderers " + UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length + " scene " + new FileInfo(HyakkiPath).Length / 1024 + " KB");
    }

    static void HyakkiMaterials()
    {
        const string E = "Environment";
        mats["hyakki_field"] = Mat("hyakki_field", "Field", ("_Turf", Tex("turf")), ("_Dirt", Tex("dirt")), ("_Litter", Tex("litter")), ("_Autumn", 1f), ("_Earth", C(.40f, .31f, .24f)), ("_LeafA", new Vector4(.52f, .07f, .03f, 0)), ("_LeafB", new Vector4(.86f, .34f, .07f, 0)), ("_LeafFar", new Vector4(.58f, .17f, .06f, 0)));
        mats["hyakki_plain"] = Mat("hyakki_plain", E, ("_Rim", .25f), ("_Grain", .35f), ("_Soft", .14f), ("_Gloss", 18f), ("_Shade", C(.66f, .62f, .82f))); mats["hyakki_stone"] = Mat("hyakki_stone", E, ("_Stone", .7f), ("_Moss", .35f), ("_Rim", .2f), ("_Soft", .14f), ("_Shade", C(.66f, .66f, .84f)));
        mats["hyakki_body"] = Mat("hyakki_body", E, ("_Rim", .45f), ("_Soft", .12f), ("_Gloss", 16f), ("_Shade", C(.74f, .64f, .78f))); mats["hyakki_cane"] = Mat("hyakki_cane", E, ("_Tint", C(1.5f, .46f, .34f)), ("_Rim", .4f), ("_Spec", .3f), ("_Gloss", 40f), ("_Shade", C(.70f, .48f, .62f)));
        // 糸・石・印など、暗い所でも見える物
        mats["hyakki_ember"] = Mat("hyakki_ember", E, ("_Emit", 1.5f), ("_Rim", 0f), ("_Fog", .4f), ("_Cull", 0f)); mats["hyakki_shine"] = Mat("hyakki_shine", E, ("_Emit", 1f), ("_Rim", 0f), ("_Fog", .3f), ("_Cull", 0f));
        Material Pool(string n, Color deep, Color shallow, float absorb, float wave, Vector4 flow, float foam) => mats[n] = Mat(n, "Water", ("_Normal", Tex("water_normal")), ("_Deep", deep), ("_Shallow", shallow), ("_Absorb", absorb), ("_Wave", wave), ("_Refl", .55f), ("_Flow", flow), ("_Foam", foam), ("_Own", 1f), ("_OwnSky", C(.66f, .76f, .84f)));
        Pool("hyakki_water", C(.03f, .13f, .17f), C(.38f, .60f, .58f), 1.1f, .20f, new Vector4(0, -.9f, 0, 0), .5f); Pool("hyakki_brook", C(.05f, .17f, .20f), C(.60f, .80f, .80f), 1.6f, .30f, new Vector4(0, -1.1f, 0, 0), .8f);
    }

    static VolumeProfile HyakkiPost()
    {
        const string p = "Assets/Settings/HyakkiPost.asset"; var v = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p); if (v) return v; v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, p); T Add<T>() where T : VolumeComponent { var c = v.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, v); c.SetAllOverridesTo(false); return c; }
        var b = Add<Bloom>(); b.threshold.Override(1.0f); b.intensity.Override(.32f); b.tint.Override(C(1f, .95f, .86f)); var c = Add<ColorAdjustments>(); c.postExposure.Override(.08f); c.contrast.Override(13); c.saturation.Override(2); var g = Add<LiftGammaGain>(); g.lift.Override(new Vector4(1.0f, .99f, 1.02f, 0)); g.gain.Override(new Vector4(1.04f, 1.0f, .95f, 0)); var vi = Add<Vignette>(); vi.intensity.Override(.13f); EditorUtility.SetDirty(v); return v;
    }

    // ---- 開発用: 第三章を直接、好きな幕から始める ----
    const string Jumps = "桜鏡/第三章から始める/", JumpKey = "sakura.hyakki.act";
    [MenuItem(Jumps + "石段(03-01)")] static void Play1() => PlayFrom("Stairs");
    [MenuItem(Jumps + "茶屋(03-02)")] static void Play2() => PlayFrom("Tea");
    [MenuItem(Jumps + "並木・白衣の女(03-03)")] static void Play3() => PlayFrom("Avenue");
    [MenuItem(Jumps + "崩れ道・千鳥(03-04)")] static void Play4() => PlayFrom("Cliff");
    [MenuItem(Jumps + "崖下・情報屋(03-05)")] static void Play5() => PlayFrom("Broker");
    [MenuItem(Jumps + "里の門(03-06)")] static void Play6() => PlayFrom("Gate");
    [MenuItem(Jumps + "太鼓の家(03-07)")] static void Play7() => PlayFrom("Drum");
    [MenuItem(Jumps + "里を自由に歩く")] static void Play8() => PlayFrom("Free");
    [MenuItem(Jumps + "第三幕 玄風の膳(03-08)")] static void Play9() => PlayFrom("Supper");
    [MenuItem(Jumps + "第三幕 夜襲(03-10)")] static void Play10() => PlayFrom("Raid");
    [MenuItem(Jumps + "第四幕 紅葉城(03-12)")] static void Play11() => PlayFrom("Castle");
    [MenuItem(Jumps + "第四幕 里の買い物(03-13)")] static void Play12() => PlayFrom("Market");
    [MenuItem(Jumps + "第五幕 黄金平原(03-15)")] static void Play13() => PlayFrom("Bridge");
    [MenuItem(Jumps + "第五幕 白蛇(03-17)")] static void Play14() => PlayFrom("Serpent");
    [MenuItem(Jumps + "第六幕 緋竹林(03-19)")] static void Play15() => PlayFrom("Bamboo");
    [MenuItem(Jumps + "第六幕 絡繰蜘蛛(03-22)")] static void Play16() => PlayFrom("Spider");
    [MenuItem(Jumps + "第七幕 黒鉄山(03-24)")] static void Play17() => PlayFrom("Iron");
    [MenuItem(Jumps + "第七幕 獄門(03-26)")] static void Play18() => PlayFrom("Ox");
    [MenuItem(Jumps + "第八幕 天風峡(03-28)")] static void Play19() => PlayFrom("Leftover");
    [MenuItem(Jumps + "第八幕 夜叉鴉(03-30)")] static void Play20() => PlayFrom("Crow");
    [MenuItem(Jumps + "四人の将のあとの里")] static void Play21() => PlayFrom("Camp");
    [MenuItem(Jumps + "第九幕 執行者との再戦(03-32)")] static void Play22() => PlayFrom("Rematch");
    [MenuItem(Jumps + "第九幕 鏡の練習(03-34)")] static void Play23() => PlayFrom("Pretend");
    [MenuItem(Jumps + "第九幕 囲炉裏(03-35)")] static void Play24() => PlayFrom("Hearth");
    [MenuItem(Jumps + "第十幕 城下(03-38)")] static void Play25() => PlayFrom("Courier");
    [MenuItem(Jumps + "第十幕 大橋(03-39)")] static void Play26() => PlayFrom("Dragon");
    [MenuItem(Jumps + "第十幕 天守(03-40)")] static void Play27() => PlayFrom("Keep1");
    [MenuItem(Jumps + "第十一幕 王の膳(03-41)")] static void Play28() => PlayFrom("Table");
    [MenuItem(Jumps + "第十一幕 羅刹(03-43)")] static void Play29() => PlayFrom("Club");
    [MenuItem(Jumps + "第十一幕 一拍(03-44)")] static void Play30() => PlayFrom("Beat");
    [MenuItem(Jumps + "第十一幕のあと(確認用)")] static void Play31() => PlayFrom("Edge");
    [MenuItem(Jumps + "第十二幕 お帰り(03-46)")] static void Play32() => PlayFrom("Home");
    [MenuItem(Jumps + "第十二幕 非番(03-47)")] static void Play33() => PlayFrom("Offday");
    [MenuItem(Jumps + "第十二幕 紅葉祭り(03-48)")] static void Play34() => PlayFrom("Street");
    [MenuItem(Jumps + "第十二幕 髪飾りの店(03-50)")] static void Play35() => PlayFrom("Pin");
    [MenuItem(Jumps + "第十二幕 帰り太鼓(03-51)")] static void Play36() => PlayFrom("Dance");
    [MenuItem(Jumps + "第十二幕 丘の上(03-52)")] static void Play37() => PlayFrom("Hill");
    [MenuItem(Jumps + "第十三幕 紅葉の部屋(03-53)")] static void Play38() => PlayFrom("Mats");
    [MenuItem(Jumps + "第十三幕 お代(03-54)")] static void Play39() => PlayFrom("Fee");
    [MenuItem(Jumps + "第十三幕 金の鶴(03-55)")] static void Play40() => PlayFrom("Crane");
    [MenuItem(Jumps + "第十三幕 上の宮(03-56)")] static void Play41() => PlayFrom("Upper");
    [MenuItem(Jumps + "第十三幕 百段(03-56)")] static void Play42() => PlayFrom("Steps");
    [MenuItem(Jumps + "章を終えたあと")] static void Play43() => PlayFrom("End");
    static void PlayFrom(string act)
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(HyakkiPath)) BuildHyakki(); else EditorSceneManager.OpenScene(HyakkiPath);
        SessionState.SetString(JumpKey, act); EditorApplication.EnterPlaymode();
    }
    // 再生を始めると静的な値は消えるので、控えておいた幕の名前を、シーンが動き出す前に渡す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Jumped() { var act = SessionState.GetString(JumpKey, ""); if (act == "") return; SessionState.EraseString(JumpKey); HyakkiStory.StartAt = act; }
}
