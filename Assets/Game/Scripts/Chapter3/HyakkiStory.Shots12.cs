using UnityEngine;
using Map = HyakkiMap;

// 第十二幕からの、場所や物の決まったカメラ。使い方は Shots と同じ
public partial class HyakkiStory
{
    /// <summary>抱き合うときの、二人の間 (m)。伸ばした手が相手の肩に届き、胴と顔は重ならない</summary>
    const float Hug12 = .78f;
    /// <summary>澪とつぐみが、互いに手を伸ばして寄り添う。薙刀は、つぐみを貫くので下ろす</summary>
    void Embrace12(bool on)
    {
        mio.Armed = !on;
        if (on) { mio.Place(G(P + player.transform.forward * Hug12), P); mio.Play(PlayerAnimation.Reach, .2f); player.Anim.Play(PlayerAnimation.Reach, .2f); }
        else { mio.Idle(); player.Anim.Play(PlayerAnimation.Locomotion, .3f); }
    }

    (Vector3, Vector3, float)? Shots12(string n, float slow)
    {
        Vector3 f = player.transform.forward, r = player.transform.right, me = P, up = Vector3.up;
        switch (n)
        {
            case "湯気": { var o = T("手桶").position; return (o + new Vector3(-1.7f + slow * .02f, .9f, 1.7f), o + up * .35f, 40); }
            case "抱き上げ": return (me + f * .3f + r * 3.1f + up * 1.2f, me + f * .25f + up * 1.6f, 48);
            case "寝ぼけ": return (Loft3(1.1f, -2, 2.55f - slow * .01f), me + up * .3f, 42);
            case "浴衣": { var o = T("浴衣山吹").position; return (o + new Vector3(.75f, 1.0f, -.95f), o + new Vector3(-.25f, 0, 0), 42); }
            case "石垣": { var w = T("石垣"); return (w.position + w.forward * (4.2f - slow * .03f) + w.right * .9f + up * 1.7f, w.position + up * 1.6f, 38); }
            case "弁当箱": { var w = T("弁当箱"); return (w.position + w.forward * .85f + up * (.72f - slow * .01f), w.position, 42); }
            case "髪飾り": { var o = T("髪飾り").position; var d = Flat(me - o).normalized; return (o + d * .5f + Vector3.Cross(up, d) * .18f + up * .48f, o, 34); }
            case "鏡前": return (me + f * (1.15f - slow * .01f) + r * .3f + up * 1.42f, me + up * 1.34f, 34);
            case "座布団": { var o = T("座布団").position; return (o + new Vector3(-.8f, 1.15f, -1.0f + slow * .02f), o, 40); }
            case "櫓の上": { var k = kotaro.Eye; var d = Flat(me - k).normalized; return (k + d * 3.3f - up * 1.3f, k - up * .05f, 40); }
            case "踊りの輪": { var o = T("祭りの櫓").position; return (o + new Vector3(-8.2f, 4.6f + slow * .05f, -7.4f), o + up * 1.3f, 50); }
            case "天井": { var o = (me + momiji.transform.position) / 2; return (o + new Vector3(0, 2.6f - slow * .02f, -.05f), o, 46); }
            case "新しい梁": { var b = T("新しい梁").position; var d = Flat(b - mio.transform.position).normalized; return (mio.transform.position + d * 1.2f + up * 2.1f, b + up * 1.7f, 40 - Mathf.Min(slow, 4)); }
            case "抱きつく": return (me + f * Hug12 / 2 + r * (2.6f - slow * .02f) + up * 1.4f, me + f * Hug12 / 2 + up * 1.12f, 38);   // 二人のあいだを、真横から
            case "帰りの地図": { var m = T("帰りの地図"); return (m.position - m.forward * (.85f - slow * .01f), m.position, 40); }
            case "池と鏡":
            {
                Vector3 a = T("池の紅葉").position, b = T("上の宮の鏡").position + up * 1.3f; var mid = (a + b) / 2; var d = Flat(Map.UpTorii - mid).normalized;
                return (mid + d * 6.2f + up * (2.6f - slow * .03f), mid + up * .2f, 50);
            }
            case "下の澪":
            {   // 石段の途中の高さから。上からまっすぐ見ると、斜面に隠れる
                var o = mio.transform.position; var d = Flat(Map.UpA - Map.UpFoot).normalized;
                return (o + d * (9 - slow * .1f) + up * 5.2f, o + up * 1.0f, 34);
            }
            case "右の坂": { var d = Flat(Map.UpSlopeEnd - me).normalized; return (me - d * 2.4f + Vector3.Cross(up, d) * 1.1f + up * 1.9f, me + d * 5 + up * .9f, 46); }
        }
        return null;
    }
}
