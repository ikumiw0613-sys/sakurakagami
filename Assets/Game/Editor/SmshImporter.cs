// Blender の生成スクリプト(Tools/blender)が書いた .smsh を Mesh として取り込む
using System.IO; using System.Text; using UnityEditor; using UnityEditor.AssetImporters; using UnityEngine; using UnityEngine.Rendering;
[ScriptedImporter(6, "smsh")]
public class SmshImporter : ScriptedImporter
{
    // 遠くで自動的に簡素な形へ切り替える、動かない物。桜は花の札が崩れるので SceneBuilder.LodMesh で幹だけを減らす
    static bool Coarse(string n) { foreach (var k in new[] { "shrine", "hokora", "lantern", "fence", "torii", "rock", "stairs", "mountains", "cedar", "boulder", "sato_house", "sato_bridge", "sato_stairs", "garden_stone", "garden_gate", "garden_holy" }) if (n.StartsWith(k)) return true; return false; }
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var r = new BinaryReader(File.OpenRead(ctx.assetPath)); int nv = r.ReadInt32(), ns = r.ReadInt32(), skin = r.ReadInt32(), nb = r.ReadInt32(); string Str() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); Vector3 V3() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        Vector3[] p = new Vector3[nv], n = new Vector3[nv]; var c = new Color32[nv]; var u = new Vector2[nv]; for (int i = 0; i < nv; i++) p[i] = V3(); for (int i = 0; i < nv; i++) n[i] = V3(); for (int i = 0; i < nv; i++) c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); for (int i = 0; i < nv; i++) u[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
        var info = ScriptableObject.CreateInstance<ModelInfo>(); info.name = "info"; var m = new Mesh { name = Path.GetFileNameWithoutExtension(ctx.assetPath), indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = p; m.normals = n; m.colors32 = c; m.uv = u;
        if (skin == 1)
        {
            var w = new BoneWeight[nv]; var ix = new int[nv * 4]; for (int i = 0; i < nv * 4; i++) ix[i] = r.ReadInt32(); for (int i = 0; i < nv; i++) w[i] = new BoneWeight { boneIndex0 = ix[i * 4], boneIndex1 = ix[i * 4 + 1], boneIndex2 = ix[i * 4 + 2], boneIndex3 = ix[i * 4 + 3], weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
            m.boneWeights = w; info.bones = new string[nb]; info.parents = new int[nb]; info.heads = new Vector3[nb]; var bp = new Matrix4x4[nb]; for (int i = 0; i < nb; i++) { info.bones[i] = Str(); info.parents[i] = r.ReadInt32(); info.heads[i] = V3(); bp[i] = Matrix4x4.Translate(-info.heads[i]); } m.bindposes = bp;
        }
        m.subMeshCount = ns; info.materials = new string[ns]; for (int s = 0; s < ns; s++) { info.materials[s] = Str(); var t = new int[r.ReadInt32()]; for (int i = 0; i < t.Length; i++) t[i] = r.ReadInt32(); m.SetTriangles(t, s); }
        m.RecalculateBounds(); MeshUtility.Optimize(m); if (Coarse(m.name)) MeshLodUtility.GenerateMeshLods(m, 5); bool read = m.name == "walk" || m.name == "garden_hit" || m.name == "garden_mound" || m.name == "terrain" || m.name == "sato_ground" || m.name == "step" || m.name.StartsWith("rock") || skin == 1; MeshUtility.SetMeshCompression(m, read ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Medium); if (!read) m.UploadMeshData(true); ctx.AddObjectToAsset("mesh", m); ctx.SetMainObject(m); ctx.AddObjectToAsset("info", info);
    }
}
