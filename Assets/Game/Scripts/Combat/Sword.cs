using UnityEngine;

/// <summary>刀。手と鞘のあいだを移す。刃の光は Trails が描く</summary>
public class Sword : MonoBehaviour
{
    public Transform blade, hand, saya;

    public bool InHand => blade.parent == hand;
    public Vector3 Middle => blade.TransformPoint(0, 0, .42f);
    public Vector3 TipPoint => blade.TransformPoint(0, 0, .85f);

    public void ToHand() => blade.SetParent(hand, false);
    public void ToSaya() => blade.SetParent(saya, false);
}
