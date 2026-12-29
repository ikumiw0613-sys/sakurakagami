// 剣戟モーションの要所。時間は秒。攻撃の当たる時間は Combat/SlashAction.cs などの表と合わせる
using System.Collections.Generic;
using UnityEngine;

public static partial class MotionForge
{
    static readonly (string state, string clip)[] States = {
        ("ArmedJump", "armed_jump"), ("ArmedLand", "armed_land"), ("Slash1", "slash1"), ("Slash2", "slash2"), ("Slash3", "slash3"), ("Slash4", "slash4"), ("Slash5", "slash5"), ("IaiStance", "iai_stance"), ("Iai", "iai"),
        ("Draw", "draw"), ("Sheathe", "sheathe"), ("Step", "step"), ("StepBack", "step_back"), ("Guard", "guard"), ("GuardHit", "guard_hit"), ("Parry1", "parry1"), ("Parry2", "parry2"), ("Hurt", "hurt"), ("Down", "down"), ("Execute", "execute"), ("Climb", "armed_run"),
        ("Sit", "sit"), ("Lie", "lie"), ("Reach", "reach") };
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector4 F(float x, float z, float yaw, float lift = 0) => new Vector4(x, z, yaw, lift);
    static Quaternion B(Vector3 blade, Vector3 edge) => Quaternion.LookRotation(blade, edge);

