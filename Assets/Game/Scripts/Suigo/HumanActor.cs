using UnityEngine;

/// <summary>
/// 人の形の人物(澪)。見えない Humanoid の体(body)がつぐみと同じ動きをして、専用の体(Resources/Mio)がその姿勢を写す。
/// </summary>
public class HumanActor : Actor
{
    public Animator body;
    [Tooltip("持ち物。+Z が先")] public Transform weapon;
    [Tooltip("手の中での位置と向き")] public Transform hand;
    [Tooltip("つぐみを 1 とした、足の長さ")] public float tall = 1.08f;

    static readonly int MoveId = Animator.StringToHash("Move"), RateId = Animator.StringToHash("Rate");
    /// <summary>得物を、立てて持つか(立ち話のあいだ)。false なら手の動きに任せる</summary>
    public bool Rest { get; set; } = true;
    public bool Armed { get => weapon.gameObject.activeSelf; set => weapon.gameObject.SetActive(value); }
    public Vector3 Tip => weapon.TransformPoint(0, 0, 1.3f);
    public Vector3 Butt => weapon.TransformPoint(0, 0, -1.05f);

    /// <summary>石突を突きつける先</summary>
    public Vector3? Thrust { get; set; }

    Transform head;
    Vector2 turn;
    string state = PlayerAnimation.Locomotion;

    // ---- 専用の体。見えない Humanoid(body)の姿勢を、毎フレーム写す ----
    // 親が先。4 番目からは、つけ根・中ほど・先 の3本ずつで手足
    static readonly (string name, HumanBodyBones bone)[] Joints =
    {
        ("Hips", HumanBodyBones.Hips), ("Spine", HumanBodyBones.Spine), ("Chest", HumanBodyBones.UpperChest), ("Head", HumanBodyBones.Head),
        ("ArmL", HumanBodyBones.LeftUpperArm), ("ElbowL", HumanBodyBones.LeftLowerArm), ("PalmL", HumanBodyBones.LeftHand),
        ("ArmR", HumanBodyBones.RightUpperArm), ("ElbowR", HumanBodyBones.RightLowerArm), ("PalmR", HumanBodyBones.RightHand),
        ("ThighL", HumanBodyBones.LeftUpperLeg), ("ShinL", HumanBodyBones.LeftLowerLeg), ("FootL", HumanBodyBones.LeftFoot),
        ("ThighR", HumanBodyBones.RightUpperLeg), ("ShinR", HumanBodyBones.RightLowerLeg), ("FootR", HumanBodyBones.RightFoot),
    };
    const int ArmL = 4, ArmR = 7, Legs = 10;
    readonly Transform[] from = new Transform[Joints.Length], to = new Transform[Joints.Length];
    readonly Quaternion[] fix = new Quaternion[Joints.Length];   // もとの骨の向き → 専用の骨の向き
    readonly Vector3[] shift = new Vector3[Joints.Length];       // 基本の姿勢での、関節の位置の差
    Vector3 holdL, palmL, palmR;                                 // もとの左手と、専用の両手の、握る所

    Material look;
    Motion idle, walk, run;
    float step, breath, own = 1, stride;
    readonly Quaternion[] acted = new Quaternion[Joints.Length];
    void OnDestroy() { if (look) Destroy(look); }

