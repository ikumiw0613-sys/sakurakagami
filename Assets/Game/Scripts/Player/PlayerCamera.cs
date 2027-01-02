using UnityEngine;

/// <summary>肩越しの三人称カメラと、起動画面の構図からの移り変わり</summary>
public class PlayerCamera : MonoBehaviour
{
    public Camera cam;
    public float distance = 4.2f, yaw = 12, pitch = 9, playFov = 48;
    [Header("起動画面の構図")] public Vector3 titlePos;
    public Vector3 titleLook;
    public float titleFov = 50;

    /// <summary>ロックオン中に画面へ収め続ける相手の位置(なければ null)</summary>
    public Vector3? Target { get; set; }

    /// <summary>その場所の水面の高さ。カメラは水面より下へ潜らない(なければ 0)</summary>
    public System.Func<Vector3, float> Water { get; set; }
    float Surface(Vector3 at) => Water == null ? 0 : Water(at);

    /// <summary>壁を背にして詰まったとき、頭の真後ろではなく肩の横へ逃がす。髪が画面を覆いやすい所だけで使う(ふだんは切)</summary>
    public bool Shoulder { get; set; }

    /// <summary>斜面と、間に立つ人を避けるか。ふさがれやすい所だけで使う(ふだんは切で、動きは変わらない)</summary>
    public bool Careful { get; set; }
    /// <summary>避ける人の、胸の位置(なければ null)</summary>
    public Vector3? Blocker { get; set; }
    float slide, rise;

    /// <summary>「前へ」の向き。ロックオン中はカメラが斜めに構えるので、その分を戻して相手の方を前とする</summary>
    public float Heading => yaw + Aside * wide;

    const float Aside = 17;   // ロックオン中、肩越しに斜めから見る角度
    const int FoeLayer = 10;
    Vector3 focus;
    float current, fov, blend, shake, wide, stage, stageRate, tilt;
    Vector3 stageAt, stageLook;
    float stageFov;
    int stageFrame = -9;
    bool cut;

    void Awake()
    {
        focus = transform.position + Vector3.up;
        current = distance;
        fov = playFov;
    }

    public void Look(Vector2 look, float zoom)
    {
        distance = Mathf.Clamp(distance * Mathf.Exp(-zoom * .12f), 1.0f, 9);
        yaw += look.x;
        float was = pitch;
        pitch = Mathf.Clamp(pitch - look.y, -28, 68);
        tilt = Target.HasValue ? tilt + pitch - was : 0;   // ロックオン中に見上げた・見下ろした分は、戻さずに残す
    }

    /// <summary>画面を揺らす。強さは m のずれ</summary>
    public void Shake(float power) => shake = Mathf.Max(shake, Calm ? power * .12f : power);
    /// <summary>画面の揺れをおさえるか(起動画面の設定)。揺れで伝えていることは、床の波紋などでも見せる</summary>
    public bool Calm { get; private set; }
    public void SetCalm(int on) => Calm = on != 0;

    /// <summary>離れた場所へ移したあと、追いかけずにその場へ付く</summary>
    public void Snap() => focus = transform.position + Vector3.up * 1.3f;

    /// <summary>起動画面の構図から、移り変わりを挟まずに、いつものカメラへ切り替える。起動画面の場所から遠い所で始めるときに使う(間の地形を突き抜けない)</summary>
    public void SkipTitle() => blend = 1;

    /// <summary>次の Stage を、なめらかに移らず、その場で切り替える</summary>
    public void Cut() => cut = true;

    /// <summary>見せ場の構図。毎フレーム呼んでいる間だけ、いつものカメラから移る</summary>
    public void Stage(Vector3 at, Vector3 look, float wideness, float rate = 5)
    {
        bool fresh = cut || stage <= 0 || rate > 20 && stageRate <= 20;
        float k = fresh ? 1 : 1 - Mathf.Exp(-9 * Time.deltaTime);
        stageAt = Vector3.Lerp(stageAt, at, k);
        stageLook = Vector3.Lerp(stageLook, look, k);
        stageFov = wideness;
        stageRate = rate;
        stageFrame = Time.frameCount;
        if (cut) stage = 1;
        cut = false;
    }

