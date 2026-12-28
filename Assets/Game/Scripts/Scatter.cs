using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
/// <summary>杉・低木・草を、区画ごとにまとめて描く(遠い区画と視界の外は描かない)</summary>
[ExecuteAlways]
public class Scatter : MonoBehaviour
{
    [System.Serializable] public class Set { public Mesh mesh; public Material[] mats; public Matrix4x4[] m; public float maxDist = 400, cell = 24; public bool shadow; public int layer; }
    public Set[] sets; public float distScale = 1, coarse = 1, shadowDist = 36; class Cell { public Set s; public Matrix4x4[] m; public Bounds b; } List<Cell> cells;
    readonly Plane[] planes = new Plane[6];
    void OnEnable() => cells = null;
    void Build()
    {
        cells = new List<Cell>(); if (sets == null) return;
        foreach (var s in sets)
        {
            var g = new Dictionary<Vector2Int, List<Matrix4x4>>(); foreach (var m in s.m) { var k = new Vector2Int(Mathf.FloorToInt(m.m03 / s.cell), Mathf.FloorToInt(m.m23 / s.cell)); if (!g.TryGetValue(k, out var l)) g[k] = l = new List<Matrix4x4>(); l.Add(m); }
            foreach (var l in g.Values) { var b = new Bounds(); for (int i = 0; i < l.Count; i++) { var c = l[i].MultiplyPoint(s.mesh.bounds.center); var q = new Bounds(c, Vector3.one * s.mesh.bounds.size.magnitude * l[i].lossyScale.x); if (i == 0) b = q; else b.Encapsulate(q); } for (int i = 0; i < l.Count; i += 500) cells.Add(new Cell { s = s, m = l.GetRange(i, Mathf.Min(500, l.Count - i)).ToArray(), b = b }); }
        }
    }
    void Update() { if (Application.isPlaying) Draw(Camera.main); }
    public void Draw(Camera cam)
    {
        if (cells == null) Build(); if (!cam) return; var p = cam.transform.position;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        float sDist = shadowDist * Mathf.Min(1f, distScale);
        foreach (var c in cells)
        {
            float dist = Mathf.Sqrt(c.b.SqrDistance(p));
            if (dist > c.s.maxDist * distScale) continue;
            bool cast = c.s.shadow && dist < sDist;
            // 影を落とさない草・花・遠景は、カメラ視錐台の外なら描画送信ごと省く
            if (!cast && !GeometryUtility.TestPlanesAABB(planes, c.b)) continue;
            short lod = (short)Mathf.Min(c.s.mesh.lodCount - 1, dist * coarse / 38);
            for (int i = 0; i < c.s.mats.Length; i++)
            {
                var r = new RenderParams(c.s.mats[i]) { forceMeshLod = lod, worldBounds = c.b, layer = c.s.layer, receiveShadows = true, shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(r, c.s.mesh, i, c.m);
            }
        }
    }
}
