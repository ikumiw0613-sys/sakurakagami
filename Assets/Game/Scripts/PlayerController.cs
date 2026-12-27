using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UniVRM10;
/// <summary>主人公つぐみの操作と三人称カメラ。WASD 移動 / Shift ダッシュ / Space ジャンプ / マウス 視点 / ホイール 距離 / R 手を振る / 1〜5 表情</summary>
[RequireComponent(typeof(CharacterController)), DefaultExecutionOrder(100)]
public class PlayerController : MonoBehaviour
{
    [Header("速さ (m/s)")] public float walkSpeed = 1.6f; public float jogSpeed = 3.6f, dashSpeed = 6.4f, jumpVelocity = 4.6f, gravity = 11.5f;
    [Header("つながり")] public Animator animator; public Vrm10Instance vrm; public Camera cam; public ParticleSystem splash; public Light lampLight; public Transform[] lamps;
    [Header("カメラ")] public float distance = 4.2f; public float yaw = 12, pitch = 9, sensitivity = .12f; public Vector3 titlePos, titleLook; public float titleFov = 50, playFov = 48;
    public const float WalkClip = .97f, RunClip = 3.93f; static readonly int Move = Animator.StringToHash("Move"), Rate = Animator.StringToHash("Rate");
    static readonly ExpressionPreset[] Faces = { ExpressionPreset.happy, ExpressionPreset.relaxed, ExpressionPreset.sad, ExpressionPreset.angry, ExpressionPreset.surprised };
    public bool playing, started; [HideInInspector] public bool scripted, sRun, sJump; [HideInInspector] public Vector2 sMove; public string State { get; private set; } = "Move"; public float Speed { get; private set; } public bool Grounded { get; private set; } = true;
    CharacterController body; float vy, jumpWait, stateTime, blink = 2, dist, blend, fall, buffer = 9, coyote, fov; int face = -1; Vector3 focus, start; readonly float[] w = new float[5]; Transform[] feet; readonly float[] footY = new float[2]; readonly float[] footT = new float[2]; Transform head; float lookY, lookP, idleRipple;
    void Awake()
    {
        body = GetComponent<CharacterController>(); focus = transform.position + Vector3.up; dist = distance; start = transform.position; fov = playFov; feet = new[] { animator.GetBoneTransform(HumanBodyBones.LeftToes) ?? animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightToes) ?? animator.GetBoneTransform(HumanBodyBones.RightFoot) }; head = animator.GetBoneTransform(HumanBodyBones.Head);
        foreach (var r in vrm.GetComponentsInChildren<Renderer>()) foreach (var mt in r.sharedMaterials) if (mt && !mt.IsKeywordEnabled("_MTOON_OUTLINE_WORLD") && !mt.IsKeywordEnabled("_MTOON_OUTLINE_SCREEN")) mt.SetShaderPassEnabled("MToonOutline", false);   // 輪郭線なしの材質は輪郭線パスで描かない
    }
    // 画面(HTML)側から呼ばれる
    public void Begin() { playing = true; started = true; Lock(true); }
    public void Pause() { playing = false; Lock(false); }
    public void SetSensitivity(float v) => sensitivity = v;
    // ブラウザではマウスの固定を HTML 側で行う。Unity から頼むと、断られたときにエラーの窓が出てしまうため
    bool locked; public void SetLocked(int on) => locked = on != 0;
#if UNITY_WEBGL && !UNITY_EDITOR
    static void Lock(bool on) { }
#else
    // Unity の再生では HTML の「始める」ボタンがないので、クリックかキーで始め、Esc で止める
    void EditorStart(Keyboard k, Mouse p, Gamepad g)
    {
        bool esc = k != null && k.escapeKey.wasPressedThisFrame; if (playing) { if (esc) Pause(); return; }
        if (!esc && ((k != null && k.anyKey.wasPressedThisFrame) || (p != null && p.leftButton.wasPressedThisFrame) || (g != null && (g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame)))) Begin();
    }
    GUIStyle hint; void OnGUI()
    {
        if (scripted || Time.timeSinceLevelLoad < .5f) return; float s = Screen.height / 900f; hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter }; hint.fontSize = Mathf.Max(12, Mathf.RoundToInt((playing ? 16 : 26) * s));
        string t = playing ? "WASD 移動　Shift ダッシュ　Space ジャンプ　マウス 視点　R 手を振る　Esc 止める" : "この画面をクリックすると" + (started ? "再開します" : "始まります"); var r = new Rect(0, 0, Screen.width, Screen.height - 22 * s); hint.normal.textColor = new Color(.02f, .03f, .15f, .8f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, hint); hint.normal.textColor = new Color(1, .95f, 1); GUI.Label(r, t, hint);
    }
    void Lock(bool on) { locked = on; Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; }
