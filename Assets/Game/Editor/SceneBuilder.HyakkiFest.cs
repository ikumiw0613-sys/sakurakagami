// 第三章・第十二幕と第十三幕のシーン: 祭りの屋台と提灯、石垣、丘の池と大鯉、物干し竿、城の裏の百段、上の宮の鏡と池、新しい人物
//   名前は HyakkiStory の T(名前)・R(名前)・Use(名前) と同じ。石垣と丘は、地形を見て決まった順に探す(乱数は使わない)
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
using Map = HyakkiMap; using Bone = UnityEngine.HumanBodyBones;
public static partial class SceneBuilder
{
    const string FestGoals = " home yukata cord street pin clasp tryon wrap seat dance anchorPond apart flipPond mochi peek write mio palms pole turnmap tile3 crane steps moon wipe quell3 torii tie anchorTop down flipTop untie slope";
    const string FestTips = " street dance pond apart2 down flipTop";
    const string FestKeys = " yukata cord clasp tryon wrap stomp mochi peek write palms turnmap wipe quell3 readmap tie untie";

    static Vector3 wallAt, hillAt, hillWay;
    static readonly Vector3[] UpLine = { Map.UpFoot, Map.UpA, Map.UpB, Map.UpTop };

    /// <summary>祭りと旅立ちの場所に重なる草木を除く。植える順は変えない</summary>
    static bool InFest(Vector3 p)
    {
        var q = V2(p); bool Near(Vector3 c, float r) => (V2(c) - q).magnitude < r;
        for (int i = 0; i < 3; i++) if (Segment(q, V2(UpLine[i]), V2(UpLine[i + 1]), out _) < 3.8f) return true;
        return Near(hillAt, 12) || Near(wallAt, 5) || Near(Map.UpPond, 4) || Near(Map.UpPine, 4) || Segment(q, V2(Map.UpSlope), V2(Map.UpSlopeEnd), out _) < 2.6f || Segment(q, V2(hillAt), V2(hillAt - hillWay * 14), out _) < 4;
    }

    /// <summary>草木を植える前に、場所を決め、石段を組む</summary>
    static void FestLand()
    {
        Collider[] Things(Vector3 p, float r) => Physics.OverlapSphere(p, r, 1, QueryTriggerInteraction.Ignore).Where(c => !c.name.StartsWith("hyakki_ground")).ToArray();
        // 踊りの輪に掛かる家だけを除く
        var tower = OnLand(new Vector3(13, 0, 6.5f)); string[] houses = { "家", "二階屋", "三階屋", "高床", "蔵" };
        for (int a = 0; a < 360; a += 15) foreach (var c in Things(tower + Quaternion.Euler(0, a, 0) * Vector3.forward * 3.9f + Vector3.up * 1.2f, .7f)) { if (c && houses.Contains(c.name)) { Debug.Log($"SAKURA 祭りの輪に掛かる家を除く: {c.name} {c.transform.position}"); UnityEngine.Object.DestroyImmediate(c.gameObject); } else if (c) Debug.LogWarning($"SAKURA 祭りの輪に掛かる物: {c.name} {c.transform.position}"); }
        Physics.SyncTransforms();
        // 広場の裏の石垣: 広場から見通せて、家のない所
        bool found = false;
        for (float r = 18; r < 34 && !found; r += 1) for (int a = 0; a < 360 && !found; a += 6)
        {
            var d = Quaternion.Euler(0, a, 0) * Vector3.forward; var p = OnLand(d * r); if (RoadAt(V2(p)).bare < 2.2f || Mathf.Abs(p.y - 24) > 1.2f || (V2(p) - V2(tower)).magnitude < 9 || Things(p + Vector3.up * 1.4f, 2.6f).Length > 0) continue;
            var front = OnLand(p - d * 4); if (Things(front + Vector3.up * 1.4f, 1.2f).Length > 0) continue; var eye = OnLand(d * 8) + Vector3.up * 1.2f; var to = front + Vector3.up * 1.2f - eye; if (Physics.SphereCast(eye, .5f, to.normalized, out _, to.magnitude, 1, QueryTriggerInteraction.Ignore)) continue;
            wallAt = p; found = true;
        }
        if (!found) throw new Exception("石垣を置ける所がありません");
        // 丘: 里のまわりの、道から外れた、高くて平らな所
        float best = float.MaxValue;
        for (float r = 40; r < 86; r += 3) for (int a = 0; a < 360; a += 5)
        {
            var p = OnLand(Quaternion.Euler(0, a, 0) * Vector3.forward * r); if (p.y < 27 || RoadAt(V2(p)).away < 5 || RiverAway(V2(p)) < 38 || Things(p + Vector3.up * 2, 6).Length > 0) continue;
            float lo = 99, hi = -99; for (int b = 0; b < 360; b += 45) { float y = Land3(p.x + Mathf.Sin(b * Mathf.Deg2Rad) * 3, p.z + Mathf.Cos(b * Mathf.Deg2Rad) * 3); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            foreach (int way in new[] { 0, 45, 90, 135, 180, 225, 270, 315 })
            {
                var d = Quaternion.Euler(0, way, 0) * Vector3.forward; var back = OnLand(p - d * 7.6f); if (Things(back + Vector3.up * 1.4f, 1).Length > 0) continue;
                float score = (hi - lo) * 3 + Mathf.Abs(back.y - p.y) * 1.5f - Mathf.Min(p.y, 36) * .05f; if (score < best) { best = score; hillAt = p; hillWay = d; }
            }
        }
        if (best == float.MaxValue) throw new Exception("丘にできる所がありません");
        Debug.Log($"SAKURA 祭りの石垣 {wallAt} 丘 {hillAt} 向き {hillWay} 起伏 {best:F2}");

        // 城の裏から上の宮へ、三つに折れた百段。組み方は峠の石段と同じ
        int[] count = { 30, 35, 35 };
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = OnLand(UpLine[k]), b = OnLand(UpLine[k + 1]); var d = new Vector3(b.x - a.x, 0, b.z - a.z); float len = d.magnitude, high = b.y - a.y, poke = 0; int N = count[k]; var f = new MeshForge();
            for (int i = 0; i < N; i++) { float rise = high / N; f.Box(new Vector3((i * 37 % 5 - 2) * .012f, rise * (i + 1) - .32f, len * (i + .5f) / N), new Vector3(4.1f, .7f, len / N + .02f), Color.Lerp(Stone, C(.34f, .36f, .30f), (i * 13 % 7) * .09f)); var at = Vector3.Lerp(a, b, (i + .5f) / N); poke = Mathf.Max(poke, Land3(at.x, at.z) - at.y); }
            f.Box(new Vector3(0, high - .3f, len), new Vector3(4.6f, .7f, 3.2f), Stone);   // 曲がり角の踊り場
            var g = MeshObj("上の百段" + (k + 1), Save(f.Make(), "hyakki_up_steps" + k), mats["hyakki_stone"]); g.transform.SetParent(town, true); g.transform.SetPositionAndRotation(a + Vector3.up * .05f, Quaternion.LookRotation(d)); float pitch = Mathf.Atan2(high, len) * Mathf.Rad2Deg, slope = Mathf.Sqrt(len * len + high * high);
            var ramp = Node("石段の当たり", g.transform); ramp.transform.localPosition = new Vector3(0, high / 2 + .02f, len / 2); ramp.transform.localRotation = Quaternion.Euler(-pitch, 0, 0); Box(ramp, new Vector3(0, -.15f, 0), new Vector3(4.2f, .3f, slope + .5f)); var flat = Node("踊り場の当たり", g.transform); flat.transform.localPosition = new Vector3(0, high - .1f, len); Box(flat, Vector3.zero, new Vector3(4.6f, .3f, 3.2f));
            Debug.Log($"SAKURA 上の百段 {k + 1}: 長さ {len:F1} 高さ {high:F1} 地面の出 {poke:F2}");
        }
    }

