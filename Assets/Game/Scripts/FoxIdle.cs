using UnityEngine;
/// <summary>白面の妖狐の待機: 息づかい、尾のうねり、主人公を目で追う首。戦いの姿勢は FoxRig がこの上に重ねる</summary>
public class FoxIdle : MonoBehaviour
{
    public Transform target; public Transform[] bones; Transform chest, neck, head, spine; Quaternion[] rest; Vector3 chestP; float look, lookP;
    Transform F(string n) { foreach (var b in bones) if (b.name == n) return b; return null; }
    void Start() { rest = new Quaternion[bones.Length]; for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation; chest = F("chest"); neck = F("neck"); head = F("head"); spine = F("spine"); chestP = chest.localPosition; }
    void LateUpdate() { if (!GetComponent<FoxRig>()) Pose(Time.time, Time.deltaTime); }   // 戦う体(FoxRig)があれば、そちらから呼ばれる
    public void Pose(float t, float dt)
    {
        if (rest == null) Start(); float br = Mathf.Sin(t * 1.25f); chest.localPosition = chestP + new Vector3(0, br * .035f, 0); spine.localRotation = Quaternion.Euler(br * .5f, 0, 0);
        if (target) { var d = transform.InverseTransformPoint(target.position + Vector3.up) - new Vector3(0, 2.5f, -3); float y = Mathf.Clamp(Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg, -58, 58), p = Mathf.Clamp(Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg - 12, -18, 14); if (Mathf.Abs(y) > 57.9f && d.z > 4) y = 0; float k = 1 - Mathf.Exp(-dt * 1.8f); look += (y - look) * k; lookP += (p - lookP) * k; }
        neck.localRotation = Quaternion.Euler(-lookP * .4f - br * .8f, -look * .45f * -1, Mathf.Sin(t * .6f) * 1.2f); head.localRotation = Quaternion.Euler(-lookP * .6f + br * 1.1f, look * .5f, look * -.08f + Mathf.Sin(t * .43f) * 1.6f);
        for (int i = 0; i < bones.Length; i++)
        {
            var n = bones[i].name; if (!n.StartsWith("tail")) continue; int a = n[4] - '0', q = n[6] - '0'; float ph = t * (.85f + a * .035f) - q * .62f + a * 1.35f, amp = 1.6f + q * 1.35f;
            bones[i].localRotation = rest[i] * Quaternion.Euler(Mathf.Sin(ph) * amp, Mathf.Sin(ph * .73f + 1.3f) * amp * 1.15f, Mathf.Sin(ph * .61f + a) * amp * .7f);
        }
    }
}
