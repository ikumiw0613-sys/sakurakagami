using UnityEngine;

/// <summary>肩越しの三人称カメラと、起動画面の構図からの移り変わり</summary>
public class PlayerCamera : MonoBehaviour
{
    public Camera cam;
    public float distance = 4.2f, yaw = 12, pitch = 9, playFov = 48;
    [Header("起動画面の構図")] public Vector3 titlePos;
    public Vector3 titleLook;
    public float titleFov = 50;

    Vector3 focus;
    float current, fov, blend;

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
        pitch = Mathf.Clamp(pitch - look.y, -28, 68);
    }

    public void Rig(float dt, float speed, float dashSpeed, bool started)
    {
        if (!cam) return;
        float close = Mathf.InverseLerp(2.6f, 1.1f, current);   // 近づくほど顔の高さへ
        var want = transform.position + Vector3.up * Mathf.Lerp(1.18f, 1.40f, close);
        focus.x = Mathf.Lerp(focus.x, want.x, 1 - Mathf.Exp(-14 * dt));
        focus.z = Mathf.Lerp(focus.z, want.z, 1 - Mathf.Exp(-14 * dt));
        focus.y = Mathf.Lerp(focus.y, want.y, 1 - Mathf.Exp(-8 * dt));

        var q = Quaternion.Euler(pitch, yaw, 0);
        var origin = focus + q * Vector3.right * (.42f * (1 - close));
        float free = distance;
        int mask = ~((1 << gameObject.layer) | (1 << 2));
        if (Physics.SphereCast(origin, .18f, -(q * Vector3.forward), out var hit, distance, mask, QueryTriggerInteraction.Ignore)) free = Mathf.Max(.7f, hit.distance);
        current = Mathf.Lerp(current, free, 1 - Mathf.Exp(-(free < current ? 22 : 5) * dt));

        var p = origin - q * Vector3.forward * current;
        p.y = Mathf.Max(p.y, .16f);   // 水面の下へ潜らない
        fov = Mathf.Lerp(fov, playFov + Mathf.InverseLerp(4.2f, dashSpeed, speed) * 7, 1 - Mathf.Exp(-4 * dt));

        blend = Mathf.MoveTowards(blend, started ? 1 : 0, dt / 2.2f);
        float b = blend * blend * (3 - 2 * blend), t = Time.time;
        var title = titlePos + new Vector3(Mathf.Sin(t * .17f) * .22f, Mathf.Sin(t * .23f) * .06f, Mathf.Sin(t * .13f) * .15f);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(title, p, b), Quaternion.Slerp(Quaternion.LookRotation(titleLook - title), q, b));
        cam.fieldOfView = Mathf.Lerp(titleFov, fov, b);
    }
}
