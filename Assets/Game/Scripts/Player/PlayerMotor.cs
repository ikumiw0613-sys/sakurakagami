using System;
using UnityEngine;

/// <summary>走る・跳ぶ・落ちる。CharacterController を動かすのはこの部品だけ</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [Header("速さ (m/s)")] public float walkSpeed = 1.6f;
    public float jogSpeed = 3.6f, dashSpeed = 6.4f, jumpVelocity = 4.6f, gravity = 11.5f;
    [Tooltip("これより下へ落ちたら、最初の場所へ戻す高さ")] public float fallLimit = -6;
    [Tooltip("これより急な斜面(法線の上向き成分)では踏ん張れず、滑り落ちる。0 なら使わない")] public float steep;
    [Tooltip("steep で足もとを調べるときの、地面の層")] public LayerMask ground = 1;
    /// <summary>滑り落ちる面か。入れなければ、どの面でも</summary>
    public Func<Collider, bool> Slippery { get; set; }

    const float JumpBuffer = .14f, CoyoteTime = .1f, JumpWindup = .10f, HardLanding = -2.2f;

    public float Speed { get; private set; }
    /// <summary>踏み切りの瞬間に false になる。足音や波紋の判定に使う</summary>
    public bool Grounded { get; private set; } = true;
    /// <summary>このフレームで床に触れているか</summary>
    public bool OnGround { get; private set; }
    /// <summary>斬り込みや瞬歩が、歩きとは別に加える速さ。1フレームで消えるので毎フレーム入れる</summary>
    public Vector3 Drift { get; set; }
    /// <summary>決まった通り道を動くときの、このフレームの位置(断妖)。入っている間は重力も壁も効かない</summary>
    public Vector3? Path { get; set; }
    /// <summary>歩かずに位置が飛んだ回数。前の位置から線でつなぐ判定は、これが変わったら履歴を捨てる</summary>
    public int Jumps { get; private set; }
    public event Action TookOff, Landed;

    CharacterController body;
    Vector3 start;
    float vy, fallSpeed, windup, buffer = 9, coyote;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        start = transform.position;
    }

    /// <summary>入力から向きと速さを決める</summary>
    public void Drive(float dt, in PlayerCommands c, float yaw)
    {
        buffer = c.jump ? 0 : buffer + dt;
        float mag = Mathf.Min(1, c.move.magnitude);
        float want = mag < .1f ? 0 : (c.dash ? dashSpeed : c.slow ? walkSpeed : jogSpeed) * mag;
        if (want > 0)
        {
            var q = Quaternion.LookRotation(Quaternion.Euler(0, yaw, 0) * new Vector3(c.move.x, 0, c.move.y));
            transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-(Grounded ? 11 : 4) * dt));
            want *= Mathf.Lerp(.35f, 1, Mathf.InverseLerp(150, 40, Quaternion.Angle(transform.rotation, q)));   // 振り向く間は遅く
        }
        Speed += (want - Speed) * (1 - Mathf.Exp(-dt * (want > Speed ? 6.5f : 9)));
        if (Speed < .01f) Speed = 0;
    }

    /// <summary>重力と着地</summary>
    public void Fall(float dt)
    {
        if (Path.HasValue) { OnGround = Grounded = true; vy = -3; coyote = fallSpeed = 0; return; }
        if (dt <= 0) return;   // 時間が止まっている間は、立っているか浮いているかも変わらない
        OnGround = body.isGrounded && vy <= 0;
        if (OnGround && steep > 0 && Slips(out var down)) { OnGround = false; coyote = CoyoteTime; vy = Mathf.Max(vy, -5); Drift += down * 2.5f; }
        if (OnGround)
        {
            if (!Grounded && fallSpeed < HardLanding) Landed?.Invoke();
            vy = -3;
            coyote = 0;
        }
        else
        {
            if (Grounded && vy < 0) vy = 0;
            vy -= gravity * dt * (vy < 0 ? 1.25f : 1);
            coyote += dt;
            fallSpeed = vy;
        }
        Grounded = OnGround;
    }

    // 足もとの面が、体の幅で見ても真下で見ても急なとき。片方だけなら、段の角に立っている
    bool Slips(out Vector3 down)
    {
        down = Vector3.zero;
        var p = transform.position;
        if (!Physics.SphereCast(p + Vector3.up * .6f, body.radius * .9f, Vector3.down, out var a, 1.0f, ground, QueryTriggerInteraction.Ignore) || a.normal.y >= steep || Slippery != null && !Slippery(a.collider)) return false;
        if (Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var b, 1.0f, ground, QueryTriggerInteraction.Ignore) && b.normal.y >= steep) return false;
        down = Vector3.ProjectOnPlane(a.normal, Vector3.up).normalized;
        return true;
    }

    /// <summary>ジャンプの入力が残っていて跳べる状態なら、踏み切りの溜めに入って true を返す</summary>
    public bool TryStartJump(bool allowed)
    {
        if (!allowed || buffer >= JumpBuffer || windup > 0 || !(OnGround || coyote < CoyoteTime)) return false;
        windup = JumpWindup;
        buffer = 9;
        return true;
    }

    /// <summary>踏み切りの溜めを進める。溜めている間は true</summary>
    public bool TickTakeOff(float dt)
    {
        if (windup <= 0) return false;
        windup -= dt;
        if (windup <= 0)
        {
            vy = jumpVelocity;
            Grounded = false;
            TookOff?.Invoke();
        }
        return true;
    }

    /// <summary>跳ぶ溜めと落ちる勢いを消す。行動が体の動きを引き取るときに呼ぶ</summary>
    public void Settle()
    {
        windup = 0;
        buffer = 9;
        vy = -3;
        Speed = 0;
    }

    public void Move(float dt)
    {
        if (Path.HasValue)
        {
            body.enabled = false;
            transform.position = Path.Value;
            Drift = Vector3.zero;
            return;
        }
        if (!body.enabled) body.enabled = true;
        if (dt > 0) body.Move((transform.forward * Speed + Vector3.up * vy + Drift) * dt);
        Drift = Vector3.zero;
        if (transform.position.y < fallLimit) Warp(start);   // 地面の外へ落ちたら最初の場所へ
    }

    /// <summary>歩きの速さを直接決める(瞬歩のあと、そのままダッシュへつなぐ)</summary>
    public void SetSpeed(float speed) => Speed = speed;

    /// <summary>水平にその向きへ体を向ける。sharp が大きいほど速い</summary>
    public void Face(Vector3 direction, float sharp, float dt)
    {
        direction.y = 0;
        if (direction.sqrMagnitude < 1e-4f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1 - Mathf.Exp(-sharp * dt));
    }

    /// <summary>大きな敵の体に押し出される</summary>
    public void Nudge(Vector3 offset)
    {
        if (body.enabled) body.Move(offset);
    }

    public void Warp(Vector3 p)
    {
        Path = null;
        Jumps++;
        body.enabled = false;
        transform.position = p;
        body.enabled = true;
        Speed = 0;
        Drift = Vector3.zero;
    }
}
