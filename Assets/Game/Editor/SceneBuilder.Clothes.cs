// 着せ替えの服をシーンへ用意する
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UniVRM10;
public static partial class SceneBuilder
{
    /// <summary>服のモデル。先頭はつぐみ本体で、2つめからは骨組みの寸法が同じもの</summary>
    static readonly string[] Outfits = new[] { "Assets/Tsugumi/tsugumi.vrm", "Assets/Tsugumi/tsugumi_sakura.vrm", KimonoModel }.Where(File.Exists).ToArray();
    /// <summary>序章の藍の着物。このファイルを置けば、藍に染めた和装(代役)の代わりに使う。骨組みはつぐみ本体と同じにする</summary>
    const string KimonoModel = "Assets/Tsugumi/tsugumi_kimono.vrm";
    const int FirstOutfit = 1;   // 最初に着ている服
    /// <summary>前の和装。母とひわの代役だけが着る(つぐみと同じ骨組み)</summary>
    static readonly string[] StandIn = { Outfits[0], "Assets/Tsugumi/tsugumi_wasou.vrm" };
    const string Look = "Assets/Tsugumi/Look/";   // 新しい姿の、圧縮した絵を使う材質

    // VRM の中の絵は確認用の小さいもの。隣に置いた同じ名前の絵を圧縮して取り込み、日向と影の両方に使う
    static readonly Dictionary<string, Material> painted = new Dictionary<string, Material>();
    static Material Paint(Material m)
    {
        if (!m || !m.HasProperty("_MainTex") || !m.GetTexture("_MainTex")) return m;
        string file = new[] { "tsugumi_fuku.jpg", "tsugumi_kao.jpg", "tsugumi_mon.png" }.FirstOrDefault(f => m.GetTexture("_MainTex").name.StartsWith(Path.GetFileNameWithoutExtension(f)));
        if (file == null) return m;
        if (painted.TryGetValue(m.name, out var done) && done) return done;
        string at = "Assets/Tsugumi/" + file;
        var im = (TextureImporter)AssetImporter.GetAtPath(at);
        var want = file == "tsugumi_kao.jpg" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        if (im.textureCompression != want || im.maxTextureSize != 4096 || im.npotScale != TextureImporterNPOTScale.None)
        {
            im.maxTextureSize = 4096;
            im.textureCompression = want;
            im.npotScale = TextureImporterNPOTScale.None;
            im.alphaSource = TextureImporterAlphaSource.None;
            im.wrapMode = TextureWrapMode.Clamp;
            im.mipmapEnabled = true;
            im.anisoLevel = 4;
            im.SaveAndReimport();
        }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(at);
        var c = new Material(m) { name = m.name };   // 表情が材質を名前で探すので、名前は替えない
        c.SetTexture("_MainTex", t);
        if (c.HasProperty("_ShadeTex")) c.SetTexture("_ShadeTex", t);
        Directory.CreateDirectory(Look);
        string to = Look + m.name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(to) is Material old) { EditorUtility.CopySerialized(c, old); c = old; }
        else AssetDatabase.CreateAsset(c, to);
        return painted[m.name] = c;
    }

    /// <summary>本体に、最初の服だけを着せる(動きの確認の撮影用。揺れものは動かない)</summary>
    public static void Wear(GameObject body)
    {
        PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        for (int pass = 0; pass < 3; pass++) foreach (var m in body.GetComponentsInChildren<MonoBehaviour>(true)) if (m) UnityEngine.Object.DestroyImmediate(m);
        Layer(body, new[] { Outfits[0], Outfits[FirstOutfit] });
        foreach (var r in Sets(body, 1)[0].skins) UnityEngine.Object.DestroyImmediate(r.gameObject);
    }

    static GameObject Dress(string model)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        if (!pf) { AssetDatabase.ImportAsset(model, ImportAssetOptions.ForceUpdate); pf = AssetDatabase.LoadAssetAtPath<GameObject>(model); }
        if (!pf) throw new Exception(model + " を読めません");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(Paint).ToArray();
        return g;
    }

    static IEnumerable<HumanBodyBones> Human => Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(b => (HumanBodyBones)b);

    // 本体のほかの服を、本体と同じ場所に置く
    static Wardrobe Clothes(GameObject pl)
    {
        var w = pl.AddComponent<Wardrobe>();
        w.worn = FirstOutfit;
        w.looks = new Vrm10Instance[Outfits.Length];
        w.looks[0] = pl.GetComponent<Vrm10Instance>();
        for (int i = 1; i < Outfits.Length; i++)
        {
            var g = Dress(Outfits[i]);
            g.name = "服" + i;
            g.transform.SetPositionAndRotation(pl.transform.position, pl.transform.rotation);
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = PlayerL;
            w.looks[i] = g.GetComponent<Vrm10Instance>();
            Same(pl.GetComponent<Animator>(), g.GetComponent<Animator>(), Outfits[i]);
            g.GetComponent<Animator>().enabled = false;   // 姿勢は本体から写す
        }
        return w;
    }

    // 骨組みが違う服を入れると、手から刀が離れたり足が浮いたりする
    static void Same(Animator a, Animator b, string name)
    {
        foreach (var h in Human)
        {
            var p = a.GetBoneTransform(h); var q = b.GetBoneTransform(h);
            if (!p != !q || p && ((p.position - q.position).magnitude > .002f || Quaternion.Angle(p.rotation, q.rotation) > .2f)) throw new Exception($"{name} の骨 {h} が、つぐみ本体と違います");
        }
    }

    // 分身に、すべての服を重ねて着せる。体の骨は共用し、髪や袖の骨は分身の骨の子へ移す
    static void Layer(GameObject body, string[] outfits)
    {
        var an = body.GetComponent<Animator>();
        for (int i = 1; i < outfits.Length; i++)
        {
            var g = Dress(outfits[i]);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            var from = g.GetComponent<Animator>();
            var pair = Human.Where(h => from.GetBoneTransform(h)).ToDictionary(h => from.GetBoneTransform(h), h => an.GetBoneTransform(h));
            var skins = g.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var s in skins) { s.bones = s.bones.Select(b => b && pair.TryGetValue(b, out var to) ? to : b).ToArray(); if (s.rootBone && pair.TryGetValue(s.rootBone, out var r)) s.rootBone = r; }
            foreach (var (mine, to) in pair) foreach (var c in mine.Cast<Transform>().Where(c => !pair.ContainsKey(c)).ToArray()) c.SetParent(to, true);
            var set = new GameObject("服" + i).transform;
            set.SetParent(body.transform, false);
            foreach (var s in skins) s.transform.SetParent(set, true);
            // 残る骨のうち、皮が使っているものがあれば分身へ付ける
            foreach (var b in skins.SelectMany(s => s.bones).Where(b => b && b.IsChildOf(g.transform)).Distinct().ToArray()) b.SetParent(body.transform, true);
            for (int pass = 0; pass < 3; pass++) foreach (var m in body.GetComponentsInChildren<MonoBehaviour>(true)) if (m) UnityEngine.Object.DestroyImmediate(m);
            UnityEngine.Object.DestroyImmediate(g);
        }
    }

    // 分身の体を、服ごとに分ける
    static Wardrobe.SkinSet[] Sets(GameObject body, int count) => Enumerable.Range(0, count).Select(i =>
    {
        var set = body.transform.Find("服" + i);
        return new Wardrobe.SkinSet { skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => i == 0 ? !s.transform.parent.name.StartsWith("服") : s.transform.IsChildOf(set)).ToArray() };
    }).ToArray();

    static void Fit(Wardrobe w)
    {
        w.images = w.GetComponent<MirrorSelf>().images;
        var story = UnityEngine.Object.FindFirstObjectByType<Story>();   // 水の中のつぐみは、物語のあるシーンにだけいる
        w.twin = story ? Sets(story.twin.gameObject, Outfits.Length) : new Wardrobe.SkinSet[0];
        foreach (var s in w.images.SelectMany(m => m.outfits).Concat(w.twin)) if (s.skins.Length != 2) throw new Exception("分身の服がそろっていません: " + s.skins.Length);
        Debug.Log("SAKURA 服 " + Outfits.Length);
    }
}