    // ---- 部品 ----
    /// <summary>絵を貼った札。-z を向く</summary>
    static Transform Sheet3(string n, string tex, float w, float h, Transform par)
    {
        var m = new Mesh(); m.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2), new Vector3(w / 2, -h / 2) }); m.SetNormals(Enumerable.Repeat(Vector3.back, 4).ToList()); m.SetColors(Enumerable.Repeat(Color.white, 4).ToList()); m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.RecalculateBounds();
        var g = MeshObj(n, Save(m, "hyakki_" + tex), Mat("hyakki_" + tex, "Environment", ("_MainTex", Tex("ui_hyakki_" + tex) ?? throw new Exception("絵がありません: " + tex)), ("_Rim", 0f), ("_Soft", .2f), ("_Cull", 0f))); g.transform.SetParent(par, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return g.transform;
    }
    static Transform Shared3(string file, Transform par) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(G + "Meshes/hyakki_" + file + ".asset") ?? throw new Exception("形がありません: " + file); var g = MeshObj(file, m, mats["hyakki_plain"]).transform; g.SetParent(par, false); g.localPosition = Vector3.zero; g.localRotation = Quaternion.identity; return g; }
    static void Maple3(MeshForge f, Vector3 p, float s, Color c) { for (int i = 0; i < 5; i++) { var q = Quaternion.Euler(0, -70 + i * 35, 0); var tip = p + q * new Vector3(0, 0, s * (i == 2 ? 1 : .82f)); var side = q * new Vector3(s * .2f, 0, s * .36f); var other = q * new Vector3(-s * .2f, 0, s * .36f); f.Tri(p, p + other, tip, c); f.Tri(p, tip, p + side, c); f.Tri(p, tip, p + other, c); f.Tri(p, p + side, tip, c); } }
    /// <summary>二体で使い回す着物の模様入りの浴衣(畳んで置く形)。+z が裾</summary>
    static void Yukata3(MeshForge f, Color cloth, Color mark, Color obi) { f.Box(new Vector3(0, .02f, .05f), new Vector3(.42f, .035f, .95f), cloth); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .36f, .018f, -.28f), new Vector3(.34f, .03f, .3f), cloth); f.Box(new Vector3(0, .04f, -.05f), new Vector3(.44f, .03f, .12f), obi); for (int i = 0; i < 7; i++) Maple3(f, new Vector3((i * 37 % 5 - 2) * .075f, .041f, -.34f + i * .12f), .06f, mark); for (int i = 0; i < 8; i++) f.Box(new Vector3(.2f, .04f, -.36f + i * .11f), new Vector3(.008f, .004f, .05f), White); }

    static void HyakkiFest(HyakkiStory o, PlayerController pc)
    {
        Color brown = C(.34f, .20f, .12f), black = C(.09f, .08f, .11f), grey = C(.62f, .62f, .64f), navy = C(.14f, .18f, .38f), amber = C(.92f, .66f, .18f), crimson = C(.78f, .16f, .10f), straw = C(.78f, .64f, .36f), glow = C(1, .74f, .34f), koi = C(.95f, .44f, .22f); Vector3 up = Vector3.up;

        // ---- 人物(すべて仮の体。正式なモデルは PuppetActor の formal へ) ----
        var roles = o.roles.ToList(); PuppetActor Role(string name, string id, float tall, Garb g) { var a = Puppet(pc, taleHome, name, id, tall, g, null, false, true); roles.Add(new HyakkiStory.Role { name = name, who = a }); return a; }
        Color[] hair = { brown, grey, black, White }, robe = { C(.50f, .30f, .34f), C(.34f, .42f, .30f), C(.30f, .34f, .48f), C(.52f, .44f, .30f) }; float[] tall = { 1.02f, .98f, 1.0f, .92f }; string[] names = { "おかみさん", "おかみさん二", "おかみさん三", "おかみさん四" };
        for (int i = 0; i < 4; i++) { int k = i; Role(names[i], "matron" + (i + 1), tall[i], new Garb { hair = hair[i], robe = robe[i], trim = White, sash = robe[(i + 2) % 4], skirt = true, girth = i == 0 ? 1.25f : 1.05f, extra = (f, at, on) => { Bun(f, at, on, hair[k]); Apron(f, at, on, k == 2 ? C(.80f, .84f, .88f) : White); if (k % 2 == 0) Band(f, at, on, White); else Ears(f, at, on, brown, 1); } }); }
        Role("店主", "goldfish_keeper", 1.04f, new Garb { hair = black, robe = C(.24f, .44f, .52f), trim = White, sash = crimson, girth = 1.15f, extra = (f, at, on) => { Band(f, at, on, C(.24f, .44f, .62f)); Apron(f, at, on, navy); } });
        o.festive = Role("紅葉・浴衣", "momiji_yukata", 1.10f, new Garb { hair = C(.74f, .20f, .08f), robe = navy, trim = White, sash = crimson, legs = navy, skirt = true, extra = (f, at, on) => { Wings(f, at, on, C(.80f, .32f, .14f), 1.05f); Bun(f, at, on, C(.74f, .20f, .08f)); on(Bone.Head); f.Ball(at(Bone.Head) + new Vector3(.08f, .17f, .03f), new Vector3(.035f, .035f, .02f), amber, 7); on(Bone.Hips); for (int i = 0; i < 5; i++) f.Ball(at(Bone.Hips) + new Vector3(-.1f + i * .05f, -.16f - i % 2 * .12f, .17f), new Vector3(.022f, .022f, .01f), C(.96f, .62f, .30f), 6); } });
        o.festive.curious = true; o.roles = roles.ToArray();
        {   // アトリの首の赤い紐
            var c = Forged("atori_cord", f => { const int N = 14; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; f.Pole(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .058f, new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * .058f, .005f, .005f, C(.86f, .08f, .10f), 5); } foreach (int s in new[] { -1, 1 }) { f.Ball(new Vector3(s * .016f, -.004f, .064f), new Vector3(.014f, .009f, .005f), C(.86f, .08f, .10f), 6); f.Box(new Vector3(s * .01f, -.026f, .064f), new Vector3(.005f, .034f, .004f), C(.86f, .08f, .10f), Quaternion.Euler(0, 0, s * 16)); } });
            var bird = o.atori; Transform head = bird.bones[1], body = bird.bones[0]; c.SetPositionAndRotation(Vector3.Lerp(head.position, body.position, .3f), bird.transform.rotation); c.SetParent(head, true); c.name = "赤い紐"; o.cord = c.gameObject; c.gameObject.SetActive(false);
        }

        // ---- 03-46 城の台所 ----
        {
            var t = Group("厨の夜", Map.Council); Forged("kitchen_night", f =>
            {
                f.Ball(new Vector3(-4.5f, .7f, -7.4f), new Vector3(.62f, .72f, .62f), C(.34f, .24f, .20f), 12); f.Pole(new Vector3(-4.5f, 1.3f, -7.4f), new Vector3(-4.5f, 1.44f, -7.4f), .46f, .5f, C(.30f, .20f, .17f), 14); f.Box(new Vector3(-4.5f, 1.47f, -7.4f), new Vector3(.9f, .04f, .9f), Old);
                f.Box(new Vector3(5.1f, 1.25f, -6.3f), new Vector3(1.9f, .1f, 3.2f), Old); foreach (float z in new[] { -7.7f, -6.3f, -4.9f }) f.Box(new Vector3(4.25f, .6f, z), new Vector3(.12f, 1.2f, .12f), Wood);
                for (int i = 0; i < 5; i++) f.Ball(new Vector3(-5.3f + (i % 3) * .5f, .28f + i / 3 * .45f, -5.6f + (i % 2) * .5f), new Vector3(.34f, .26f, .3f), C(.80f, .70f, .48f), 8); for (int i = 0; i < 4; i++) { var p = new Vector3(3 + i * .55f, 0, -9.2f); f.Pole(p, p + up * .62f, .22f, .25f, Wood, 10, C(.44f, .28f, .16f)); f.Pole(p + up * .2f, p + up * .25f, .25f, .25f, straw, 10); }
            }, t);
            var pot = Group("大鍋", Map.Council + new Vector3(-1.6f, 0, -4.6f)); Forged("great_pot", f => { f.Pole(new Vector3(0, .06f, 0), new Vector3(0, .2f, 0), .36f, .52f, Iron, 16); f.Pole(new Vector3(0, .2f, 0), new Vector3(0, .52f, 0), .52f, .58f, Iron, 16); f.Pole(new Vector3(0, .47f, 0), new Vector3(0, .5f, 0), .54f, .54f, C(.56f, .72f, .78f), 16); }, pot);
            var pails = Group("手桶", Map.Council + new Vector3(2.5f, 0, -5.2f)); for (int i = 0; i < 4; i++) { var g = Thing("oke", Vector3.zero, i * 40, 1, pails); g.transform.localPosition = new Vector3((i - 1.5f) * .62f, 0, (i % 2) * .16f); }
            // 湯気: 光る薄い房を、桶の上に重ねる(新しい描き方は足さない)
            Lit(Forged("steam", f => { for (int i = 0; i < 12; i++) { var p = new Vector3((i % 4 - 1.5f) * .62f, .55f + i / 4 * .22f, (i % 4 % 2) * .16f + Mathf.Sin(i * 2f) * .05f); f.Box(p, new Vector3(.02f, .16f, .012f), C(.80f, .84f, .88f), Quaternion.Euler(0, i * 30, Mathf.Sin(i * 1.7f) * 24)); } }, pails), "hyakki_shine");
            Forged("scrub", f => { for (int i = 0; i < 9; i++) f.Box(new Vector3((i - 4) * .012f, 0, 0), new Vector3(.01f, .05f, .12f), i % 2 == 0 ? straw : Old, Quaternion.Euler(0, 0, (i - 4) * 5)); f.Pole(new Vector3(-.055f, 0, 0), new Vector3(.055f, 0, 0), .03f, .03f, Old, 8); }, Group("束子", Map.Council));
        }

        // ---- 03-47・53 紅葉の部屋 ----
        {
            Vector3 L(float x, float z, float y = 0) => Map.Loft + new Vector3(x, y, z);
            Forged("step_stool", f => { f.Box(new Vector3(0, .66f, 0), new Vector3(.6f, .07f, .42f), Old); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Box(new Vector3(x * .24f, .32f, z * .15f), new Vector3(.07f, .64f, .07f), Wood); }, Group("踏み台", L(-.1f, -.88f)));
            Forged("red_rice_bowl", f => { f.Pole(Vector3.zero, new Vector3(0, .07f, 0), .04f, .085f, C(.44f, .10f, .09f), 14, C(.12f, .05f, .05f)); foreach (var (x, z) in new[] { (.02f, .03f), (-.03f, .01f), (.01f, -.035f) }) f.Ball(new Vector3(x, .05f, z), Vector3.one * .008f, C(.56f, .14f, .12f), 5); f.Box(new Vector3(.02f, .085f, 0), new Vector3(.24f, .008f, .008f), Wood, Quaternion.Euler(0, 28, 0)); }, Group("赤飯の椀", L(.35f, -.1f, 1.665f)));
            Forged("yukata_gold", f => Yukata3(f, amber, crimson, C(.50f, .12f, .12f)), Group("浴衣山吹", L(-.5f, -2.2f, .01f))); Forged("yukata_navy", f => Yukata3(f, navy, C(.96f, .62f, .30f), crimson), Group("浴衣紺", L(-.5f, -1.15f, .01f)));
            Forged("sewing_box", f => { f.Box(new Vector3(0, .1f, 0), new Vector3(.36f, .2f, .26f), C(.46f, .16f, .10f)); f.Box(new Vector3(0, .205f, 0), new Vector3(.38f, .02f, .28f), Wood); f.Ball(new Vector3(.1f, .235f, .04f), new Vector3(.04f, .03f, .04f), C(.86f, .08f, .10f), 8); f.Box(new Vector3(0, .1f, -.135f), new Vector3(.08f, .02f, .01f), Gold); }, Group("裁縫箱", L(1.5f, -2.7f)));
            Forged("mats_book", f => { f.Box(Vector3.zero, new Vector3(.17f, .02f, .24f), C(.28f, .36f, .50f)); f.Box(new Vector3(0, .012f, 0), new Vector3(.155f, .008f, .225f), White); }, Group("帳面", L(.5f, -2)));
            Forged("fallen_futon", f => { f.Box(new Vector3(0, .06f, 0), new Vector3(1.9f, .12f, 1.6f), C(.86f, .80f, .70f)); f.Ball(new Vector3(.5f, .12f, .5f), new Vector3(.6f, .18f, .4f), C(.60f, .26f, .24f), 9); f.Box(new Vector3(-.7f, .15f, -.4f), new Vector3(.3f, .12f, .46f), White, Quaternion.Euler(0, 20, 0)); }, Group("落ちた布団", L(-.3f, -1.95f, -.05f)));
            var note = Group("三十五の行", L(0, -2)); Sheet3("頁", "note", .40f, .32f, note); var cover = Forged("note_cover", f => f.Box(Vector3.zero, new Vector3(1, 1, .002f), C(236 / 255f, 226 / 255f, 200 / 255f)), note); cover.name = "まだ白い所"; cover.localScale = new Vector3(.052f, .1f, 1); cover.localPosition = new Vector3((430 - 320) / 640f * .40f, (256 - 283) / 512f * .32f, -.003f); cover.GetComponent<MeshRenderer>().sharedMaterial = mats["hyakki_shine"]; cover.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- 03-48 祭りの通り。店ごとに、暖簾と品を変える ----
        Transform Shop(string n, Vector3 at, Color cloth, Action<MeshForge> draw)
        {
            var t = Group(n, OnLand(at)); t.rotation = Quaternion.LookRotation(-new Vector3(at.x, 0, at.z)); Forged("fest_" + n, f => { for (int i = 0; i < 4; i++) f.Box(new Vector3(-1.05f + i * .7f, 1.98f, 1.36f), new Vector3(.66f, .5f, .02f), i % 2 == 0 ? cloth : Color.Lerp(cloth, White, .18f), Quaternion.Euler(4, 0, (i * 7 % 3 - 1) * 1.4f)); f.Pole(new Vector3(-1.5f, 2.24f, 1.36f), new Vector3(1.5f, 2.24f, 1.36f), .03f, .03f, Wood, 6); draw(f); }, t); return t;
        }
        Shop("団子の店", Map.DangoShop, C(.70f, .30f, .22f), f => { for (int k = 0; k < 2; k++) { f.Box(new Vector3(-.6f + k * 1.15f, 1.0f, .84f), new Vector3(.9f, .03f, .36f), Wood); for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) f.Ball(new Vector3(-.95f + k * 1.15f + i * .14f, 1.06f, .74f + j * .09f), Vector3.one * .046f, k == 0 ? C(.66f, .40f, .18f) : j == 0 ? C(.94f, .62f, .66f) : j == 1 ? White : C(.60f, .74f, .44f), 7); } foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 3; j++) f.Ball(new Vector3(s * 1.56f, 2.9f - j * .3f, 1.3f), Vector3.one * .16f, j == 1 ? White : C(.94f, .62f, .66f), 9); });
        Shop("蕎麦の店", Map.SobaShop, navy, f => { f.Ball(new Vector3(-.8f, 1.06f, .7f), new Vector3(.3f, .2f, .3f), Iron, 11); f.Pole(new Vector3(-.8f, 1.14f, .7f), new Vector3(-.8f, 1.2f, .7f), .27f, .28f, Wood, 12); for (int i = 0; i < 9; i++) { var p = new Vector3(.1f + i % 3 * .2f, .9f + i / 3 * .075f, .72f); f.Pole(p, p + up * .07f, .045f, .08f, i % 2 == 0 ? C(.20f, .24f, .40f) : C(.80f, .76f, .66f), 11); } f.Box(new Vector3(1.05f, 1.02f, .74f), new Vector3(.5f, .2f, .3f), C(.46f, .16f, .10f)); });
        Shop("金魚の店", Map.Goldfish, C(.28f, .58f, .66f), f => { f.Box(new Vector3(0, .42f, 1.55f), new Vector3(1.5f, .1f, .8f), Old); foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(s * .74f, .54f, 1.55f), new Vector3(.06f, .26f, .8f), Wood); f.Box(new Vector3(0, .54f, 1.55f + s * .39f), new Vector3(1.5f, .26f, .06f), Wood); f.Box(new Vector3(s * .6f, .2f, 1.55f), new Vector3(.1f, .4f, .6f), Wood); } f.Box(new Vector3(0, .53f, 1.55f), new Vector3(1.42f, .12f, .72f), C(.42f, .68f, .72f)); for (int i = 0; i < 5; i++) { var p = new Vector3(-1 + i * .5f, 1.02f, .8f); f.Pole(p, p + new Vector3(.02f, 0, .11f), .045f, .045f, White, 9); f.Pole(p, p + new Vector3(0, -.1f, -.06f), .008f, .008f, Wood, 4); } });
        {
            Vector3 In(Vector3 stall, float x, float y, float z) { var q = Quaternion.LookRotation(-new Vector3(stall.x, 0, stall.z)); return OnLand(stall) + q * new Vector3(x, y, z); }
            Quaternion Out(Vector3 stall) => Quaternion.LookRotation(-new Vector3(stall.x, 0, stall.z));
            var fish = Group("金魚", In(Map.Goldfish, 0, .6f, 1.55f)); fish.rotation = Out(Map.Goldfish); for (int i = 0; i < 7; i++) { var g = Node("金魚" + i, fish).transform; g.localPosition = Vector3.zero; Forged(i % 3 == 0 ? "goldfish_white" : "goldfish", f => { Color c = i % 3 == 0 ? C(.96f, .88f, .82f) : C(.94f, .26f, .10f); f.Ball(Vector3.zero, new Vector3(.028f, .018f, .055f), c, 8); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .018f, 0, -.07f), new Vector3(.018f, .006f, .05f), c, Quaternion.Euler(0, s * -26, 0)); }, g); }
            var board = Group("お断りの札", In(Map.Goldfish, 1.15f, 1.5f, 1.42f)); board.rotation = Quaternion.LookRotation(-(Out(Map.Goldfish) * Vector3.forward)); Sheet3("札の字", "nodragon", .36f, .8f, board); Forged("board", f => { f.Box(new Vector3(0, 0, .02f), new Vector3(.4f, .84f, .03f), Old); f.Box(new Vector3(0, -.9f, .02f), new Vector3(.05f, 1.1f, .04f), Wood); }, board);
            Shop("髪飾りの店", Map.PinShop, C(.52f, .26f, .46f), f => { for (int i = 0; i < 8; i++) { var p = new Vector3(-1.25f + i % 4 * .22f, .9f, .62f + i / 4 * .24f); f.Box(p, new Vector3(.17f, .03f, .17f), C(.20f, .12f, .14f)); Maple3(f, p + up * .03f, .07f, new[] { crimson, amber, C(.90f, .52f, .20f), C(.94f, .70f, .74f) }[i % 4]); } f.Box(new Vector3(.85f, 1.02f, .55f), new Vector3(.34f, .32f, .05f), C(.30f, .10f, .10f), Quaternion.Euler(-14, 0, 0)); f.Ball(new Vector3(.85f, 1.04f, .585f), new Vector3(.13f, .13f, .01f), C(.76f, .84f, .90f), 14, Quaternion.Euler(-14, 0, 0)); });
            var tray = Group("髪飾り", In(Map.PinShop, .1f, .9f, .86f)); tray.rotation = Out(Map.PinShop); foreach (var (x, s, n) in new[] { (-.1f, .11f, "pin_big"), (.1f, .07f, "pin_small") }) { var g = Node(n, tray).transform; g.localPosition = new Vector3(x, .02f, 0); Forged(n, f => { Maple3(f, new Vector3(0, .012f, -s * .4f), s, crimson); f.Box(new Vector3(0, .004f, 0), new Vector3(.016f, .008f, s * 1.3f), Gold); if (s < .1f) f.Box(new Vector3(0, .008f, -s * .6f), new Vector3(.03f, .014f, .016f), Gold); }, g); } Forged("pin_tray", f => f.Box(Vector3.zero, new Vector3(.46f, .02f, .26f), C(.14f, .09f, .11f)), tray);
            Point("髪飾りの鏡", In(Map.PinShop, .85f, 1.05f, .6f));
            var worn = Group("つけた髪飾り", OnLand(Map.PinShop)); var leaf = Shared3("pin_small", worn); leaf.localRotation = Quaternion.Euler(0, 0, -74);
            Forged("thin_wrap", f => { f.Box(Vector3.zero, new Vector3(.13f, .03f, .1f), C(.96f, .94f, .90f)); f.Box(new Vector3(0, .016f, 0), new Vector3(.135f, .006f, .012f), crimson); }, Group("薄紙の包み", OnLand(Map.PinShop))); { var t = Group("稲穂のお守り", OnLand(Map.PinShop)); var g = Put("sato_omamori", Vector3.zero, 0, 1.0f, t); g.GetComponent<MeshRenderer>().sharedMaterials = Day("sato_omamori"); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
        }
        Forged("dango_stick", f => { f.Pole(new Vector3(0, -.08f, 0), new Vector3(0, .17f, 0), .005f, .004f, straw, 5); for (int i = 0; i < 3; i++) f.Ball(new Vector3(0, .03f + i * .056f, 0), Vector3.one * .03f, i == 0 ? C(.60f, .74f, .44f) : i == 1 ? White : C(.94f, .62f, .66f), 8); }, Group("団子の串", OnLand(Map.DangoShop)));
        foreach (bool full in new[] { true, false }) Forged(full ? "soba_bowl" : "empty_bowl", f => { f.Pole(Vector3.zero, new Vector3(0, .09f, 0), .05f, .105f, navy, 14, full ? C(.44f, .26f, .12f) : C(.84f, .82f, .76f)); if (full) { for (int i = 0; i < 7; i++) f.Ball(new Vector3(Mathf.Cos(i) * .04f, .088f, Mathf.Sin(i) * .04f), new Vector3(.03f, .01f, .012f), C(.62f, .54f, .44f), 6, Quaternion.Euler(0, i * 50, 0)); f.Ball(new Vector3(.03f, .1f, -.02f), new Vector3(.02f, .008f, .02f), C(.40f, .62f, .26f), 6); } }, Group(full ? "蕎麦の椀" : "空の椀", OnLand(Map.SobaShop)));
        Forged("mio_tail", f => { Vector3 a = Vector3.zero; for (int i = 0; i < 9; i++) { var b = a + new Vector3(Mathf.Sin(i * .8f) * .07f, i < 4 ? -.14f : .03f * (i - 4), -.13f); f.Pole(a, b, .085f - i * .008f, .078f - i * .008f, i % 2 == 0 ? C(.22f, .58f, .62f) : C(.30f, .68f, .70f), 9); a = b; } foreach (int s in new[] { -1, 1 }) f.Box(a + new Vector3(s * .05f, .03f, -.06f), new Vector3(.03f, .1f, .16f), C(.72f, .92f, .92f), Quaternion.Euler(0, s * -24, 0)); }, Group("澪の尾", OnLand(Map.Goldfish)));
        {   // 提灯。灯の入る順に三つのまとまり。一つのまとまりが、一つのメッシュ
            var lines = new List<(Vector3 a, Vector3 b)>(); foreach (var s in new[] { Map.PinShop, Map.Goldfish, Map.DangoShop, Map.SobaShop }) { var q = Quaternion.LookRotation(-new Vector3(s.x, 0, s.z)); var p = OnLand(s); lines.Add((p + q * new Vector3(-1.9f, 2.75f, 1.5f), p + q * new Vector3(1.9f, 2.75f, 1.5f))); }
            var mast = OnLand(new Vector3(13, 0, 6.5f)) + up * 5.1f; foreach (var d in new[] { new Vector3(-9, -1.4f, -3), new Vector3(-7, -1.4f, 5), new Vector3(-2, -1.5f, -9), new Vector3(5.5f, -1.3f, -6) }) lines.Add((mast, mast + d)); lines.Add((OnLand(new Vector3(19, 0, -11), 4.2f), OnLand(new Vector3(34, 0, -21), 4.2f))); lines.Add((OnLand(new Vector3(23, 0, -17), 4.2f), OnLand(new Vector3(38, 0, -27.5f), 4.2f)));
            var poles = Group("提灯の柱", Vector3.zero);
            for (int k = 0; k < 3; k++) { int part = k; var t = Group(new[] { "提灯一", "提灯二", "提灯三" }[k], Vector3.zero); Lit(Forged("lanterns" + k, f => { for (int j = part; j < lines.Count; j += 3) { var (a, b) = lines[j]; int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / 1.25f)); for (int i = 0; i < n; i++) { float u = (i + .5f) / n; var p = Vector3.Lerp(a, b, u) - up * (.5f * 4 * u * (1 - u) + .2f); f.Ball(p, new Vector3(.13f, .17f, .13f), i % 3 == 1 ? C(1, .46f, .26f) : glow, 8); foreach (int s in new[] { -1, 1 }) f.Pole(p + up * s * .16f, p + up * s * .19f, .06f, .06f, C(.10f, .06f, .05f), 7); } } }, t), "hyakki_shine"); }
            Forged("lantern_poles", f => { foreach (var (a, b) in lines.Skip(4)) foreach (var p in new[] { a, b }) if ((p - mast).magnitude > .1f) f.Pole(new Vector3(p.x, Land3(p.x, p.z) - .3f, p.z), p + up * .1f, .06f, .045f, Wood, 6); foreach (var (a, b) in lines) { var was = a; for (int i = 1; i <= 8; i++) { float u = i / 8f; var p = Vector3.Lerp(a, b, u) - up * (.5f * 4 * u * (1 - u)); f.Pole(was, p, .012f, .012f, C(.24f, .18f, .14f), 4); was = p; } } }, poles);
        }

        // ---- 03-49 石垣 ----
        {
            var t = Group("石垣", wallAt); var d = -new Vector3(wallAt.x, 0, wallAt.z).normalized; t.rotation = Quaternion.LookRotation(d); Forged("low_wall", f => { for (int r = 0; r < 3; r++) for (int i = 0; i < 7; i++) f.Box(new Vector3(-2.1f + i * .7f + (r % 2) * .18f, -.1f + r * .38f, -.3f + (i * 3 + r) % 3 * .03f), new Vector3(.68f, .4f, .9f - r * .06f), Color.Lerp(Stone, C(.34f, .36f, .30f), (i * 5 + r * 3) % 7 * .1f), Quaternion.Euler(0, (i * 11 + r * 7) % 5 - 2, 0)); f.Box(new Vector3(0, .94f, -.28f), new Vector3(4.9f, .14f, .9f), C(.56f, .55f, .52f)); }, t); Box(t.gameObject, new Vector3(0, .4f, -.3f), new Vector3(4.9f, 1.3f, .9f));
            var clogs = Group("下駄", t.position + d * .24f + up * .5f); clogs.rotation = t.rotation; for (int i = 0; i < 4; i++) { var g = Node("下駄" + i, clogs).transform; g.localPosition = new Vector3((i < 2 ? -.62f : .62f) + (i % 2 == 0 ? -.1f : .1f), 0, 0); g.localRotation = Quaternion.identity; Forged(i < 2 ? "clog_big" : "clog_small", f => { float s = i < 2 ? 1 : .88f; f.Box(Vector3.zero, new Vector3(.1f, .025f, .25f) * s, Old); foreach (float z in new[] { -.06f, .06f }) f.Box(new Vector3(0, -.035f, z) * s, new Vector3(.1f, .05f, .02f) * s, Wood); foreach (int k in new[] { -1, 1 }) f.Box(new Vector3(k * .025f, .025f, .04f) * s, new Vector3(.012f, .02f, .12f) * s, i < 2 ? navy : crimson, Quaternion.Euler(0, k * 20, 0)); f.Ball(new Vector3(0, .03f, .03f) * s, new Vector3(.04f, .03f, .09f) * s, White, 8); }, g); }
            var boxes = Group("弁当箱", t.position + up * 1.04f + d * .14f); boxes.rotation = t.rotation; Forged("lunch_boxes", f => { foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(s * .24f, .04f, 0), new Vector3(.24f, .08f, .18f), C(.40f, .12f, .10f)); f.Box(new Vector3(s * .24f, .078f, 0), new Vector3(.21f, .01f, .15f), White); f.Box(new Vector3(s * .24f - .06f, .09f, 0), new Vector3(.07f, .02f, .12f), C(.34f, .46f, .24f)); f.Ball(new Vector3(s * .24f, .088f, .02f), Vector3.one * .014f, crimson, 6); } f.Box(new Vector3(-.24f + .07f, .096f, 0), new Vector3(.07f, .022f, .05f), C(.90f, .68f, .24f)); f.Box(new Vector3(.28f, .1f, -.06f), new Vector3(.22f, .008f, .008f), Wood); }, boxes);
            var egg = Group("卵焼き", t.position + up * 1.15f + d * .17f + t.right * .30f); egg.rotation = t.rotation; Forged("egg", f => { f.Box(Vector3.zero, new Vector3(.075f, .045f, .055f), C(.96f, .78f, .30f)); f.Box(new Vector3(0, .024f, 0), new Vector3(.07f, .006f, .05f), C(.84f, .56f, .20f)); }, egg);
            Hang("石垣で休む", "hyakki_wall", t.position + d * 1.4f, 2.2f, 1.2f);
        }
        foreach (var (n, k, at) in new[] { ("団子", "dango", Map.DangoShop), ("蕎麦", "soba", Map.SobaShop), ("金魚", "goldfish", Map.Goldfish), ("髪飾りを見る", "look", Map.PinShop) }) Hang(n, "hyakki_" + k, OnLand(at - at.normalized * 2.2f), 2.0f, 1.3f);

        // ---- 03-51 見物席と足跡 ----
        {
            var tower = OnLand(new Vector3(13, 0, 6.5f)); var seat = OnLand(new Vector3(7.9f, 0, 4.6f), .03f); Forged("seat", f => { f.Pole(Vector3.zero, new Vector3(0, .07f, 0), .34f, .32f, C(.60f, .20f, .22f), 18, C(.70f, .28f, .28f)); f.Ball(new Vector3(0, .075f, 0), new Vector3(.03f, .012f, .03f), Gold, 7); f.Tri(new Vector3(-.16f, .078f, .1f), new Vector3(.02f, .078f, .3f), new Vector3(.2f, .078f, .1f), White); f.Tri(new Vector3(-.16f, .079f, .1f), new Vector3(.2f, .079f, .1f), new Vector3(.02f, .079f, .3f), White); foreach (var x in new[] { -.05f, .0f, .055f }) f.Ball(new Vector3(x, .09f, -.1f + Mathf.Abs(x) * .5f), Vector3.one * .014f, C(.72f, .56f, .30f), 7); }, Group("座布団", seat)); Hang("座布団に座る", "hyakki_sit", seat, 2.0f, .8f);
            Lit(Forged("foot_mark", f => { f.Ball(new Vector3(0, 0, .06f), new Vector3(.055f, .004f, .09f), C(1, .84f, .50f), 10); f.Ball(new Vector3(0, 0, -.09f), new Vector3(.042f, .004f, .05f), C(1, .84f, .50f), 9); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; f.Box(new Vector3(Mathf.Cos(a) * .24f, 0, Mathf.Sin(a) * .24f), new Vector3(.02f, .006f, .09f), C(1, .66f, .30f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0)); } }, Group("足跡", tower)), "hyakki_shine");
        }

        // ---- 03-52 丘の池と、六郎の大鯉 ----
        {
            float top = -99; for (int a = 0; a < 360; a += 20) foreach (float r in new[] { 0f, 1.2f, 2.3f }) top = Mathf.Max(top, Land3(hillAt.x + Mathf.Sin(a * Mathf.Deg2Rad) * r, hillAt.z + Mathf.Cos(a * Mathf.Deg2Rad) * r)); var at = new Vector3(hillAt.x, top + .05f, hillAt.z);
            var hill = Group("丘", at, true); hill.rotation = Quaternion.LookRotation(hillWay); var pond = Group("丘の池", at); pond.rotation = hill.rotation; Pool3(pond, 2.2f, 26);
            Forged("koi_mast", f => { f.Pole(new Vector3(3.2f, -1.6f, 1.6f), new Vector3(3.2f, 10.6f, 1.6f), .12f, .07f, Wood, 8); f.Pole(new Vector3(3.2f, 10.2f, 1.6f), new Vector3(0, 9.9f, 1.6f), .06f, .04f, Wood, 6); f.Ball(new Vector3(3.2f, 10.8f, 1.6f), Vector3.one * .2f, Gold, 10); f.Pole(new Vector3(0, 9.9f, 1.6f), new Vector3(0, 2.6f, 1.6f), .012f, .012f, White, 4); }, pond);
            var big = Group("大鯉", at + hill.rotation * new Vector3(0, 8.6f, 1.6f)); big.rotation = hill.rotation * Quaternion.Euler(0, 78, 0); var fish = Shared3("carp", big); fish.localScale = Vector3.one * 5; fish.name = "鯉の体";
            var seam = Node("継ぎ目", big).transform; seam.localPosition = new Vector3(0, 0, -2.5f); seam.localRotation = Quaternion.identity; Forged("koi_seam", f => { for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; f.Box(new Vector3(Mathf.Cos(a) * .44f, Mathf.Sin(a) * .44f, 0), new Vector3(.03f, .03f, .2f), i % 2 == 0 ? White : C(.34f, .24f, .18f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); } f.Pole(new Vector3(0, 0, -.05f), new Vector3(0, 0, .05f), .43f, .44f, C(.80f, .62f, .36f), 14); }, seam);
            var tube = Node("手紙筒", big).transform; tube.localPosition = new Vector3(0, -1.25f, 1.1f); tube.localRotation = Quaternion.identity; Forged("empty_tube", f => { f.Pole(new Vector3(0, 0, -.22f), new Vector3(0, 0, .2f), .07f, .07f, C(.62f, .64f, .34f), 10, Dark); f.Pole(new Vector3(0, 0, .2f), new Vector3(0, 0, .26f), .075f, .075f, Wood, 10, Dark); f.Pole(new Vector3(0, .05f, 0), new Vector3(0, .55f, 0), .014f, .014f, C(.86f, .08f, .10f), 5); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .05f, .09f, 0), new Vector3(.08f, .03f, .02f), C(.86f, .08f, .10f), Quaternion.Euler(0, 0, s * 24)); }, tube);
            var small = Group("小鯉", at + hill.rotation * new Vector3(0, 0, 1.6f)); small.rotation = hill.rotation; for (int i = 0; i < 5; i++) { var g = Node("小鯉" + i, small).transform; g.localPosition = new Vector3(0, 6.9f - i * .95f, 0); var c = Shared3("carp", g); c.localScale = Vector3.one * (1.5f - i * .13f); c.localPosition = new Vector3(0, 0, -.8f); c.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 12 : -12, 0); }
            Color[] tone = { C(1, .62f, .26f), C(1, .46f, .56f), C(.66f, .84f, 1) }; for (int i = 0; i < 3; i++) { int k = i; Lit(Forged("hanabi" + i, f => { for (int j = 0; j < 90; j++) { float y = 1 - 2 * (j + .5f) / 90, a = j * 2.39996f, r = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); foreach (float u in new[] { .55f, .78f, 1 }) f.Box(d * (5.5f * u), new Vector3(.09f, .09f, .5f) * (.6f + u * .5f), Color.Lerp(White, tone[k], u), Quaternion.LookRotation(d)); } }, Group(new[] { "花火一", "花火二", "花火三" }[i], at + hill.rotation * new Vector3((i - 1) * 9, 19 + i % 2 * 4, 24))), "hyakki_shine"); }
            Forged("miso_mochi", f => { f.Ball(Vector3.zero, new Vector3(.05f, .024f, .042f), C(.78f, .54f, .28f), 9); }, Node("大きいほう", Group("味噌餅", at)).transform); { var t = taleProps.Last().at; t.GetChild(0).localPosition = new Vector3(.03f, 0, 0); var g = Shared3("miso_mochi", t); g.localScale = Vector3.one * .66f; g.localPosition = new Vector3(-.05f, 0, 0); }
        }

        // ---- 03-54・55 広場、物干し竿、門 ----
        {
            var bare = taleProps.First(p => p.name == "屋根のない家").at; var t = Group("新しい梁", bare.position); t.rotation = bare.rotation; Forged("new_beams", f => { Color fresh = C(.88f, .74f, .52f); foreach (float z in new[] { -2.4f, 0, 2.4f }) f.Box(new Vector3(0, 3.1f, z), new Vector3(6.9f, .24f, .22f), fresh); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * 3, 3.2f, 0), new Vector3(.22f, .22f, 5.6f), fresh); for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(-2.7f + i * 1.8f, 3.85f, s * 1.3f), new Vector3(.14f, .14f, 3), fresh, Quaternion.Euler(s * 26, 0, 0)); f.Box(new Vector3(0, 4.5f, 0), new Vector3(6.4f, .2f, .2f), fresh); f.Box(new Vector3(3, 1.6f, 2.4f), new Vector3(.24f, 2.9f, .24f), fresh); }, t);
            Forged("souvenirs", f => { f.Ball(new Vector3(0, .02f, -.08f), new Vector3(.27f, .24f, .18f), C(.28f, .46f, .36f), 12); foreach (int s in new[] { -1, 1 }) f.Ball(new Vector3(s * .07f, .25f, -.06f), new Vector3(.07f, .04f, .04f), C(.36f, .56f, .44f), 7); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .13f, .06f, .13f), new Vector3(.035f, .42f, .03f), C(.36f, .56f, .44f)); f.Box(new Vector3(.2f, -.02f, -.12f), new Vector3(.16f, .12f, .14f), straw, Quaternion.Euler(0, 20, 12)); f.Pole(new Vector3(-.2f, .1f, -.12f), new Vector3(-.24f, .42f, -.14f), .018f, .018f, straw, 6); for (int i = 0; i < 4; i++) f.Box(new Vector3(-.24f, .42f, -.14f) + Quaternion.Euler(0, 0, i * 90 + 20) * new Vector3(0, .07f, 0), new Vector3(.05f, .1f, .01f), i % 2 == 0 ? crimson : amber, Quaternion.Euler(0, 0, i * 90 + 20)); }, Group("土産", OnLand(Map.Plaza)));
            Forged("miso_parcel", f => { f.Box(Vector3.zero, new Vector3(.2f, .08f, .14f), C(.52f, .44f, .24f)); f.Box(new Vector3(0, .04f, 0), new Vector3(.21f, .012f, .02f), straw); }, Group("澪の味噌餅", OnLand(Map.Plaza)));
            var pole = Group("物干し竿", OnLand(new Vector3(.4f, 0, 31.6f))); Forged("laundry_pole", f => { foreach (int s in new[] { -1, 1 }) { f.Pole(new Vector3(s * 1.7f, -.3f, 0), new Vector3(s * 1.7f, 1.95f, 0), .06f, .05f, Wood, 7); f.Pole(new Vector3(s * 1.7f, 1.95f, 0), new Vector3(s * 1.58f, 2.1f, 0), .03f, .025f, Wood, 5); } f.Pole(new Vector3(-2, 1.95f, 0), new Vector3(2, 1.95f, 0), .028f, .026f, C(.66f, .70f, .36f), 7); f.Box(new Vector3(1.0f, 1.55f, 0), new Vector3(.66f, .76f, .02f), C(.60f, .70f, .78f)); }, pole);
            Shared3("towel", Group("竿の手拭い", pole.position + new Vector3(-.5f, 1.94f, 0))); Hang("竿の手拭いを取る", "hyakki_towel", pole.position, 2.4f, 1.5f); Shared3("towel", Group("振る手拭い", pole.position));
            var map = Group("帰りの地図", pole.position); Forged("way_back", f =>
            {   // -z が帰りの面: 左に滝と岩、まん中に茶屋の暖簾、右に松。+z が行きの面
                f.Box(Vector3.zero, new Vector3(.62f, .44f, .008f), C(.88f, .80f, .60f)); Color ink = C(.20f, .15f, .13f); void Ink(float x, float y, float w, float h, Color c, float turn = 0, int side = -1) => f.Box(new Vector3(x, y, side * .007f), new Vector3(w, h, .003f), c, Quaternion.Euler(0, 0, turn));
                Ink(0, -.13f, .014f, .14f, ink); Ink(.07f, .0f, .014f, .17f, ink, -48); Ink(-.07f, 0, .014f, .17f, ink, 48); Ink(.15f, .1f, .014f, .1f, ink, -16);
                foreach (float x in new[] { -.2f, -.17f, -.14f }) Ink(x, .12f, .012f, .12f, C(.30f, .48f, .64f)); foreach (var (x, y) in new[] { (-.24f, .03f), (-.18f, .02f), (-.21f, -.02f) }) Ink(x, y, .05f, .04f, C(.44f, .42f, .40f), 24); foreach (int s in new[] { -1, 1 }) Ink(-.17f, .05f, .012f, .16f, Red, s * 45);
                Ink(.23f, .06f, .014f, .1f, ink); foreach (float y in new[] { .07f, .1f, .13f }) Ink(.23f, y, .1f - (y - .07f) * .8f, .022f, C(.20f, .36f, .20f)); Ink(0, .17f, .15f, .012f, ink); for (int i = 0; i < 4; i++) Ink(-.054f + i * .036f, .135f, .03f, .06f, C(.66f, .20f, .16f)); Ink(.1f, .14f, .05f, .05f, C(.44f, .42f, .40f), 12);
                Ink(0, 0, .012f, .34f, ink, 30, 1); Ink(.02f, .02f, .3f, .012f, ink, 8, 1); for (int i = 0; i < 4; i++) Ink(-.18f + i * .12f, -.1f + i * .06f, .04f, .03f, Red, 0, 1);
            }, map);
            var crane = Group("金の鶴", pole.position); Forged("crane_body", f => { f.Tri(new Vector3(-.018f, 0, .05f), new Vector3(0, .03f, 0), new Vector3(0, -.01f, -.06f), Gold); f.Tri(new Vector3(.018f, 0, .05f), new Vector3(0, -.01f, -.06f), new Vector3(0, .03f, 0), C(1, .78f, .30f)); f.Pole(new Vector3(0, .005f, .04f), new Vector3(0, .085f, .1f), .009f, .003f, Gold, 4); f.Pole(new Vector3(0, .085f, .1f), new Vector3(0, .07f, .13f), .006f, .001f, C(1, .78f, .30f), 4); f.Pole(new Vector3(0, .005f, -.04f), new Vector3(0, .09f, -.12f), .009f, .002f, Gold, 4); }, crane);
            foreach (int s in new[] { -1, 1 }) { var w = Node(s < 0 ? "左の翼" : "右の翼", crane).transform; w.localPosition = new Vector3(0, .02f, 0); w.localRotation = Quaternion.Euler(0, 0, s * 62); var g = Forged(s < 0 ? "crane_left" : "crane_right", f => { var a = new Vector3(0, 0, .045f); var b = new Vector3(0, 0, -.045f); var c = new Vector3(s * .15f, .02f, 0); f.Tri(a, c, b, C(1, .78f, .30f)); f.Tri(a, b, c, Gold); }, w); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
        }

        // ---- 03-56 上の宮 ----
        {
            var at = OnLand(Map.UpMirror); var front = new Vector3(.88f, 0, -.47f).normalized; var t = Group("上の宮の鏡", at); t.rotation = Quaternion.LookRotation(front);
            Forged("moon_mirror", f => { f.Frustum(Vector3.zero, new Vector2(1.5f, .8f), new Vector2(1.2f, .6f), .34f, Stone); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .5f, .5f, 0), new Vector3(.14f, .5f, .2f), Wood, Quaternion.Euler(0, 0, s * -18)); f.Pole(new Vector3(0, 1.3f, -.05f), new Vector3(0, 1.3f, .03f), .78f, .78f, C(.66f, .78f, .84f), 28); for (int i = 0; i < 26; i++) { float a = (150 + i * 240f / 25) * Mathf.Deg2Rad, w = .17f * Mathf.Sin((i + .5f) / 26 * Mathf.PI) + .03f; f.Box(new Vector3(Mathf.Cos(a) * .82f, 1.3f + Mathf.Sin(a) * .82f, 0), new Vector3(w, .16f, .14f), Gold, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); } }, t); Box(t.gameObject, new Vector3(0, .9f, 0), new Vector3(1.5f, 1.8f, .7f));
            var dull = Group("縁の曇り", at); dull.rotation = t.rotation; for (int i = 0; i < 12; i++) { float a = (155 + i * 230f / 11) * Mathf.Deg2Rad; var g = Forged("dull", f => f.Box(Vector3.zero, new Vector3(.2f, .2f, .17f), C(.28f, .27f, .25f)), dull); g.localPosition = new Vector3(Mathf.Cos(a) * .82f, 1.3f + Mathf.Sin(a) * .82f, 0); g.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); }
            Transform Petals(string n, string file, Vector3 p, Quaternion q, Action<MeshForge> draw) { var g = Group(n, p); g.rotation = q; for (int i = 0; i < 9; i++) { var c = Forged(file, draw, g); c.localScale = Vector3.one * (.8f + i % 3 * .2f); c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; } return g; }
            Petals("鏡の桜", "mirror_petal", at + up * 1.3f + front * .05f, t.rotation, f => { for (int i = 0; i < 5; i++) f.Ball(Quaternion.Euler(0, 0, i * 72) * new Vector3(0, .028f, 0), new Vector3(.016f, .026f, .003f), C(1, .78f, .86f), 6, Quaternion.Euler(0, 0, i * 72)); });
            float top = -99; for (int a = 0; a < 360; a += 20) foreach (float r in new[] { 0f, 1, 2 }) top = Mathf.Max(top, Land3(Map.UpPond.x + Mathf.Sin(a * Mathf.Deg2Rad) * r, Map.UpPond.z + Mathf.Cos(a * Mathf.Deg2Rad) * r)); var water = new Vector3(Map.UpPond.x, top + .04f, Map.UpPond.z); Pool3(Group("上の宮の池", water, true), 2.0f, 24);
            Petals("池の紅葉", "pond_leaf", water + up * .03f, Quaternion.identity, f => Maple3(f, Vector3.zero, .11f, crimson));
            Lit(Forged("mirror_light", f => { f.Ball(Vector3.zero, Vector3.one * .2f, C(1, .94f, .84f), 12); for (int i = 0; i < 8; i++) f.Box(Quaternion.Euler(0, 0, i * 45) * new Vector3(0, .34f, 0), new Vector3(.014f, .18f, .014f), C(1, .82f, .88f), Quaternion.Euler(0, 0, i * 45)); }, Group("鏡の灯", at + up * 1.3f + front * .2f)), "hyakki_shine");
            Forged("wipe_cloth", f => { f.Box(Vector3.zero, new Vector3(.2f, .16f, .03f), White); f.Box(new Vector3(.05f, -.1f, 0), new Vector3(.12f, .1f, .025f), C(.86f, .85f, .82f), Quaternion.Euler(0, 0, 14)); }, Group("拭き布", at));
            // 分かれ道の松。形は、峠の石段の下の松と同じ
            var p = OnLand(Map.UpPine); var pine = Shared3("pine", taleHome); pine.name = "分かれ道の松"; pine.position = p; Cap(pine.gameObject, new Vector3(.1f, 1, 0), .14f, 2.2f); var tied = Group("松の手拭い", p + new Vector3(-.55f, 1.62f, -.4f)); tied.rotation = Quaternion.Euler(0, 38, 0); Shared3("towel", tied); Hang("上の松", "hyakki_tie", p, 2.4f, 1.9f);
            // 左は滝と岩の道(札だけ)、右は坂
            var left = new Vector3(-226.5f, 0, 231.5f); foreach (var (q, s, y) in new[] { (Vector3.zero, .55f, 20f), (new Vector3(1.5f, 0, 1.1f), .4f, 110f), (new Vector3(-1.2f, 0, 1.6f), .46f, 200f) }) Thing("boulder" + (s > .5f ? 0 : 1), OnLand(left + q, -.1f), y, s); var sign = Raise("道しるべ", new Vector3(-229.4f, 0, 221.6f), Map.UpTop); sign.name = "分かれ道の道しるべ";
            var slope = Group("右の坂", Vector3.zero); Forged("right_slope", f => { int N = 16; for (int i = 0; i < N; i++) { Vector3 Q(float u) { var w = Vector3.LerpUnclamped(Map.UpSlope, Map.UpSlopeEnd, u) + new Vector3(Mathf.Sin(u * 5) * .35f, 0, 0); return OnLand(w, .03f); } var a = Q((float)i / N); var b = Q((i + .82f) / N); f.Box((a + b) / 2, new Vector3(1.5f + (i * 7 % 3) * .12f, .1f, (b - a).magnitude), Color.Lerp(Stone, C(.60f, .54f, .42f), (i * 5 % 4) * .2f), Quaternion.LookRotation(b - a)); } }, slope);
            Debug.Log($"SAKURA 上の宮: 池 {water} 鏡 {at} 松 {p} 右の坂 {OnLand(Map.UpSlope)}→{OnLand(Map.UpSlopeEnd)} 鳥居 {OnLand(Map.UpTorii)} 池の丘 {hillAt}");
        }
    }

    /// <summary>石で縁どった、丸い小さな池。水は、並木の流れと同じ材質を使う</summary>
    static void Pool3(Transform par, float r, int stones)
    {
        Forged("pool_rim" + stones, f => { f.Pole(new Vector3(0, -1.2f, 0), new Vector3(0, -.03f, 0), r + .1f, r + .1f, C(.24f, .22f, .20f), 24); for (int i = 0; i < stones; i++) { float a = i * Mathf.PI * 2 / stones; f.Ball(new Vector3(Mathf.Cos(a) * (r + .08f), -.04f - i * 7 % 3 * .02f, Mathf.Sin(a) * (r + .08f)), new Vector3(.24f + i * 5 % 3 * .05f, .17f, .22f), Color.Lerp(Stone, C(.34f, .38f, .30f), i * 3 % 5 * .2f), 7); } }, par);
        const int N = 28; var V = new List<Vector3> { Vector3.zero }; var U = new List<Vector2> { new Vector2(.5f, .5f) }; var K = new List<Color> { Color.white }; var T = new List<int>(); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; V.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); U.Add(new Vector2(Mathf.Cos(a) * .2f + .5f, Mathf.Sin(a) * .5f + .5f)); K.Add(Color.white); T.AddRange(new[] { 0, (i + 1) % N + 1, i + 1 }); }
        var m = new Mesh(); m.SetVertices(V); m.SetNormals(Enumerable.Repeat(Vector3.up, V.Count).ToList()); m.SetUVs(0, U); m.SetColors(K); m.SetTriangles(T, 0); m.RecalculateBounds(); var w = MeshObj("池の水", Save(m, "hyakki_pool" + stones), mats["hyakki_brook"], WaterL).transform; w.SetParent(par, false); w.localPosition = Vector3.zero; w.localRotation = Quaternion.identity;
    }
}