    /// <summary>つぐみの向いている方を見る位置へ、いつものカメラを回しておく</summary>
    public void Behind()
    {
        yaw = transform.eulerAngles.y;
        if (stage > 0 && Vector3.Dot(stageLook - stageAt, transform.forward) < 0) stage = 0;   // 前から写していた構図からは、本人を突き抜けて回り込まずに切り替える
    }

    /// <summary>見下ろす角度を、ゆっくり寄せる</summary>
    public void Nod(float to, float dt) => pitch = Mathf.Lerp(pitch, to, 1 - Mathf.Exp(-5 * dt));

    // 見せ場の構図も、壁や柱の向こうへは回り込まない
    void Direct(float dt)
    {
        stage = Mathf.MoveTowards(stage, Time.frameCount - stageFrame <= 1 ? 1 : 0, dt * (Time.frameCount - stageFrame <= 1 ? stageRate : 2.6f));
        if (stage <= 0) return;
        var d = stageAt - stageLook;
        int mask = ~((1 << gameObject.layer) | (1 << 2) | (1 << FoeLayer));
        var at = Physics.SphereCast(stageLook, .2f, d.normalized, out var hit, d.magnitude, mask, QueryTriggerInteraction.Ignore) && hit.distance > 1.5f ? stageLook + d.normalized * hit.distance : stageAt;
        at.y = Mathf.Max(at.y, Surface(at) + .25f);
        float s = stage * stage * (3 - 2 * stage), n = Time.time * 34;
        var c = cam.transform;
        var q = Quaternion.LookRotation(stageLook - at);
        at += q * new Vector3(Mathf.PerlinNoise(n, 1) - .5f, Mathf.PerlinNoise(2, n) - .5f, 0) * (2 * shake);
        c.SetPositionAndRotation(Vector3.Lerp(c.position, at, s), Quaternion.Slerp(c.rotation, q, s));
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, stageFov, s);
    }

    // 相手とつぐみが同時に画面へ入るように、向きを寄せる
    void Follow(float dt)
    {
        wide = Mathf.MoveTowards(wide, Target.HasValue ? 1 : 0, dt * 2);
        if (!Target.HasValue) return;
        var d = Target.Value - (transform.position + Vector3.up * 1.2f);
        float flat = new Vector2(d.x, d.z).magnitude, k = 1 - Mathf.Exp(-7 * dt);
        if (flat > .8f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - Aside, k * Mathf.InverseLerp(.8f, 3, flat));
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(15 - Mathf.Atan2(d.y, Mathf.Max(flat, 3)) * Mathf.Rad2Deg * .55f, -3, 21) + tilt, k * .6f);
    }

    // 近くの斜面が画面を覆うときは上へ、つぐみとの間に人が立つときは横へ、少しだけずらす。つぐみは画面の同じ所に残す
    void Ease(ref Vector3 p, ref Quaternion q, int mask, float dt)
    {
        float aside = 0, lift = 0;
        var right = q * Vector3.right;
        if (Careful)
        {
            if (Blocker.HasValue)
            {
                Vector3 line = focus - p, to = Blocker.Value - p;
                line.y = to.y = 0;
                float far = line.magnitude, along = far > .1f ? Vector3.Dot(to, line) / far : -1, off = Vector3.Dot(to, right);
                if (along > -.2f && along < far - .5f && Mathf.Abs(off) < .8f) aside = (off > 0 ? -1 : 1) * Mathf.Min(1.5f, (.8f - Mathf.Abs(off)) / Mathf.Max(.3f, 1 - along / far));
            }
            foreach (float s in new[] { 0f, .9f, -.9f })
                if (Physics.Raycast(p + right * s + Vector3.up * 1.2f, Vector3.down, out var ground, 1.7f, 1, QueryTriggerInteraction.Ignore)) lift = Mathf.Max(lift, ground.point.y + .5f - p.y);
            lift = Mathf.Min(lift, 1.1f);
        }
        float k = 1 - Mathf.Exp(-5 * dt);
        slide = Mathf.Lerp(slide, aside, k);
        rise = Mathf.Lerp(rise, lift, k);
        if (Mathf.Abs(slide) < .005f && rise < .005f) { if (!Careful) slide = rise = 0; return; }
        var moved = p + right * slide + Vector3.up * rise;
        var d = moved - focus;
        if (d.magnitude < .5f) return;
        if (Physics.SphereCast(focus, .18f, d.normalized, out var hit, d.magnitude, mask, QueryTriggerInteraction.Ignore)) moved = focus + d.normalized * Mathf.Max(.7f, hit.distance);
        q = Quaternion.LookRotation(Quaternion.FromToRotation(focus - p, focus - moved) * (q * Vector3.forward));
        p = moved;
    }

    public void Rig(float dt, float speed, float dashSpeed, bool started)
    {
        if (!cam) return;
        Follow(dt);
        float reach = distance + wide * Mathf.Max(0, 4.6f - distance);
        float close = Mathf.InverseLerp(2.6f, 1.1f, current);   // 近づくほど顔の高さへ
        var want = transform.position + Vector3.up * Mathf.Lerp(1.18f, 1.40f, close);
        focus.x = Mathf.Lerp(focus.x, want.x, 1 - Mathf.Exp(-14 * dt));
        focus.z = Mathf.Lerp(focus.z, want.z, 1 - Mathf.Exp(-14 * dt));
        focus.y = Mathf.Lerp(focus.y, want.y, 1 - Mathf.Exp(-8 * dt));

        var q = Quaternion.Euler(pitch, yaw, 0);
        var origin = focus + q * Vector3.right * (.42f * (1 - close));
        float free = reach;
        int mask = ~((1 << gameObject.layer) | (1 << 2) | (1 << FoeLayer));
        float tight = Shoulder ? Mathf.InverseLerp(2.2f, 1.1f, current) : 0;
        if (tight > 0)
        {
            var beside = focus + q * Vector3.right * Mathf.Lerp(.42f * (1 - close), .55f, tight) + Vector3.up * (.28f * tight);
            if (!Physics.SphereCast(focus, .18f, (beside - focus).normalized, out _, (beside - focus).magnitude, mask, QueryTriggerInteraction.Ignore)) origin = beside;
        }
        if (Physics.SphereCast(origin, .18f, -(q * Vector3.forward), out var hit, reach, mask, QueryTriggerInteraction.Ignore)) free = Mathf.Max(.7f, hit.distance);
        current = Mathf.Lerp(current, free, 1 - Mathf.Exp(-(free < current ? 22 : 5) * dt));

        var p = origin - q * Vector3.forward * current;
        p.y = Mathf.Max(p.y, Surface(p) + .16f);   // 水面の下へ潜らない
        Ease(ref p, ref q, mask, dt);
        fov = Mathf.Lerp(fov, playFov + Mathf.InverseLerp(4.2f, dashSpeed, speed) * 7, 1 - Mathf.Exp(-4 * dt));

        if (shake > .0005f)
        {
            float n = Time.time * 34;
            p += q * new Vector3(Mathf.PerlinNoise(n, 1) - .5f, Mathf.PerlinNoise(2, n) - .5f, 0) * (2 * shake);
            shake *= Mathf.Exp(-9 * dt);
        }
        else shake = 0;

        blend = Mathf.MoveTowards(blend, started ? 1 : 0, dt / 2.2f);
        float b = blend * blend * (3 - 2 * blend), t = Time.time;
        var title = titlePos + new Vector3(Mathf.Sin(t * .17f) * .22f, Mathf.Sin(t * .23f) * .06f, Mathf.Sin(t * .13f) * .15f);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(title, p, b), Quaternion.Slerp(Quaternion.LookRotation(titleLook - title), q, b));
        cam.fieldOfView = Mathf.Lerp(titleFov, fov, b);
        Direct(dt);
        // 間に入った枝や妖狐を透かす。起動画面と見せ場では透かさない
        Shader.SetGlobalVector("_SkVeil", new Vector4(focus.x, focus.y, focus.z, b * (1 - stage)));
    }
}
