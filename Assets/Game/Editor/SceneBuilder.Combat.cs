// 剣戟の部品をシーンへ付ける: 刀、行動、妖狐の戦う体、エフェクト、効果音、画面表示
using System; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SceneBuilder
{
    const int FoeL = 10;

    static void Combat(PlayerController pc, Animator an, GameObject fox, Material flame, SakuraWorld world, Renderer path)
    {
        // つぐみ
        var pl = pc.gameObject;
        var (hand, saya) = MotionForge.Sockets(an);
        var sword = pl.AddComponent<Sword>();
        sword.hand = hand;
        sword.saya = saya;
        SwordPart("saya", saya).name = "saya";
        sword.blade = SwordPart("katana", saya);
        sword.blade.name = "katana";
        sword.trail = Mat("trail", "Fx", ("_Mode", 6f), ("_Dst", 10f), ("_Color", C(1.0f, .75f, 1.1f)), ("_Core", C(1.6f, 1.5f, 1.7f)));
        pl.AddComponent<Health>().max = 100;
        pl.AddComponent<PlayerCombat>();
        // 並び順が、同じ瞬間に始められるときの優先順
        foreach (var t in new[] { typeof(DownAction), typeof(HurtAction), typeof(DodgeAction), typeof(GuardAction), typeof(IaiAction), typeof(SlashAction), typeof(SheatheAction) }) pl.AddComponent(t);

        // 妖狐
        fox.layer = FoeL;
        fox.AddComponent<FoxRig>();
        var boss = fox.AddComponent<FoxBoss>();
        boss.player = pc;
        boss.skin = fox.GetComponentInChildren<SkinnedMeshRenderer>();
        var ball = MeshObj("foxfire_shot", Save(Cards(new[] { (new Vector3(0, -.45f, 0), new Vector2(1.5f, 1.8f), .37f, 1f) }), "foxfire_shot"), flame);
        ball.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
        ball.layer = FoeL;
        var hit = ball.AddComponent<SphereCollider>();
        hit.isTrigger = true;
        hit.radius = .65f;
        boss.firePrefab = ball.AddComponent<FoxFire>();
        ball.SetActive(false);

        // エフェクト
        var fx = new GameObject("CombatFx").AddComponent<CombatFx>();
        var spark = Mat("spark", "Fx", ("_Mode", 7f), ("_Color", C(3.2f, 3.2f, 3.2f)));
        fx.spark = Particles("spark", fx.transform, spark, 900, .9f, .10f, .045f);
        fx.drop = Particles("drop", fx.transform, spark, 700, 1.1f, 0, .030f);
        fx.ember = Particles("ember", fx.transform, Mat("ember", "Fx", ("_Mode", 7f), ("_Color", C(1.1f, 1.1f, 1.1f))), 600, -.05f, 0, 0);
        fx.glow = Particles("glow", fx.transform, Mat("flare", "Fx", ("_Mode", 8f), ("_Color", C(1.7f, 1.7f, 1.7f))), 40, 0, 0, 0);
        fx.petal = Particles("petal", fx.transform, Mat("petal_burst", "Petals", ("_MainTex", Tex("petal")), ("_Float", 2f)), 900, .10f, .22f, 0);

        // 音
        var sound = new GameObject("CombatSound").AddComponent<CombatSound>();
        sound.clips = AssetDatabase.FindAssets("t:AudioClip", new[] { G + "Audio" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        if (sound.clips.Length < 20) throw new Exception("効果音が足りません。python Tools/make_sounds.py");

        // 画面表示と進行
        var hud = new GameObject("CombatHud").AddComponent<CombatHud>();
        hud.player = pc;
        hud.fox = boss;
        hud.petal = Tex("petal");
        hud.foxName = Tex("ui_fox");
        hud.danger = Tex("ui_danger");
        hud.retry = Tex("ui_retry");
        hud.rematch = Tex("ui_rematch");
        hud.words = new[] { "perfect", "evade", "break", "win", "lose" }.Select(n => Tex("ui_" + n)).ToArray();
        var duel = new GameObject("Duel").AddComponent<Duel>();
        duel.player = pc;
        duel.fox = boss;
        duel.hud = hud;
        duel.world = world;
        duel.path = path;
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
        m.startRotation3D = name == "petal";
        var e = p.emission;
        e.rateOverTime = 0;
        var s = p.shape;
        s.enabled = false;
        var size = p.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, name == "petal" ? new AnimationCurve(new Keyframe(0, 1), new Keyframe(.8f, 1), new Keyframe(1, 0)) : AnimationCurve.Linear(0, 1, 1, 0));
        if (drag > 0)
        {
            var l = p.limitVelocityOverLifetime;
            l.enabled = true;
            l.limit = name == "petal" ? 1.1f : 3;
            l.dampen = drag;
        }
        if (name == "petal")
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
