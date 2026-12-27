/// <summary>コードから使うレイヤー番号</summary>
public static class Layers
{
    /// <summary>水の映り込みにだけ現れるもの。ふつうのカメラは描かない(白面の狐の影、もう一人のつぐみ、幻の橋、鳥居の紋)</summary>
    public const int MirrorOnly = 11;
    /// <summary>触れられるが、カメラは避けないもの(Ignore Raycast)</summary>
    public const int Unseen = 2;
}