    static IEnumerable<Motion> Motions()
    {
        Motion M(string n, params Key[] k) => new Motion { name = n, keys = new List<Key>(k) }; Motion Loop(string n, params Key[] k) { var m = M(n, k); m.loop = true; return m; }
        // 構え: 右足前の中段
        var st = new Key { hip = V(0, -.055f, -.01f), hipR = V(3, -14, 0), spine = V(4, 6, 0), head = V(2, 0, 0), r = V(.035f, 1.05f, .295f), plane = 4, angle = -30, fr = F(.10f, .17f, 6), fl = F(-.10f, -.21f, -34), toe = new Vector2(6, 0) };
        yield return Loop("armed_idle", st.At(0), st.At(1.1f).With(k => { k.hip.y -= .012f; k.r.y -= .010f; k.spine.x += 1.5f; k.angle = -28; }), st.At(2.4f));
        // 走り・跳躍: 右腕だけ刀を後ろへ流す
        var trail = new Key { r = V(.25f, .96f, -.09f), blade = B(V(.42f, -.30f, -.85f), V(.13f, -.92f, .36f)), elbowR = V(.55f, .1f, -.9f) };
        foreach (var n in new[] { "walk", "run", "jump", "land" }) yield return new Motion { name = "armed_" + n, over = n, loop = n == "walk" || n == "run", keys = new List<Key> { trail } };

        foreach (var m in Slashes(st)) yield return m;

        // 断妖の斬り抜いた姿
        var s5 = st.At(.375f).With(k => { k.arc = true; k.hip = V(0, -.27f, .12f); k.hipR = V(14, -6, 0); k.spine = V(24, 0, 0); k.head = V(6, 0, 0); k.r = V(.01f, .86f, .42f); k.plane = 2; k.angle = 30; k.fr = F(.12f, .42f, 4); k.fl = F(-.13f, -.36f, -30); k.toe = new Vector2(34, 0); });
        // 断妖: 宙で体を丸めて回り、開いて振りかぶり、落ちながら真下へ斬り抜く(ExecuteAction の時刻から .78 秒引いたもの)
        var tuck = st.At(.20f).With(k => { k.hip = V(0, .05f, 0); k.hipR = V(20, 0, 0); k.spine = V(30, 0, 0); k.head = V(24, 0, 0); k.r = V(.12f, 1.08f, .30f); k.plane = 2; k.angle = -70; k.fr = F(.09f, .22f, 0, .62f); k.fl = F(-.09f, .14f, 0, .55f); k.toe = new Vector2(40, 40); });
        var high = st.At(.50f).With(k => { k.hip = V(0, .10f, .02f); k.hipR = V(-8, 0, 0); k.spine = V(-22, 0, 0); k.head = V(20, 0, 0); k.r = V(.02f, 1.75f, -.04f); k.plane = 2; k.angle = -150; k.fr = F(.10f, .20f, 4, .42f); k.fl = F(-.11f, -.34f, -10, .30f); k.toe = new Vector2(48, 24); k.elbowR = V(.9f, .1f, .5f); k.elbowL = V(-.9f, .1f, .5f); });
        yield return M("execute", tuck.At(0).With(k => { k.hipR = V(6, 0, 0); k.spine = V(6, 0, 0); k.fr = F(.09f, .24f, 0, .30f); k.fl = F(-.09f, -.20f, 0, .16f); }), tuck.At(.16f), tuck.At(.34f), high.At(.52f), high.At(.64f).With(k => k.arc = true), s5.At(.76f).With(k => { k.arc = true; k.hip = V(0, .02f, .10f); k.angle = 10; k.r = V(.01f, 1.10f, .44f); k.fr = F(.11f, .34f, 4, .16f); k.fl = F(-.11f, -.30f, -24, .14f); }),
            s5.At(.85f).With(k => { k.arc = true; k.hip.y = -.34f; k.angle = 34; }), s5.At(1.15f).With(k => { k.arc = true; k.hip.y = -.30f; k.angle = 36; }), st.At(1.42f));

        // 居合: 鞘に手をかけて沈む → 左から右へ抜き放つ
        var ia = st.At(0).With(k => { k.sheath = 1; k.hilt = 0; k.onSaya = 1; k.hip = V(-.01f, -.235f, -.02f); k.hipR = V(10, -30, 0); k.spine = V(16, -16, 0); k.head = V(6, 0, 0); k.fr = F(.12f, .34f, 6); k.fl = F(-.13f, -.34f, -46); k.toe = new Vector2(26, 0); k.elbowR = V(.8f, -.4f, .5f); k.elbowL = V(-.8f, .1f, -.7f); });
        yield return Loop("iai_stance", ia.At(0), ia.At(.8f).With(k => { k.hip.y -= .012f; k.spine.x += 2; }), ia.At(1.6f));
        var i2 = st.At(.13f).With(k => { k.arc = true; k.hilt = 0; k.onSaya = 1; k.hip = V(.03f, -.20f, .16f); k.hipR = V(8, 26, 0); k.spine = V(6, 40, -4); k.head = V(3, 8, 0); k.r = V(.31f, 1.27f, .15f); k.plane = -101; k.angle = 94; k.fr = F(.13f, .48f, 10); k.fl = F(-.13f, -.38f, -46); k.toe = new Vector2(32, 0); k.elbowL = V(-.8f, .1f, -.7f); });
        yield return M("iai", ia.At(0), ia.At(.035f).With(k => { k.pull = .22f; k.hipR = V(10, -16, 0); k.spine = V(14, -8, 0); }), i2.At(.085f).With(k => { k.arc = false; k.hipR = V(9, 4, 0); k.spine = V(9, 6, 0); k.r = V(.05f, 1.18f, .42f); k.angle = -8; k.hip.z = .12f; }), i2.At(.13f).With(k => k.arc = true), i2.At(.46f).With(k => { k.arc = true; k.angle = 108; k.r = V(.33f, 1.27f, .08f); }), st.At(.85f));
        // 抜刀と納刀
        var wear = new Key { hip = V(0, -.01f, 0), head = V(2, 0, 0), hilt = 0, sheath = 1, onSaya = 1, fl = F(-.06f, -.02f, -10), fr = F(.08f, .04f, 8), elbowL = V(-.8f, .1f, -.7f), elbowR = V(.8f, -.4f, .5f) };
        yield return M("draw", wear.At(0), wear.At(.12f).With(k => { k.hip = V(0, -.07f, 0); k.hipR = V(4, -18, 0); k.spine = V(6, -10, 0); }), wear.At(.20f).With(k => { k.hip = V(0, -.07f, 0); k.hipR = V(4, 0, 0); k.pull = .26f; }), st.At(.31f).With(k => { k.r = V(.22f, 1.30f, .34f); k.plane = -110; k.angle = 30; k.hilt = 0; k.onSaya = .6f; k.spine = V(2, 16, 0); }), st.At(.52f));
        yield return M("sheathe", st.At(0), st.At(.20f).With(k => { k.hilt = 0; k.r = V(.24f, 1.24f, .28f); k.plane = -60; k.angle = -20; k.l = V(-.16f, 1.02f, .10f); k.hip = V(0, -.04f, 0); }), st.At(.32f).With(k => { k.arc = true; k.hilt = 0; k.r = V(.28f, .98f, .24f); k.plane = -60; k.angle = 62; k.onSaya = 1; k.hip = V(0, -.05f, 0); k.spine = V(5, 10, 0); }), st.At(.50f).With(k => { k.hilt = 0; k.r = V(.27f, .98f, .22f); k.plane = -60; k.angle = 64; k.onSaya = 1; k.hip = V(0, -.04f, 0); k.spine = V(4, 10, 0); }),
            wear.At(.78f).With(k => { k.pull = .30f; k.hipR = V(3, 6, 0); k.spine = V(5, 6, 0); k.head = V(14, -16, 0); }), wear.At(1.10f).With(k => { k.pull = .10f; k.spine = V(5, -2, 0); k.head = V(14, -14, 0); }), wear.At(1.26f).With(k => { k.pull = .045f; k.spine = V(5, -4, 0); k.head = V(10, -8, 0); }), wear.At(1.33f).With(k => { k.spine = V(3, -4, 0); k.head = V(4, 0, 0); }), wear.At(1.60f));
        // 瞬歩
        var back = B(V(.38f, -.22f, -.90f), V(.13f, -.92f, .36f));
        var sp = st.At(0).With(k => { k.hip = V(0, -.21f, .06f); k.hipR = V(26, 8, 0); k.spine = V(16, 6, 0); k.head = V(4, 0, 0); k.hilt = 0; k.r = V(.27f, .98f, -.12f); k.blade = back; k.elbowR = V(.5f, .2f, -.9f); k.l = V(-.24f, 1.00f, -.16f); k.fr = F(.08f, .36f, 0, .07f); k.fl = F(-.08f, -.46f, -6, .12f); k.toe = new Vector2(58, -10); });
        yield return M("step", sp.At(0).With(k => { k.hip = V(0, -.10f, .02f); k.hipR = V(14, 4, 0); k.fr = F(.08f, .16f, 0, .03f); k.fl = F(-.08f, -.20f, -6, .02f); k.toe = new Vector2(20, 0); }), sp.At(.05f), sp.At(.20f).With(k => { k.fr = F(.08f, .42f, 0, .02f); k.toe = new Vector2(64, -6); }), sp.At(.30f).With(k => { k.hip = V(0, -.16f, .02f); k.hipR = V(10, 6, 0); k.spine = V(10, 4, 0); k.fr = F(.10f, .28f, 4); k.fl = F(-.10f, -.26f, -20); k.toe = new Vector2(30, 0); }), st.At(.52f).With(k => { k.hilt = 0; k.l = V(-.22f, .98f, .06f); }));
        var sb = st.At(0).With(k => { k.hip = V(0, -.12f, -.06f); k.hipR = V(-8, -10, 0); k.spine = V(10, 0, 0); k.hilt = 0; k.r = V(.22f, 1.02f, .12f); k.plane = -30; k.angle = 30; k.l = V(-.26f, 1.08f, .12f); k.fr = F(.09f, .34f, 4, .10f); k.fl = F(-.09f, -.20f, -20, .06f); k.toe = new Vector2(36, 20); });
        yield return M("step_back", sb.At(0).With(k => { k.hip.y = -.10f; k.fr = F(.09f, .18f, 4); k.fl = F(-.09f, -.12f, -20); k.toe = Vector2.zero; }), sb.At(.06f), sb.At(.20f), sb.At(.30f).With(k => { k.hip = V(0, -.18f, -.04f); k.hipR = V(6, -12, 0); k.fr = F(.10f, .26f, 4); k.fl = F(-.11f, -.28f, -30); k.toe = new Vector2(10, 0); }), st.At(.52f));
        // 防御と弾き: 刃を横にして左手を峰に添える
        var gd = st.At(0).With(k => { k.hip = V(0, -.10f, -.02f); k.hipR = V(4, -8, 0); k.spine = V(6, 0, 0); k.r = V(.20f, 1.24f, .27f); k.blade = B(V(-.90f, .30f, .20f), V(.20f, .45f, .87f)); k.hilt = 0; k.l = V(-.19f, 1.33f, .27f); k.elbowR = V(.8f, -.6f, -.1f); k.elbowL = V(-.8f, -.6f, 0); });
        yield return Loop("guard", gd.At(0), gd.At(.7f).With(k => { k.hip.y -= .008f; k.r.y -= .006f; k.l.y -= .006f; }), gd.At(1.4f));
        yield return M("guard_hit", gd.At(0), gd.At(.05f).With(k => { k.hip = V(0, -.16f, -.12f); k.hipR = V(-4, -8, 0); k.spine = V(14, 0, 0); k.r = V(.17f, 1.22f, .19f); k.l = V(-.19f, 1.30f, .19f); }), gd.At(.32f));
        yield return M("parry1", gd.At(0), gd.At(.045f).With(k => { k.hip = V(0, -.13f, .05f); k.hipR = V(4, 14, 0); k.spine = V(4, 18, 0); k.r = V(.24f, 1.36f, .32f); k.blade = B(V(-.35f, .86f, .36f), V(.55f, -.12f, .82f)); k.l = V(-.24f, 1.18f, .20f); }), gd.At(.18f).With(k => { k.hip = V(0, -.12f, .03f); k.hipR = V(3, 12, 0); k.spine = V(3, 16, 0); k.r = V(.26f, 1.34f, .28f); k.blade = B(V(-.25f, .92f, .28f), V(.6f, -.08f, .79f)); k.l = V(-.24f, 1.18f, .18f); }), gd.At(.40f));
        yield return M("parry2", gd.At(0), gd.At(.045f).With(k => { k.hip = V(0, -.13f, .05f); k.hipR = V(4, -22, 0); k.spine = V(5, -20, 0); k.hilt = 1; k.r = V(-.05f, 1.24f, .37f); k.blade = B(V(-.62f, .70f, .34f), V(-.72f, -.42f, .55f)); }), gd.At(.18f).With(k => { k.hip = V(0, -.12f, .03f); k.hipR = V(3, -20, 0); k.spine = V(4, -18, 0); k.hilt = 1; k.r = V(-.08f, 1.22f, .34f); k.blade = B(V(-.72f, .62f, .28f), V(-.62f, -.52f, .58f)); }), gd.At(.40f));
        // 被弾と、力尽きて膝をつく
        yield return M("hurt", st.At(0), st.At(.06f).With(k => { k.hip = V(.02f, -.12f, -.12f); k.hipR = V(-14, 18, 5); k.spine = V(-10, 22, 8); k.head = V(16, -12, 0); k.hilt = 0; k.r = V(.30f, 1.05f, .10f); k.plane = -60; k.angle = 40; k.l = V(-.28f, 1.12f, .14f); k.fr = F(.11f, .22f, 12, .03f); k.toe = Vector2.zero; }), st.At(.24f).With(k => { k.hip = V(.01f, -.17f, -.08f); k.hipR = V(12, 12, 2); k.spine = V(18, 12, 4); k.head = V(12, -6, 0); k.hilt = 0; k.r = V(.24f, .98f, .16f); k.plane = -40; k.angle = 42; k.l = V(-.16f, 1.02f, .20f); }), st.At(.52f));
        var kn = st.At(0).With(k => { k.hip = V(0, -.585f, -.06f); k.hipR = V(10, 0, 0); k.spine = V(22, 0, 0); k.head = V(38, 0, 0); k.r = V(.10f, .72f, .34f); k.blade = B(V(-.05f, -1, .06f), V(0, .06f, 1)); k.hilt = .0f; k.l = V(-.10f, .66f, .24f); k.fl = F(-.07f, -.44f, -4, .02f); k.fr = F(.09f, -.44f, 4, .02f); k.toe = new Vector2(62, 62); k.elbowR = V(.8f, 0, -.2f); });
        yield return M("down", st.At(0), st.At(.12f).With(k => { k.hip = V(0, -.10f, -.10f); k.hipR = V(-12, 10, 0); k.spine = V(-12, 10, 0); k.head = V(-10, 0, 0); k.hilt = 0; k.r = V(.28f, 1.10f, .14f); k.plane = -60; k.angle = 20; k.l = V(-.28f, 1.05f, .08f); }), st.At(.42f).With(k => { k.hip = V(0, -.30f, -.02f); k.hipR = V(16, 0, 0); k.spine = V(18, 0, 0); k.head = V(20, 0, 0); k.hilt = 0; k.r = V(.16f, 1.00f, .32f); k.blade = kn.blade; k.l = V(-.18f, .90f, .22f); k.fl = F(-.08f, -.34f, -8, .03f); k.fr = F(.10f, .02f, 6); k.toe = new Vector2(56, 0); }), kn.At(.74f).With(k => { k.hip.y = -.60f; k.spine.x = 30; }), kn.At(1.0f), kn.At(1.6f).With(k => k.head = V(44, 0, 0)));
        // 暮らしの動き(序章): 正座、仰向けに寝る、鏡へ手をのばす。手には何も持たない
        Motion Bare(Motion m) { m.bare = true; return m; }
        var flat = B(V(0, 0, 1), V(1, 0, 0));
        var sit = new Key { hip = V(0, -.70f, -.10f), hipR = V(2, 0, 0), spine = V(3, 0, 0), head = V(6, 0, 0), hilt = 0, r = V(.09f, .37f, .06f), l = V(-.09f, .37f, .06f), blade = B(V(-.45f, -.35f, .80f), V(.1f, -.95f, -.28f)), elbowR = V(.9f, -.1f, -.6f), elbowL = V(-.9f, -.1f, -.6f), fl = F(-.07f, -.26f, 6, -.02f), fr = F(.07f, -.26f, -6, -.02f), toe = new Vector2(84, 84) };
        yield return Bare(Loop("sit", sit.At(0), sit.At(1.7f).With(k => { k.spine.x += 1.4f; k.head.x -= 1; k.hip.y -= .004f; }), sit.At(3.6f)));
        var lie = new Key { hip = V(0, -.80f, 0), hipR = V(-90, 0, 0), spine = V(0, 0, 0), head = V(-84, 0, 0), hilt = 0, r = V(.24f, .10f, -.02f), l = V(-.24f, .10f, -.02f), blade = flat, elbowR = V(1, .2f, 0), elbowL = V(-1, .2f, 0), fl = F(-.08f, 1.05f, -8, .02f), fr = F(.08f, 1.05f, 8, .02f), toe = new Vector2(-70, -70) };
        yield return Bare(Loop("lie", lie.At(0), lie.At(1.9f).With(k => k.spine.x += 1.2f), lie.At(4.0f)));
        var stand = new Key { hip = V(0, -.01f, 0), head = V(2, 0, 0), hilt = 0, r = V(.21f, .80f, .06f), l = V(-.21f, .80f, .06f), blade = B(V(0, -1, .1f), V(1, 0, 0)), fl = F(-.06f, 0, -8), fr = F(.07f, .02f, 8) };
        var touch = stand.At(1.1f).With(k => { k.hip = V(0, -.02f, .05f); k.hipR = V(4, -8, 0); k.spine = V(5, -14, 0); k.head = V(2, 0, 0); k.r = V(.06f, 1.36f, .46f); k.blade = B(V(0, .95f, .3f), V(-1, 0, 0)); k.elbowR = V(.6f, -.8f, 0); k.toe = new Vector2(8, 0); });
        yield return Bare(M("reach", stand.At(0), touch.At(1.0f), touch.At(4.0f).With(k => k.r.z += .02f)));
    }
}
