// 序章の進行役・ひわ・アトリ・お守りと旅の荷を置く。舞台は SceneBuilder.Village.cs
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UniVRM10;
public static partial class SceneBuilder
{
    /// <summary>ひわのモデル。Tools/blender/hiwa.py で作る。このファイルがなければ、代役(黄に染めて縮めたつぐみ)が立つ</summary>
    const string HiwaModel = "Assets/Hiwa/hiwa.vrm";

    static void Opening(PlayerController pc, SakuraWorld world, Village sato)
    {
        var o = new GameObject("Prologue").AddComponent<Prologue>();   // 起動画面(HTML)が、この名前で呼ぶ
        var (g_, bones, skin) = Skinned("atori", "アトリ", new Bounds(new Vector3(0, .5f, 0), Vector3.one * 2.6f));
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g_.transform.position = pc.transform.position + new Vector3(-.6f, 1.4f, 0);
        var bird = o.atori = g_.AddComponent<Atori>();
        bird.bones = bones;
        bird.player = pc;
        var duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        duel.prologue = o;
        duel.story.atori = bird;
        duel.story.prologue = o;
        bird.story = o.story = duel.story;
        o.player = pc;
        o.duel = duel;
        o.hud = duel.hud;
        o.village = sato;
        o.garden = UnityEngine.Object.FindFirstObjectByType<Garden>();
        o.waveKey = Tex("ui_key_wave");
        o.mirrorKey = Tex("ui_key_mirror");
        o.bellKey = Tex("ui_key_bell");

        // つぐみの着物: 専用のモデルがあればそれを、なければ和装の布を藍に染める
        bool own = Outfits.Contains(KimonoModel);
        o.kimono = own ? Outfits.Length - 1 : FirstOutfit;
        o.dyes = own ? new Prologue.Dye[0] : Indigo();
        Roomy(pc.gameObject);
        foreach (var look in pc.GetComponent<Wardrobe>().looks) Roomy(look.gameObject);
        o.sister = Hiwa(pc, sato);
        o.mother = Haha(pc, sato);

        GameObject Prop(string model, Transform par, Vector3 at, Quaternion turn, float s) { var p = MeshObj(model, Me(model), null); p.GetComponent<MeshRenderer>().sharedMaterials = Day(model); p.transform.SetParent(par, true); p.transform.SetPositionAndRotation(at, turn); p.transform.localScale = Vector3.one * s; return p; }
        o.charm = Prop("sato_omamori", sato.transform, sato.transform.position, Quaternion.identity, 1).transform;
        var back = sato.spots.First(s => s.name == "morning").at;
        o.pack = Prop("sato_pack", sato.transform, back + new Vector3(-.4f, .04f, 1.55f), Quaternion.Euler(0, 160, 0), 1.25f).transform;
        // 弁当の包み: 左手に提げる
        var hand = pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
        o.bento = Prop("sato_bento", pc.transform, hand.position, pc.transform.rotation, 1);
        o.bento.transform.SetParent(hand, true);
        o.bento.transform.position = hand.position - pc.transform.right * .09f;
        o.bento.transform.rotation = pc.transform.rotation * Quaternion.Euler(0, 0, -90);   // 腕を下ろすと、結び目が上になる
        foreach (var x in o.bento.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;
        o.picnic = sato.GetComponentsInChildren<Transform>(true).First(x => x.name == "sato_picnic").gameObject;
        o.picnic.SetActive(false);

        // 社の軒の鈴と、軒下に祀られた鏡。鏡の面には、向こう側の夜が映る
        o.bell = Prop("sato_bell", sato.era.transform, sato.World(new Vector3(-18.75f, 8.35f, 40.85f)), Quaternion.identity, 1.25f).transform;
        var stand = Prop("sato_mirror", sato.era.transform, sato.World(new Vector3(-17.6f, 5.95f, 40.72f)), Quaternion.identity, 1);
        Box(stand, new Vector3(0, .8f, 0), new Vector3(.95f, 1.8f, .62f));
        GameObject Disc(string n, string tex, float rx, float ry, Vector3 at, Quaternion turn)
        {
            const int N = 48;
            var m = new Mesh { vertices = Enumerable.Range(0, N).Select(i => new Vector3(Mathf.Cos(i * Mathf.PI * 2 / N) * rx, Mathf.Sin(i * Mathf.PI * 2 / N) * ry, 0)).Append(Vector3.zero).ToArray() };
            m.uv = m.vertices.Select(q => new Vector2(q.x / rx * .48f + .5f, q.y / ry * .48f + .5f)).ToArray();
            m.normals = m.vertices.Select(_ => Vector3.back).ToArray();
            m.colors = m.vertices.Select(_ => Color.white).ToArray();
            m.triangles = Enumerable.Range(0, N).SelectMany(i => new[] { N, (i + 1) % N, i }).ToArray();
            var g = MeshObj(n, Save(m, tex), Mat(tex, "Environment", ("_MainTex", Tex(tex)), ("_Emit", .9f), ("_Rim", 0f), ("_Spec", 0f), ("_Cull", 0f), ("_Tint", C(1, 1, 1))));
            g.transform.SetParent(sato.era.transform, true);
            g.transform.SetPositionAndRotation(at, turn);
            return g;
        }
        o.mirror = Disc("鏡の面", "beyond_mirror", .30f, .30f, stand.transform.position + new Vector3(0, 1.42f, -.034f), Quaternion.identity).transform;
        // 旅立ちの朝までは、曇った銅の面だけが見える
        var dull = UnityEngine.Object.Instantiate(o.mirror.gameObject, o.mirror.parent); dull.name = "曇った鏡"; dull.transform.position += new Vector3(0, 0, .008f);
        dull.GetComponent<MeshRenderer>().sharedMaterial = Mat("bronze", "Environment", ("_Tint", C(.62f, .56f, .40f)), ("_Spec", 1.2f), ("_Rim", .5f), ("_Emit", .06f), ("_Cull", 0f));
        o.below = Disc("水に映る枝", "beyond_water", .54f, .345f, sato["basin"] + new Vector3(-1.35f, .672f, 0), Quaternion.Euler(90, -90, 0));

        var chest = pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.UpperChest) ?? pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest);
        var t = pc.transform;
        var load = Prop("sato_pack", t, t.position, t.rotation, .72f);
        load.transform.SetParent(chest, true);
        load.transform.SetPositionAndRotation(chest.position - t.forward * .185f - t.up * .17f, t.rotation * Quaternion.Euler(0, 180, 0));
        o.load = load.transform;
        foreach (var x in load.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;
    }

