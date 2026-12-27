using UnityEngine;
/// <summary>石段1区間ぶんの段を、起動時に1つの網へまとめる(保存容量を増やさないため)</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter))]
public class Steps : MonoBehaviour
{
    public Mesh step, far; public float[] at; Mesh near, rough; MeshRenderer body; public void Set(Mesh m, Mesh f, float[] a) { step = m; far = f; at = a; }
    void OnEnable() { if (at != null && at.Length > 0) Make(); }
    void Start() => Make();
    void Make()
    {
        var f = GetComponent<MeshFilter>(); if (!step || at == null || f.sharedMesh) return; f.sharedMesh = near = Join(step); if (Application.isPlaying && far) { rough = Join(far); body = GetComponent<MeshRenderer>(); }
    }
    // 離れたら、角の丸みを省いた段にする
    void Update()
    {
        if (!rough) return; var c = Camera.main; if (!c) return; var f = GetComponent<MeshFilter>(); bool away = f.sharedMesh == rough; float d = Mathf.Sqrt(body.bounds.SqrDistance(c.transform.position)); if (d > (away ? 13 : 15) != away) f.sharedMesh = away ? near : rough;
    }
    Mesh Join(Mesh part)
    {
        var c = new CombineInstance[at.Length / 5]; for (int i = 0; i < c.Length; i++) { bool fl = i % 2 == 1; c[i] = new CombineInstance { mesh = part, transform = Matrix4x4.TRS(new Vector3(at[i * 5], at[i * 5 + 1], at[i * 5 + 2] + (fl ? .5f : 0)), Quaternion.Euler(0, fl ? 180 : 0, 0), Vector3.one) }; }
        var m = new Mesh { name = "steps", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(c, true, true); return m;
    }
}
