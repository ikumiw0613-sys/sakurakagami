using System.Collections.Generic;
using UnityEngine;

/// <summary>割れた面のかけら1つ。飛び散って、水に落ちると消える</summary>
public class MaskShard : MonoBehaviour
{
    Vector3 velocity, spin;
    float age;

    /// <summary>いま見えている面を、かけらに分けて飛ばす</summary>
    public static void Shatter(SkinnedMeshRenderer skin, Material mask, Vector3 forward, int count = 11)
    {
        int sub = System.Array.IndexOf(skin.sharedMaterials, mask);
        if (sub < 0) return;
        var whole = new Mesh();
        skin.BakeMesh(whole, true);
        var tris = whole.GetTriangles(sub);
        var V = whole.vertices;
        var N = whole.normals;
        var U = whole.uv;
        var K = whole.colors;
        Destroy(whole);
        var seeds = new Vector3[count];
        for (int i = 0; i < count; i++) seeds[i] = V[tris[Random.Range(0, tris.Length)]];
        var parts = new List<int>[count];
        for (int i = 0; i < count; i++) parts[i] = new List<int>();
        for (int t = 0; t < tris.Length; t += 3)
        {
            var c = (V[tris[t]] + V[tris[t + 1]] + V[tris[t + 2]]) / 3;
            int best = 0;
            for (int i = 1; i < count; i++) if ((seeds[i] - c).sqrMagnitude < (seeds[best] - c).sqrMagnitude) best = i;
            parts[best].Add(tris[t]); parts[best].Add(tris[t + 1]); parts[best].Add(tris[t + 2]);
        }
        var toWorld = skin.transform.localToWorldMatrix;
        foreach (var p in parts)
        {
            if (p.Count == 0) continue;
            var index = new Dictionary<int, int>();
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            var u = new List<Vector2>();
            var k = new List<Color>();
            var tri = new List<int>();
            var middle = Vector3.zero;
            foreach (int i in p) middle += toWorld.MultiplyPoint3x4(V[i]);
            middle /= p.Count;
            foreach (int i in p)
            {
                if (!index.TryGetValue(i, out int j))
                {
                    index[i] = j = v.Count;
                    v.Add(toWorld.MultiplyPoint3x4(V[i]) - middle);
                    n.Add(toWorld.MultiplyVector(N[i]));
                    u.Add(U[i]);
                    k.Add(K.Length > 0 ? K[i] : Color.white);
                }
                tri.Add(j);
            }
            var m = new Mesh { name = "面のかけら" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, u);
            m.SetColors(k);
            m.SetTriangles(tri, 0);
            var g = new GameObject("面のかけら");
            g.transform.position = middle;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = mask;
            var s = g.AddComponent<MaskShard>();
            var head = toWorld.MultiplyPoint3x4(seeds[0]);
            s.velocity = (middle - head).normalized * Random.Range(1, 3f) + forward * Random.Range(2, 5.5f) + Vector3.up * Random.Range(1.5f, 4.5f) + Random.insideUnitSphere * 1.5f;
            s.spin = Random.insideUnitSphere * 540;
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f) * CombatTime.World;
        age += dt;
        velocity += Vector3.down * 9 * dt;
        transform.position += velocity * dt;
        transform.Rotate(spin * dt, Space.World);
        if (transform.position.y > -.3f && age < 6) return;
        var at = transform.position;
        SakuraWorld.Ripple(new Vector3(at.x, 0, at.z), .8f);
        Destroy(gameObject);
    }

    void OnDestroy() => Destroy(GetComponent<MeshFilter>().sharedMesh);
}
