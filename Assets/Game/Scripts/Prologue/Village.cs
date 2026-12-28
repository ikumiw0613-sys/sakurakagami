using System;
using UnityEngine;

/// <summary>
/// 灯野の里(1855年の春)。地形の下に、時代で変わる建物・草木をまとめて持つ。社とは離れた場所にあり、使うときだけ表に出す。
/// 別の時代に使い回すときは、era を差し替えれば、地形と道と川はそのまま残る。
/// </summary>
public class Village : MonoBehaviour
{
    [Serializable] public class Spot { public string name; public Vector3 at; }
    /// <summary>道。折れ線(里の座標の x と z)と、中央からの幅</summary>
    [Serializable] public class Path { public string name; public float half; public Vector2[] p; }

    public SakuraWorld world;
    [Header("この時代の建物と草木")] public GameObject era;
    public Material sky;
    public SakuraWorld.Mood day;
    [Tooltip("太陽の方向")] public Vector3 sun = new Vector3(.5f, .78f, -.38f);
    public float sunPower = 1.7f;
    [Header("里にいるあいだ消す、社の花びら")] public Renderer[] hide;
    public Spot[] spots;
    public Path[] paths;

    Material wasSky;
    Quaternion wasSun;
    float wasPower;

    public bool Shown { get; private set; }

    /// <summary>名前の付いた場所(ワールド座標)。村の寸法は Tools/blender/village_plan.py が決める</summary>
    public Vector3 this[string name]
    {
        get
        {
            foreach (var s in spots) if (s.name == name) return s.at;
            throw new ArgumentException("里にない場所: " + name);
        }
    }

    public Vector3 World(Vector3 local) => transform.position + local;

    static float Near(Path path, Vector2 q, out float at)
    {
        float best = 1e9f, run = 0;
        at = 0;
        for (int i = 0; i + 1 < path.p.Length; i++)
        {
            Vector2 a = path.p[i], d = path.p[i + 1] - a;
            float l = d.magnitude, t = l > 0 ? Mathf.Clamp01(Vector2.Dot(q - a, d) / (l * l)) : 0, r = (q - a - d * t).magnitude;
            if (r < best) { best = r; at = run + t * l; }
            run += l;
        }
        return best;
    }

    /// <summary>二人が並べない、狭い道か</summary>
    public bool Narrow(Vector3 p)
    {
        var q = new Vector2(p.x - transform.position.x, p.z - transform.position.z);
        bool narrow = false;
        foreach (var path in paths)
        {
            float d = Near(path, q, out _);
            if (path.half >= 1.4f && d < path.half) return false;
            narrow |= path.half < 1.4f && d < path.half + .4f;
        }
        return narrow;
    }

    /// <summary>道のうち、p から step だけ先へ進んだ所。off は p から道までの距離</summary>
    public Vector3 Along(string name, Vector3 p, float step, out float off)
    {
        var path = Array.Find(paths, x => x.name == name);
        off = Near(path, new Vector2(p.x - transform.position.x, p.z - transform.position.z), out float at);
        at += step;
        for (int i = 0; i + 1 < path.p.Length; i++)
        {
            float l = (path.p[i + 1] - path.p[i]).magnitude;
            if (at <= l || i + 2 == path.p.Length) { var q = Vector2.Lerp(path.p[i], path.p[i + 1], l > 0 ? at / l : 1); return new Vector3(transform.position.x + q.x, p.y, transform.position.z + q.y); }
            at -= l;
        }
        return p;
    }

    /// <summary>川の流れの中央までの距離</summary>
    public float River(Vector3 p) => Mathf.Abs(p.z - transform.position.z + 2.5f * Mathf.Sin((p.x - transform.position.x) / 13));

    public void Show(bool on)
    {
        if (on == Shown) return;
        Shown = on;
        gameObject.SetActive(on);
        var light = world.moon;
        if (on)
        {
            wasSky = RenderSettings.skybox;
            wasSun = light.transform.rotation;
            wasPower = light.intensity;
        }
        world.Place = on ? day : null;
        RenderSettings.skybox = on ? sky : wasSky;
        light.transform.rotation = on ? Quaternion.LookRotation(-sun) : wasSun;
        light.intensity = on ? sunPower : wasPower;
        foreach (var r in hide) r.enabled = !on;
    }

    void OnDestroy()
    {
        if (Shown) RenderSettings.skybox = wasSky;
    }
}
