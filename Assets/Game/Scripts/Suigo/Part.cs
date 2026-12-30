using System;
using UnityEngine;

/// <summary>斬れる所。竿の布、竹の先、綱、大蛇の尾や石に付ける。当たったら知らせるだけで、何が起きるかは付けた側が決める</summary>
public class Part : MonoBehaviour, IDamageable
{
    /// <summary>斬られたとき。効いたら true を返す</summary>
    public Func<Damage, bool> Cut { get; set; }
    /// <summary>いま斬れるか</summary>
    public bool Live { get; set; } = true;
    public int Hits { get; private set; }

    public bool TakeDamage(in Damage d)
    {
        if (!Live || Cut == null || !Cut(d)) return false;
        Hits++;
        return true;
    }

    public void Clear() => Hits = 0;

    public static Part On(Transform t, float radius, Func<Damage, bool> cut)
    {
        var g = new GameObject("当たり") { layer = global::Cut.FoeLayer };
        g.transform.SetParent(t, false);
        var c = g.AddComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = radius;
        var p = g.AddComponent<Part>();
        p.Cut = cut;
        return p;
    }
}
