using UnityEngine;

/// <summary>Animator の状態と、その状態に入ってからの時間を持つ</summary>
public class PlayerAnimation : MonoBehaviour
{
    public const string Locomotion = "Move", Jump = "Jump", Land = "Land", Wave = "Wave";
    /// <summary>暮らしの姿勢: 正座、仰向けに寝る、手をのばす。次に Play するまで続く</summary>
    public const string Sit = "Sit", Lie = "Lie", Reach = "Reach";
    /// <summary>正座したとき、顔が下がる高さ (m)</summary>
    public const float SitDrop = .70f;
    /// <summary>歩き・走りの動きが足の滑らない速さ (m/s)</summary>
    public const float WalkClip = .97f, RunClip = 3.93f;
    static readonly int Move = Animator.StringToHash("Move"), Rate = Animator.StringToHash("Rate");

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
        animator.SetFloat(Move, speed <= WalkClip ? speed : Mathf.Lerp(WalkClip, RunClip, Mathf.InverseLerp(WalkClip, RunClip, speed)));
        animator.SetFloat(Rate, speed <= RunClip ? 1 : Mathf.Lerp(1, speed / RunClip, .8f));
    }
}
