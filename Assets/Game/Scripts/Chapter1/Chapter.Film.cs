using UnityEngine;

/// <summary>第一章の進行に関わる構図: カメラの位置、見る所、画角</summary>
public partial class Chapter
{
    public (Vector3 at, Vector3 look, float fov) Frame(Story.Shot shot, float t)
    {
        var p = P;
        var f = player.transform.forward;
        var r = player.transform.right;
        var up = Vector3.up;
        switch (shot)
        {
            case Story.Shot.Bare:
            case Story.Shot.Overlap:
            {
                var d = Flat(bareNow - p).normalized;
                return (p - d * (2.3f - t * .03f) + Vector3.Cross(up, d) * .9f + up * .95f, p + d * 3.5f + up * (2.9f + t * .04f), 58);
            }
            case Story.Shot.Beside:
            {
                var m = folk.mame.transform.position;
                var mid = Vector3.Lerp(m, p, .5f);
                return (mid + new Vector3(-.15f, 1.42f, -1.32f + t * .01f), mid + up * .38f, 42);   // 根をよけて、少し上から二人の横顔を見る
            }
            case Story.Shot.Toy: { var m = folk.mino.transform; return (toy.position + m.forward * (.62f - t * .005f) + m.right * .20f + up * .16f, toy.position + up * .09f, 40); }
            case Story.Shot.Blade: { var s = bladeAt + Vector3.left * .92f; return (s + new Vector3(-.95f + t * .01f, .42f, .62f), s + new Vector3(.45f, .20f, 0), 44); }
            case Story.Shot.Catch: { var m = p + new Vector3(.6f, 0, 0); return (m + new Vector3(-.35f, 1.35f, -2.25f + t * .02f), m + up * 1.05f, 44); }
            case Story.Shot.Tremble: return (p + f * (1.05f - t * .01f) - r * .45f + up * 1.02f, p - r * .20f + up * (.84f + .004f * Mathf.Sin(Time.time * 31)), 34);   // 鞘にかかった左手
            case Story.Shot.Dropped:
            {
                var d = Flat(flyTo - fox.transform.position).normalized;
                return (flyTo + d * (1.9f - t * .02f) + Vector3.Cross(up, d) * .3f + up * .42f, flyTo - d * 2 + up * .46f, 50);
            }
            case Story.Shot.Image: { var m = p + r * .57f; return (m + f * (3.1f - t * .02f) - r * .5f + up * 1.25f, m + up * .92f, 44); }
            case Story.Shot.Hand: {
                var ahead = FoxAhead;   // 妖狐の前のほうから、二人の横顔を見る
                return (p + f * .35f + ahead * (2.0f - t * .015f) + up * .95f, p + f * .45f + up * .66f, 46);
            }
            default: return (p - f * (2.7f - t * .02f) + r * 1.35f + up * 1.25f, new Vector3(great.position.x, 1.45f, great.position.z), 54);   // 浮鏡
        }
    }
}
