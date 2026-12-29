using UnityEngine;

/// <summary>Animator の状態と、その状態に入ってからの時間を持つ</summary>
public class PlayerAnimation : MonoBehaviour
{
    public const string Locomotion = "Move", Jump = "Jump", Land = "Land", Wave = "Wave";
    /// <summary>暮らしの姿勢: 正座、仰向けに寝る、手をのばす。次に Play するまで続く</summary>
    public const string Sit = "Sit", Lie = "Lie", Reach = "Reach";
    /// <summary>正座したとき、顔が下がる高さ (m)</summary>
    public const float SitDrop = .57f;
    /// <summary>歩き・走りの動きが足の滑らない速さ (m/s)。元の動きは脚の長さ .943 m のもの</summary>
    public const float WalkClip = .97f, RunClip = 3.93f;
    /// <summary>元の動きの体に対する、つぐみの脚の長さ。同じ速さなら、そのぶん細かく足を運ぶ</summary>
    public const float Leg = .806f;
    static readonly int Move = Animator.StringToHash("Move"), Rate = Animator.StringToHash("Rate");
    /// <summary>踏み込みの大きさ(0=その場 1=いっぱい)。足の運びを、進む距離に合わせる</summary>
    public static readonly int Lunge = Animator.StringToHash("Lunge");

    public Animator animator;
    public string State { get; private set; } = Locomotion;
    public bool Posed => State == Sit || State == Lie || State == Reach;
    public float StateTime { get; private set; }
    /// <summary>刀を抜いているか。立つ・歩く・跳ぶの動きが、刀を持ったものに替わる</summary>
    public bool Armed { get; set; }

    public void Tick(float dt)
    {
        StateTime += dt;
        float speed = CombatTime.Player;   // 斬った瞬間に止める(ヒットストップ)
        if (animator.speed != speed) animator.speed = speed;
    }

    public void Play(string state, float fade, float from = 0)
    {
        State = state;
        StateTime = 0;
        animator.CrossFadeInFixedTime(Armed && (state == Locomotion || state == Jump || state == Land) ? "Armed" + state : state, fade, 0, from);
    }

    public void SetSpeed(float speed)
    {
        speed /= Leg;
        animator.SetFloat(Move, speed <= WalkClip ? speed : Mathf.Lerp(WalkClip, RunClip, Mathf.InverseLerp(WalkClip, RunClip, speed)));
        animator.SetFloat(Rate, speed <= RunClip ? 1 : Mathf.Lerp(1, speed / RunClip, .8f));
    }
}
