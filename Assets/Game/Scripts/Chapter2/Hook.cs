using System;
using UnityEngine;

/// <summary>近づいて E で使う仕掛け(縄、てこ、舟、堰)。案内を出すのと、押されたかを見るのは Suikyo が行う</summary>
public class Hook : MonoBehaviour
{
    public Texture2D key;
    [Tooltip("手の届く距離 (m)")] public float reach = 2.1f;
    [Tooltip("案内を出す高さ (m)")] public float rise = 1.3f;
    [Tooltip("使える側。0 でなければ、この向き(自分から見た水平の向き)にいるときだけ使える")] public Vector3 side;

    /// <summary>いま使えるか(なければ、いつでも)</summary>
    public Func<bool> Ready { get; set; }
    public event Action Used;

    public void Use() => Used?.Invoke();

    /// <summary>from から手が届くなら、その距離。届かなければ負</summary>
    public float Within(Vector3 from)
    {
        if (!isActiveAndEnabled || Ready != null && !Ready()) return -1;
        var d = from - transform.position;
        if (Mathf.Abs(d.y) > 2.2f) return -1;
        d.y = 0;
        if (side != Vector3.zero && Vector3.Dot(d, side) < .15f) return -1;
        return d.magnitude <= reach ? d.magnitude : -1;
    }
}
