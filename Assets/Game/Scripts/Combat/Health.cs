using System;
using UnityEngine;

/// <summary>体力。のけぞりや倒れる演出、体力の表示は Damaged と Died を聞いて行う</summary>
public class Health : MonoBehaviour, IDamageable
{
    public float max = 100;
    /// <summary>回避などの間だけ攻撃を受け付けない</summary>
    public bool invulnerable;
    /// <summary>体力がこれより減らない(物語の途中で、倒れさせないため)</summary>
    [HideInInspector] public float floor;
    public float Current { get; private set; }
    public bool Dead => Current <= 0;
    public event Action<Damage> Damaged;
    public event Action<Damage> Died;

    void Awake() => Current = max;

    public bool TakeDamage(in Damage damage)
    {
        if (Dead || invulnerable || damage.amount <= 0) return false;
        Current = Mathf.Max(Mathf.Min(floor, Current), Current - damage.amount);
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

    /// <summary>最大体力を更新する。増えた分を現在体力へも足すか選べる</summary>
    public void SetMax(float value, bool healDelta = true)
    {
        float next = Mathf.Max(1, value);
        float delta = next - max;
        max = next;
        if (!Dead && healDelta && delta > 0) Current += delta;
        Current = Mathf.Min(Current, max);
    }
}
