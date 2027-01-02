// 剣戟の部品をシーンへ付ける: 刀、行動、妖狐の戦う体、エフェクト、効果音、画面表示
using System; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SceneBuilder
{
    const int FoeL = 10;

    static void Combat(PlayerController pc, Animator an, GameObject fox, Material flame, SakuraWorld world, Renderer path, PlanarReflection water)
    {
        var trail = Arms(pc, an);
        var mirror = pc.GetComponent<MirrorSelf>();

        // 妖狐
        fox.layer = FoeL;
        fox.AddComponent<FoxRig>();
        var boss = fox.AddComponent<FoxBoss>();
        boss.player = pc;
        boss.skin = fox.GetComponentInChildren<SkinnedMeshRenderer>();
        boss.firePrefab = Shot(flame);
        // 妖狐と幹は、つぐみを隠すときに透ける。ほかの物と共用の材質は、妖狐用に写しを作る
        Material Veiled(Material m) { m.EnableKeyword("_VEIL"); EditorUtility.SetDirty(m); return m; }
        Veiled(mats["bark"]);
        boss.skin.sharedMaterials = boss.skin.sharedMaterials.Select(m =>
        {
            if (m == mats["fur"] || m == mats["mask"] || m == mats["eye"]) return Veiled(m);
            var copy = Mat("fox_" + m.name, "Environment");
            copy.CopyPropertiesFromMaterial(m);
            if (m == mats["paper"]) copy.SetFloat("_Sway", .16f);
            return Veiled(copy);
        }).ToArray();
        boss.mask = mats["mask"];
        boss.bare = Mat("none", "None");
        // 第二形態で尾の先に灯る火。水の中にいるときは、映り込みにだけ描く
        var small = Save(Cards(new[] { (new Vector3(0, -.1f, 0), new Vector2(1.15f, 1.5f), .61f, 1f) }), "foxfire_tail");
        small.bounds = new Bounds(Vector3.zero, Vector3.one * 5);
        boss.tailFires = fox.GetComponent<FoxIdle>().bones.Where(b => b.name.StartsWith("tail") && b.name.EndsWith("_6")).Select(b =>
        {
            var f = MeshObj("foxfire_tail", small, flame);
            f.transform.SetParent(b, false);
            var along = b.position - b.parent.position;
            f.transform.position = b.position + along * .85f;
            return f.transform;
        }).ToArray();
        if (boss.tailFires.Length != 7) throw new Exception("尾の先の骨が見つかりません");
        boss.bodies = boss.tailFires.Select(f => f.gameObject).Append(boss.skin.gameObject).ToArray();
        var eye = pc.GetComponent<PlayerCamera>();
        eye.cam.cullingMask &= ~(1 << FoxBoss.MirrorLayer);

        // 小妖: 狐火の道の上に、近づくまで隠れている
        var pack = new GameObject("KoyoPack").AddComponent<KoyoPack>();
        pack.player = pc;
        Koyo Masked(Vector3 at, string name) => Imp(pc, at, name, boss.bare, boss.firePrefab);
        pack.members = new[] { new Vector3(2.4f, 0, 3.0f), new Vector3(6.2f, 0, 5.8f), new Vector3(3.4f, 0, 8.6f) }.Select((at, i) => Masked(at, "小妖" + (i + 1))).ToArray();
        // 境内の外れの、一体だけの小妖。境内のどこまでも追ってくる
        var stray = new GameObject("Stray").AddComponent<KoyoPack>();
        stray.player = pc;
        stray.arena = new Vector3(-3, 0, -14);
        stray.arenaRadius = 31;
        stray.beside = 4;
        stray.members = new[] { Masked(new Vector3(21.5f, 0, -18.5f), "外れの小妖") };

        Effects(eye, trail);
        Sounds();

        // 画面表示と進行
        var hud = Hud(pc);
        hud.fox = boss;
        hud.pack = pack;
        hud.stray = stray;
        var duel = new GameObject("Duel").AddComponent<Duel>();
        duel.player = pc;
        duel.fox = boss;
        duel.pack = pack;
        duel.stray = stray;
        duel.hud = hud;
        duel.world = world;
        duel.path = path;

        // 物語: 台本と、水の中にだけ映るもう一人のつぐみ
        var story = new GameObject("Story").AddComponent<Story>();
        story.player = pc;
        story.hud = hud;
        story.fox = boss;
        story.pack = pack;
        story.stray = stray;
        story.water = water;
        story.letters = Tex("ui_story");
        story.petal = Tex("petal");
        story.script = JsonUtility.FromJson<Story.Script>(System.IO.File.ReadAllText(G + "Story/story.json"));
        if (story.script.lines.Length == 0) throw new Exception("台本がありません。python Tools/make_story.py");
        var twin = Double("水の中のつぐみ", an.runtimeAnimatorController);
        var (_, sheath) = MotionForge.Sockets(twin.GetComponent<Animator>());
        SwordPart("saya", sheath);
        SwordPart("katana", sheath);
        foreach (var t in twin.GetComponentsInChildren<Transform>()) t.gameObject.layer = FoxBoss.MirrorLayer;
        foreach (var r in twin.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        story.twin = twin.transform;
        story.twinBody = twin.GetComponent<Animator>();
        duel.story = story;
    }

    // ---- どの章のシーンでも使う組み立て ----
    /// <summary>つぐみの刀、体力、鏡影、剣戟の行動。刀の軌跡の材質を返す</summary>
    static Material Arms(PlayerController pc, Animator an)
    {
        var pl = pc.gameObject;
        var (hand, saya) = MotionForge.Sockets(an);
        var sword = pl.AddComponent<Sword>();
        sword.hand = hand;
        sword.saya = saya;
        SwordPart("saya", saya).name = "saya";
        sword.blade = SwordPart("katana", saya);
        sword.blade.name = "katana";
        var trail = Mat("trail", "Fx", ("_Mode", 6f), ("_Dst", 10f), ("_Color", C(1.0f, .75f, 1.1f)), ("_Core", C(1.6f, 1.5f, 1.7f)));
        pl.AddComponent<Health>().max = 100;
        pl.AddComponent<PlayerCombat>();
        var ghost = Mat("ghost", "Ghost", ("_Color", C(.16f, .55f, 1.05f)), ("_Rim", C(.9f, 1.9f, 2.8f)), ("_Petal", C(2.2f, .9f, 1.5f)), ("_Body", .52f));
        var mirror = pl.AddComponent<MirrorSelf>();
        mirror.images = Enumerable.Range(0, 2).Select(i => Image(ghost, an.runtimeAnimatorController, i)).ToArray();
        // 並び順が、同じ瞬間に始められるときの優先順
        foreach (var t in new[] { typeof(DownAction), typeof(HurtAction), typeof(OugiAction), typeof(ExecuteAction), typeof(RendAction), typeof(FlipAction), typeof(DodgeAction), typeof(GuardAction), typeof(IaiAction), typeof(SlashAction), typeof(SheatheAction) }) pl.AddComponent(t);

        var ougi = pl.GetComponent<OugiAction>();
        ougi.model = mirror.images[0];
        ougi.ghost = ghost;
        var plate = new Mesh { vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 200) };
        ougi.disc = MeshObj("水鏡", Save(plate, "mirror_disc"), Mat("mirror", "Mirror"), NoReflect).GetComponent<Renderer>();
        return trail;
    }

    /// <summary>狐火の弾のひな型</summary>
    static FoxFire Shot(Material flame)
    {
        var ball = MeshObj("foxfire_shot", Save(Cards(new[] { (new Vector3(0, -.45f, 0), new Vector2(1.5f, 1.8f), .37f, 1f) }), "foxfire_shot"), flame);
        ball.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
        ball.layer = FoeL;
        var hit = ball.AddComponent<SphereCollider>();
        hit.isTrigger = true;
        hit.radius = .65f;
        var fire = ball.AddComponent<FoxFire>();
        ball.SetActive(false);
        return fire;
    }

    /// <summary>小妖</summary>
    static Koyo Imp(PlayerController pc, Vector3 at, string name, Material bare, FoxFire fire)
    {
        var (g, bones, skin) = Skinned("koyo", name, new Bounds(new Vector3(0, .9f, 0), new Vector3(3.2f, 2.8f, 3.2f)));
        g.transform.position = at;
        g.layer = FoeL;
        var c = g.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        c.center = new Vector3(0, .85f, 0);
        c.radius = .34f;
        c.height = 1.7f;
        g.AddComponent<KoyoRig>().bones = bones;
        var k = g.AddComponent<Koyo>();
        k.player = pc;
        k.skin = skin;
        k.body = c;
        k.mask = mats["koyo_mask"];
        k.bare = bare;
        k.firePrefab = fire;
        return k;
    }

    static void Effects(PlayerCamera eye, Material trail)
    {
        var fx = new GameObject("CombatFx").AddComponent<CombatFx>();
        var spark = Mat("spark", "Fx", ("_Mode", 7f), ("_Color", C(3.2f, 3.2f, 3.2f)));
        var trails = fx.gameObject.AddComponent<Trails>();
        trails.material = trail;
        trails.view = eye;
        fx.spark = Particles("spark", fx.transform, spark, 900, .9f, .10f, .045f);
        fx.drop = Particles("drop", fx.transform, spark, 700, 1.1f, 0, .030f);
        fx.ember = Particles("ember", fx.transform, Mat("ember", "Fx", ("_Mode", 7f), ("_Color", C(1.1f, 1.1f, 1.1f))), 600, -.05f, 0, 0);
        fx.glow = Particles("glow", fx.transform, Mat("flare", "Fx", ("_Mode", 8f), ("_Color", C(1.7f, 1.7f, 1.7f))), 40, 0, 0, 0);
        fx.petal = Particles("petal", fx.transform, Mat("petal_burst", "Petals", ("_MainTex", Tex("petal")), ("_Float", 2f)), 900, .10f, .22f, 0);
    }

    static void Sounds()
    {
        var sound = new GameObject("CombatSound").AddComponent<CombatSound>();
        sound.clips = AssetDatabase.FindAssets("t:AudioClip", new[] { G + "Audio" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        if (sound.clips.Length < 20) throw new Exception("効果音が足りません。python Tools/make_sounds.py");
    }

    static CombatHud Hud(PlayerController pc)
    {
        var hud = new GameObject("CombatHud").AddComponent<CombatHud>();
        hud.player = pc;
        hud.petal = Tex("petal");
        hud.foxName = Tex("ui_fox");
        hud.danger = Tex("ui_danger");
        hud.retry = Tex("ui_retry");
        hud.rematch = Tex("ui_rematch");
        hud.keyFlip = Tex("ui_key_flip");
        hud.keyExecute = Tex("ui_key_execute");
        hud.keyOugi = Tex("ui_key_ougi");
        hud.keyTouch = Tex("ui_key_touch");
        hud.words = new[] { "perfect", "evade", "break", "win", "lose", "execute", "ougi", "unmask", "chapter", "fin", "prologue", "gift", "chapter2", "fin2", "chapter3", "fin3" }.Select(n => Tex("ui_" + n)).ToArray();
        return hud;
    }

    // .smsh の骨と皮を組み立てる
    static (GameObject, Transform[], SkinnedMeshRenderer) Skinned(string model, string name, Bounds bounds)
    {
        var g = Node(name);
        var info = Info(model);
        var b = new Transform[info.bones.Length];
        for (int i = 0; i < b.Length; i++)
        {
            b[i] = new GameObject(info.bones[i]).transform;
            b[i].SetParent(info.parents[i] < 0 ? g.transform : b[info.parents[i]]);
            b[i].position = info.heads[i];
        }
        var s = Node("mesh", g.transform).AddComponent<SkinnedMeshRenderer>();
        s.sharedMesh = Me(model);
        s.bones = b;
        s.rootBone = g.transform;
        s.sharedMaterials = For(model);
        s.localBounds = bounds;
        return (g, b, s);
    }

    // つぐみと同じ体と動きを持つ、もう一人。揺れものや表情の部品は外す
    static GameObject Double(string name, RuntimeAnimatorController moves, string[] outfits = null)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tsugumi/tsugumi.vrm"));
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        g.name = name;
        g.transform.position = new Vector3(0, -30, 0);
        for (int pass = 0; pass < 3; pass++)   // 互いに頼り合う部品があるので、外せるものから順に
            foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true)) if (m) UnityEngine.Object.DestroyImmediate(m);
        var a = g.GetComponent<Animator>();
        a.runtimeAnimatorController = moves;
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Layer(g, outfits ?? Outfits);
        return g;
    }

    // 鏡影: 水の材質で描く分身
    static MirrorImage Image(Material ghost, RuntimeAnimatorController moves, int i)
    {
        var g = Double("鏡影" + (i + 1), moves);
        var s = g.AddComponent<MirrorImage>();
        s.animator = g.GetComponent<Animator>();
        var skins = g.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var r in skins)
        {
            r.sharedMaterials = r.sharedMaterials.Select(_ => ghost).ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        s.outfits = Sets(g, Outfits.Length);
        s.skins = s.outfits[0].skins;
        return s;
    }

    // 粒は CombatFx.Emit から1つずつ出す。stretch が 0 でなければ、飛ぶ向きへ伸ばす
    static ParticleSystem Particles(string name, Transform parent, Material mat, int max, float gravity, float drag, float stretch)
    {
        var p = new GameObject(name).AddComponent<ParticleSystem>();
        p.transform.SetParent(parent);
        p.gameObject.layer = NoReflect;
        p.Stop();
        var m = p.main;
        m.playOnAwake = true;
        m.loop = true;
        m.startSpeed = 0;
        m.gravityModifier = gravity;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = max;
        m.startRotation3D = name.Contains("petal");
        var e = p.emission;
        e.rateOverTime = 0;
        var s = p.shape;
        s.enabled = false;
        var size = p.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, name.Contains("petal") ? new AnimationCurve(new Keyframe(0, 1), new Keyframe(.8f, 1), new Keyframe(1, 0)) : AnimationCurve.Linear(0, 1, 1, 0));
        if (drag > 0)
        {
            var l = p.limitVelocityOverLifetime;
            l.enabled = true;
            l.limit = name.Contains("petal") ? 1.1f : 3;
            l.dampen = drag;
        }
        if (name.Contains("petal"))
        {
            var r3 = p.rotationOverLifetime;
            r3.enabled = true;
            r3.separateAxes = true;
            var n = p.noise;
            n.enabled = true;
            n.strength = .7f;
            n.frequency = .5f;
        }
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.maxParticleSize = 3;
        if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; }
        return p;
    }
}
