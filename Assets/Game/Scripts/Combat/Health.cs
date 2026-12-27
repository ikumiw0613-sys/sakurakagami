using System;
using UnityEngine;

/// <summary>体力。のけぞりや倒れる演出、体力の表示は Damaged と Died を聞いて行う</summary>
public class Health : MonoBehaviour, IDamageable
{
    public float max = 100;
    /// <summary>回避などの間だけ攻撃を受け付けない</summary>
    public bool invulnerable;
    public float Current { get; private set; }
    public bool Dead => Current <= 0;
    public event Action<Damage> Damaged;
    public event Action<Damage> Died;

    void Awake() => Current = max;

    public bool TakeDamage(in Damage damage)
    {
        if (Dead || invulnerable || damage.amount <= 0) return false;
        Current = Mathf.Max(0, Current - damage.amount);
        Damaged?.Invoke(damage);
        if (Dead) Died?.Invoke(damage);
        return true;
    }

    /// <summary>倒れたあとでも、満タンから始め直す</summary>
    public void Restore() => Current = max;

    public void Heal(float amount)
    {
        if (!Dead && amount > 0) Current = Mathf.Min(max, Current + amount);
    }
}
