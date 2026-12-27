using System.Collections.Generic;
using UnityEngine;

/// <summary>刀。手と鞘のあいだを移し、斬っているあいだは刃の通ったあとに光の帯(剣閃)を残す</summary>
[DefaultExecutionOrder(150)]
public class Sword : MonoBehaviour
{
    public Transform blade, hand, saya;
    public Material trail;
    [ColorUsage(false, true)] public Color normal = new Color(1.0f, .75f, 1.1f), strong = new Color(1.6f, .55f, .9f);

    const float Life = .22f, Radius = 1.75f, Inner = .42f;
    const float Openness = .5f;
    const int Fine = 44;   // 1つの弧をいくつに割るか

    // 1振り分の弧。面と角度は、モーション(MotionForge.Keys.cs の plane と angle)と同じ決め方
    class Arc { public Quaternion facing; public Vector3 center, side; public float from, to, length, age, power; }
    readonly List<Arc> arcs = new List<Arc>();
    readonly List<Vector3> V = new List<Vector3>();
    readonly List<Vector2> U = new List<Vector2>();
    readonly List<Color> C = new List<Color>();
    readonly List<int> T = new List<int>();
    Mesh mesh;
    MaterialPropertyBlock look;

    public bool InHand => blade.parent == hand;
    public Vector3 Middle => blade.TransformPoint(0, 0, .42f);
    public Vector3 TipPoint => blade.TransformPoint(0, 0, .85f);

    void Awake()
    {
        mesh = new Mesh { name = "trail" };
        mesh.MarkDynamic();
        look = new MaterialPropertyBlock();
    }

    public void ToHand() => blade.SetParent(hand, false);
    public void ToSaya() => blade.SetParent(saya, false);

    /// <summary>剣閃を1つ出す。plane は刃の通る面(0=真下 90=右から左 -90=左から右 180=上)、from から to(度、0=正面)へ seconds 秒で振る</summary>
    public void Cut(float power, float plane, float from, float to, float seconds)
    {
        var a = new Arc { facing = transform.rotation, from = from, to = to, length = seconds, power = power };
        a.side = a.facing * (Quaternion.Euler(0, 0, -plane) * Vector3.down);
        Open(a);
        arcs.Add(a);
    }

    // 面を真横から見ると線になってしまうので、カメラへ開いて見えるところまで、正面側を上げ下げする
    void Open(Arc a)
    {
        var view = GetComponent<PlayerCamera>();
        if (!view || !view.cam) return;
        var eye = (view.cam.transform.position - transform.position - Vector3.up * 1.12f).normalized;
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
        foreach (var a in arcs)
        {
            a.age += dt;
            if (a.age <= a.length + .05f) a.center = transform.position + Vector3.up * 1.12f + a.facing * Vector3.forward * .3f;   // 振っている間は体について動く
        }
        arcs.RemoveAll(a => a.age > a.length + Life);
        if (arcs.Count == 0) return;
        V.Clear(); U.Clear(); C.Clear(); T.Clear();
        foreach (var a in arcs) Add(a);
        if (T.Count == 0) return;
        mesh.Clear();
        mesh.SetVertices(V);
        mesh.SetUVs(0, U);
        mesh.SetColors(C);
        mesh.SetTriangles(T, 0);
        float strongest = 0;
        foreach (var a in arcs) strongest = Mathf.Max(strongest, a.power);
        look.SetColor("_Color", Color.Lerp(normal, strong, strongest - 1) * (.6f + strongest * .5f));
        Graphics.DrawMesh(mesh, Matrix4x4.identity, trail, 0, null, 0, look, false, false);
    }

    // 刃が通り終えたところまでを三日月の形にし、古いところから消す
    void Add(Arc a)
    {
        float head = Mathf.Clamp01(a.age / a.length), outer = Radius * (.85f + a.power * .3f);
        var forward = a.facing * Vector3.forward;
        int start = V.Count;
        for (int i = 0; i <= Fine; i++)
        {
            float s = head * i / Fine, k = Mathf.Clamp01((a.age - s * a.length) / Life), angle = Mathf.Lerp(a.from, a.to, s) * Mathf.Deg2Rad;
            var d = forward * Mathf.Cos(angle) + a.side * Mathf.Sin(angle);
            float thick = (1 - Inner) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(s * .94f + .03f) * Mathf.PI))) * (1 - k * k * .75f);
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

    void OnDestroy() { if (mesh) Destroy(mesh); }
}
