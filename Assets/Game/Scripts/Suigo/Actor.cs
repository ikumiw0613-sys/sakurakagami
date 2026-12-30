using UnityEngine;

/// <summary>
/// 物語に出る人物の共通の動き。立つ・歩く・ついていく・話す・見る、だけを外へ見せる。
/// 進行役(SuikyoStory)はこの形だけを知っていて、骨の名前もモデルの寸法も知らない。モデルを替えるときは、下の HumanActor か RigActor を組み立て直す。
/// </summary>
[DefaultExecutionOrder(130)]
public abstract class Actor : MonoBehaviour
{
    public PlayerController player;
    [Tooltip("目の高さ (m)")] public float eye = 1.4f;
    [Tooltip("つぐみについていくときの間 (m)")] public float gap = 1.7f;
    public enum Mode { Stay, Walk, Follow }

    public Mode Now { get; private set; }
    public float Speed { get; private set; }
    public bool Arrived => Now != Mode.Walk || Flat(goal - transform.position).magnitude < .25f;
    public virtual Vector3 Eye => transform.position + Vector3.up * eye;
    public Vector3 Forward => transform.forward;
    /// <summary>見る先。なければ正面</summary>
    public Vector3? Gaze { get; set; }
    /// <summary>足もとの高さを地面に合わせるか</summary>
    public bool Grounded { get; set; } = true;
    /// <summary>気分。-1 は心配、1 は笑顔</summary>
    public float Mood { get; set; }
    /// <summary>話しているあいだ、毎フレーム呼ぶ</summary>
    public void Speak() => talk = .12f;
    protected bool Speaking => talk > 0;
    public bool Shown => gameObject.activeSelf;

    Vector3 goal;
    Vector3? face;
    float pace = 3, talk, lost;

    protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

    /// <summary>その場に立たせる。toward の方を向く</summary>
    public void Place(Vector3 at, Vector3 toward)
    {
        Show(true);
        transform.position = Grounded ? Snap(at) : at;
        var d = Flat(toward - at);
        if (d.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(d);
        Speed = 0;
        Stay(toward);
        Settled();
    }
    protected virtual void Settled() { }

    public void Stay(Vector3? toward = null) { Now = Mode.Stay; face = toward; goal = transform.position; }
    public void Walk(Vector3 to, Vector3? toward = null, float speed = 3) { Now = Mode.Walk; goal = to; face = toward; pace = speed; }
    public void Follow() { Now = Mode.Follow; face = null; lost = 0; }

    public static Vector3 Snap(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.4f, Vector3.down, out var hit, 5, 1, QueryTriggerInteraction.Ignore) ? hit.point : p;

    bool Seen(Vector3 p)
    {
        var v = player.View.cam.WorldToViewportPoint(p + Vector3.up);
        return v.z > 0 && v.x > -.1f && v.x < 1.1f && v.y > -.2f && v.y < 1.2f;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (dt <= 0) return;
        talk -= dt;
        var at = transform.position;
        if (Now == Mode.Follow)
        {
            var p = player.transform.position;
            var off = Flat(at - p);
            goal = off.magnitude < gap ? at : p + (off.sqrMagnitude < .01f ? -player.transform.forward : off.normalized) * gap;
            pace = Mathf.Max(player.Speed + 1.2f, 2.4f);
            lost = off.magnitude > 13 || Mathf.Abs(at.y - p.y) > 3.5f ? lost + dt : 0;
            var back = p - Flat(player.View.cam.transform.forward).normalized * 5;
            if (lost > .8f && player.Motor.OnGround && (!Seen(at) || lost > 4) && !Physics.Linecast(p + Vector3.up, back + Vector3.up, 1, QueryTriggerInteraction.Ignore)) { transform.position = at = Snap(back); lost = 0; }   // 画面の外で追いつかせる
        }
        var to = Flat(goal - at);
        float left = Now == Mode.Stay ? 0 : to.magnitude;
        float want = left > (Speed > 0 ? .06f : .3f) ? Mathf.Clamp(left * 3.4f, .5f, pace) : 0;
        Speed = Mathf.Lerp(Speed, want, 1 - Mathf.Exp(-(want > Speed ? 7 : 12) * dt));
        if (Speed < .04f) Speed = 0;
        if (Speed > 0 && left > .01f) at += to / left * Mathf.Min(Speed * dt, left);
        if (Grounded) { float y = Snap(at).y; at.y = Mathf.Abs(y - at.y) > 2.5f ? y : Mathf.Lerp(at.y, y, 1 - Mathf.Exp(-16 * dt)); }
        transform.position = at;
        var see = Speed > .4f ? to : face.HasValue ? Flat(face.Value - at) : Now == Mode.Follow ? Flat(player.transform.position - at) : Vector3.zero;
        if (see.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(see), 1 - Mathf.Exp(-(Speed > .4f ? 10 : 5) * dt));
        Pose(dt);
    }

    /// <summary>体と顔を動かす。モデルごとに違うのは、ここだけ</summary>
    protected abstract void Pose(float dt);

    /// <summary>見る先への、体から見た左右と上下の角度</summary>
    protected Vector2 Look(float wide)
    {
        if (!Gaze.HasValue) return Vector2.zero;
        var d = transform.InverseTransformDirection(Gaze.Value - Eye);
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        if (Mathf.Abs(yaw) > 115) return Vector2.zero;
        return new Vector2(Mathf.Clamp(yaw, -wide, wide), Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -28, 30));
    }
}
