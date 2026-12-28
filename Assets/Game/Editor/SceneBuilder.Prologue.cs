// 序章の進行役・ひわ・アトリ・お守りと旅の荷を置く。舞台は SceneBuilder.Village.cs
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UniVRM10;
public static partial class SceneBuilder
{
    /// <summary>ひわのモデル。このファイルを置いて組み立て直せば、代役(黄に染めて縮めたつぐみ)と入れ替わる。VRM 1.0 の人型なら、背の高さは自由</summary>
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
        o.basinKey = Tex("ui_key_basin");
        o.petal = Tex("petal");

        // つぐみの着物: 専用のモデルがあればそれを、なければ和装を藍に染める
        bool own = Outfits.Contains(KimonoModel);
        o.kimono = own ? Outfits.Length - 1 : FirstOutfit;
        o.dyes = own ? new Prologue.Dye[0] : Dyes("藍", (.30f, .37f, .68f), (.93f, .77f, .40f), false);
        o.sister = Hiwa(pc, sato);

        GameObject Prop(string model, Transform par, Vector3 at, Quaternion turn, float s) { var p = MeshObj(model, Me(model), null); p.GetComponent<MeshRenderer>().sharedMaterials = Day(model); p.transform.SetParent(par, true); p.transform.SetPositionAndRotation(at, turn); p.transform.localScale = Vector3.one * s; return p; }
        o.charm = Prop("sato_omamori", sato.transform, sato.transform.position, Quaternion.identity, 1).transform;
        var back = sato.spots.First(s => s.name == "back").at;
        o.pack = Prop("sato_pack", sato.transform, back + new Vector3(-.2f, .02f, 1.75f), Quaternion.Euler(0, 160, 0), 1.25f).transform;
        var chest = pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.UpperChest) ?? pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest);
        var t = pc.transform;
        var load = Prop("sato_pack", t, t.position, t.rotation, .72f);
        load.transform.SetParent(chest, true);
        load.transform.SetPositionAndRotation(chest.position - t.forward * .185f - t.up * .17f, t.rotation * Quaternion.Euler(0, 180, 0));
        o.load = load.transform;
        foreach (var x in load.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;
    }

    static Sister Hiwa(PlayerController pc, Village sato)
    {
        var s = new GameObject("ひわ").AddComponent<Sister>();
        s.transform.SetParent(sato.transform, false);
        s.player = pc;
        s.village = sato;
        var moves = pc.GetComponent<Animator>().runtimeAnimatorController;
        GameObject body;
        float High(Animator a) => a.GetBoneTransform(HumanBodyBones.Head).position.y - a.transform.position.y;
        if (File.Exists(HiwaModel))
        {
            body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HiwaModel));
            var a = body.GetComponent<Animator>();
            a.runtimeAnimatorController = moves;
            a.applyRootMotion = false;
            s.tall = High(a) / High(pc.GetComponent<Animator>());
        }
        else
        {
            body = Double("代役", moves);
            foreach (var r in Sets(body)[0].skins) UnityEngine.Object.DestroyImmediate(r.gameObject);
            var dye = Dyes("黄", (1.0f, .84f, .44f), (.96f, .80f, .42f), true);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => dye.FirstOrDefault(d => d.from == m)?.to ?? m).ToArray();
            body.transform.localScale = Vector3.one * s.tall;
        }
        body.name = "見た目";
        body.transform.SetParent(s.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        s.animator = body.GetComponent<Animator>();
        s.animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        foreach (var x in s.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = PlayerL;   // カメラも足場の判定も、ひわを数えない
        return s;
    }

    // 和装の布を染め直した材質。上の布と帯の色を替え、背の水鏡と光る飾りは消す。whole なら袴も同じ色に
    static Prologue.Dye[] Dyes(string name, (float r, float g, float b) cloth, (float r, float g, float b) other, bool whole)
    {
        var look = AssetDatabase.LoadAssetAtPath<GameObject>(Outfits[1]);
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
            string file = G + "Textures/kimono_" + (whole ? "hiwa" : "tsugumi") + ".png";
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            if (!File.Exists(file) || !File.ReadAllBytes(file).SequenceEqual(png)) { File.WriteAllBytes(file, png); AssetDatabase.ImportAsset(file); }
            var to = new Material(m) { name = "着物_" + name };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            to.SetTexture("_MainTex", tex);
            if (to.HasProperty("_ShadeTex") && to.GetTexture("_ShadeTex")) to.SetTexture("_ShadeTex", tex);
            string at = G + "Materials/kimono_" + (whole ? "hiwa" : "tsugumi") + ".mat";
            AssetDatabase.DeleteAsset(at);
            AssetDatabase.CreateAsset(to, at);
            list.Add(new Prologue.Dye { from = m, to = to });
        }
        return list.ToArray();
    }
}