    // mio_human.py が出力した30fpsのループ。親から順に絶対回転を適用する。
    sealed class Motion
    {
        readonly Vector3[] hips;
        readonly Quaternion[,] rotations;
        public Motion(string name, int[] slot)
        {
            var data = Resources.Load<TextAsset>("Mio/" + name);
            using var input = new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes));
            int count = input.ReadInt32(), bones = input.ReadInt32();
            if (count <= 0 || bones != slot.Length) throw new System.IO.InvalidDataException(name);
            hips = new Vector3[count];
            rotations = new Quaternion[count, bones];
            for (int f = 0; f < count; f++)
                for (int b = 0; b < bones; b++)
                {
                    int j = System.Array.IndexOf(slot, b);
                    var point = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                    if (j == 0) hips[f] = point;
                    rotations[f, j] = new Quaternion(input.ReadSingle(), input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                }
        }
        public float Seconds => hips.Length / 30f;
        public (Vector3 hip, Quaternion rotation) Sample(float phase, int joint)
        {
            float u = phase * hips.Length;
            int i = (int)u % hips.Length, next = (i + 1) % hips.Length;
            float t = u - Mathf.Floor(u);
            return (Vector3.Lerp(hips[i], hips[next], t), Quaternion.Slerp(rotations[i,joint], rotations[next,joint], t));
        }
    }

    void Locomotion(float dt, Quaternion gaze)
    {
        bool free = state == PlayerAnimation.Locomotion && Rest && !Thrust.HasValue;
        own = Mathf.MoveTowards(own, free ? 1 : 0, dt * (free ? 6 : 12));
        if (own < 1)
        {
            Mirror();
            // 親の回転を混ぜる前に子のワールド回転を保存する。
            if (own > 0) for (int i = 0; i < to.Length; i++) acted[i] = to[i].rotation;
        }
        if (own <= 0) return;
        stride = Mathf.MoveTowards(stride, Speed, dt * 18);
        float moving = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.02f, 1.2f, stride));
        float fast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.7f, 3.6f, stride));
        step = Mathf.Repeat(step + dt * Mathf.Clamp(stride / Mathf.Lerp(1.55f, 2.0f, fast), .45f, 3.6f), 1);
        breath = Mathf.Repeat(breath + dt / idle.Seconds, 1);
        for (int i = 0; i < to.Length; i++)
        {
            var a = idle.Sample(breath, i);
            var b = walk.Sample(step, i);
            var c = run.Sample(step, i);
            if (i == 0)
            {
                var at = Vector3.Lerp(a.hip, Vector3.Lerp(b.hip, c.hip, fast), moving);
                to[i].localPosition = Vector3.Lerp(to[i].localPosition, at, own);
            }
            var rot = transform.rotation * Quaternion.Slerp(a.rotation, Quaternion.Slerp(b.rotation, c.rotation, fast), moving);
            if (i == 3) rot = gaze * rot;
            to[i].rotation = own >= 1 ? rot : Quaternion.Slerp(acted[i], rot, own);
        }
    }

    void Awake()
    {
        head = body.GetBoneTransform(HumanBodyBones.Head);
        Dress();
    }

    /// <summary>専用の体を組み立てて、もとの体の絵を消す。body が基本の姿勢(T ポーズ)でいる Awake で呼ぶ</summary>
    void Dress()
    {
        var mesh = Resources.Load<Mesh>("Mio/mio");
        var infos = Resources.LoadAll<ModelInfo>("Mio/mio");
        var paint = Resources.Load<Texture2D>("Mio/albedo");
        if (!mesh || infos.Length == 0 || !paint) throw new System.Exception("澪のモデルがありません。Tools/blender/mio_human.py");
        var info = infos[0];

        var root = new GameObject("見た目").transform;
        root.SetParent(transform, false);
        var bones = new Transform[info.bones.Length];
        for (int i = 0; i < bones.Length; i++) bones[i] = new GameObject(info.bones[i]).transform;
        for (int i = 0; i < bones.Length; i++) bones[i].SetParent(info.parents[i] < 0 ? root : bones[info.parents[i]], false);
        for (int i = 0; i < bones.Length; i++) bones[i].localPosition = info.heads[i] - (info.parents[i] < 0 ? Vector3.zero : info.heads[info.parents[i]]);

        var skin = root.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh; skin.bones = bones; skin.rootBone = root;
        var room = mesh.bounds; room.Expand(3); skin.localBounds = room;
        look = new Material(Shader.Find("Sakura/Environment")) { name = "澪", mainTexture = paint };
        look.SetFloat("_Rim", .45f); look.SetFloat("_Soft", .18f); look.SetFloat("_Spec", .15f); look.SetFloat("_Cull", 0);
        look.SetColor("_Shade", new Color(.66f, .70f, .92f));
        var looks = new Material[mesh.subMeshCount]; System.Array.Fill(looks, look); skin.sharedMaterials = looks;
        foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = body.gameObject.layer;
        foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

        var spot = new int[Joints.Length];
        for (int i = 0; i < Joints.Length; i++)
        {
            spot[i] = System.Array.IndexOf(info.bones, Joints[i].name);
            if (spot[i] < 0) throw new System.Exception("澪のモデルに骨がありません: " + Joints[i].name);
            to[i] = bones[spot[i]];
            from[i] = body.GetBoneTransform(Joints[i].bone);
            if (!from[i] && Joints[i].bone == HumanBodyBones.UpperChest) from[i] = body.GetBoneTransform(HumanBodyBones.Chest);
        }
        for (int i = 0; i < Joints.Length; i++)
        {
            // 手足は、基本の姿勢の向きの差を埋める。手は前腕に合わせ、足の裏と胴は、もとのまま
            var turn = Quaternion.identity;
            int part = (i - ArmL) % 3;
            if (i >= ArmL && !(i >= Legs && part == 2))
            {
                int a = part == 2 ? i - 1 : i;
                turn = Quaternion.FromToRotation(to[a + 1].position - to[a].position, from[a + 1].position - from[a].position);
            }
            fix[i] = Quaternion.Inverse(from[i].rotation) * turn * transform.rotation;
            shift[i] = transform.InverseTransformPoint(to[i].position) - transform.InverseTransformPoint(from[i].position);
        }

        idle = new Motion("idle", spot);
        walk = new Motion("walk", spot);
        run = new Motion("run", spot);

        // 握る所: もとの左手は、右手の持ち手を左右に返したもの。専用の手は、手に付いた頂点のまんなか
        var grip = transform.InverseTransformVector(hand.position - from[ArmR + 2].position); grip.x = -grip.x;
        holdL = from[ArmL + 2].InverseTransformVector(transform.TransformVector(grip));
        var points = mesh.vertices; var weights = mesh.boneWeights;
        Vector3 Palm(int bone)
        {
            var sum = Vector3.zero; int n = 0;
            for (int i = 0; i < points.Length; i++) if (weights[i].boneIndex0 == bone && weights[i].weight0 > .5f) { sum += points[i]; n++; }
            return n == 0 ? Vector3.zero : Vector3.ClampMagnitude(sum / n - info.heads[bone], .10f);
        }
        palmL = Palm(spot[ArmL + 2]); palmR = Palm(spot[ArmR + 2]) + Vector3.forward * .033f;
    }

    /// <summary>もとの体の姿勢を、専用の体へ写す。手は得物の柄へ、足はもとの足の動きへ届かせる</summary>
    void Mirror()
    {
        to[0].position = Shifted(0);
        for (int i = 0; i < Joints.Length; i++) to[i].rotation = from[i].rotation * fix[i];
        var elbow = -transform.up - transform.forward;
        Reach(ArmL, from[ArmL + 2].TransformPoint(holdL) - to[ArmL + 2].rotation * palmL, elbow);
        Reach(ArmR, hand.position - to[ArmR + 2].rotation * palmR, elbow);
        Reach(Legs, Shifted(Legs + 2), transform.forward);
        Reach(Legs + 3, Shifted(Legs + 5), transform.forward);
    }
    Vector3 Shifted(int i) => from[i].position + transform.TransformVector(shift[i]);
    Vector3 Grip => to[ArmR + 2].TransformPoint(palmR);

    /// <summary>i から3本の手足の先を goal へ届かせる。曲げる向きは、もとの体のひじ・ひざに合わせ、伸びきったときだけ spare を使う</summary>
    void Reach(int i, Vector3 goal, Vector3 spare)
    {
        Transform a = to[i], b = to[i + 1], c = to[i + 2];
        var end = c.rotation;
        float upper = (b.position - a.position).magnitude, lower = (c.position - b.position).magnitude;
        var way = goal - a.position;
        float far = Mathf.Clamp(way.magnitude, Mathf.Abs(upper - lower) + .001f, (upper + lower) * .999f);
        way.Normalize();
        var bend = Vector3.ProjectOnPlane(from[i + 1].position - (from[i].position + from[i + 2].position) / 2 + spare * .01f, way).normalized;
        float along = (upper * upper - lower * lower + far * far) / (2 * far);
        var joint = a.position + way * along + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
        a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + way * far - b.position) * b.rotation;
        c.rotation = end;
    }

    public void Play(string name, float fade = .15f, float speed = 1) { state = name; body.speed = speed; body.CrossFadeInFixedTime(name, fade, 0, 0); }
    public void Rate(float speed) => body.speed = speed;
    public void Idle(float fade = .25f) { if (state != PlayerAnimation.Locomotion || body.speed != 1) Play(PlayerAnimation.Locomotion, fade); }
    protected override void Settled() { Idle(0); Rest = true; Thrust = null; own = 1; stride = 0; }

    protected override void Pose(float dt)
    {
        float s = Speed / (tall * PlayerAnimation.Leg);
        body.SetFloat(MoveId, s <= PlayerAnimation.WalkClip ? s : Mathf.Lerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, Mathf.InverseLerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, s)));
        body.SetFloat(RateId, s <= PlayerAnimation.RunClip ? 1 : Mathf.Lerp(1, s / PlayerAnimation.RunClip, .8f));
        var want = state == PlayerAnimation.Locomotion || state == PlayerAnimation.Sit ? Look(52) : Vector2.zero;
        turn = Vector2.Lerp(turn, want, 1 - Mathf.Exp(-6 * dt));
        float nod = Speaking ? Mathf.Sin(Time.time * 7.3f) * 2.2f * Mathf.Sin(Time.time * 2.1f) : 0;
        var gaze = Quaternion.AngleAxis(turn.x * .8f, Vector3.up) * Quaternion.AngleAxis(turn.y * .7f + nod, transform.right);
        head.rotation = gaze * head.rotation;
        Locomotion(dt, gaze);
        // 立てて持つときは、石突を地面につける
        var grip = Grip;
        if (Thrust.HasValue) { var way = (grip - Thrust.Value).normalized; weapon.SetPositionAndRotation(Thrust.Value + way * 1.05f, Quaternion.LookRotation(way)); return; }
        if (Rest)
        {
            float moving = Mathf.Clamp01(Speed / 3.6f);
            var shaft = (Vector3.up + transform.forward * (.04f - .72f * moving) + transform.right * .10f).normalized;
            float offset = 1.05f - (grip.y - transform.position.y) / shaft.y;
            weapon.SetPositionAndRotation(grip + shaft * Mathf.Lerp(offset, .31f, moving), Quaternion.LookRotation(shaft, -transform.forward));
        }
        else weapon.SetPositionAndRotation(grip, hand.rotation);
    }
}
