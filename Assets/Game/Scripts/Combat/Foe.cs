using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>戦う相手の共通の土台。ロックオン、鏡影、奥義、画面表示は、相手が誰でもここだけを見る</summary>
public abstract class Foe : MonoBehaviour, IDamageable, IDeflectable
{
    static readonly List<Foe> all = new List<Foe>();
    public static IReadOnlyList<Foe> All => all;

    /// <summary>戦いの最中か</summary>
    public abstract bool Fighting { get; }
    /// <summary>いま狙えて、攻撃が効くか</summary>
    public abstract bool Lockable { get; }
    /// <summary>霊障が崩れているか</summary>
    public abstract bool Broken { get; }
    /// <summary>防げない攻撃の予兆が出ているか(赤い印)</summary>
    public virtual bool Danger => false;
    /// <summary>いまの行動の名前(記録用)</summary>
    public abstract string Doing { get; }
    public abstract float ActTime { get; }
    public abstract Vector3 LockPoint { get; }
    /// <summary>体の表面でいちばん近いところ(高さは無視)</summary>
    public abstract Vector3 Closest(Vector3 from);
    /// <summary>打ち返した狐火が与える傷と、削る霊障</summary>
    public virtual float FireDamage => 22;
    public virtual float FirePosture => 7;

    public abstract bool TakeDamage(in Damage d);
    public abstract void Deflected(bool perfect, Vector3 from);

    protected virtual void OnEnable() => all.Add(this);
    protected virtual void OnDisable() => all.Remove(this);

    public static bool AnyFighting
    {
        get { foreach (var f in all) if (f.Fighting) return true; return false; }
    }

    /// <summary>from から range m 以内で、条件に合ういちばん近い相手</summary>
    public static Foe Nearest(Vector3 from, float range, Predicate<Foe> want)
    {
        Foe best = null;
        foreach (var f in all)
        {
            float d = f.Distance(from);
            if (d >= range || !want(f)) continue;
            best = f;
            range = d;
        }
        return best;
    }

    public float Distance(Vector3 from)
    {
        var d = Closest(from) - from;
        d.y = 0;
        return d.magnitude;
    }
}
