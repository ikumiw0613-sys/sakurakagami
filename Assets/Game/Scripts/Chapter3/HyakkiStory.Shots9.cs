using UnityEngine;
using Map = HyakkiMap;

// 第九幕からの、場所や物の決まったカメラ。使い方は Shots と同じ
public partial class HyakkiStory
{
    (Vector3, Vector3, float)? Shots9(string n, float slow)
    {
        Vector3 f = player.transform.forward, r = player.transform.right, me = P, up = Vector3.up;
        switch (n)
        {
            case "三人":
            {   // 三人とも倒れて、空を見ている
                var mid = (me + mio.transform.position + sangoku.transform.position) / 3;
                return (mid + new Vector3(.6f, 4.6f + slow * .08f, -2.6f), mid + up * .2f, 46);
            }
            case "西の川": { var d = Flat(white.Forward).normalized; return (white.Eye - d * 1.9f + Vector3.Cross(up, d) * .8f + up * .25f, white.Eye + d * 8 - up * .5f, 46); }
            case "去る山獄": { var o = sangoku.Eye; var d = Flat(me - o).normalized; return (o + d * (4.6f - slow * .05f) + Vector3.Cross(up, d) * 1.3f - up * .5f, o - up * .25f, 44); }
            case "影役": { var k = R("影役"); var o = k.transform.position; return (o + k.Forward * 2.9f + Vector3.Cross(up, k.Forward) * 1.0f + up * 1.1f, o + up * .6f, 36); }
            case "空の扇": { var o = T("空の扇").position; return (o + new Vector3(.28f, .5f, -.42f + slow * .01f), o + new Vector3(0, 0, .06f), 32); }
            case "橋の図": { var o = T("橋の図"); return (o.position + up * 1.15f + o.forward * -.75f + o.right * .15f, o.position, 40); }
            case "短い影": return (me + new Vector3(1.6f, 3.6f - slow * .03f, -1.4f), me + new Vector3(0, .1f, .2f), 42);
            case "抱き留める": { var o = Map.Ledge5 + up * 1.1f; return (o + new Vector3(2.2f - slow * .03f, .8f, 1.9f), o + new Vector3(-.3f, -.1f, -.4f), 42); }
            case "龍": { var h = dragon.Head.position; var d = Flat(h - me).normalized; return (me - d * 1.5f + Vector3.Cross(up, d) * 1.5f + up * 1.75f, Vector3.Lerp(me + up * 1.4f, h, .72f), 50); }
            case "狭間": { var h = dragon.Head.position; var d = Flat(h - me); d = d.sqrMagnitude < .1f ? f : d.normalized; return (h + d * 4.2f + Vector3.Cross(up, d) * 2.4f + up * 1.3f, h - d * .6f, 48); }
            case "一段目": { var o = T("三の一段目").position; var d = Flat(Map.Keep[2] - o).normalized; return (o + d * (3.1f - slow * .03f) - Vector3.Cross(up, d) * .5f + up * 1.45f, o + up * 1.05f, 38); }
            case "額の目": { var k = R("羅刹"); var o = T("額の目").position; return (o + k.Forward * (1.3f - slow * .02f) + up * .06f, o - up * .08f, 30); }
            case "冷めた膳": { var o = T("ずれた箸").position; return (o + new Vector3(.45f - slow * .01f, .55f, -.75f), o + new Vector3(0, 0, .04f), 34); }
            case "西の窓": return (Top(-3.2f, -.9f) + up * 1.75f, Top(-30, 4) + up * .5f, 50 - Mathf.Min(slow, 4));
            case "白い道": { var o = T("白い道").position; return (Map.Top5 + new Vector3(-8.5f, 3.4f, 1), o, 20 - Mathf.Min(slow * .5f, 3)); }
            case "物陰の兵": { var o = bandits[2].Eye; var d = Flat(Top(-2, 0) - o).normalized; return (o + d * 3.0f + Vector3.Cross(up, d) * .8f, o - up * .25f, 42); }
            case "櫓の見える窓": { var o = T("祭りの櫓").position; return (Map.Top5 + new Vector3(8.4f, 3, -3), o + up * 2.5f, 7.5f - Mathf.Min(slow * .1f, 1)); }
            case "襟の手": { var k = R("羅刹"); var o = k.transform.position + k.Forward * .6f + up * 1.55f; return (o + Vector3.Cross(up, k.Forward) * 1.9f + k.Forward * .5f + up * .15f, o, 38); }
            case "喉の手": { var k = R("羅刹"); var o = k.transform.position + k.Forward * .6f + up * 1.6f; return (o - Vector3.Cross(up, k.Forward) * 1.7f + k.Forward * .9f, o, 38); }
            case "王の手":
            {
                var k = R("羅刹");
                if (king.Carrying && king.Carrying.Alive) { var m = king.Carrying.transform; var o = m.position + up * 1.36f; return (o + m.forward * (-.2f) + m.right * 1.25f + up * .05f, o, 32); }
                return (k.Hand + k.Forward * 1.1f + Vector3.Cross(up, k.Forward) * .55f + up * .1f, Vector3.Lerp(k.Hand, k.Eye, .4f), 48);
            }
        }
        return Shots12(n, slow);
    }
}
