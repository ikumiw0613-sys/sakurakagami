using UnityEngine;
using Map = HyakkiMap;

// 第三幕からの、場所や物の決まったカメラ。台本の3列目の @名前 と、演出(Film)の両方から使う
public partial class HyakkiStory
{
    (Vector3, Vector3, float)? Shots(string n, float slow)
    {
        Vector3 f = player.transform.forward, r = player.transform.right, me = P, up = Vector3.up;
        // 物を斜め上から見る
        (Vector3, Vector3, float) Over(Vector3 o, float away, float high, float fov) { var d = Flat(me - o); d = d.sqrMagnitude < .05f ? -f : d.normalized; return (o + d * (away - slow * .01f) + Vector3.Cross(up, d) * away * .4f + up * high, o, fov); }
        switch (n)
        {
            case "四本の刃": return (Map.Memory + new Vector3(1.3f - slow * .03f, .72f, -2.5f), Map.Memory + new Vector3(0, .44f, .2f), 26);
            case "膳": { var o = T("膳").position; return (o + new Vector3(.7f, .8f, -.95f + slow * .01f), o + up * .1f, 36); }
            case "寝床": { var o = Map.Loft + new Vector3(.15f, 2.15f, .3f); return (o + new Vector3(.1f, .35f, -2.9f + slow * .02f), o + up * .15f, 38); }
            case "棚": { var o = T("棚板").position; return (o + new Vector3(.4f, .55f, -1.1f), o, 40); }
            case "火矢": return (me - f * 1.6f + up * 1.7f + r * .9f, Map.Gate + new Vector3(4, 9, -3), 52);
            case "低い屋根": { var o = T("低い屋根").position; return (me - f * .9f + up * 1.9f + r * .7f, o + up * .7f, 30 - Mathf.Min(slow, 4)); }
            case "釜": { var o = T("釜").position; return (o + new Vector3(1.9f, 1.5f, -2.2f + slow * .02f), o + new Vector3(0, .95f, .3f), 42); }
            case "軍議": { var o = R("羅刹").Eye; return (o + R("羅刹").Forward * (2.9f - slow * .03f) - up * .55f + Vector3.Cross(up, R("羅刹").Forward) * .7f, o - up * .15f, 42); }
            case "地図": { var o = T("地図").position; return (o + new Vector3(.25f, 1.9f, -1.35f), o + new Vector3(0, .02f, .1f), 40); }
            case "瓦": { var o = T("花の瓦").position; return (o - f * .3f + up * .5f + r * .22f, o, 38); }
            case "手紙": { var o = T("手紙").position; return (o - f * .42f + up * .28f + r * .1f, o, 40); }
            case "通り過ぎる":
            {   // 白蛇の視線は、アトリを通り過ぎて、石の上で止まる
                var o = R("白蛇");
                var stone = T("白い石").position + up * 1.1f;
                float k = Mathf.SmoothStep(0, 1, (slow - .8f) / 1.6f);
                return (o.Eye - o.Forward * .5f + up * .25f + Vector3.Cross(up, o.Forward) * .35f, Vector3.Lerp(atori.Eye, stone, k), 40);
            }
            case "水の中": return (me + f * .9f + up * .22f - r * .8f, me + up * .55f + f * .1f, 52);
            case "影と爪": { var m = Mirror.Latest ? Mirror.Latest.transform.position : me; var d = Flat(R("白蛇").transform.position - m); d = d.sqrMagnitude < .05f ? f : d.normalized; return (m + d * .6f + Vector3.Cross(up, d) * (2.4f - slow * .02f) + up * 1.35f, m + d * .55f + up * 1.15f, 40); }
            case "二通": { var o = T("二通").position; return (o - f * .5f + up * .55f + r * .12f, o, 40); }
            case "右手": { var h = R("平吉").Hand; var d = R("平吉").Forward; return (h + d * 1.0f + Vector3.Cross(up, d) * -.25f + up * .1f, h, 32); }
            case "車": { var o = T("荷車").position; var d = T("荷車").forward; return (o + d * 1.4f + Vector3.Cross(up, d) * 4.4f + up * 2.0f, o + up * 1.1f, 46); }
            case "幕": { var o = homes["緋の幕"].position; var d = Flat(me - o).normalized; return (o + d * (7 - slow * .1f) + up * 1.3f, o + up * 2.4f, 46); }
            case "逆さ": return (Rope3 + new Vector3(.1f, -3.0f, -4.6f + slow * .03f), Rope3 + new Vector3(.1f, -2.7f, 0), 44);
            case "袖": return Over(T("落ちた袖").position + up * .05f, 1.15f, .85f, 38);
            case "箱": return (Map.Memory + new Vector3(.9f - slow * .02f, 1.3f, -2.1f), Map.Memory + new Vector3(0, .55f, 0), 38);
            case "門の上": { var o = T("櫓の上").position; return (o + new Vector3(.2f, 1.95f, 2.7f - slow * .03f), o + new Vector3(0, .8f, .2f), 46); }
            case "栗": return Over(T("栗").position, 1.0f, .75f, 36);
            case "鉄扉": { var o = homes["鉄扉"].position; return (o + new Vector3(-3.4f, 1.5f, -8 + slow * .05f), o + up * 1.9f, 48); }
            case "覗き穴": { var o = T("鉄扉").position + new Vector3(0, 1.28f, -.16f);   // 扉が持ち上がれば、穴もいっしょに上がる
 return (o + new Vector3(.25f, .05f, -1.0f), o, 34); }
            case "札": { var o = T("札").position; return (o + new Vector3(1.3f - slow * .05f, 1.5f, -2.4f), o + up * 1.15f, 40); }
            case "白砂": return Over(T("白砂").position, 1.0f, 1.25f, 42);
            case "抱える": return (me + new Vector3(2.5f - slow * .03f, 1.9f, 2.3f), me + up * 1.15f, 44);
            case "花の瓦": return Over(T("花の瓦").position, .8f, .75f, 36);
        }
        return Shots9(n, slow);
    }
}
