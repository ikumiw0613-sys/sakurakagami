// 箱・錐台・屋根・柱・玉を足し合わせて、頂点の色だけで塗り分けた1枚のメッシュを作る。第三章の仮の建物と仮の人物に使う
using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
public class MeshForge
{
    readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
    readonly List<Color32> K = new List<Color32>();
    readonly List<Vector2> U = new List<Vector2>();
    readonly List<int> T = new List<int>();
    readonly List<BoneWeight> W = new List<BoneWeight>();
    readonly Stack<Matrix4x4> keep = new Stack<Matrix4x4>();
    Matrix4x4 at = Matrix4x4.identity;
    /// <summary>これから足す形が、ついていく骨の番号</summary>
    public int Bone { get; set; }
    public int Count => V.Count;

    /// <summary>このあとの形を、動かして置く。Pop で戻す</summary>
    public MeshForge Push(Vector3 p, float yaw = 0, float scale = 1) => Push(Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one * scale));
    public MeshForge Push(Vector3 p, Quaternion r) => Push(Matrix4x4.TRS(p, r, Vector3.one));
    MeshForge Push(Matrix4x4 m) { keep.Push(at); at *= m; return this; }
    public MeshForge Pop() { at = keep.Pop(); return this; }

    int Add(Vector3 p, Vector3 n, Color c, Vector2 u)
    {
        V.Add(at.MultiplyPoint3x4(p)); N.Add(at.MultiplyVector(n).normalized); c.a = 1; K.Add(c); U.Add(u);
        W.Add(new BoneWeight { boneIndex0 = Bone, weight0 = 1 });
        return V.Count - 1;
    }

    /// <summary>四方の壁の、外を向いた面を除く。カメラが壁の外へ出ても、中が見える</summary>
    public void Hollow(float from)
    {
        for (int i = T.Count - 3; i >= 0; i -= 3)
        {
            var c = (V[T[i]] + V[T[i + 1]] + V[T[i + 2]]) / 3; var n = N[T[i]];
            if (c.y > 0 && (Mathf.Abs(c.x) > from && n.x * Mathf.Sign(c.x) > .5f || Mathf.Abs(c.z) > from && n.z * Mathf.Sign(c.z) > .5f || Mathf.Abs(c.z) > from + .2f && Mathf.Abs(n.x) > .5f)) T.RemoveRange(i, 3);   // 最後は、襖の枠の細い横の面
        }
    }

    /// <summary>表が a→b→c→d と時計回りに見える四角</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k, Color? top = null)
    {
        var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
        float w = (d - a).magnitude, h = (b - a).magnitude; var t = top ?? k;
        int i = Add(a, n, k, new Vector2(0, 0)); Add(b, n, t, new Vector2(0, h)); Add(c, n, t, new Vector2(w, h)); Add(d, n, k, new Vector2(w, 0));
        T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color k) { var n = Vector3.Cross(b - a, c - a); int i = Add(a, n, k, Vector2.zero); Add(b, n, k, Vector2.up); Add(c, n, k, Vector2.right); T.AddRange(new[] { i, i + 1, i + 2 }); }

    /// <summary>底の中心 c から上へ h。底と上の大きさが違ってよい四角い台</summary>
    public MeshForge Frustum(Vector3 c, Vector2 low, Vector2 high, float h, Color k, Color? roof = null, bool under = false)
    {
        Vector3 P(float x, float z, bool up) { var s = up ? high : low; return c + new Vector3(x * s.x / 2, up ? h : 0, z * s.y / 2); }
        var q = new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) };
        for (int i = 0; i < 4; i++) { var (ax, az) = q[(i + 1) % 4]; var (bx, bz) = q[i]; Quad(P(ax, az, false), P(ax, az, true), P(bx, bz, true), P(bx, bz, false), k); }
        Quad(P(-1, -1, true), P(-1, 1, true), P(1, 1, true), P(1, -1, true), roof ?? k);
        if (under) Quad(P(-1, 1, false), P(-1, -1, false), P(1, -1, false), P(1, 1, false), k);
        return this;
    }
    /// <summary>中心 c の箱</summary>
    public MeshForge Box(Vector3 c, Vector3 size, Color k, Quaternion? r = null)
    {
        Push(c, r ?? Quaternion.identity); Frustum(new Vector3(0, -size.y / 2, 0), new Vector2(size.x, size.z), new Vector2(size.x, size.z), size.y, k, null, true); return Pop();
    }

    /// <summary>軒の四隅が反り上がった、寄棟の屋根。c は軒の高さの中心、ridge は棟の長さ</summary>
    public MeshForge Roof(Vector3 c, Vector2 eave, float h, float ridge, Color k, float flare = .12f, float thick = .22f)
    {
        const int S = 6, L = 4; float ex = eave.x / 2, ez = eave.y / 2, rx = Mathf.Min(ridge / 2, ex * .96f);
        Vector3 On(int side, float u, float t)   // side 0:+z 1:+x 2:-z 3:-x、u は -1..1、t は軒 0 から棟 1
        {
            float curve = Mathf.Lerp(t * t, t, .55f), lift = flare * h * Mathf.Pow(Mathf.Abs(u), 3) * (1 - t) * 2; bool wide = side % 2 == 0;
            float x = wide ? u * Mathf.Lerp(ex, rx, t) : Mathf.Lerp(ex, rx, t), z = wide ? ez * (1 - t) : u * ez * (1 - t);
            if (side == 2) { x = -x; z = -z; } else if (side == 3) { x = -x; z = -z; } else if (side == 1) z = -z;
            return c + new Vector3(x, curve * h + lift, z);
        }
        var dark = Color.Lerp(k, Color.black, .28f);
        for (int s = 0; s < 4; s++) for (int i = 0; i < S; i++)
        {
            float a = -1 + 2f * i / S, b = -1 + 2f * (i + 1) / S;
            for (int j = 0; j < L; j++)
            {
                float t = (float)j / L, n = (float)(j + 1) / L; Vector3 p = On(s, a, t), q = On(s, a, n), r = On(s, b, n), o = On(s, b, t); var tone = Color.Lerp(k, dark, (j % 2) * .35f);
                if (Vector3.Cross(q - p, r - p).y > 0) Quad(p, q, r, o, tone); else Quad(o, r, q, p, tone);
            }
            Vector3 e = On(s, a, 0), f = On(s, b, 0), down = Vector3.down * thick, mid = c;
            void Out(Vector3 w, Vector3 x, Vector3 y, Vector3 z) { if (Vector3.Dot(Vector3.Cross(x - w, y - w), (w + y) / 2 - mid) > 0) Quad(w, x, y, z, dark); else Quad(z, y, x, w, dark); }
            Out(e + down, e, f, f + down);
            Vector3 g = Vector3.Lerp(e, c, .35f) + down, l = Vector3.Lerp(f, c, .35f) + down; if (Vector3.Cross(g - e, l - e).y < 0) Quad(e + down, g, l, f + down, dark); else Quad(f + down, l, g, e + down, dark);
        }
        if (rx > .2f) Box(c + Vector3.up * (h + .08f), new Vector3(rx * 2 + .3f, .3f, .34f), dark);
        return this;
    }

    /// <summary>a から b への柱。両端の太さが違ってよい</summary>
    public MeshForge Pole(Vector3 a, Vector3 b, float ra, float rb, Color k, int n = 8, Color? tip = null)
    {
        var d = b - a; var q = Quaternion.FromToRotation(Vector3.up, d.normalized); var end = tip ?? k;
        Vector3 R(int i) { float t = i * Mathf.PI * 2 / n; return q * new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); }
        int s = V.Count; for (int i = 0; i <= n; i++) { var r = R(i % n); Add(a + r * ra, r, k, new Vector2((float)i / n, 0)); Add(b + r * rb, r, end, new Vector2((float)i / n, d.magnitude)); }
        for (int i = 0; i < n; i++) { int o = s + i * 2; T.AddRange(new[] { o, o + 1, o + 3, o, o + 3, o + 2 }); }
        foreach (var (c, r, up, kk) in new[] { (a, ra, false, k), (b, rb, true, end) })
        {
            if (r < .001f) continue; var nn = up ? d.normalized : -d.normalized; int m = Add(c, nn, kk, Vector2.zero); for (int i = 0; i < n; i++) Add(c + R(i) * r, nn, kk, Vector2.zero);
            for (int i = 0; i < n; i++) { int x = m + 1 + i, y = m + 1 + (i + 1) % n; T.AddRange(up ? new[] { m, y, x } : new[] { m, x, y }); }
        }
        return this;
    }

    /// <summary>つぶしたり伸ばしたりできる玉</summary>
    public MeshForge Ball(Vector3 c, Vector3 r, Color k, int n = 10, Quaternion? turn = null)
    {
        int m = Mathf.Max(4, n / 2 + 1), s = V.Count; var q = turn ?? Quaternion.identity;
        for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++)
        {
            float a = Mathf.PI * j / m, b = Mathf.PI * 2 * i / n; var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
            Add(c + q * Vector3.Scale(d, r), q * new Vector3(d.x / r.x, d.y / r.y, d.z / r.z), k, new Vector2((float)i / n, (float)j / m));
        }
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int o = s + j * (n + 1) + i, p = o + n + 1; T.AddRange(new[] { o, o + 1, p + 1, o, p + 1, p }); }
        return this;
    }

    /// <summary>メッシュのアセットの中身を入れ替える。CopySerialized では頂点が古いまま残るので、ひとつずつ入れ直す</summary>
    public static void Refill(Mesh from, Mesh to)
    {
        to.Clear();
        to.name = from.name;
        to.indexFormat = from.indexFormat;
        to.SetVertices(from.vertices);
        to.SetNormals(from.normals);
        to.SetTangents(from.tangents);
        if (from.HasVertexAttribute(VertexAttribute.Color)) { if (from.GetVertexAttributeFormat(VertexAttribute.Color) == VertexAttributeFormat.UNorm8) to.SetColors(from.colors32); else to.SetColors(from.colors); }
        for (int c = 0; c < 8; c++)
            switch (from.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + c))
            {
                case 1: case 2: { var u = new List<Vector2>(); from.GetUVs(c, u); to.SetUVs(c, u); break; }
                case 3: { var u = new List<Vector3>(); from.GetUVs(c, u); to.SetUVs(c, u); break; }
                case 4: { var u = new List<Vector4>(); from.GetUVs(c, u); to.SetUVs(c, u); break; }
            }
        to.subMeshCount = from.subMeshCount;
        for (int s = 0; s < from.subMeshCount; s++) to.SetIndices(from.GetIndices(s), from.GetTopology(s), s);
        if (from.HasVertexAttribute(VertexAttribute.BlendWeight)) to.boneWeights = from.boneWeights;
        to.bindposes = from.bindposes;
        to.bounds = from.bounds;
    }

    public Mesh Make(bool skinned = false)
    {
        var m = new Mesh { indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(V); m.SetNormals(N); m.SetColors(K); m.SetUVs(0, U); m.SetTriangles(T, 0); if (skinned) m.boneWeights = W.ToArray(); m.RecalculateBounds(); return m;
    }
}
