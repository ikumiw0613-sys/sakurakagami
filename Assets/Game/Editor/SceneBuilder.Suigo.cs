// 第二章の物語の、人物・大蛇・小物を置く。流れは Assets/Game/Scripts/Suigo、台本は Assets/Game/Story/story2.txt
//
// 仮のモデルと差し替え方
//   澪(人)  … HumanActor が Resources/Mio を着せる。攻撃と芝居には既存の Humanoid を使う。
//   大蛇     … shirohebi.smsh(とぐろ・首・社)と hebi_tail.smsh(柱へ巻く胴と、尾の攻撃)。絵は同じ名前の .jpg、動きは shirohebi_*.bytes。骨は SerpentRig が動かす
//   水龍     … mio_dragon.smsh。骨は DragonRig が動かす。どれも Tools/blender/longs.py が元の .glb から作る
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SceneBuilder
{
    static SuikyoStory Tale(Suikyo ch, PlayerController pc, CombatHud hud, Light sun, Swing bridge, Swing ladder, Swing pier, Shutter shutter, GameObject mirage, Func<string, Vector3> at, Func<string, string, Vector3, float, Hook> hang)
    {
        mats["yokai"] = Mat("yokai", "Environment", ("_Rim", .55f), ("_Soft", .16f), ("_Spec", .35f), ("_Gloss", 40f), ("_Shade", C(.66f, .68f, .92f)));
        mats["wood2"] = Mat("wood2", "Environment", ("_Grain", 1f), ("_Rim", .25f), ("_Soft", .12f), ("_Shade", C(.72f, .62f, .74f)));
        mats["dark2"] = Mat("dark2", "Environment", ("_Spec", .8f), ("_Gloss", 60f), ("_Rim", .7f), ("_Soft", .1f), ("_Shade", C(.60f, .68f, .82f)));
        var o = new GameObject("SuikyoStory").AddComponent<SuikyoStory>();   // 起動画面(HTML)が、この名前で呼ぶ
        var home = Node("物語の人と物").transform;
        Vector3 On(float x, float y, float z) => Physics.Raycast(new Vector3(x, y + 2, z), Vector3.down, out var h, 8, 1) ? h.point : new Vector3(x, y, z);

        // ---- 会話 ----
        var story = new GameObject("Story").AddComponent<Story>();
        story.player = pc; story.hud = hud; story.stage = o; story.letters = Tex("ui_story2"); story.petal = Tex("petal");
        story.script = JsonUtility.FromJson<Story.Script>(File.ReadAllText(G + "Story/story2.json"));
        if (story.script.lines.Length == 0) throw new Exception("第二章の台本がありません。python Tools/make_story.py");
        story.tints = new[] { C(.72f, .90f, 1), C(.56f, .92f, .96f), C(1, .56f, .48f), C(.74f, .94f, .66f), C(1, .84f, .30f), C(.88f, .96f, .62f), C(.80f, .90f, .72f), C(.90f, .80f, .70f), C(.86f, .78f, 1), C(1, .74f, .60f), C(1, .86f, .62f), Color.white, Color.white };

        // ---- つぐみのそばの者 ----
        var (wing, feathers, coat) = Skinned("atori", "アトリ", new Bounds(new Vector3(0, .5f, 0), Vector3.one * 2.6f));
        coat.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        wing.transform.position = pc.transform.position + new Vector3(-.6f, 1.4f, 0);
        var bird = wing.AddComponent<Atori>(); bird.bones = feathers; bird.player = pc; bird.story = story; story.atori = o.atori = bird;
        Roomy(pc.gameObject);
        foreach (var look in pc.GetComponent<Wardrobe>().looks) Roomy(look.gameObject);

        // ---- 妖怪 ----
        RigActor Beast(string model, string name, float eye, bool face, bool loop, float scale = 1, Color? dye = null)
        {
            string near = model.Replace("_far", "");
            var (g, bones, skin) = Skinned(model, name, new Bounds(new Vector3(0, .7f, 0), Vector3.one * 3));
            g.transform.SetParent(home, true);
            g.transform.localScale = Vector3.one * scale;
            if (dye.HasValue) { var m = Mat("yokai_" + ColorUtility.ToHtmlStringRGB(dye.Value), "Environment", ("_Tint", dye.Value), ("_Rim", .55f), ("_Soft", .16f), ("_Spec", .35f), ("_Gloss", 40f), ("_Shade", C(.66f, .68f, .92f))); skin.sharedMaterials = skin.sharedMaterials.Select(_ => m).ToArray(); }
            var a = g.AddComponent<RigActor>();
            a.player = pc; a.bones = bones; a.eye = eye * scale; a.face = face; a.loop = loop;
            a.motion = AssetDatabase.LoadAssetAtPath<TextAsset>(M + near + "_motion.bytes") ?? throw new Exception(near + " の動きがありません。Tools/blender/yokai.py");
            return a;
        }
        o.nagi = Beast("nagi", "ナギ", .86f, true, false);
        o.shizuku = Beast("shizuku", "シズク", .66f, true, false); o.shizuku.smileAt = 5.2f;
        o.kasa = Beast("kasa", "傘海月", 1.2f, false, true); o.otter = Beast("kagami", "鏡獺", .55f, false, true); o.crab = Beast("suimon", "水門蟹", 1.1f, false, true); o.koi = Beast("koi", "花流しの鯉", .3f, false, true);
        o.folk = new[] { ("nagi_far", 1.04f, C(.96f, .90f, .74f)), ("shizuku_far", 1.22f, C(.86f, .96f, 1.06f)), ("nagi_far", .92f, C(1.04f, .92f, .92f)), ("shizuku_far", 1.36f, C(1.02f, .98f, .80f)), ("nagi_far", 1.12f, C(.82f, .98f, .88f)) }
            .Select((q, i) => { var who = Beast(q.Item1, "里の河童" + (i + 1), q.Item1 == "nagi_far" ? .86f : .66f, true, false, q.Item2, q.Item3); var hook = hang("里の河童" + (i + 1), "talk", new Vector3(-105, 5.6f, 22 + i), 2.0f); hook.rise = 1.45f; return new SuikyoStory.Talker { who = who, hook = hook }; }).ToArray();

        // ---- 澪 ----
        o.mio = Mio(pc, home);
        o.spar = o.mio.gameObject.AddComponent<MioFighter>(); o.spar.player = pc; o.spar.actor = o.mio;

        // ---- 大蛇と水龍 ----
        LongBody Long(string model, string name)
        {
            var (g, bones, skin) = Skinned(model, name, new Bounds(Vector3.zero, Vector3.one * 60));
            var b = g.AddComponent<LongBody>(); b.bones = bones; b.skin = skin; return b;
        }
        var snake = new GameObject("大蛇"); snake.layer = FoeL; o.orochi = snake.AddComponent<Orochi>(); o.orochi.player = pc;
        // 白蛇と龍は、骨の並びが LongBody と違う。見えない道しるべの骨を LongBody が並べ、LongRig が本物の骨をそこへ沿わせる
        LongBody Guided<T>(string model, string name, int length, Vector3 facing, float ahead, params string[] clips) where T : LongRig
        {
            var (g, bones, skin) = Skinned(model, name, new Bounds(Vector3.zero, Vector3.one * 60));
            var rig = g.AddComponent<T>(); rig.bones = bones; rig.skin = skin; rig.facing = facing; rig.ahead = ahead;
            rig.clips = clips.Select(c => AssetDatabase.LoadAssetAtPath<TextAsset>(M + model + "_" + c + ".bytes") ?? throw new Exception(model + " の動きがありません。Tools/blender/longs.py")).ToArray();
            var way = Node(name + "の道しるべ"); var b = way.AddComponent<LongBody>(); b.rig = rig;
            b.bones = Enumerable.Range(0, length + 2).Select(i => { var t = Node(i == 0 ? "head" : i == 1 ? "jaw" : "b" + (i - 2), i == 1 ? null : way.transform).transform; return t; }).ToArray();
            b.bones[1].SetParent(b.bones[0], false);
            return b;
        }
        Texture2D Skin(string n, bool tile)
        {
            string file = G + "Textures/" + n + ".jpg"; var im = (TextureImporter)AssetImporter.GetAtPath(file);
            if (im.maxTextureSize != 2048 || im.textureCompression != TextureImporterCompression.CompressedHQ || im.wrapMode != (tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp)) { im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ; im.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; im.anisoLevel = 4; im.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
        foreach (var n in new[] { "shirohebi", "hebi_tail", "mio_dragon" })
            mats[n] = Mat(n, "Environment", ("_Tint", n == "mio_dragon" ? C(1.3f, 1.3f, 1.36f) : Color.white), ("_MainTex", Skin(n, n == "hebi_tail")), ("_Rim", n == "mio_dragon" ? .75f : .45f), ("_Soft", .18f), ("_Spec", .40f), ("_Gloss", 55f), ("_Shade", C(.66f, .70f, .92f)));
        mats["hebi_mouth"] = Mat("hebi_mouth", "Environment", ("_Rim", 0f), ("_Soft", .3f), ("_Spec", .25f), ("_Gloss", 30f), ("_Shade", C(.75f, .60f, .70f)));
        o.orochi.body = Guided<SerpentRig>("shirohebi", "大蛇", 6, new Vector3(.408f, 0, .913f), .6f, "idle", "threat", "strike");
        o.orochi.tail = Long("hebi_tail", "大蛇の尾"); o.orochi.coil = Long("hebi_tail", "大蛇の胴");
        o.ryu = Guided<DragonRig>("mio_dragon", "水龍", 16, new Vector3(-.10f, .02f, .133f), 1.2f, "idle", "swim", "dash");
        var heap = Node("大蛇のとぐろ").AddComponent<CapsuleCollider>(); heap.radius = 2.5f; heap.height = 8; heap.center = new Vector3(0, 1.5f, 0); o.orochi.mound = heap;
        var red = Mat("suigo_gem", "Environment", ("_Emit", 2.6f), ("_Rim", .6f), ("_Tint", C(1.3f, .34f, .24f)));
        Transform Stone(string n, Material m) { var g = MeshObj(n, Me("gem"), m); g.transform.SetParent(home, true); return g.transform; }
        o.orochi.gem = Stone("首の石", red); o.orochi.waterGem = Stone("水に映る石", red); o.orochi.waterGem.gameObject.layer = NoReflect;

        // ---- 大蛇の手下 ----
        var band = new GameObject("大蛇の手下").AddComponent<KoyoPack>(); band.player = pc; band.arena = new Vector3(-66.6f, .95f, -15.6f); band.arenaRadius = 8;
        var flame = Mat("foxfire", "Fx", ("_Mode", 0f), ("_Color", C(.05f, 1.15f, 1.7f)), ("_Core", C(.9f, 1.7f, 1.8f)), ("_Speed", 1f));
        var dyed = new Dictionary<Material, Material>();
        band.members = new[] { new Vector3(-66.2f, .95f, -13.4f), new Vector3(-68.6f, .95f, -12.6f) }.Select((p, i) =>
        {
            var k = Imp(pc, p, "大蛇の手下" + (i + 1), Mat("none", "None"), Shot(flame));
            k.maxHealth = 280; k.slashDamage = 8;
            k.skin.sharedMaterials = k.skin.sharedMaterials.Select(m =>
            {
                if (m == mats["koyo_mask"]) return m;
                if (dyed.TryGetValue(m, out var done)) return done;
                string file = MT + "thief_" + m.name + ".mat"; AssetDatabase.DeleteAsset(file); var c = new Material(m) { name = "thief_" + m.name };
                c.SetColor("_Tint", C(.62f, 1.05f, .72f)); AssetDatabase.CreateAsset(c, file); return dyed[m] = c;
            }).ToArray();
            return k;
        }).ToArray();
        o.thieves = band;

        // ---- 小物 ----
        var list = new List<SuikyoStory.Prop>();
        void Name(string n, Transform t) => list.Add(new SuikyoStory.Prop { name = n, at = t });
        GameObject Thing(string model, Vector3 p, float yaw = 0, float s = 1, Transform par = null) { var g = Put(model, p, yaw, s, par ? par : home); g.GetComponent<MeshRenderer>().sharedMaterials = Info(model).materials.Select(x => x == "glow" ? mats["glow"] : x == "eye" ? mats["eye"] : Wet(model)[Array.IndexOf(Info(model).materials, x)]).ToArray(); return g; }
        Transform Group(string n, Vector3 p) { var g = Node(n, home); g.transform.position = p; Name(n, g.transform); return g.transform; }
        Transform One(string n, string model, Vector3 p, float yaw = 0, float s = 1) { var g = Thing(model, p, yaw, s); g.name = n; Name(n, g.transform); return g.transform; }

        var way = On(-4.0f, 11.2f, -103.4f); var jizo = One("地蔵", "jizo", way, -105, .82f); Cap(jizo.gameObject, new Vector3(0, .6f, 0), .32f, 1.3f);
        // 水車の脇の板: ナギが外すまで、川底への道をふさぐ
        var plank = One("板", "tenken", On(-91.6f, 4.8f, 18.7f) + Vector3.down * .5f, 78, 1); plank.localScale = new Vector3(1.75f, .8f, 1.3f); Box(plank.gameObject, new Vector3(0, 1.4f, 0), new Vector3(2.6f, 5, .3f));
        One("水の粒", "gem", Vector3.zero).GetComponent<MeshRenderer>().sharedMaterial = Mat("suigo_drop", "Environment", ("_Emit", .55f), ("_Rim", 1.4f), ("_Spec", 1.6f), ("_Tint", C(1.0f, 6f, 9f)));
        { var t = Group("荷", On(-66.2f, .95f, -13.2f)); Thing("nimotsu", t.position, 20, 1.1f, t); Thing("nimotsu", t.position + new Vector3(.5f, .1f, -.3f), 80, .9f, t).transform.rotation = Quaternion.Euler(80, 30, 0); Thing("oke", t.position + new Vector3(-.7f, 0, .1f), 10, .8f, t); }
        One("鱗", "uroko", On(-62.0f, .95f, -5.0f) + Vector3.up * .03f, 40, .9f);
        { var t = Group("切り口", On(-62.9f, .95f, -5.9f)); for (int i = 0; i < 4; i++) Thing("itakire", t.position + new Vector3(-.5f + i * .35f, .10f + .03f * i, .2f * (i % 2)), i * 37, .9f, t).transform.rotation = Quaternion.Euler(8 * i, i * 37, 14 * (i % 3)); }
        // 取水口の柱: もとからある柱を、根もとで傾けられるようにする
        { var post = GameObject.Find("置き物").GetComponentsInChildren<Transform>().Where(x => x.name == "mizu_pillar").OrderBy(x => (new Vector2(x.position.x, x.position.z) - new Vector2(-44.5f, 5.7f)).sqrMagnitude).First();
          if ((new Vector2(post.position.x, post.position.z) - new Vector2(-44.5f, 5.7f)).magnitude > 1.5f) throw new Exception("大蛇が巻きつく柱が見つかりません");
          var t = Group("柱の傾き", post.position); post.SetParent(t, true); }
        { var t = Group("飛ぶ刀", Vector3.zero); var b = Put("katana", Vector3.zero, 0, 1, t); b.transform.localPosition = new Vector3(0, 0, -.3f); }

        // 稽古
        { var t = Group("線", On(-57.3f, 1.2f, -6.6f)); for (int i = 0; i < 9; i++) { var g = Thing("sao", On(-58.6f + i * .33f, 1.2f, -6.9f + .13f * i) + Vector3.up * .012f, 66, .11f, t); g.transform.localScale = new Vector3(.9f, .12f, .15f); } }
        One("竹", "take", On(-56.5f, 1.2f, -4.0f), 0, .62f);
        { var t = Group("父の刀", On(-55.2f, 1.2f, -2.4f)); Thing("kui", t.position, 0, 1, t); var s = Put("saya", Vector3.zero, 0, 1, t); s.transform.localPosition = new Vector3(.17f, .86f, 0); s.transform.localRotation = Quaternion.Euler(78, 90, 0); var k = Put("katana", Vector3.zero, 0, 1, t); k.transform.localPosition = s.transform.localPosition; k.transform.localRotation = s.transform.localRotation; }
        foreach (int i in new[] { 1, 2 }) One("丸太" + i, "maruta", new Vector3(-90, 5, 18));
        One("杭", "kui", On(8, 1.1f, -33)); One("鈴", "suzu_kui", On(6.7f, 1.0f, -34.3f), 30); { var t = One("印", "kui", On(17, 1.6f, -33), 0, .8f); var c = Thing("nuno", Vector3.zero, 0, 1, t); c.transform.localPosition = new Vector3(0, 1.3f, -2.42f); }
        for (int i = 1; i <= 3; i++) { var t = One("竿" + i, "sao", new Vector3(101, 7, -47)); var c = Thing("nuno", Vector3.zero, 0, 1, t); c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity; c.name = "布" + i; Name(c.name, c.transform); }
        One("小枝", "sao", Vector3.zero, 0, .13f);
        { var t = Group("炉", On(-61, 1, -7.2f)); Thing("ro", t.position, 0, 1, t); for (int i = 0; i < 3; i++) { float a = (-50 + i * 50) * Mathf.Deg2Rad; var g = Thing("yakizakana", t.position + new Vector3(Mathf.Sin(a) * .56f, .05f, Mathf.Cos(a) * .56f), 0, i == 1 ? 1.35f : 1, t); g.transform.rotation = Quaternion.AngleAxis(14, new Vector3(-Mathf.Cos(a), 0, Mathf.Sin(a))); }
          var fire = MeshObj("炉の火", Save(Cards(new[] { (new Vector3(0, -.05f, 0), new Vector2(.62f, .74f), .2f, 1f), (new Vector3(.08f, -.05f, .05f), new Vector2(.44f, .52f), .7f, 1f) }), "suigo_fire"), Mat("suigo_fire", "Fx", ("_Mode", 0f), ("_Color", C(1.9f, .55f, .10f)), ("_Core", C(2.2f, 1.7f, .8f)), ("_Speed", 1f)), NoReflect); fire.transform.SetParent(t, false); fire.transform.localPosition = new Vector3(0, .12f, 0); }

        // 迷宮
        One("絵図", "ezu", Vector3.zero, 200);
        var cover = One("石蓋", "ishibuta", new Vector3(8, 3.02f, 14.9f)); Box(cover.gameObject, new Vector3(0, .1f, 0), new Vector3(3.5f, .22f, 5));
        var check = One("点検板", "tenken", new Vector3(-13.6f, -6.7f, 57.4f), 78); check.localScale = new Vector3(1.9f, 1.25f, 1); Box(check.gameObject, new Vector3(0, 1.4f, 0), new Vector3(2.8f, 3.4f, .5f));
        { var t = Group("割れた板", Vector3.zero); for (int i = 0; i < 7; i++) { var g = Thing("itakire", Vector3.zero, 0, .8f + .1f * (i % 3), t); g.transform.localPosition = new Vector3(-.8f + .4f * (i % 4), .06f, -1.1f + .37f * i); g.transform.localRotation = Quaternion.Euler(6 * i, 57 * i, 0); } }
        // 大水門の、格子のはまった覗き窓。奥を灯りが流れる
        {
            var from = new Vector3(-21.6f, 5.4f, 74); float z = Physics.Raycast(from, Vector3.forward, out var hit, 20, 1) ? hit.point.z : 82;
            var t = Group("格子窓", new Vector3(-21.6f, 5.3f, z - .06f));
            void Bar(string n, Vector3 at_, Vector3 size, Material m) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>()); b.name = n; b.transform.SetParent(t, false); b.transform.localPosition = at_; b.transform.localScale = size; b.GetComponent<MeshRenderer>().sharedMaterial = m; }
            Bar("奥", new Vector3(0, 0, .16f), new Vector3(3.3f, 1.3f, .04f), Mat("suigo_dark", "Environment", ("_Tint", C(.03f, .035f, .05f)), ("_Rim", 0f)));
            var beam = Mat("suigo_beam", "Environment", ("_Tint", C(.20f, .12f, .08f)), ("_Grain", 1f), ("_Rim", .25f));
            foreach (int s in new[] { -1, 1 }) { Bar("枠", new Vector3(0, s * .72f, 0), new Vector3(3.6f, .14f, .2f), beam); Bar("枠", new Vector3(s * 1.72f, 0, 0), new Vector3(.14f, 1.5f, .2f), beam); }
            for (int i = 0; i < 11; i++) Bar("格子", new Vector3(-1.5f + i * .3f, 0, 0), new Vector3(.055f, 1.36f, .06f), beam);
        }
        { var t = Thing("chochin", Vector3.zero, 0, 1.1f); t.name = "流れる灯"; Name(t.name, t.transform); }
        // 脇の水路: 戸と、斜面を下る溝。水は手前から流れるように伸ばす
        {
            Vector3 a = On(17.0f, 5.3f, 81.0f), b = On(9.6f, 4.9f, 74.6f); var d = b - a; d.y = 0; float len = d.magnitude; var turn = Quaternion.LookRotation(d); const int N = 16;
            float High(float u, float side) { var p = a + d * u + turn * Vector3.right * side; return On(p.x, a.y, p.z).y - a.y; }
            Mesh Strip(string n, float half, float up, bool wall)
            {
                var V = new List<Vector3>(); var T_ = new List<int>(); var K = new List<Color>(); var U = new List<Vector2>(); var Nn = new List<Vector3>();
                void Band(Func<int, (Vector3, Vector3)> f) { int s = V.Count; for (int i = 0; i <= N; i++) { var (l, r) = f(i); V.Add(l); V.Add(r); U.Add(new Vector2(0, i)); U.Add(new Vector2(1, i)); K.Add(C(.40f, .33f, .26f)); K.Add(C(.40f, .33f, .26f)); Nn.Add(Vector3.up); Nn.Add(Vector3.up); if (i < N) { int q = s + i * 2; T_.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); } } }
                if (!wall) Band(i => { float u = i / (float)N, y = Mathf.Max(High(u, -half), High(u, half), High(u, 0)) + up; return (new Vector3(-half, y, u * len), new Vector3(half, y, u * len)); });
                else foreach (int s in new[] { -1, 1 }) Band(i => { float u = i / (float)N, y = Mathf.Max(High(u, 0), High(u, s * half)) + up; return (new Vector3(s * half - .06f, y, u * len), new Vector3(s * half + .06f, y, u * len)); });
                var m = new Mesh(); m.SetVertices(V); m.SetUVs(0, U); m.SetColors(K); m.SetNormals(Nn); m.SetTriangles(T_, 0); m.RecalculateBounds(); return Save(m, n);
            }
            var ditch = Group("溝", a); ditch.rotation = turn;
            var edge = MeshObj("溝の縁", Strip("suigo_ditch", .42f, .10f, true), mats["wood2"]); edge.transform.SetParent(ditch, false); var bed = MeshObj("溝の底", Strip("suigo_ditch_bed", .36f, .025f, false), mats["rock2"]); bed.transform.SetParent(ditch, false);
            var flow = MeshObj("溝の水", Strip("suigo_ditch_water", .36f, .055f, false), mats["mizu_stream"], WaterL); flow.transform.SetParent(home, true); flow.transform.SetPositionAndRotation(a, turn); Name("溝の水", flow.transform);
            var gate_ = Thing("tenken", a, turn.eulerAngles.y, 1); gate_.name = "脇の戸"; gate_.transform.localScale = new Vector3(.42f, .34f, 1); gate_.transform.SetParent(ditch, true); Name("脇の戸", gate_.transform);
            foreach (int s in new[] { -1, 1 }) Thing("kui", a + turn * new Vector3(s * .58f, 0, 0), 0, 1, ditch);
            o.side = hang("脇の水路の戸", "side", a, 2.3f);
        }

        // 淵
        Transform Rope(string n, Vector3 p, float yaw) { var t = One(n, "tomezuna", p, yaw, 1.1f); return t; }
        Rope("留め綱1", On(77.5f, 8, 74.5f), 40); Rope("留め綱2", On(69.5f, 8, 81.5f), 220);
        One("ころがる綱", "tomezuna", Vector3.zero, 90, .7f).rotation = Quaternion.Euler(0, 40, 90);
        { Vector3 a = On(69.5f, 8, 81.5f), b = On(77.5f, 8, 74.5f); var t = Group("足場", (a + b) / 2); t.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(b - a, Vector3.up)); for (int i = 0; i < 7; i++) { var g = Thing("maruta", Vector3.zero, 0, 1, t); g.transform.localPosition = new Vector3(0, -.24f, -3.6f + i * 1.2f); g.transform.localScale = new Vector3(.72f, .62f, .62f); } }
        { var t = Group("桶の山", On(62.5f, 8, 94.5f)); for (int i = 0; i < 6; i++) { var g = Thing("oke", t.position + new Vector3((i % 3) * .72f - .7f, i > 2 ? .42f : .02f, (i % 2) * .4f), i * 60, 1, t); if (i % 3 == 1) g.transform.rotation = Quaternion.Euler(84, i * 50, 0); } }
        // 牙を受ける、水の壁
        { var m = new Mesh { vertices = new[] { new Vector3(-2.4f, 0, 0), new Vector3(2.4f, 0, 0), new Vector3(-2.1f, 3.6f, 0), new Vector3(2.1f, 3.6f, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, normals = Enumerable.Repeat(Vector3.back, 4).ToArray(), colors = Enumerable.Repeat(Color.white, 4).ToArray(), triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 } }; m.RecalculateBounds();
          var w = MeshObj("水の壁", Save(m, "suigo_wall"), Mat("mizu_fall", "Fx"), NoReflect); w.transform.SetParent(home, true); o.rain = new[] { w }; }

        // 里の宴
        One("椀1", "wan", Vector3.zero, 0, 1.25f); One("椀2", "wan", Vector3.zero, 0, 1.1f);
        { var t = Group("屋台", Vector3.zero); Thing("yatai", On(-103.2f, 5.6f, 30.2f), 35, .92f, t); Thing("yatai", On(-113.2f, 5.6f, 28.4f), -50, .92f, t); }
        { var t = Group("宴の灯", Vector3.zero); foreach (var p in new[] { new Vector3(-104.6f, 0, 28.4f), new Vector3(-112.0f, 0, 26.6f), new Vector3(-103.4f, 0, 17.4f), new Vector3(-99.0f, 0, 14.2f), new Vector3(-110.6f, 0, 15.8f), new Vector3(-84.4f, 0, 27.2f), new Vector3(-96.6f, 0, 24.0f), new Vector3(-106.4f, 0, 33.0f) }) { var q = On(p.x, 5.6f, p.z); var g = Thing("chochin", q + Vector3.up * 2.05f, 0, 1, t); var s = Thing("sao", q, 0, 1, g.transform); s.transform.rotation = Quaternion.Euler(-90, 0, 0); s.transform.position = q + Vector3.up * .1f; } }

        // 鏡鎮めと旅立ち
        { var t = Group("大鏡", Vector3.zero); Put("great_mirror", Vector3.zero, 0, 1, t).transform.localPosition = Vector3.zero; var face = MeshObj("大鏡の面", AssetDatabase.LoadAssetAtPath<Mesh>(G + "Meshes/great_face.asset"), AssetDatabase.LoadAssetAtPath<Material>(MT + "great_face.mat")); face.transform.SetParent(t, false); t.localScale = Vector3.one * .86f; }
        var piece = AssetDatabase.LoadAssetAtPath<Mesh>(G + "Meshes/great_shard.asset"); var glass = AssetDatabase.LoadAssetAtPath<Material>(MT + "great_face.mat");
        o.shards = Enumerable.Range(0, 34).Select(i => { var g = MeshObj("鏡の破片", piece, glass); g.transform.SetParent(home, true); return g.transform; }).ToArray();
        { var g = Put("sato_omamori", Vector3.zero, 0, 1.1f, home); g.GetComponent<MeshRenderer>().sharedMaterials = Day("sato_omamori"); g.name = "お守り"; Name(g.name, g.transform); }
        One("旅の荷", "nimotsu", Vector3.zero, 0, 1.0f);
        { var t = Group("行く舟", Vector3.zero); Thing("mizu_boat", Vector3.zero, 0, 1.15f, t).transform.localPosition = Vector3.zero;
          // 左右に細く広がる、二本の引き波
          var m = new Mesh { vertices = new[] { -1f, 1f }.SelectMany(k => new[] { new Vector3(k * .45f, .03f, -.6f), new Vector3(k * 1.15f, .03f, -5.5f), new Vector3(k * 1.33f, .03f, -5.5f), new Vector3(k * 2.2f, .03f, -14) }).ToArray(), uv = new Vector2[8], normals = Enumerable.Repeat(Vector3.up, 8).ToArray(), colors = Enumerable.Repeat(Color.white, 8).ToArray(), triangles = new[] { 0, 1, 2, 1, 3, 2, 4, 5, 6, 5, 7, 6 } }; m.RecalculateBounds();
          var w = MeshObj("航跡", Save(m, "suigo_wake"), Mat("suigo_wake", "Environment", ("_Tint", C(.62f, .74f, .80f)), ("_Emit", .2f), ("_Rim", 0f), ("_Cull", 0f)), NoReflect); w.transform.SetParent(t, false); }
        Name("逆さの社", mirage.transform);
        o.props = list.ToArray();

        // 柄杓から器へ落ちる水
        o.pour = new GameObject("柄杓の水").AddComponent<LineRenderer>(); o.pour.transform.SetParent(home); o.pour.positionCount = 16; o.pour.useWorldSpace = true; o.pour.numCapVertices = 4; o.pour.numCornerVertices = 3;
        o.pour.widthCurve = new AnimationCurve(new Keyframe(0, .050f), new Keyframe(1, .030f)); o.pour.sharedMaterial = Mat("suigo_pour", "Environment", ("_Tint", C(.49f, .88f, .96f)), ("_Emit", .45f), ("_Rim", .8f), ("_Spec", 1.2f)); o.pour.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.pour.startColor = o.pour.endColor = Color.white; o.pour.enabled = false;

        // 木刀: 刀と同じ場所に重ね、稽古のあいだだけ見せる
        var wood = SwordPart("bokken", pc.GetComponent<Sword>().blade); wood.name = "木刀"; o.bokken = wood.gameObject;
        foreach (var r in wood.GetComponentsInChildren<Renderer>()) r.enabled = false;

        // ---- 空と光 ----
        SakuraWorld.Mood Mood(Color away, Color toward, Color sky, Color ground, Color fill, Color sunny, float density) => new SakuraWorld.Mood { fogAway = away, fogToward = toward, sky = sky, ground = ground, fill = fill, sun = sunny, fire = C(1.0f, .52f, .22f), density = density, low = .9f, height = .06f, start = 24, people = 1 };
        var dayDir = -sun.transform.forward;
        o.airs = new[]
        {
            new SuikyoStory.Air { name = "昼", mood = ch.day, sun = 1.6f, toSun = dayDir, light = sun.color, sky = RenderSettings.skybox },
            new SuikyoStory.Air { name = "朝", mood = Mood(C(.62f, .72f, .86f), C(1f, .88f, .74f), C(.56f, .60f, .74f), C(.40f, .37f, .32f), C(.12f, .10f, .09f), C(1f, .86f, .66f), .0014f), sun = 1.5f, toSun = new Vector3(.80f, .34f, -.30f), light = C(1f, .86f, .66f), sky = Mat("suikyo_sky_morning", "Sky", ("_Night", 0f), ("_Cover", .05f), ("_Top", C(.24f, .40f, .70f)), ("_Mid", C(.56f, .66f, .84f)), ("_Low", C(1f, .88f, .74f)), ("_Glow", C(.55f, .34f, .16f)), ("_CloudLit", C(1.16f, 1.02f, .88f)), ("_CloudDark", C(.72f, .74f, .88f))) },
            new SuikyoStory.Air { name = "夕", mood = Mood(C(.44f, .36f, .54f), C(.98f, .58f, .36f), C(.52f, .50f, .66f), C(.40f, .36f, .36f), C(.16f, .13f, .12f), C(1f, .72f, .48f), .0020f), sun = 1.15f, toSun = new Vector3(-.80f, .24f, -.36f), light = C(1f, .74f, .52f), sky = Mat("suikyo_sky_evening", "Sky", ("_Night", 0f), ("_Cover", .12f), ("_Top", C(.18f, .20f, .46f)), ("_Mid", C(.62f, .40f, .52f)), ("_Low", C(1.05f, .62f, .36f)), ("_Glow", C(.80f, .36f, .12f)), ("_CloudLit", C(1.15f, .68f, .46f)), ("_CloudDark", C(.42f, .32f, .50f))) },
            new SuikyoStory.Air { name = "夜", mood = Mood(C(.06f, .09f, .20f), C(.12f, .15f, .28f), C(.36f, .39f, .50f), C(.18f, .18f, .23f), C(.05f, .05f, .08f), C(.74f, .72f, .84f), .0030f), sun = .55f, toSun = new Vector3(.30f, .62f, -.55f), light = C(.78f, .82f, 1f), sky = Mat("suikyo_sky_night", "Sky", ("_Night", 1f), ("_Cover", .06f)) },
        };
        o.airs[2].mood.people = 1.2f; o.airs[3].mood.people = 1.5f; o.airs[3].mood.fire = C(1.5f, .80f, .34f);
        o.sun = sun;

        o.chapter = ch; o.story = story; o.player = pc; o.hud = hud; o.shutter = shutter; o.bridge = bridge; o.ladder = ladder; o.pier = pier;
        o.keyQuell = Tex("ui_key_quell"); o.memory = Tex("memory_lunch");
        var gp = new GameObject("Progress").AddComponent<GameProgress>(); gp.player = pc; gp.story = story; gp.wardrobe = pc.GetComponent<Wardrobe>();
        return o;
    }

    static HumanActor Mio(PlayerController pc, Transform home)
    {
        const float Tall = 1.08f;
        var a = new GameObject("澪").AddComponent<HumanActor>(); a.transform.SetParent(home, false); a.player = pc; a.tall = Tall; a.eye = 1.36f * Tall;
        var body = Double("澪の動作用骨格", pc.GetComponent<Animator>().runtimeAnimatorController, StandIn);
        // 骨と Animator を残す。描画は HumanActor の専用モデルだけ。
        foreach (var r in body.GetComponentsInChildren<Renderer>(true)) UnityEngine.Object.DestroyImmediate(r);
        body.transform.SetParent(a.transform, false); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = Vector3.one * Tall;
        a.body = body.GetComponent<Animator>(); a.body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        a.hand = MotionForge.Sockets(a.body).hand;
        var spear = Put("naginata", Vector3.zero, 0, 1, a.transform); spear.name = "薙刀(仮)"; a.weapon = spear.transform;
        foreach (var x in a.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;
        return a;
    }
}
