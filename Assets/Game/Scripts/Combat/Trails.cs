using System.Collections.Generic;
using UnityEngine;

/// <summary>剣閃: 刃の通ったあとに残る三日月の光。つぐみのものと、鏡影のもの(水の色)を描く</summary>
[DefaultExecutionOrder(150)]
public class Trails : MonoBehaviour
{
    public Material material;
    public PlayerCamera view;
    [ColorUsage(false, true)] public Color normal = new Color(1.0f, .75f, 1.1f), strong = new Color(1.6f, .55f, .9f), mirror = new Color(.35f, .85f, 1.5f);

    const float Life = .22f, Radius = 1.75f, Inner = .42f, Height = 1.12f;
    const float Openness = .5f;
    const int Fine = 44;   // 1つの弧をいくつに割るか

    // 1振り分の弧。面と角度は、モーション(MotionForge.Keys.cs の plane と angle)と同じ決め方
    class Arc { public Transform owner; public Quaternion facing; public Vector3 center, side; public float from, to, length, age, power, size; }

    class Group
    {
        public readonly List<Arc> arcs = new List<Arc>();
        public Mesh mesh;
        public MaterialPropertyBlock look;
    }

    static Trails I;
    Group own, image;
    readonly List<Vector3> V = new List<Vector3>();
    readonly List<Vector2> U = new List<Vector2>();
    readonly List<Color> C = new List<Color>();
    readonly List<int> T = new List<int>();

    void Awake()
    {
        I = this;
        own = Make();
        image = Make();
    }
    static Group Make()
    {
        var g = new Group { mesh = new Mesh { name = "trail" }, look = new MaterialPropertyBlock() };
        g.mesh.MarkDynamic();
        return g;
    }

    void OnDestroy()
    {
        if (I == this) I = null;
        Destroy(own.mesh);
        Destroy(image.mesh);
    }

    /// <summary>体について動く剣閃。plane は刃の通る面(0=真下 90=右から左 -90=左から右 180=上)、from から to(度、0=正面)へ seconds 秒で振る</summary>
    public static void Cut(Transform owner, bool mirrored, float power, float plane, float from, float to, float seconds)
    {
        if (I) I.Add(mirrored ? I.image : I.own, new Arc { owner = owner, facing = owner.rotation, center = owner.position, from = from, to = to, length = seconds, power = power, size = 1 }, plane);
    }

    /// <summary>その場に残る大きな剣閃</summary>
    public static void Slash(Vector3 at, Quaternion facing, float size, float power, float plane, float from, float to, float seconds)
    {
        if (I) I.Add(I.image, new Arc { facing = facing, center = at, from = from, to = to, length = seconds, power = power, size = size }, plane);
    }

    void Add(Group g, Arc a, float plane)
    {
        a.side = a.facing * (Quaternion.Euler(0, 0, -plane) * Vector3.down);
        Open(a);
        if (a.owner) Follow(a);
        g.arcs.Add(a);
    }

    static void Follow(Arc a) => a.center = a.owner.position + Vector3.up * Height + a.facing * Vector3.forward * .3f;

    // 面を真横から見ると線になってしまうので、カメラへ開いて見えるところまで、正面側を上げ下げする
    void Open(Arc a)
    {
        if (!view || !view.cam) return;
        var eye = (view.cam.transform.position - a.center - (a.owner ? Vector3.up * Height : Vector3.zero)).normalized;
        for (int i = 0; i <= 18; i++)
            foreach (int sign in new[] { 1, -1 })
            {
                var q = Quaternion.AngleAxis(i * 3 * sign, a.side) * a.facing;
                if (Mathf.Abs(Vector3.Dot(Vector3.Cross(q * Vector3.forward, a.side), eye)) < Openness) continue;
                a.facing = q;
                return;
            }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime * CombatTime.Player;
        Draw(own, dt, normal, strong);
        Draw(image, dt, mirror, mirror * 1.3f);
    }

    void Draw(Group g, float dt, Color weak, Color heavy)
    {
        foreach (var a in g.arcs)
        {
            a.age += dt;
            if (a.owner && a.age <= a.length + .05f) Follow(a);   // 振っている間は体について動く
        }
        g.arcs.RemoveAll(a => a.age > a.length + Life);
        if (g.arcs.Count == 0) return;
        V.Clear(); U.Clear(); C.Clear(); T.Clear();
        float strongest = 0;
        foreach (var a in g.arcs)
        {
            Shape(a);
            strongest = Mathf.Max(strongest, a.power);
        }
        g.mesh.Clear();
        g.mesh.SetVertices(V);
        g.mesh.SetUVs(0, U);
        g.mesh.SetColors(C);
        g.mesh.SetTriangles(T, 0);
        g.look.SetColor("_Color", Color.Lerp(weak, heavy, strongest - 1) * (.6f + strongest * .5f));
        Graphics.DrawMesh(g.mesh, Matrix4x4.identity, material, 0, null, 0, g.look, false, false);
    }

    // 刃が通り終えたところまでを三日月の形にし、古いところから消す
    void Shape(Arc a)
    {
        float head = Mathf.Clamp01(a.age / a.length), outer = Radius * (.85f + a.power * .3f) * a.size;
        var forward = a.facing * Vector3.forward;
        int start = V.Count;
        for (int i = 0; i <= Fine; i++)
        {
            float s = head * i / Fine, k = Mathf.Clamp01((a.age - s * a.length) / Life), angle = Mathf.Lerp(a.from, a.to, s) * Mathf.Deg2Rad;
            var d = forward * Mathf.Cos(angle) + a.side * Mathf.Sin(angle);
            float thick = (1 - Inner) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(s * .94f + .03f) * Mathf.PI))) * (1 - k * k * .75f) / Mathf.Sqrt(a.size);
            V.Add(a.center + d * (outer * (1 - thick)));
            V.Add(a.center + d * outer);
            U.Add(new Vector2(k, 0));
            U.Add(new Vector2(k, 1));
            var c = new Color(1, 1, 1, Mathf.Sqrt(1 - k) * Mathf.Min(1, .55f + a.power * .4f));
            C.Add(c);
            C.Add(c);
            if (i == 0) continue;
            int n = start + i * 2;
            T.Add(n - 2); T.Add(n - 1); T.Add(n);
            T.Add(n - 1); T.Add(n + 1); T.Add(n);
        }
    }
}
