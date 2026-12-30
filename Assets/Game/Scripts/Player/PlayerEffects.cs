using UnityEngine;

/// <summary>足もとの水しぶきと波紋、近くの灯籠の明かり</summary>
public class PlayerEffects : MonoBehaviour
{
    public Animator animator;
    public ParticleSystem splash;
    public Light lampLight;
    public Transform[] lamps;
    /// <summary>火の消えている灯籠。つぐみを照らさない</summary>
    public readonly System.Collections.Generic.HashSet<Transform> Unlit = new System.Collections.Generic.HashSet<Transform>();

    /// <summary>足が着いた瞬間に呼ぶ。true を返すと、足音はそちらが引き受けたものとして水しぶきを出さない</summary>
    public System.Func<Vector3, float, bool> Stepped { get; set; }

    /// <summary>その場所の水面の高さ(なければ 0)</summary>
    public System.Func<Vector3, float> Water { get; set; }
    float Surface(Vector3 at) => Water == null ? 0 : Water(at);

    Transform[] feet;
    readonly float[] footY = new float[2], footT = new float[2];
    float idleRipple;

    void Awake() => feet = new[] { Foot(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot), Foot(HumanBodyBones.RightToes, HumanBodyBones.RightFoot) };

    Transform Foot(HumanBodyBones toes, HumanBodyBones foot)
    {
        var t = animator.GetBoneTransform(toes);
        return t ? t : animator.GetBoneTransform(foot);
    }

    public void TakeOff() => Splash(transform.position, 14, 1);
    public void Land() => Splash(transform.position, 26, 1.35f);

    public void Tick(float dt, PlayerMotor motor)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!feet[i]) continue;
            float y = feet[i].position.y - transform.position.y;
            footT[i] += dt;
            if (motor.Grounded && motor.Speed > .4f && y < .075f && footY[i] >= .075f && footT[i] > .16f)
            {
                footT[i] = 0;
                if (Stepped == null || !Stepped(feet[i].position, motor.Speed)) Splash(feet[i].position, motor.Speed > 2.5f ? 9 : 3, Mathf.Lerp(.35f, 1, motor.Speed / 5));
            }
            footY[i] = y;
        }
        idleRipple += dt;
        if (motor.Grounded && motor.Speed < .1f && idleRipple > 2.2f)
        {
            idleRipple = 0;
            if (Wet) SakuraWorld.Ripple(transform.position, .22f);
        }
        FollowLamp(dt);
    }

    bool Wet => transform.position.y < Surface(transform.position) + .03f;

    void Splash(Vector3 p, int count, float power)
    {
        if (!Wet) return;
        p.y = Surface(p) + .02f;
        SakuraWorld.Ripple(p, power);
        if (splash) splash.Emit(new ParticleSystem.EmitParams { position = p, applyShapeToPosition = true }, count);
    }

    void FollowLamp(float dt)
    {
        if (!lampLight) return;
        // 昼の里など別場所(Place != null)や灯籠がない場面では追加ポイントライトを停止する
        if (lamps == null || lamps.Length == 0 || SakuraWorld.I && SakuraWorld.I.Place != null)
        {
            if (lampLight.enabled) lampLight.enabled = false;
            return;
        }
        Transform best = null;
        float min = 28f * 28f;
        foreach (var l in lamps)
        {
            if (!l || Unlit.Contains(l)) continue;
            float d = (l.position - transform.position).sqrMagnitude;
            if (d < min) { min = d; best = l; }
        }
        if (!best)
        {
            if (lampLight.enabled) lampLight.enabled = false;
            return;
        }
        if (!lampLight.enabled) lampLight.enabled = true;
        lampLight.transform.position = Vector3.Lerp(lampLight.transform.position, best.position + Vector3.up * 1.9f, 1 - Mathf.Exp(-6 * dt));
        lampLight.intensity = 2.6f * (.94f + .06f * Mathf.Sin(Time.time * 7));
    }
}
