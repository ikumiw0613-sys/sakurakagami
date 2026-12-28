// 着せ替えの服をシーンへ用意する
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UniVRM10;
public static partial class SceneBuilder
{
    /// <summary>服のモデル。先頭はつぐみ本体で、2つめからは骨組みの寸法が同じもの</summary>
    static readonly string[] Outfits = new[] { "Assets/Tsugumi/tsugumi.vrm", "Assets/Tsugumi/tsugumi_wasou.vrm", KimonoModel }.Where(File.Exists).ToArray();
    /// <summary>序章の藍の着物。このファイルを置けば、藍に染めた和装(代役)の代わりに使う。骨組みはつぐみ本体と同じにする</summary>
    const string KimonoModel = "Assets/Tsugumi/tsugumi_kimono.vrm";
    const int FirstOutfit = 1;   // 最初に着ている服

    static GameObject Dress(int i)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Outfits[i]);
        if (!pf) { AssetDatabase.ImportAsset(Outfits[i], ImportAssetOptions.ForceUpdate); pf = AssetDatabase.LoadAssetAtPath<GameObject>(Outfits[i]); }
        if (!pf) throw new Exception(Outfits[i] + " を読めません");
        return (GameObject)PrefabUtility.InstantiatePrefab(pf);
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
            var g = Dress(i);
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
    static void Layer(GameObject body)
    {
        var an = body.GetComponent<Animator>();
        for (int i = 1; i < Outfits.Length; i++)
        {
            var g = Dress(i);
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
    static Wardrobe.SkinSet[] Sets(GameObject body) => Enumerable.Range(0, Outfits.Length).Select(i =>
    {
        var set = body.transform.Find("服" + i);
        return new Wardrobe.SkinSet { skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => i == 0 ? !s.transform.parent.name.StartsWith("服") : s.transform.IsChildOf(set)).ToArray() };
    }).ToArray();

    static void Fit(Wardrobe w)
    {
        w.images = w.GetComponent<MirrorSelf>().images;
        w.twin = Sets(UnityEngine.Object.FindFirstObjectByType<Story>().twin.gameObject);
        foreach (var s in w.images.SelectMany(m => m.outfits).Concat(w.twin)) if (s.skins.Length != 2) throw new Exception("分身の服がそろっていません: " + s.skins.Length);
        Debug.Log("SAKURA 服 " + Outfits.Length);
    }
}
