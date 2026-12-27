using UnityEngine;
/// <summary>石段1区間ぶんの段を、起動時に1つの網へまとめる(保存容量を増やさないため)</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter))]
public class Steps : MonoBehaviour
{
    public Mesh step; public float[] at; public void Set(Mesh m, float[] a) { step = m; at = a; }
    void OnEnable() { if (at != null && at.Length > 0) Make(); }
    void Start() => Make();
    void Make()
    {
        var f = GetComponent<MeshFilter>(); if (!step || at == null || f.sharedMesh) return; var c = new CombineInstance[at.Length / 5]; for (int i = 0; i < c.Length; i++) { bool fl = i % 2 == 1; c[i] = new CombineInstance { mesh = step, transform = Matrix4x4.TRS(new Vector3(at[i * 5], at[i * 5 + 1], at[i * 5 + 2] + (fl ? .5f : 0)), Quaternion.Euler(0, fl ? 180 : 0, 0), Vector3.one) }; }
        var m = new Mesh { name = "steps", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(c, true, true); f.sharedMesh = m;
    }
}
