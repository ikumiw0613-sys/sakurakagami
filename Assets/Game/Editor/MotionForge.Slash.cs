// 通常攻撃の5段。時間は秒で、当たる時間・次へ移れる時間は Combat/SlashAction.cs の表と合わせる
//   どの段も「顔 → 前足 → 腰 → 胸 → 手 → 切っ先」の順に動き出し、前の段の、次へ移れる瞬間の姿から始める
//   足は、踏み込む体の下で地面に留める(Plant)。踏み込まずに振ったときの版も同じ要所から焼き、ゲームでは進んだ距離に合わせて混ぜる
using System.Collections.Generic;
using UnityEngine;

public static partial class MotionForge
{
    static Plant On(float a, float b, float x, float z, float yaw, float toe = 0, float lift = 0, float? toe2 = null, float? yaw2 = null, float air = 0) => new Plant { air = air, a = a, b = b, x = x, z = z, yaw = yaw, yaw2 = yaw2 ?? yaw, toe = toe, toe2 = toe2 ?? toe, lift = lift };
    static Plant Stay(Vector4 f, float toe, float until, float toe2, float? yaw2 = null) => On(0, until, f.x, f.y, f.z, toe, 0, toe2, yaw2);

    static IEnumerable<Motion> Slashes(Key st)
    {
        Vector3 up = V(.9f, .1f, .5f), upL = V(-.9f, .1f, .5f);
        Motion M(string n, float next, float from, float to, float far, float lead, Plant[] left, Plant[] right, params Key[] k) => new Motion { name = n, next = next, from = from, to = to, far = far, lead = lead, left = left, right = right, keys = new List<Key>(k) };

        // 1 袈裟: 右上から左下。右足を大きく踏み出し、右足に乗って止まる
        var s1 = M("slash1", .25f, .05f, .18f, 1.0f, .016f,
            new[] { Stay(st.fl, st.toe.x, .080f, 46), On(.205f, .38f, -.11f, -.34f, -40, 40, .05f, 30), On(.56f, .62f, -.10f, -.21f, -34, 6, .03f) },
            new[] { Stay(st.fr, 0, .030f, 8), On(.160f, .42f, .10f, .37f, 4, -6, .09f, 0), On(.60f, .62f, .10f, .17f, 6, 0, .03f) },
            st.At(0),
            st.At(.045f).With(k => { k.hip = V(.02f, -.075f, -.045f); k.hipR = V(1, 14, 0); k.spine = V(-2, 20, -3); k.head = V(3, 0, 0); k.r = V(.13f, 1.29f, .15f); k.plane = 42; k.angle = -84; k.elbowR = V(.9f, -.2f, -.2f); k.elbowL = V(-.6f, -.3f, .5f); }),
            st.At(.088f).With(k => { k.arc = true; k.hip = V(.02f, -.06f, -.01f); k.hipR = V(-1, 24, 0); k.spine = V(-8, 32, -6); k.head = V(5, 0, 0); k.r = V(.17f, 1.46f, -.02f); k.plane = 42; k.angle = -126; k.elbowR = V(.9f, .1f, -.3f); k.elbowL = V(-.6f, -.2f, .6f); }),
            st.At(.128f).With(k => { k.arc = true; k.hip = V(.01f, -.10f, .07f); k.hipR = V(5, 2, 0); k.spine = V(6, 8, 0); k.head = V(3, 0, 0); k.r = V(.07f, 1.30f, .34f); k.plane = 42; k.angle = -40; k.elbowR = V(.8f, -.4f, -.2f); k.elbowL = V(-.7f, -.4f, .2f); }),
            st.At(.158f).With(k => { k.arc = true; k.hip = V(-.01f, -.14f, .11f); k.hipR = V(8, -16, 0); k.spine = V(13, -14, 3); k.r = V(-.04f, 1.14f, .40f); k.plane = 42; k.angle = 28; }),
            st.At(.196f).With(k => { k.arc = true; k.hip = V(-.02f, -.17f, .13f); k.hipR = V(9, -30, 0); k.spine = V(18, -32, 6); k.head = V(1, 0, 0); k.r = V(-.18f, .96f, .25f); k.plane = 42; k.angle = 84; }),
            st.At(.270f).With(k => { k.arc = true; k.hip = V(-.02f, -.185f, .13f); k.hipR = V(9, -33, 0); k.spine = V(19, -36, 7); k.head = V(1, 0, 0); k.r = V(-.21f, .92f, .17f); k.plane = 42; k.angle = 97; }),
            st.At(.360f).With(k => { k.arc = true; k.hip = V(-.02f, -.165f, .11f); k.hipR = V(8, -31, 0); k.spine = V(16, -32, 6); k.r = V(-.20f, .94f, .18f); k.plane = 42; k.angle = 95; }),
            st.At(.62f));
        yield return s1;

        // 2 横薙ぎ: 左から右へ、右手一本で。左足を踏みかえ、左手は柄を離れて後ろへ残る
        var k2 = Take(s1, .25f);
        var s2 = M("slash2", .25f, .045f, .17f, .8f, .014f,
            new[] { Stay(k2.fl, k2.toe.x, .025f, 40), On(.145f, .40f, -.11f, .24f, -14, -4, .08f, 0), On(.58f, .64f, -.10f, -.21f, -34, 6, .05f) },
            new[] { Stay(k2.fr, 0, .100f, 26, 14), On(.205f, .36f, .13f, -.20f, 34, 34, .03f, 26), On(.52f, .64f, .10f, .17f, 6, 0, .05f) },
            k2,
            k2.At(.040f).With(k => { k.hip = V(-.03f, -.17f, .06f); k.hipR = V(8, -36, 0); k.spine = V(13, -40, 5); k.r = V(-.24f, 1.02f, .13f); k.blade = Body.Blade(-128, -124); k.elbowR = V(.6f, -.5f, .3f); }),
            st.At(.074f).With(k => { k.hip = V(-.03f, -.15f, .05f); k.hipR = V(6, -34, 0); k.spine = V(9, -42, 5); k.r = V(-.25f, 1.14f, .13f); k.plane = -103; k.angle = -116; k.elbowR = V(.5f, -.5f, .7f); }),
            st.At(.108f).With(k => { k.arc = true; k.hip = V(-.01f, -.13f, .09f); k.hipR = V(5, -10, 0); k.spine = V(7, -20, 2); k.r = V(-.13f, 1.18f, .34f); k.plane = -103; k.angle = -56; k.hilt = .55f; k.l = V(-.24f, 1.06f, .24f); k.elbowR = V(.5f, -.5f, .5f); }),
            st.At(.134f).With(k => { k.arc = true; k.hip = V(.01f, -.12f, .11f); k.hipR = V(5, 10, 0); k.spine = V(6, 6, 0); k.r = V(.05f, 1.20f, .43f); k.plane = -103; k.angle = 3; k.hilt = 0; k.l = V(-.33f, 1.06f, .12f); }),
            st.At(.166f).With(k => { k.arc = true; k.hip = V(.03f, -.12f, .11f); k.hipR = V(5, 26, 0); k.spine = V(5, 30, -3); k.head = V(2, 4, 0); k.r = V(.24f, 1.20f, .31f); k.plane = -103; k.angle = 72; k.hilt = 0; k.l = V(-.38f, 1.06f, -.06f); }),
            st.At(.200f).With(k => { k.arc = true; k.hip = V(.03f, -.13f, .10f); k.hipR = V(5, 32, 0); k.spine = V(5, 42, -5); k.head = V(2, 6, 0); k.r = V(.33f, 1.18f, .13f); k.plane = -103; k.angle = 106; k.hilt = 0; k.l = V(-.38f, 1.08f, -.16f); k.elbowL = V(-.6f, -.2f, -.8f); }),
            st.At(.275f).With(k => { k.arc = true; k.hip = V(.03f, -.14f, .09f); k.hipR = V(5, 34, 0); k.spine = V(5, 45, -5); k.head = V(2, 6, 0); k.r = V(.34f, 1.16f, .07f); k.plane = -103; k.angle = 116; k.hilt = 0; k.l = V(-.38f, 1.06f, -.17f); k.elbowL = V(-.6f, -.2f, -.8f); }),
            st.At(.360f).With(k => { k.arc = true; k.hip = V(.03f, -.13f, .08f); k.hipR = V(5, 30, 0); k.spine = V(5, 40, -4); k.head = V(2, 5, 0); k.r = V(.33f, 1.14f, .08f); k.plane = -103; k.angle = 114; k.hilt = 0; k.l = V(-.36f, 1.04f, -.12f); k.elbowL = V(-.6f, -.2f, -.8f); }),
            st.At(.500f).With(k => { k.hip = V(.01f, -.08f, .02f); k.hipR = V(4, 4, 0); k.spine = V(5, 14, 0); k.r = V(.20f, 1.06f, .24f); k.plane = -60; k.angle = 20; k.hilt = .35f; k.l = V(-.14f, 1.00f, .22f); }),
            st.At(.64f));
        yield return s2;

        // 3 切り上げ: 右下から左上。深く沈んで左手を添え直し、膝と腰の伸びで斬り上げる
        var k3 = Take(s2, .25f);
        var s3 = M("slash3", .28f, .05f, .19f, 1.0f, .016f,
            new[] { Stay(k3.fl, 0, .110f, 40), On(.215f, .42f, -.11f, -.24f, -34, 42, .04f, 24), On(.62f, .68f, -.10f, -.21f, -34, 6, .03f) },
            new[] { Stay(k3.fr, k3.toe.y, .035f, 40), On(.150f, .46f, .10f, .30f, 4, -4, .08f, 0), On(.64f, .68f, .10f, .17f, 6, 0, .03f) },
            k3,
            k3.At(.045f).With(k => { k.hip = V(.04f, -.23f, .03f); k.hipR = V(12, 36, 0); k.spine = V(16, 40, -7); k.head = V(-4, 2, 0); k.r = V(.31f, .97f, .02f); k.blade = B(V(.75f, -.30f, -.60f), V(-.20f, -.95f, .20f)); k.pass = true; k.hilt = .1f; k.l = V(-.20f, .92f, .10f); k.elbowL = V(-.8f, -.4f, -.5f); }),
            st.At(.086f).With(k => { k.hip = V(.04f, -.29f, .03f); k.hipR = V(14, 32, 0); k.spine = V(20, 34, -7); k.head = V(-8, 0, 0); k.r = V(.25f, .85f, .06f); k.plane = 152; k.angle = -114; k.hilt = .9f; k.l = V(.06f, .88f, .16f); k.elbowR = V(.8f, -.3f, -.6f); k.elbowL = V(-.8f, -.5f, -.2f); }),
            st.At(.118f).With(k => { k.arc = true; k.hip = V(.03f, -.24f, .07f); k.hipR = V(9, 18, 0); k.spine = V(12, 18, -4); k.head = V(-8, 0, 0); k.r = V(.19f, .93f, .27f); k.plane = 152; k.angle = -58; }),
            st.At(.146f).With(k => { k.arc = true; k.hip = V(.01f, -.13f, .09f); k.hipR = V(2, -2, 0); k.spine = V(1, -2, 0); k.head = V(-7, 0, 0); k.r = V(.07f, 1.13f, .42f); k.plane = 152; k.angle = 0; k.elbowR = V(.7f, -.5f, .1f); k.elbowL = V(-.7f, -.5f, .1f); }),
            st.At(.178f).With(k => { k.arc = true; k.hip = V(-.01f, -.01f, .09f); k.hipR = V(-4, -18, 0); k.spine = V(-10, -18, 2); k.head = V(-6, 0, 0); k.r = V(-.04f, 1.38f, .35f); k.plane = 152; k.angle = 66; k.elbowR = V(.6f, 0, .5f); k.elbowL = V(-.8f, -.3f, .4f); }),
            st.At(.212f).With(k => { k.arc = true; k.hip = V(-.02f, .035f, .08f); k.hipR = V(-7, -26, 0); k.spine = V(-16, -28, 3); k.head = V(-6, 0, 0); k.r = V(-.11f, 1.54f, .19f); k.plane = 152; k.angle = 106; k.elbowR = V(.6f, .1f, .5f); k.elbowL = V(-.8f, -.2f, .4f); }),
            st.At(.300f).With(k => { k.arc = true; k.hip = V(-.02f, .025f, .07f); k.hipR = V(-7, -28, 0); k.spine = V(-17, -31, 3); k.head = V(-5, 0, 0); k.r = V(-.13f, 1.56f, .12f); k.plane = 152; k.angle = 119; k.elbowR = V(.6f, .1f, .5f); k.elbowL = V(-.8f, -.2f, .4f); }),
            st.At(.390f).With(k => { k.arc = true; k.hip = V(-.02f, -.01f, .06f); k.hipR = V(-5, -26, 0); k.spine = V(-13, -28, 3); k.head = V(-3, 0, 0); k.r = V(-.12f, 1.51f, .14f); k.plane = 152; k.angle = 115; k.elbowR = V(.6f, .1f, .5f); k.elbowL = V(-.8f, -.2f, .4f); }),
            st.At(.68f));
        yield return s3;

        // 4 回転薙ぎ: 左へ一回転。右足を軸に背を見せて回り、左足へ軸を移して右足で踏み込む。顔は、体より後まで敵を見て、体より先に敵へ戻る
        var k4 = Take(s3, .28f);
        var s4 = M("slash4", .36f, .065f, .31f, 1.2f, 0,
            new[] { Stay(k4.fl, k4.toe.x, .050f, 44), On(.185f, .50f, -.12f, -.30f, -196, 30, .10f, 28, -398), On(.72f, .80f, -.10f, -.21f, -394, 6, .03f) },
            new[] { Stay(k4.fr, 0, .165f, 34, -150), On(.305f, .60f, .13f, .32f, -354, -4, .11f, 0, -358), On(.76f, .80f, .10f, .17f, -354, 0, .03f) },
            k4,
            st.At(.055f).With(k => { k.turn = -6; k.hip = V(-.01f, -.06f, .05f); k.hipR = V(0, 0, 0); k.spine = V(-4, 6, 0); k.head = V(0, 4, 0); k.r = V(.05f, 1.46f, .16f); k.blade = B(V(.26f, .66f, -.70f), V(.62f, .42f, .66f)); k.pass = true; k.elbowR = V(.9f, 0, 0); k.elbowL = V(-.7f, -.1f, .5f); }),
            st.At(.105f).With(k => { k.turn = -32; k.hip = V(.01f, -.17f, .03f); k.hipR = V(6, 26, 0); k.spine = V(6, 40, -4); k.head = V(2, 30, 0); k.r = V(.25f, 1.20f, .06f); k.plane = 97; k.angle = -124; k.elbowR = V(.8f, -.3f, -.5f); k.elbowL = V(-.4f, -.5f, .8f); }),
            st.At(.160f).With(k => { k.arc = true; k.turn = -132; k.hip = V(.01f, -.13f, .04f); k.hipR = V(5, 20, 0); k.spine = V(5, 32, -3); k.head = V(2, 44, 0); k.r = V(.21f, 1.18f, .24f); k.plane = 97; k.angle = -98; k.elbowL = V(-.5f, -.5f, .6f); }),
            st.At(.220f).With(k => { k.arc = true; k.turn = -246; k.hip = V(0, -.11f, .05f); k.hipR = V(4, 10, 0); k.spine = V(4, 14, 0); k.head = V(2, -52, 0); k.r = V(.11f, 1.15f, .38f); k.plane = 97; k.angle = -56; }),
            st.At(.275f).With(k => { k.arc = true; k.turn = -328; k.hip = V(-.01f, -.15f, .08f); k.hipR = V(6, -8, 0); k.spine = V(6, -10, 2); k.head = V(2, -32, 0); k.r = V(-.01f, 1.13f, .42f); k.plane = 97; k.angle = 8; }),
            st.At(.325f).With(k => { k.arc = true; k.turn = -358; k.hip = V(-.02f, -.20f, .11f); k.hipR = V(8, -26, 0); k.spine = V(10, -32, 5); k.head = V(2, -2, 0); k.r = V(-.19f, 1.11f, .27f); k.plane = 97; k.angle = 78; }),
            st.At(.385f).With(k => { k.arc = true; k.turn = -360; k.hip = V(-.02f, -.215f, .11f); k.hipR = V(8, -31, 0); k.spine = V(11, -38, 6); k.r = V(-.23f, 1.09f, .18f); k.plane = 97; k.angle = 94; }),
            st.At(.500f).With(k => { k.arc = true; k.turn = -360; k.hip = V(-.02f, -.18f, .09f); k.hipR = V(7, -29, 0); k.spine = V(9, -33, 5); k.r = V(-.22f, 1.08f, .19f); k.plane = 97; k.angle = 91; }),
            st.At(.80f).With(k => k.turn = -360));
        yield return s4;

        // 5 唐竹割り: 回った勢いを沈んで受け、両手で頭上へ振りかぶって跳ぶ。頂点でひと息止まり、体ごと落ちて真下へ
        var k5 = Take(s4, .36f); k5.fl.z += 360; k5.fr.z += 360;
        var s5 = M("slash5", .60f, .145f, .39f, 1.8f, .012f,
            new[] { Stay(k5.fl, k5.toe.x, .125f, 58), On(.215f, .285f, -.09f, -.10f, -14, 48, .02f, 44, air: .26f), On(.385f, .74f, -.13f, -.38f, -30, 40, 0, 34), On(.94f, 1.0f, -.10f, -.21f, -34, 6, .03f) },
            new[] { Stay(k5.fr, 0, .110f, 44), On(.200f, .270f, .09f, .17f, 4, 26, .02f, 16, air: .36f), On(.355f, .80f, .12f, .40f, 4, -8, 0, 0), On(.98f, 1.0f, .10f, .17f, 6, 0, .03f) },
            k5,
            k5.At(.065f).With(k => { k.hip = V(-.02f, -.29f, .06f); k.hipR = V(13, -24, 0); k.spine = V(20, -28, 4); k.head = V(-6, 0, 0); k.r = V(-.20f, 1.04f, .22f); k.blade = Body.Blade(110, 104); }),
            st.At(.115f).With(k => { k.hip = V(-.01f, -.10f, .05f); k.hipR = V(2, -10, 0); k.spine = V(-2, -10, 1); k.head = V(0, 0, 0); k.r = V(-.08f, 1.38f, .26f); k.blade = B(V(-.50f, .64f, -.58f), V(-.40f, .43f, .81f)); k.pass = true; k.elbowR = V(.9f, -.1f, .4f); k.elbowL = V(-.9f, -.1f, .4f); }),
            st.At(.185f).With(k => { k.hip = V(0, .19f, .01f); k.hipR = V(-7, 0, 0); k.spine = V(-18, 0, 0); k.head = V(10, 0, 0); k.r = V(.02f, 1.73f, .01f); k.plane = 2; k.angle = -132; k.elbowR = up; k.elbowL = upL; }),
            st.At(.262f).With(k => { k.arc = true; k.hip = V(0, .225f, .02f); k.hipR = V(-8, 0, 0); k.spine = V(-23, 0, 0); k.head = V(13, 0, 0); k.r = V(.02f, 1.77f, -.03f); k.plane = 2; k.angle = -146; k.elbowR = up; k.elbowL = upL; }),
            st.At(.302f).With(k => { k.arc = true; k.hip = V(0, .12f, .06f); k.hipR = V(0, 0, 0); k.spine = V(-6, 0, 0); k.head = V(8, 0, 0); k.r = V(.02f, 1.62f, .24f); k.plane = 2; k.angle = -104; k.elbowR = V(.8f, -.2f, .3f); k.elbowL = V(-.8f, -.2f, .3f); }),
            st.At(.336f).With(k => { k.arc = true; k.hip = V(0, -.07f, .10f); k.hipR = V(9, -2, 0); k.spine = V(12, 0, 0); k.head = V(6, 0, 0); k.r = V(.01f, 1.26f, .45f); k.plane = 2; k.angle = -38; }),
            st.At(.372f).With(k => { k.arc = true; k.hip = V(0, -.30f, .13f); k.hipR = V(16, -5, 0); k.spine = V(27, 0, 0); k.head = V(2, 0, 0); k.r = V(.01f, .84f, .42f); k.plane = 2; k.angle = 33; }),
            st.At(.415f).With(k => { k.arc = true; k.hip = V(0, -.37f, .13f); k.hipR = V(18, -6, 0); k.spine = V(30, 0, 0); k.head = V(0, 0, 0); k.r = V(.01f, .79f, .40f); k.plane = 2; k.angle = 36; }),
            st.At(.520f).With(k => { k.arc = true; k.hip = V(0, -.335f, .12f); k.hipR = V(16, -6, 0); k.spine = V(27, 0, 0); k.head = V(-2, 0, 0); k.r = V(.01f, .81f, .40f); k.plane = 2; k.angle = 35; }),
            st.At(.660f).With(k => { k.arc = true; k.hip = V(0, -.315f, .12f); k.hipR = V(15, -6, 0); k.spine = V(25, 0, 0); k.head = V(-2, 0, 0); k.r = V(.01f, .82f, .40f); k.plane = 2; k.angle = 34; }),
            st.At(1.0f));
        yield return s5;
    }
}