#endif
    void Play(string s, float fade) { State = s; stateTime = 0; animator.CrossFadeInFixedTime(s, fade, 0, 0); }
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f); var m = Vector2.zero; bool dash = false, jump = false, wave = false, slow = false; var k = Keyboard.current; var g = Gamepad.current;
#if !UNITY_WEBGL || UNITY_EDITOR
        if (!scripted) EditorStart(k, Mouse.current, g);
#endif
        if (scripted) { m = sMove; dash = sRun; jump = sJump; sJump = false; }
        else if (playing)
        {
            if (k != null)
            {
                m = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0)); if (m.sqrMagnitude > 1) m.Normalize();
                dash = k.shiftKey.isPressed; slow = k.cKey.isPressed; jump = k.spaceKey.wasPressedThisFrame; wave = k.rKey.wasPressedThisFrame; if (k.digit0Key.wasPressedThisFrame) face = -1; for (int i = 0; i < 5; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) face = i;
            }
            if (g != null) { var s = g.leftStick.ReadValue(); if (s.sqrMagnitude > .03f) m = s; dash |= g.rightTrigger.isPressed; jump |= g.buttonSouth.wasPressedThisFrame; }
            var p = Mouse.current; if (p != null && p.leftButton.wasPressedThisFrame && !locked) Lock(true);
        }
        buffer = jump ? 0 : buffer + dt; float mag = Mathf.Min(1, m.magnitude), want = mag < .1f ? 0 : (dash ? dashSpeed : slow ? walkSpeed : jogSpeed) * mag;
        if (want > 0) { var d = Quaternion.Euler(0, yaw, 0) * new Vector3(m.x, 0, m.y); var q = Quaternion.LookRotation(d); transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-(Grounded ? 11 : 4) * dt)); want *= Mathf.Lerp(.35f, 1, Mathf.InverseLerp(150, 40, Quaternion.Angle(transform.rotation, q))); }
        Speed += (want - Speed) * (1 - Mathf.Exp(-dt * (want > Speed ? 6.5f : 9))); if (Speed < .01f) Speed = 0;
        stateTime += dt; bool ground = body.isGrounded && vy <= 0; if (ground) { if (!Grounded && fall < -2.2f) Land(); vy = -3; coyote = 0; } else { if (Grounded && vy < 0) vy = 0; vy -= gravity * dt * (vy < 0 ? 1.25f : 1); coyote += dt; fall = vy; }
        Grounded = ground;
        if (buffer < .14f && (ground || coyote < .1f) && jumpWait <= 0 && State != "Jump") { Play("Jump", .07f); jumpWait = .10f; buffer = 9; }
        if (jumpWait > 0) { jumpWait -= dt; if (jumpWait <= 0) { vy = jumpVelocity; Grounded = false; Splash(transform.position, 14, 1); } } else if (State == "Jump" && ground && stateTime > .25f) Play(Speed < 1.6f ? "Land" : "Move", .10f);
        if (wave && ground && State == "Move" && Speed < .3f) Play("Wave", .2f);
        if ((State == "Wave" && (stateTime > 2.4f || Speed > .35f)) || (State == "Land" && (stateTime > .54f || (Speed > .35f && stateTime > .10f)))) Play("Move", .2f);
        body.Move((transform.forward * Speed + Vector3.up * vy) * dt); if (transform.position.y < -6) { body.enabled = false; transform.position = start; body.enabled = true; }
        float mv = Speed <= WalkClip ? Speed : Mathf.Lerp(WalkClip, RunClip, Mathf.InverseLerp(WalkClip, RunClip, Speed)); animator.SetFloat(Move, mv); animator.SetFloat(Rate, Speed <= RunClip ? 1 : Mathf.Lerp(1, Speed / RunClip, .8f)); Face(dt);
        if (vrm && vrm.Runtime != null && SakuraWorld.I) vrm.Runtime.SpringBone.SetModelLevel(vrm.transform, new UniGLTF.SpringBoneJobs.Blittables.BlittableModelLevel(SakuraWorld.I.Wind * (.10f + .24f * Mathf.PerlinNoise(Time.time * 1.1f, 3))));
    }
    void Land() { Splash(transform.position, 26, 1.35f); }
    bool Wet(Vector3 p) => p.y < .03f;
    void Splash(Vector3 p, int n, float power)
    {
        if (!Wet(transform.position)) return; p.y = .02f; SakuraWorld.Ripple(p, power); if (!splash) return; var e = new ParticleSystem.EmitParams { position = p, applyShapeToPosition = true }; splash.Emit(e, n);
    }
    void Face(float dt)
    {
        if (!vrm || vrm.Runtime == null) return; int f = face >= 0 ? face : State == "Wave" ? 0 : -1; var E = vrm.Runtime.Expression; float e = 1 - Mathf.Exp(-14 * dt); for (int i = 0; i < 5; i++) { w[i] += ((i == f ? 1 : 0) - w[i]) * e; E.SetWeight(ExpressionKey.CreateFromPreset(Faces[i]), w[i]); }
        blink -= dt; if (blink < -.16f) blink = Random.Range(1.8f, 5.3f); E.SetWeight(ExpressionKey.CreateFromPreset(ExpressionPreset.blink), blink < 0 ? Mathf.Sin(-blink / .16f * Mathf.PI) : 0);
    }
    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        for (int i = 0; i < 2; i++) { if (!feet[i]) continue; float y = feet[i].position.y - transform.position.y; footT[i] += dt; if (Grounded && Speed > .4f && y < .075f && footY[i] >= .075f && footT[i] > .16f) { footT[i] = 0; Splash(feet[i].position, Speed > 2.5f ? 9 : 3, Mathf.Lerp(.35f, 1, Speed / 5)); } footY[i] = y; }
        idleRipple += dt; if (Grounded && Speed < .1f && idleRipple > 2.2f) { idleRipple = 0; if (Wet(transform.position)) SakuraWorld.Ripple(transform.position, .22f); }
        if (lampLight && lamps != null) { Transform b = null; float bd = 1e9f; foreach (var l in lamps) { float d = (l.position - transform.position).sqrMagnitude; if (d < bd) { bd = d; b = l; } } if (b) { lampLight.transform.position = Vector3.Lerp(lampLight.transform.position, b.position + Vector3.up * 1.9f, 1 - Mathf.Exp(-6 * dt)); lampLight.intensity = 2.6f * (.94f + .06f * Mathf.Sin(Time.time * 7)); } }
        if (!cam) return; var ms = Mouse.current; bool look = playing && !scripted; Vector2 dl = Vector2.zero;
        if (look && ms != null) { if (locked || ms.leftButton.isPressed) dl = ms.delta.ReadValue() * sensitivity; distance = Mathf.Clamp(distance * Mathf.Exp(-Mathf.Clamp(ms.scroll.ReadValue().y, -1, 1) * .12f), 1.0f, 9); }
        if (look && Gamepad.current != null) { var s = Gamepad.current.rightStick.ReadValue(); dl += s * 150 * dt; }
        yaw += dl.x; pitch = Mathf.Clamp(pitch - dl.y, -28, 68); Rig(dt);
    }
    public void Rig(float dt)
    {
        float close = Mathf.InverseLerp(2.6f, 1.1f, dist); var want = transform.position + Vector3.up * Mathf.Lerp(1.18f, 1.40f, close); focus.x = Mathf.Lerp(focus.x, want.x, 1 - Mathf.Exp(-14 * dt)); focus.z = Mathf.Lerp(focus.z, want.z, 1 - Mathf.Exp(-14 * dt)); focus.y = Mathf.Lerp(focus.y, want.y, 1 - Mathf.Exp(-8 * dt));
        var q = Quaternion.Euler(pitch, yaw, 0); var side = q * Vector3.right * (.42f * (1 - close)); var o = focus + side; float d = distance; int mask = ~((1 << gameObject.layer) | (1 << 2)); if (Physics.SphereCast(o, .18f, -(q * Vector3.forward), out var h, distance, mask, QueryTriggerInteraction.Ignore)) d = Mathf.Max(.7f, h.distance); dist = d < dist ? Mathf.Lerp(dist, d, 1 - Mathf.Exp(-22 * dt)) : Mathf.Lerp(dist, d, 1 - Mathf.Exp(-5 * dt));
        var p = o - q * Vector3.forward * dist; p.y = Mathf.Max(p.y, .16f); fov = Mathf.Lerp(fov, playFov + Mathf.InverseLerp(4.2f, dashSpeed, Speed) * 7, 1 - Mathf.Exp(-4 * dt));
        blend = Mathf.MoveTowards(blend, started || scripted ? 1 : 0, dt / 2.2f); float b = blend * blend * (3 - 2 * blend); float t = Time.time; var tp = titlePos + new Vector3(Mathf.Sin(t * .17f) * .22f, Mathf.Sin(t * .23f) * .06f, Mathf.Sin(t * .13f) * .15f);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(tp, p, b), Quaternion.Slerp(Quaternion.LookRotation(titleLook - tp), q, b)); cam.fieldOfView = Mathf.Lerp(titleFov, fov, b);
    }
}
