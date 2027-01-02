using UnityEngine;

/// <summary>
/// 第三章の地図の要の場所。地形を作る SceneBuilder.HyakkiLand と、進行の HyakkiStory が、同じ値を使う。
/// x は東、z は北、y は道の高さの目安(実際の足もとは地面に合わせる)。川の水面は y=0。
/// </summary>
public static class HyakkiMap
{
    public static readonly Vector3
        Start = new Vector3(231, 45.5f, -260),        // 石段の下の道
        Pine = new Vector3(227.5f, 45.5f, -252.5f),    // 手拭いを干した小さな松
        StairFoot = new Vector3(222, 46, -246), StairTop = new Vector3(206, 64, -221),
        Top = new Vector3(203, 64.5f, -217.5f),        // 石段を上りきった所
        Branch = new Vector3(178, 66.5f, -199),        // 鯉のかかった枝
        Tea = new Vector3(160, 66, -186),              // 峠の茶屋
        View = new Vector3(150, 65.5f, -174),          // 茶屋の前の見晴らし
        White = new Vector3(98, 49.5f, -126),          // 並木。白衣の女と出会う所
        Dosojin = new Vector3(182, 64, -138),          // 崩れ道の道祖神
        CliffTop = new Vector3(178, 62, -112),         // 崩れ道の先の崖の上
        Ledge = new Vector3(190, 52, -101),            // 枝の下の狭い足場
        SledTop = new Vector3(170, 59, -106),
        SledEnd = new Vector3(92, 30, -60),
        Below = new Vector3(84, 29, -50),              // 崖下
        Gate = new Vector3(46, 24.5f, -30),            // 天狗の里の門
        Plaza = new Vector3(0, 24, 0), Hall = new Vector3(-8, 30, 40),
        Plain = new Vector3(-190, 5, -70), Bamboo = new Vector3(190, 21, 66), Clearing = new Vector3(215, 23, 92),
        Mine = new Vector3(20, 56, 168), Crater = new Vector3(34, 64, 206),
        Gorge = new Vector3(-20, 27, -152), GorgeSouth = new Vector3(-30, 27, -226),
        BridgeEast = new Vector3(-90, 16, 130), CastleGate = new Vector3(-168, 18, 130), Castle = new Vector3(-198, 36, 166), Shrine = new Vector3(-240, 60, 228);

    /// <summary>白椿の河原(平原の南西)</summary>
    public static readonly Vector3 Camellia = new Vector3(-218, 5.5f, -96);
    /// <summary>竹の舞台(庵の横)</summary>
    public static readonly Vector3 Theater = new Vector3(211.5f, 23, 91);
    /// <summary>部屋の中。地形と混ざらないよう、ずっと上に組んであり、使う幕だけ出す</summary>
    public static readonly Vector3 Zashiki = new Vector3(0, 200, 40), Loft = new Vector3(30, 200, 40), Council = new Vector3(-198, 200, 166), Memory = new Vector3(70, 200, 40);

    /// <summary>橇で下る斜面の、まん中の線</summary>
    public static readonly Vector3[] Slide = { SledTop, new Vector3(150, 50.5f, -94), new Vector3(124, 41, -78), new Vector3(106, 34.5f, -67), SledEnd };
}