    /// <summary>母のモデル。Tools/blender/haha.py で作る。このファイルがなければ、代役(藤鼠に染め、髪を濃くしたつぐみ)が立つ</summary>
    const string HahaModel = "Assets/Haha/haha.vrm";

    // 座る・寝ると頭が大きく動く。目や口だけの網が、画面の外と見なされて消えないように、描く範囲を広げる
    static void Roomy(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var b = r.localBounds; b.Expand(3); r.localBounds = b; }
    }

    static Sister Haha(PlayerController pc, Village sato)
    {
        var s = Person("母", pc, sato, HahaModel, 1.05f, File.Exists(HahaModel) ? null : Dyes("藤鼠", (.52f, .46f, .60f), (.34f, .30f, .42f), true, "haha"));
        if (File.Exists(HahaModel)) return s;
        foreach (var r in s.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m =>
        {
            if (!m || !m.name.StartsWith("vrm_hair")) return m;
            string at = G + "Materials/hair_haha.mat";
            AssetDatabase.DeleteAsset(at);
            var dark = new Material(m) { name = "髪_母" };
            dark.SetColor("_Color", C(.30f, .25f, .36f));
            dark.SetColor("_ShadeColor", C(.17f, .13f, .24f));
            AssetDatabase.CreateAsset(dark, at);
            return dark;
        }).ToArray();
        return s;
    }

    // VRM の中の画像は、圧縮されず、影用にもう1枚ずつ増える。隣に同じ名前の PNG があれば、圧縮したその1枚を日向と影の両方に使う
    static void Lighten(GameObject body, string model)
    {
        var made = new Dictionary<Material, Material>();
        string home = Path.GetDirectoryName(model).Replace('\\', '/') + "/";
        Material Light(Material m)
        {
            if (!m || made.TryGetValue(m, out var done)) return m ? made[m] : m;
            string name = m.GetTexture("_MainTex") ? m.GetTexture("_MainTex").name : "";   // 使い回した画像には、後ろに番号が付く
            string png = Directory.GetFiles(home, "*.png").Select(f => f.Replace('\\', '/')).FirstOrDefault(f => name.StartsWith(Path.GetFileNameWithoutExtension(f)));
            if (png == null) return made[m] = m;
            var im = (TextureImporter)AssetImporter.GetAtPath(png);
            if (im.textureCompression != TextureImporterCompression.CompressedHQ || im.maxTextureSize != 2048)
            {
                im.maxTextureSize = 2048;
                im.textureCompression = TextureImporterCompression.CompressedHQ;
                im.alphaSource = TextureImporterAlphaSource.None;
                im.wrapMode = TextureWrapMode.Clamp;
                im.anisoLevel = 4;
                im.SaveAndReimport();
            }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            var copy = new Material(m) { name = m.name + "_light" };
            copy.SetTexture("_MainTex", t);
            copy.SetTexture("_ShadeTex", t);
            string at = home + copy.name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(at) is Material old) { EditorUtility.CopySerialized(copy, old); copy = old; }
            else AssetDatabase.CreateAsset(copy, at);
            return made[m] = copy;
        }
        foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(Light).ToArray();
        if (made.Values.Any(m => m && m.mainTexture && AssetDatabase.GetAssetPath(m.mainTexture) == model)) throw new Exception(model + " の中の画像が残っています");
    }

    static Sister Hiwa(PlayerController pc, Village sato) => Person("ひわ", pc, sato, HiwaModel, .77f, File.Exists(HiwaModel) ? null : Dyes("黄", (1.0f, .84f, .44f), (.96f, .80f, .42f), true, "hiwa"));

    static Sister Person(string name, PlayerController pc, Village sato, string model, float tall, Prologue.Dye[] dye)
    {
        var s = new GameObject(name).AddComponent<Sister>();
        s.tall = tall;
        s.transform.SetParent(sato.transform, false);
        s.player = pc;
        s.village = sato;
        var moves = pc.GetComponent<Animator>().runtimeAnimatorController;
        GameObject body;
        float High(Animator a) => a.GetBoneTransform(HumanBodyBones.Head).position.y - a.transform.position.y;
        if (File.Exists(model))
        {
            body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model) ?? throw new Exception(model + " を読めません"));
            var a = body.GetComponent<Animator>();
            a.runtimeAnimatorController = moves;
            a.applyRootMotion = false;
            s.tall = High(a) / High(pc.GetComponent<Animator>());
            s.vrm = body.GetComponent<Vrm10Instance>();
            Lighten(body, model);
            // 頭身がつぐみと違うので、正座したときの頭の高さは、仮に座らせて測る
            var trial = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
            moves.animationClips.First(c => c.name == "sit").SampleAnimation(trial, .3f);
            s.sitEye = High(trial.GetComponent<Animator>());
            UnityEngine.Object.DestroyImmediate(trial);
            Debug.Log($"SAKURA {name}の背 {s.tall:F2} 正座の目 {s.sitEye:F2} (代役なら {(1.36f - PlayerAnimation.SitDrop) * s.tall:F2})");
        }
        else
        {
            body = Double("代役", moves, StandIn);
            foreach (var r in Sets(body, 1)[0].skins) UnityEngine.Object.DestroyImmediate(r.gameObject);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => dye.FirstOrDefault(d => d.from == m)?.to ?? m).ToArray();
            body.transform.localScale = Vector3.one * s.tall;
        }
        Roomy(body);
        body.name = "見た目";
        body.transform.SetParent(s.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        s.animator = body.GetComponent<Animator>();
        s.animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        foreach (var x in s.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;   // カメラも足場の判定も、ひわを数えない
        return s;
    }

    // つぐみの羽織と袴を、藍に染めた材質。赤と金の飾りは残し、背の花びらは消す
    static Prologue.Dye[] Indigo()
    {
        var used = Dress(Outfits[FirstOutfit]);
        var from = used.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToDictionary(m => m.name);
        UnityEngine.Object.DestroyImmediate(used);
        var cloth = from["vrm_cloth"];
        var t = new Texture2D(2, 2, TextureFormat.RGB24, false);
        t.LoadImage(File.ReadAllBytes("Assets/Tsugumi/tsugumi_fuku.jpg"));
        var px = t.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            float r = px[i].r / 255f, g = px[i].g / 255f, b = px[i].b / 255f, l = r * .3f + g * .5f + b * .2f;
            float ornament = Mathf.InverseLerp(.16f, .30f, r - b) + Mathf.InverseLerp(.20f, .34f, r - g);   // 金と赤
            float k = Mathf.Clamp01(1 - ornament) * Mathf.InverseLerp(.42f, .62f, l);                        // 明るい布だけ
            var to = new Color(.17f, .22f, .46f) * (.35f + l * .95f);
            px[i] = new Color(Mathf.Lerp(r, to.r, k), Mathf.Lerp(g, to.g, k), Mathf.Lerp(b, to.b, k));
        }
        t.SetPixels32(px);
        string file = G + "Textures/kimono_tsugumi.jpg";
        byte[] jpg = t.EncodeToJPG(90);
        UnityEngine.Object.DestroyImmediate(t);
        if (!File.Exists(file) || !File.ReadAllBytes(file).SequenceEqual(jpg)) { File.WriteAllBytes(file, jpg); AssetDatabase.ImportAsset(file); }
        var im = (TextureImporter)AssetImporter.GetAtPath(file);
        if (im.maxTextureSize != 2048 || im.wrapMode != TextureWrapMode.Clamp) { im.maxTextureSize = 2048; im.wrapMode = TextureWrapMode.Clamp; im.anisoLevel = 4; im.SaveAndReimport(); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        var dyed = new Material(cloth) { name = "着物_藍" };
        dyed.SetTexture("_MainTex", tex);
        if (dyed.HasProperty("_ShadeTex")) dyed.SetTexture("_ShadeTex", tex);
        string at = G + "Materials/kimono_tsugumi.mat";
        AssetDatabase.DeleteAsset(at);
        AssetDatabase.CreateAsset(dyed, at);
        return new[] { new Prologue.Dye { from = cloth, to = dyed }, new Prologue.Dye { from = from["vrm_petal"], to = Mat("none", "None") } };
    }

    // 和装の布を染め直した材質。上の布と帯の色を替え、背の水鏡と光る飾りは消す。whole なら袴も同じ色に
    static Prologue.Dye[] Dyes(string name, (float r, float g, float b) cloth, (float r, float g, float b) other, bool whole, string file_)
    {
        var look = AssetDatabase.LoadAssetAtPath<GameObject>(StandIn[1]);
        var used = look.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct().ToArray();
        var list = new List<Prologue.Dye>();
        foreach (var m in used)
        {
            if (m.name.StartsWith("vrm_glow") || m.name.StartsWith("vrm_petal")) { list.Add(new Prologue.Dye { from = m, to = Mat("none", "None") }); continue; }
            if (!m.name.StartsWith("vrm_pattern")) continue;   // 着物の絵柄。小物の布(vrm_cloth)はそのまま
            var src = (Texture2D)m.GetTexture("_MainTex");
            int W = src.width, H = src.height;
            var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                float u = (i % W) / (float)W, v = 1 - (i / W) / (float)H;   // v は上から
                var c = px[i];
                float l = c.r * .3f + c.g * .5f + c.b * .2f;
                Color Of((float r, float g, float b) k, float gain) => new Color(Mathf.Clamp01(k.r * gain), Mathf.Clamp01(k.g * gain), Mathf.Clamp01(k.b * gain), c.a);
                bool navy = c.b > c.r + .12f && c.b < .62f;
                if (u > .725f && u < .855f && v > .325f && v < .46f) px[i] = Of(cloth, .92f);                       // 背の水鏡
                else if (v < .49f) px[i] = new Color(c.r * cloth.r, c.g * cloth.g, c.b * cloth.b, c.a);             // 上の布(柄は残る)
                else if (v < .78f && u < .725f) { if (whole && navy) px[i] = Of(cloth, .74f + l * .9f); }           // 袴
                else if (v < .93f && u < .67f && !whole && navy) px[i] = Of(other, .66f + l * 1.3f);                // 帯
            }
            t.SetPixels(px);
            string file = G + "Textures/kimono_" + file_ + ".png";
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            if (!File.Exists(file) || !File.ReadAllBytes(file).SequenceEqual(png)) { File.WriteAllBytes(file, png); AssetDatabase.ImportAsset(file); }
            var to = new Material(m) { name = "着物_" + name };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            to.SetTexture("_MainTex", tex);
            if (to.HasProperty("_ShadeTex") && to.GetTexture("_ShadeTex")) to.SetTexture("_ShadeTex", tex);
            string at = G + "Materials/kimono_" + file_ + ".mat";
            AssetDatabase.DeleteAsset(at);
            AssetDatabase.CreateAsset(to, at);
            list.Add(new Prologue.Dye { from = m, to = to });
        }
        return list.ToArray();
    }
}
