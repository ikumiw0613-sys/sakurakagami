using UnityEngine;

/// <summary>
/// 鳥居での別れの構図。二人の立つ場所と、カメラの位置・向き・画角。里の座標(木橋の中央が原点、x=東、y=上、z=北)で持つ。
/// のちの章で同じ絵をもう一度見せられるように、進行(Prologue)から切り離してある。
/// </summary>
public static class Farewell
{
    /// <summary>ひわ: 石段の下、鳥居の手前</summary>
    public static readonly Vector3 Sister = new Vector3(-10.35f, 1.15f, 15.4f);
    /// <summary>つぐみ: 鳥居をくぐった先で、振り向く</summary>
    public static readonly Vector3 Tsugumi = new Vector3(-11.0f, 2.91f, 24.9f);
    public static readonly Vector3 Camera = new Vector3(-9.35f, 2.35f, 11.9f), Look = new Vector3(-10.95f, 3.05f, 22);
    public const float Fov = 31;
}
