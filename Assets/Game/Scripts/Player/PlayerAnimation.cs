using UnityEngine;

/// <summary>Animator の状態と、その状態に入ってからの時間を持つ</summary>
public class PlayerAnimation : MonoBehaviour
{
    public const string Locomotion = "Move", Jump = "Jump", Land = "Land", Wave = "Wave";
    /// <summary>歩き・走りの動きが足の滑らない速さ (m/s)</summary>
    public const float WalkClip = .97f, RunClip = 3.93f;
    static readonly int Move = Animator.StringToHash("Move"), Rate = Animator.StringToHash("Rate");

    public Animator animator;
    public string State { get; private set; } = Locomotion;
    public float StateTime { get; private set; }

    public void Tick(float dt) => StateTime += dt;

    public void Play(string state, float fade)
    {
        State = state;
        StateTime = 0;
        animator.CrossFadeInFixedTime(state, fade, 0, 0);
    }

    public void SetSpeed(float speed)
    {
        animator.SetFloat(Move, speed <= WalkClip ? speed : Mathf.Lerp(WalkClip, RunClip, Mathf.InverseLerp(WalkClip, RunClip, speed)));
        animator.SetFloat(Rate, speed <= RunClip ? 1 : Mathf.Lerp(1, speed / RunClip, .8f));
    }
}
