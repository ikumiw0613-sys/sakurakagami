using UnityEngine;

/// <summary>1回の攻撃が相手に渡す内容</summary>
public struct Damage
{
    public float amount;
    /// <summary>霊障(体勢)を削る量</summary>
    public float posture;
    /// <summary>防御も弾きも効かない(赤い印の攻撃)。瞬歩でかわす</summary>
    public bool unblockable;
    /// <summary>不意打ち。来る方を向いていないと防げない</summary>
    public bool sneak;
    /// <summary>鏡影の斬撃か(source はつぐみのままなので、討伐の記録ではこれで見分ける)</summary>
    public bool echo;
    public Vector3 point, direction;
    public GameObject source;
}

/// <summary>攻撃を受けられるもの。敵、つぐみ、壊せる物に付ける</summary>
public interface IDamageable
{
    /// <summary>当たって効いたら true。無敵や受け流しで効かなければ false</summary>
    bool TakeDamage(in Damage damage);
}

/// <summary>攻撃を受けた側がどうしのいだか</summary>
public enum HitResult { None, Hit, Guarded, Parried, Perfect, Dodged }

/// <summary>弾かれたことを知らせてもらう攻撃側</summary>
public interface IDeflectable
{
    void Deflected(bool perfect, Vector3 from);
}
