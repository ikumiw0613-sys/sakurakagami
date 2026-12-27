using UnityEngine;

/// <summary>1回の攻撃が相手に渡す内容</summary>
public struct Damage
{
    public float amount;
    public Vector3 point, direction;
    public GameObject source;
}

/// <summary>攻撃を受けられるもの。敵、つぐみ、壊せる物に付ける</summary>
public interface IDamageable
{
    /// <summary>当たって効いたら true。無敵や受け流しで効かなければ false</summary>
    bool TakeDamage(in Damage damage);
}
