using UnityEngine;

/// <summary>
/// 専用モデルのない人物の、仮の体。Humanoid の骨格に、色と小物で見分けのつく簡単な形を着せてある(SceneBuilder.HyakkiCast が組み立てる)。
/// 正式なモデルができたら、formal に Humanoid のプレハブを入れるだけで、仮の体は消えて、同じ動きで差し替わる。
/// </summary>
public class PuppetActor : Actor
{
    [Tooltip("人物の識別名。台本の名前とは別に、差し替えや記録に使う")] public string id;
    public Animator body;
    [Tooltip("正式なモデル(Humanoid のプレハブ)。入れると、仮の体の代わりに使う")] public GameObject formal;
    [Tooltip("つぐみを 1 とした、足の長さ")] public float tall = 1;
    [Tooltip("手に持つ物。武器を使わないときは隠す")] public Transform held;
    [Tooltip("左手にも持つ物(二刀など)。held と一緒に出し入れする")] public Transform twin;
    [Tooltip("手の中での位置と向き")] public Transform hand;
    [Tooltip("近くにいるつぐみの方を見るか")] public bool curious = true;

    static readonly int MoveId = Animator.StringToHash("Move"), RateId = Animator.StringToHash("Rate");
    Transform head;
    Vector2 turn;
    string state = PlayerAnimation.Locomotion;

    /// <summary>得物を構えているか</summary>
    public bool Armed { get => held && held.gameObject.activeSelf; set { if (held) held.gameObject.SetActive(value); if (twin) twin.gameObject.SetActive(value); } }
    /// <summary>会話や演出のあいだ、視線を進行役が決める</summary>
    public bool Led { get; set; }
    /// <summary>片足で、じっと立っているか(つぐみごっこの影役)</summary>
    public bool Storky { get; set; }
    /// <summary>縁に腰かけて、脚を垂らしているか。向きを入れると座り、transform の高さが座面になる。体をひねっても、脚はこの向きのまま</summary>
    public Vector3? Ledge { get; set; }
    /// <summary>腰かけているとき、左右の足先を前へ振る角度</summary>
    public Vector2 Swing { get; set; }
    const float HipOnSeat = .17f;
    float hipHigh;
    /// <summary>立っているときより、顔が下がる高さ</summary>
    public float Drop => Ledge.HasValue ? hipHigh - HipOnSeat : state == PlayerAnimation.Sit ? PlayerAnimation.SitDrop * tall : 0;
    public string State => state;
    public Vector3 Hand => hand ? hand.position : transform.position + Vector3.up;

    void Awake()
    {
        if (formal)
        {
            var g = Instantiate(formal, transform);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            var a = g.GetComponentInChildren<Animator>();
            if (!a || !a.isHuman) throw new System.Exception(id + " の正式モデルが Humanoid ではありません");
            a.runtimeAnimatorController = body.runtimeAnimatorController;
            a.applyRootMotion = false;
            a.cullingMode = body.cullingMode;
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            if (held) { var palm = a.GetBoneTransform(HumanBodyBones.RightHand); hand.SetParent(palm, false); held.SetParent(hand, false); if (twin) twin.parent.SetParent(a.GetBoneTransform(HumanBodyBones.LeftHand), false); }
            body.gameObject.SetActive(false);
            body = a;
        }
        head = body.GetBoneTransform(HumanBodyBones.Head);
        hipHigh = body.GetBoneTransform(HumanBodyBones.Hips).position.y - transform.position.y;
    }

    // 隠れて戻ったときに、Animator の状態が初めへ返っているので、いまの動きを入れ直す
    void OnEnable() { if (head && state != PlayerAnimation.Locomotion) body.Play(state, 0, 1); }

    public void Play(string name, float fade = .15f, float speed = 1) { state = name; body.speed = speed; if (isActiveAndEnabled) body.CrossFadeInFixedTime(name, fade, 0, 0); }
    public void Rate(float speed) => body.speed = speed;
    public void Idle(float fade = .25f) { if (state != PlayerAnimation.Locomotion || body.speed != 1) Play(PlayerAnimation.Locomotion, fade); }
    protected override void Settled() => Idle(0);

    protected override void Pose(float dt)
    {
        float s = Speed / (tall * PlayerAnimation.Leg);
        body.SetFloat(MoveId, s <= PlayerAnimation.WalkClip ? s : Mathf.Lerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, Mathf.InverseLerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, s)));
        body.SetFloat(RateId, s <= PlayerAnimation.RunClip ? 1 : Mathf.Lerp(1, s / PlayerAnimation.RunClip, .8f));
        bool free = state is PlayerAnimation.Locomotion or PlayerAnimation.Sit or PlayerAnimation.Wave;
        turn = Vector2.Lerp(turn, free ? Look(56) : Vector2.zero, 1 - Mathf.Exp(-6 * dt));
        if (Storky)
        {   // 左足を上げ、片足で立つ
            body.GetBoneTransform(HumanBodyBones.LeftUpperLeg).Rotate(transform.right, -72, Space.World);
            body.GetBoneTransform(HumanBodyBones.LeftLowerLeg).Rotate(transform.right, 96, Space.World);
        }
        if (Ledge.HasValue) Perched(Ledge.Value.normalized);
        float nod = Speaking ? Mathf.Sin(Time.time * 7.3f) * 3.5f * Mathf.Sin(Time.time * 2.1f) : 0;
        if (body.cullingMode == AnimatorCullingMode.AlwaysAnimate || Near) head.rotation = Quaternion.AngleAxis(turn.x * .8f, Vector3.up) * Quaternion.AngleAxis(turn.y * .7f + nod, transform.right) * head.rotation;
    }
    /// <summary>腰を座面に乗せ、膝から下を垂らす。骨の向きを決め打ちで入れるので、Animator が休んでいても回転は重ならない</summary>
    void Perched(Vector3 way)
    {
        var hips = body.GetBoneTransform(HumanBodyBones.Hips);
        hips.position = new Vector3(hips.position.x, transform.position.y + HipOnSeat, hips.position.z);
        void Aim(HumanBodyBones from, HumanBodyBones to, Vector3 dir) { var a = body.GetBoneTransform(from); a.rotation = Quaternion.FromToRotation(body.GetBoneTransform(to).position - a.position, dir) * a.rotation; }
        var side = Vector3.Cross(Vector3.up, way);
        Aim(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, way - side * .08f);
        Aim(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, way + side * .08f);
        Aim(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, Quaternion.AngleAxis(-Swing.x, side) * Vector3.down);
        Aim(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, Quaternion.AngleAxis(-Swing.y, side) * Vector3.down);
        if (state != PlayerAnimation.Locomotion) return;
        // 何もしていない手は、膝の上に置く
        Vector3 f = transform.forward, r = transform.right;
        Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, f + r * .25f - Vector3.up * .15f);
        Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, f - r * .25f - Vector3.up * .15f);
    }
    // 遠くで Animator が休んでいるあいだは、頭に回転を重ねない
    bool Near => (player.View.cam.transform.position - transform.position).sqrMagnitude < 60 * 60 && body.isInitialized && InView;
    bool InView { get { var v = player.View.cam.WorldToViewportPoint(transform.position + Vector3.up); return v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1; } }
}
