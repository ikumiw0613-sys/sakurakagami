// 第三章の建物と橋。形は MeshForge で組み、同じ形は使い回す。家を足すときは Town() の並び、形を変えるときは Forms() を直す
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
using Random = UnityEngine.Random; using Map = HyakkiMap;
public static partial class SceneBuilder
{
    class Form { public Mesh mesh; public (Vector3 c, Vector3 s)[] solid; }
    static Dictionary<string, Form> forms; static Transform town;
    static readonly Color Wood = C(.26f, .16f, .10f), Old = C(.42f, .31f, .21f), Plaster = C(.84f, .79f, .69f), Red = C(.66f, .13f, .07f), Slate = C(.16f, .19f, .25f), Thatch = C(.50f, .39f, .22f), Stone = C(.46f, .45f, .43f), Dark = C(.06f, .05f, .05f), Iron = C(.20f, .20f, .22f), Paper = C(.95f, .82f, .56f), Gold = C(.90f, .62f, .16f), White = C(.93f, .91f, .87f), Cloth = C(.18f, .24f, .42f);

    static Form Shape(string name, Action<MeshForge> draw, params (Vector3, Vector3)[] solid) { var f = new MeshForge(); draw(f); return forms[name] = new Form { mesh = Save(f.Make(), "hyakki_" + name), solid = solid }; }
    static float Land3(float x, float z) => Physics.RaycastAll(new Vector3(x, 220, z), Vector3.down, 300, 1, QueryTriggerInteraction.Ignore).Where(h => h.collider.name.StartsWith("hyakki_ground")).Select(h => h.point.y).DefaultIfEmpty(0).Max();
    static Vector3 OnLand(Vector3 p, float up = 0) => new Vector3(p.x, Land3(p.x, p.z) + up, p.z);
    /// <summary>組んだ形を、地面に置く。向きは、正面(+z)を向ける先</summary>
    static GameObject Raise(string form, Vector3 at, Vector3 front, float scale = 1, float up = 0, bool ground = true)
    {
        var d = front - at; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var F = forms[form]; var g = MeshObj(form, F.mesh, mats["hyakki_plain"]); g.transform.SetParent(town, true); g.transform.SetPositionAndRotation(ground ? OnLand(at, up) : at + Vector3.up * up, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = Vector3.one * scale;
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; foreach (var (c, s) in F.solid) Box(g, c, s); return g;
    }
    /// <summary>これまでの章の置き物を、地面に置く</summary>
    static GameObject Old3(string model, Vector3 at, float yaw = 0, float s = 1, float up = 0, bool shadow = true) { var g = Put(model, OnLand(at, up), yaw, s, town, shadow); g.GetComponent<MeshRenderer>().sharedMaterials = Wet(model); Solid(g, model); return g; }

    // ---- 家の部品 ----
    static void Walls(MeshForge f, Vector3 at, float w, float d, float h, Color wall, bool door)
    {
        f.Frustum(at, new Vector2(w, d), new Vector2(w, d), h, wall);
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Box(at + new Vector3(x * w / 2, h / 2, z * d / 2), new Vector3(.26f, h, .26f), Wood);
        foreach (float y in new[] { .12f, h * .52f, h - .12f }) { f.Box(at + new Vector3(0, y, 0), new Vector3(w + .1f, .16f, d + .1f), Wood); }
        // 格子窓。正面のまん中は戸口
        foreach (int side in new[] { -1, 1 }) foreach (int k in new[] { -1, 0, 1 })
        {
            if (side == 1 && k == 0 && door) { f.Box(at + new Vector3(0, 1.05f, d / 2 + .03f), new Vector3(1.5f, 2.1f, .1f), Dark); f.Box(at + new Vector3(0, 1.95f, d / 2 + .12f), new Vector3(1.7f, .62f, .05f), Cloth); continue; }
            var c = at + new Vector3(k * w * .31f, h * .66f, side * (d / 2 + .02f)); f.Box(c, new Vector3(w * .19f, h * .26f, .08f), Paper); for (int i = -2; i <= 2; i++) f.Box(c + new Vector3(i * w * .04f, 0, side * .04f), new Vector3(.05f, h * .26f, .05f), Wood);
        }
    }
    static void House(MeshForge f, float w, float d, int floors, Color wall, Color roof, float pitch = 1.9f, float stilt = 0)
    {
        f.Frustum(new Vector3(0, -2.2f, 0), new Vector2(w + 1.2f, d + 1.2f), new Vector2(w + .7f, d + .7f), 2.45f, Stone); float y = .25f;
        if (stilt > 0) { foreach (int x in new[] { -1, 0, 1 }) foreach (int z in new[] { -1, 1 }) f.Box(new Vector3(x * w * .46f, y + stilt / 2, z * d * .46f), new Vector3(.3f, stilt, .3f), Wood); f.Box(new Vector3(0, y + stilt - .1f, .5f), new Vector3(w + 1.4f, .2f, d + 1.9f), Old); for (int i = 0; i < 8; i++) f.Box(new Vector3(w * .32f, y + stilt - .22f - i * stilt / 8, d / 2 + 1.5f + i * .26f), new Vector3(1.3f, .1f, .3f), Old); y += stilt; }
        for (int i = 0; i < floors; i++)
        {
            float k = 1 - i * .17f, h = i == 0 ? 2.8f : 2.4f; Walls(f, new Vector3(0, y, 0), w * k, d * k, h, wall, i == 0); y += h;
            if (i < floors - 1) { float n = 1 - (i + 1) * .17f; f.Frustum(new Vector3(0, y - .1f, 0), new Vector2(w * k + 1.9f, d * k + 1.9f), new Vector2(w * n + .1f, d * n + .1f), .85f, roof, null, true); y += .5f; }
            else f.Roof(new Vector3(0, y, 0), new Vector2(w * k + 2, d * k + 2), pitch, w * k * .62f, roof);
        }
    }

    static void Forms()
    {
        forms = new Dictionary<string, Form>();
        Shape("家", f => House(f, 7.4f, 5.8f, 1, Old, Thatch, 2.7f), (new Vector3(0, 2, 0), new Vector3(7.8f, 8.4f, 6.2f)));
        Shape("二階屋", f => { House(f, 7, 6, 2, Plaster, Slate); f.Box(new Vector3(3.9f, 3.2f, 3.3f), new Vector3(.12f, 1.9f, .5f), Red); }, (new Vector3(0, 2.6f, 0), new Vector3(7.5f, 9.6f, 6.5f)));
        Shape("三階屋", f => { House(f, 6.4f, 6.4f, 3, C(.52f, .20f, .13f), Slate, 2.3f); foreach (int s in new[] { -1, 1 }) f.Pole(new Vector3(s * 2, 10.4f, 0), new Vector3(s * 2.4f, 12.3f, 0), .07f, .03f, Gold, 5); }, (new Vector3(0, 4, 0), new Vector3(6.9f, 12.4f, 6.9f)));
        Shape("高床", f => House(f, 5.6f, 5, 1, Old, C(.36f, .15f, .11f), 2.5f, 2.3f), (new Vector3(0, 3.9f, 0), new Vector3(6, 3.4f, 5.4f)), (new Vector3(-2.6f, 1, 0), new Vector3(.4f, 4, 5)), (new Vector3(2.6f, 1, 0), new Vector3(.4f, 4, 5)), (new Vector3(0, 1, 0), new Vector3(.4f, 4, 5)));
        Shape("蔵", f => { f.Frustum(new Vector3(0, -2.2f, 0), new Vector2(6, 5), new Vector2(5.6f, 4.6f), 2.9f, Stone); f.Frustum(new Vector3(0, .7f, 0), new Vector2(5.2f, 4.2f), new Vector2(5, 4), 3.8f, White); f.Box(new Vector3(0, 1.3f, 2.12f), new Vector3(1.5f, 2.2f, .2f), Iron); foreach (float y in new[] { 1.2f, 1.7f, 2.2f }) f.Box(new Vector3(0, y, 0), new Vector3(5.26f, .1f, 4.26f), Slate); f.Roof(new Vector3(0, 4.5f, 0), new Vector2(6.8f, 5.8f), 1.7f, 4.4f, Slate); }, (new Vector3(0, 2, 0), new Vector3(5.5f, 8, 4.5f)));
        Shape("屋根なし", f => { f.Frustum(new Vector3(0, -2, 0), new Vector2(7.4f, 6.2f), new Vector2(7, 5.8f), 2.25f, Stone); foreach (var (x, z, h) in new[] { (-3f, 2.4f, 2.7f), (3f, 2.4f, 1.9f), (-3f, -2.4f, 2.9f), (3f, -2.4f, 2.8f), (0f, -2.4f, 2.8f) }) f.Box(new Vector3(x, h / 2 + .2f, z), new Vector3(.28f, h, .28f), Wood); f.Box(new Vector3(0, 1.3f, -2.4f), new Vector3(5.9f, 2.2f, .14f), Old); f.Box(new Vector3(-3, 1.1f, 0), new Vector3(.14f, 1.8f, 4.6f), Old); f.Box(new Vector3(0, 2.95f, -2.4f), new Vector3(6.6f, .2f, .22f), Wood); f.Box(new Vector3(.8f, 1.3f, .4f), new Vector3(.2f, 4.6f, .2f), Wood, Quaternion.Euler(0, 20, 58)); f.Box(new Vector3(1.4f, .5f, .8f), new Vector3(4.2f, .16f, .2f), Wood, Quaternion.Euler(0, 34, 7)); f.Box(new Vector3(-.5f, .55f, -1.6f), new Vector3(1.5f, .6f, .8f), C(.36f, .24f, .15f)); },
            (new Vector3(0, -.9f, 0), new Vector3(7.2f, 2.3f, 6)), (new Vector3(0, 1.4f, -2.4f), new Vector3(6, 3, .3f)), (new Vector3(-3, 1.4f, 0), new Vector3(.3f, 3, 4.8f)));
        Shape("屋敷", f =>
        {
            f.Frustum(new Vector3(0, -3, 0), new Vector2(22, 15), new Vector2(20.5f, 13.5f), 3.9f, Stone); Walls(f, new Vector3(0, .9f, -.6f), 18, 9.6f, 3.6f, Plaster, true); f.Box(new Vector3(0, .95f, 5.2f), new Vector3(19, .18f, 2.6f), Old); for (int i = 0; i < 6; i++) f.Box(new Vector3(-9 + i * 3.6f, 2.7f, 6.2f), new Vector3(.34f, 3.6f, .34f), Red);
            for (int i = 0; i < 5; i++) f.Box(new Vector3(0, .8f - i * .2f, 6.7f + i * .34f), new Vector3(4.4f, .2f, .4f), Stone); f.Frustum(new Vector3(0, 4.35f, 0), new Vector2(23, 16.5f), new Vector2(14, 8), 1.9f, Slate, null, true); Walls(f, new Vector3(0, 6.1f, -.2f), 12.5f, 6.8f, 2.6f, C(.58f, .18f, .11f), false); f.Roof(new Vector3(0, 8.7f, -.2f), new Vector2(16, 10.4f), 3.3f, 8.6f, Slate, .2f); foreach (int s in new[] { -1, 1 }) f.Pole(new Vector3(s * 4.3f, 12, -.2f), new Vector3(s * 5.2f, 13.6f, -.2f), .16f, .04f, Gold, 6);
        }, (new Vector3(0, -1, 0), new Vector3(20.8f, 3.9f, 13.8f)), (new Vector3(0, 4.5f, -.6f), new Vector3(18.4f, 9, 10)), (new Vector3(0, .2f, 7.3f), new Vector3(4.4f, .5f, 1.6f)), (new Vector3(0, .5f, 6.9f), new Vector3(4.4f, .5f, .8f)));
        Shape("櫓", f => { foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Pole(new Vector3(x * 1.9f, -2, z * 1.9f), new Vector3(x * 1.2f, 8.2f, z * 1.2f), .17f, .14f, Wood, 6); foreach (float y in new[] { 2f, 4.6f }) foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(0, y, s * 1.6f), new Vector3(3.3f, .14f, .1f), Old, Quaternion.Euler(0, 0, 24)); f.Box(new Vector3(s * 1.6f, y, 0), new Vector3(.1f, .14f, 3.3f), Old, Quaternion.Euler(24, 0, 0)); } f.Box(new Vector3(0, 8.2f, 0), new Vector3(3.6f, .2f, 3.6f), Old); foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(0, 8.8f, s * 1.7f), new Vector3(3.5f, .8f, .08f), Red); f.Box(new Vector3(s * 1.7f, 8.8f, 0), new Vector3(.08f, .8f, 3.5f), Red); } foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Box(new Vector3(x * 1.5f, 9.4f, z * 1.5f), new Vector3(.16f, 2.4f, .16f), Wood); f.Roof(new Vector3(0, 10.5f, 0), new Vector2(5, 5), 2.1f, .8f, Slate, .2f); }, (new Vector3(0, 3, 0), new Vector3(3.6f, 10, 3.6f)));
        Shape("茶屋", f =>
        {
            House(f, 9, 5.4f, 1, Old, Thatch, 3.1f); f.Box(new Vector3(0, 2.5f, 4.1f), new Vector3(9.4f, .14f, 2.8f), Thatch, Quaternion.Euler(14, 0, 0)); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * 4.3f, 1.2f, 5.2f), new Vector3(.18f, 2.4f, .18f), Wood); f.Box(new Vector3(-4.9f, 2.0f, 4.2f), new Vector3(.08f, 1.7f, .6f), Red);
            f.Box(new Vector3(2.9f, .5f, 3.6f), new Vector3(1.5f, .9f, .9f), Stone); f.Ball(new Vector3(2.9f, 1.15f, 3.6f), new Vector3(.42f, .36f, .42f), Iron);
        }, (new Vector3(0, 2, 0), new Vector3(9.4f, 8, 5.8f)), (new Vector3(2.9f, .5f, 3.6f), new Vector3(1.5f, 1.4f, .9f)));
        Shape("縁台", f => { f.Box(new Vector3(0, .42f, 0), new Vector3(2.0f, .1f, .8f), Red); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .8f, .2f, 0), new Vector3(.1f, .4f, .6f), Wood); });
        Shape("野点傘", f => { f.Pole(new Vector3(0, 0, 0), new Vector3(0, 2.9f, 0), .05f, .04f, Wood, 6); f.Pole(new Vector3(0, 2.45f, 0), new Vector3(0, 3.05f, 0), 1.7f, .05f, C(.74f, .12f, .09f), 12, C(.95f, .30f, .18f)); });
        Shape("塀", f => { f.Frustum(new Vector3(0, -2, 0), new Vector2(6.1f, .9f), new Vector2(6.1f, .7f), 2.5f, Stone); f.Box(new Vector3(0, 1.5f, 0), new Vector3(6, 2, .34f), White); f.Roof(new Vector3(0, 2.5f, 0), new Vector2(6.3f, 1.2f), .5f, 6, Slate, 0, .1f); }, (new Vector3(0, 1, 0), new Vector3(6.1f, 5, .7f)));
        Shape("柵", f => { for (int i = 0; i < 9; i++) f.Pole(new Vector3(-2.4f + i * .6f, -1.2f, 0), new Vector3(-2.4f + i * .6f, 2.5f + .16f * (i % 3), 0), .17f, .13f, i % 2 == 0 ? Wood : Old, 6, Old); foreach (float y in new[] { .9f, 1.9f }) f.Box(new Vector3(0, y, .16f), new Vector3(5.3f, .14f, .1f), Wood); }, (new Vector3(0, .8f, 0), new Vector3(5.4f, 4.4f, .5f)));
        Shape("城壁", f => { f.Frustum(new Vector3(0, -6, 0), new Vector2(8.2f, 4.6f), new Vector2(8.2f, 1.6f), 7, Stone); f.Box(new Vector3(0, 2.1f, 0), new Vector3(8.1f, 2.4f, .5f), White); for (int i = -1; i < 2; i++) f.Box(new Vector3(i * 2.4f, 2.1f, 0), new Vector3(.3f, .5f, .56f), Dark); f.Roof(new Vector3(0, 3.3f, 0), new Vector2(8.3f, 1.7f), .7f, 8, Slate, 0, .14f); }, (new Vector3(0, .5f, 0), new Vector3(8.2f, 7, 1.2f)));
        Shape("隅櫓", f => { f.Frustum(new Vector3(0, -6, 0), new Vector2(10, 10), new Vector2(7, 7), 7.4f, Stone); Walls(f, new Vector3(0, 1.4f, 0), 6, 6, 2.8f, White, false); f.Frustum(new Vector3(0, 4.1f, 0), new Vector2(8, 8), new Vector2(4.8f, 4.8f), 1, Slate, null, true); Walls(f, new Vector3(0, 5, 0), 4.6f, 4.6f, 2.3f, C(.60f, .16f, .10f), false); f.Roof(new Vector3(0, 7.3f, 0), new Vector2(6.8f, 6.8f), 2.1f, 2.4f, Slate, .2f); }, (new Vector3(0, 1.5f, 0), new Vector3(7, 15, 7)));
        Shape("天守", f =>
        {
            f.Frustum(new Vector3(0, -3, 0), new Vector2(27, 25), new Vector2(20, 18), 10, Stone); float y = 7, w = 18.5f, d = 16.5f;
            for (int i = 0; i < 5; i++)
            {
                float h = 4.3f - i * .28f; Walls(f, new Vector3(0, y, 0), w, d, h, i is 1 or 3 ? C(.60f, .15f, .09f) : White, false); y += h; float nw = w * .78f, nd = d * .78f;
                if (i == 4) { f.Roof(new Vector3(0, y, 0), new Vector2(w + 3.4f, d + 3.4f), 4.2f, w * .6f, Slate, .2f, .4f); foreach (int s in new[] { -1, 1 }) { f.Pole(new Vector3(s * w * .32f, y + 4.2f, 0), new Vector3(s * w * .42f, y + 6.3f, 0), .34f, .06f, Gold, 6); } }
                else { f.Frustum(new Vector3(0, y - .1f, 0), new Vector2(w + 3.6f, d + 3.6f), new Vector2(nw + .2f, nd + .2f), 1.9f, Slate, null, true); if (i is 0 or 2) foreach (int s in new[] { -1, 1 }) f.Push(new Vector3(0, y + .2f, s * (nd / 2 + .9f)), s > 0 ? 0 : 180).Frustum(Vector3.zero, new Vector2(w * .42f, 2.2f), new Vector2(.3f, 1.8f), 2.7f, Slate, null, true).Pop(); y += 1.4f; }
                w = nw; d = nd;
            }
        }, (new Vector3(0, 2, 0), new Vector3(23, 10, 21)), (new Vector3(0, 16, 0), new Vector3(18.5f, 20, 16.5f)));
        Shape("城門", f => { foreach (int s in new[] { -1, 1 }) { f.Box(new Vector3(s * 3.9f, 2.6f, 0), new Vector3(1, 7.2f, 1), Red); f.Box(new Vector3(s * 3.3f, 2.3f, 1.3f), new Vector3(.18f, 4.4f, 2.6f), Wood); f.Frustum(new Vector3(s * 7.2f, -4, 0), new Vector2(6.4f, 4), new Vector2(5.6f, 2.6f), 8.2f, Stone); } f.Box(new Vector3(0, 5.3f, 0), new Vector3(10, .9f, 1.3f), Wood); Walls(f, new Vector3(0, 5.8f, 0), 17, 4, 2.8f, White, false); f.Roof(new Vector3(0, 8.6f, 0), new Vector2(20.5f, 7.4f), 2.9f, 13, Slate, .16f); },
            (new Vector3(-6.9f, 2, 0), new Vector3(6.8f, 10, 2.8f)), (new Vector3(6.9f, 2, 0), new Vector3(6.8f, 10, 2.8f)), (new Vector3(0, 7.5f, 0), new Vector3(17, 4, 4)));
        Shape("里の門", f => { foreach (int s in new[] { -1, 1 }) { f.Pole(new Vector3(s * 3.1f, 0, 0), new Vector3(s * 3.1f, 4.9f, 0), .42f, .36f, Red, 10); f.Box(new Vector3(s * 3.1f, .25f, 0), new Vector3(1.1f, .5f, 1.1f), Stone); } f.Box(new Vector3(0, 4.1f, 0), new Vector3(7.8f, .42f, .5f), Wood); f.Box(new Vector3(0, 4.9f, 0), new Vector3(8.8f, .5f, .7f), Red); f.Box(new Vector3(0, 4.5f, .3f), new Vector3(1.5f, .8f, .12f), Gold); f.Roof(new Vector3(0, 5.2f, 0), new Vector2(10.6f, 3.6f), 1.9f, 7, Slate, .24f); foreach (int s in new[] { -1, 1 }) f.Ball(new Vector3(s * 1.9f, 3.5f, .35f), new Vector3(.3f, .42f, .3f), C(1, .42f, .16f)); }, (new Vector3(-3.1f, 2.4f, 0), new Vector3(.9f, 5, .9f)), (new Vector3(3.1f, 2.4f, 0), new Vector3(.9f, 5, .9f)));
        Shape("露店", f => { foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Box(new Vector3(x * 1.4f, 1.1f, z * .9f), new Vector3(.12f, 2.3f, .12f), Wood); f.Box(new Vector3(0, .8f, .5f), new Vector3(2.9f, .12f, 1.1f), Old); for (int i = 0; i < 6; i++) f.Box(new Vector3(-1.5f + i * .6f, 2.35f, .1f), new Vector3(.6f, .06f, 2.5f), i % 2 == 0 ? Red : White, Quaternion.Euler(10, 0, 0)); for (int i = 0; i < 7; i++) f.Ball(new Vector3(-1.15f + i * .38f, .97f, .5f + .16f * (i % 2)), Vector3.one * .15f, i % 3 == 0 ? C(.88f, .34f, .08f) : i % 3 == 1 ? C(.72f, .10f, .08f) : C(.80f, .68f, .22f), 8); }, (new Vector3(0, .8f, .2f), new Vector3(3, 1.7f, 2)));
        Shape("旗", f => { f.Pole(new Vector3(0, -.6f, 0), new Vector3(0, 5.4f, 0), .06f, .05f, Wood, 6); f.Box(new Vector3(.42f, 3.9f, 0), new Vector3(.8f, 2.7f, .03f), Red); f.Ball(new Vector3(.42f, 4.2f, 0), new Vector3(.24f, .24f, .05f), Gold); });
        Shape("稲架", f => { foreach (int s in new[] { -1, 0, 1 }) f.Pole(new Vector3(s * 2, -.4f, 0), new Vector3(s * 2, 1.7f, 0), .06f, .05f, Wood, 5); f.Box(new Vector3(0, 1.55f, 0), new Vector3(4.5f, .08f, .08f), Wood); for (int i = 0; i < 14; i++) f.Frustum(new Vector3(-2.05f + i * .315f, .45f, 0), new Vector2(.34f, .78f), new Vector2(.26f, .14f), 1.16f, C(1, .80f, .34f)); }, (new Vector3(0, .9f, 0), new Vector3(4.5f, 2, .6f)));
        Shape("水車小屋", f => { House(f, 5.4f, 4.6f, 1, Old, Thatch, 2.4f); f.Push(new Vector3(-3.6f, .8f, 0)); for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(i * 30, 0, 0); f.Box(q * new Vector3(0, 1.9f, 0), new Vector3(.9f, .1f, 1.02f), Wood, q); f.Box(q * new Vector3(0, .95f, 0), new Vector3(.12f, 1.9f, .1f), Old, q); } f.Pop(); }, (new Vector3(0, 2, 0), new Vector3(5.8f, 8, 5)), (new Vector3(-3.6f, .8f, 0), new Vector3(1, 4, 4)));
        Shape("坑口", f => { f.Frustum(new Vector3(0, -3, -3.4f), new Vector2(13, 9), new Vector2(7, 5), 9.5f, C(.25f, .24f, .25f)); f.Box(new Vector3(0, 1.3f, 1.0f), new Vector3(3, 3, .9f), C(.02f, .02f, .02f)); foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * 1.7f, 1.4f, 1.3f), new Vector3(.4f, 3.4f, .8f), Wood); f.Box(new Vector3(0, 3.1f, 1.3f), new Vector3(4.6f, .5f, .9f), Wood); f.Ball(new Vector3(0, 3.9f, 1.4f), new Vector3(.28f, .4f, .28f), C(1, .46f, .16f)); }, (new Vector3(0, 1.5f, -3), new Vector3(11, 9, 8.6f)));
        Shape("たたら場", f => { House(f, 11, 8, 1, C(.24f, .20f, .18f), C(.14f, .13f, .14f), 2.6f); f.Frustum(new Vector3(3, 4.2f, 0), new Vector2(2, 2), new Vector2(1.3f, 1.3f), 5, Stone); f.Box(new Vector3(0, .9f, 4.1f), new Vector3(1.3f, 1, .2f), C(1, .36f, .10f)); }, (new Vector3(0, 2, 0), new Vector3(11.4f, 8, 8.4f)));
        Shape("鉱車", f => { f.Push(new Vector3(0, .5f, 0)).Frustum(Vector3.zero, new Vector2(.9f, 1.4f), new Vector2(1.2f, 1.8f), .8f, Iron, C(.12f, .11f, .12f)).Pop(); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) f.Pole(new Vector3(x * .5f - .05f, .26f, z * .5f), new Vector3(x * .5f + .05f, .26f, z * .5f), .26f, .26f, Iron, 10); for (int i = 0; i < 4; i++) f.Ball(new Vector3(-.3f + .2f * i, 1.34f, .5f - .35f * i), Vector3.one * .28f, i % 2 == 0 ? C(.16f, .15f, .17f) : C(.42f, .22f, .16f), 6); }, (new Vector3(0, .8f, 0), new Vector3(1.2f, 1.6f, 1.8f)));
        Shape("鉱路", f => { foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * .5f, .12f, 0), new Vector3(.09f, .12f, 4.1f), Iron); for (int i = 0; i < 6; i++) f.Box(new Vector3(0, .04f, -1.7f + i * .68f), new Vector3(1.5f, .1f, .2f), Wood); });
        Shape("炉の穴", f => { for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; f.Ball(new Vector3(Mathf.Cos(a) * 5.4f, .2f, Mathf.Sin(a) * 5.4f), new Vector3(1.5f, .9f + .5f * (i % 3), 1.5f), C(.20f, .19f, .20f), 7); } f.Pole(new Vector3(0, -1, 0), new Vector3(0, .22f, 0), 4.8f, 4.8f, C(1, .30f, .08f), 16); }, (new Vector3(0, .8f, 0), new Vector3(8.5f, 2.6f, 12)), (new Vector3(0, .8f, 0), new Vector3(12, 2.6f, 8.5f)));
        Shape("道しるべ", f => { f.Box(new Vector3(0, .9f, 0), new Vector3(.18f, 2.2f, .18f), Wood); f.Box(new Vector3(.45f, 1.7f, .06f), new Vector3(1.1f, .3f, .08f), Old); f.Box(new Vector3(-.35f, 1.3f, .06f), new Vector3(.9f, .26f, .08f), Old); });
    }

    /// <summary>a から b へ渡す橋。sag が正なら垂れ、負なら反る。当たりは板1枚と、両側の欄干</summary>
    static void Bridge(string name, Vector3 a, Vector3 b, float wide, float sag, Color color, bool legs, int parts)
    {
        var d = b - a; var flat = new Vector3(d.x, 0, d.z); var q = Quaternion.LookRotation(flat); float len = flat.magnitude; var f = new MeshForge(); var V = new List<Vector3>(); var T = new List<int>();
        Vector3 At(float t) => new Vector3(0, d.y * t - sag * 4 * t * (1 - t), len * t);
        for (int i = 0; i <= parts; i++) { var p = At((float)i / parts); foreach (int s in new[] { -1, 1 }) { V.Add(p + new Vector3(s * wide / 2, 0, 0)); V.Add(p + new Vector3(s * wide / 2, 1.15f, 0)); } if (i < parts) { int k = i * 4; T.AddRange(new[] { k, k + 4, k + 2, k + 2, k + 4, k + 6, k, k + 1, k + 4, k + 1, k + 5, k + 4, k, k + 4, k + 1, k + 1, k + 4, k + 5, k + 2, k + 6, k + 3, k + 3, k + 6, k + 7, k + 2, k + 3, k + 6, k + 3, k + 7, k + 6 }); } }
        int planks = Mathf.RoundToInt(len / .5f); for (int i = 0; i < planks; i++) { float t = (i + .5f) / planks; var p = At(t); var n = At(Mathf.Min(1, t + .01f)) - At(Mathf.Max(0, t - .01f)); f.Box(p - Vector3.up * .07f, new Vector3(wide + .2f, .12f, .44f), Color.Lerp(Old, Wood, (i * 7 % 5) * .14f), Quaternion.LookRotation(n)); }
        for (int i = 0; i < parts; i++) { Vector3 p = At((float)i / parts), n = At((float)(i + 1) / parts); foreach (int s in new[] { -1, 1 }) { var o = new Vector3(s * (wide / 2 + .05f), 0, 0); float thick = sag > 0 ? .035f : .09f; f.Pole(p + o, p + o + Vector3.up * 1.2f, thick, thick, color, 6, sag > 0 ? color : Gold); foreach (float y in new[] { .55f, 1.1f }) f.Pole(p + o + Vector3.up * y, n + o + Vector3.up * y, thick * .8f, thick * .8f, color, 5); if (sag <= 0) f.Pole(p + o - Vector3.up * .22f, n + o - Vector3.up * .22f, .17f, .17f, color, 5); } if (legs && i % 2 == 1) foreach (int s in new[] { -1, 1 }) { f.Pole(p + new Vector3(s * (wide / 2 - .3f), -a.y - d.y * i / parts - 3.4f, 0), p + new Vector3(s * (wide / 2 - .3f), -.2f, 0), .3f, .26f, color, 8); f.Box(p + new Vector3(0, -.45f, 0), new Vector3(wide + .6f, .34f, .36f), color); } }
        var g = MeshObj(name, Save(f.Make(), "hyakki_" + name), mats["hyakki_plain"]); g.transform.SetParent(town, true); g.transform.SetPositionAndRotation(a, q); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; var m = new Mesh(); m.SetVertices(V); m.SetTriangles(T, 0); m.RecalculateBounds(); g.AddComponent<MeshCollider>().sharedMesh = Save(m, "hyakki_" + name + "_walk");
    }

    static bool Clear3(Vector3 p, float gap, List<(Vector3, float)> taken) => RoadAt(V2(p)).bare > gap && taken.All(t => (V2(t.Item1) - V2(p)).magnitude > t.Item2 + gap);

    /// <summary>建物と橋と、目印になる物</summary>
    static void Town(out Transform roofless)
    {
        town = Node("建物").transform; Forms(); var taken = new List<(Vector3, float)>();
        GameObject Stand(string form, Vector3 at, Vector3 front, float r, float s = 1, float up = 0) { taken.Add((at, r)); return Raise(form, at, front, s, up); }

        // ---- 峠 ----
        { Vector3 a = OnLand(Map.StairFoot), b = OnLand(Map.StairTop); var d = new Vector3(b.x - a.x, 0, b.z - a.z); float len = d.magnitude; var f = new MeshForge(); const int N = 100; for (int i = 0; i < N; i++) { float rise = (b.y - a.y) / N; float y = rise * (i + 1) - .22f, z = len * (i + .5f) / N, mid = 1.15f + (i * 29 % 5) * .07f; f.Box(new Vector3(0, y, z), new Vector3(mid * 2, .5f, len / N + .02f), Color.Lerp(C(.60f, .58f, .53f), Stone, (i * 13 % 7) * .11f));
              foreach (int s in new[] { -1, 1 }) f.Box(new Vector3(s * (mid + 2.25f) / 2, y - .012f * ((i * 17 + s + 1) % 3), z), new Vector3(2.25f - mid, .5f, len / N + .02f), Color.Lerp(C(.37f, .38f, .33f), C(.27f, .31f, .22f), ((i * 11 + s * 2 + 2) % 5) * .2f)); }   // 踏まれるまん中は明るく、両隅は苔で暗い
          var g = MeshObj("百段の石段", Save(f.Make(), "hyakki_steps"), mats["hyakki_stone"]); g.transform.SetParent(town, true); g.transform.SetPositionAndRotation(a + Vector3.up * .05f, Quaternion.LookRotation(d)); float pitch = Mathf.Atan2(b.y - a.y, len) * Mathf.Rad2Deg, slope = Mathf.Sqrt(len * len + (b.y - a.y) * (b.y - a.y)); var ramp = Node("石段の当たり", g.transform); ramp.transform.localPosition = new Vector3(0, (b.y - a.y) / 2 + .02f, len / 2); ramp.transform.localRotation = Quaternion.Euler(-pitch, 0, 0); Box(ramp, new Vector3(0, -.15f, 0), new Vector3(4.6f, .3f, slope + .5f)); }
        PassForms(); PassTea();
        foreach (int s in new[] { -1, 1 }) { Old3("lantern", Map.StairTop + new Vector3(s * 3.4f, 0, s * 2.2f), 0, .8f); Old3("lantern", Map.StairFoot + new Vector3(s * 3.6f, 0, s * 2.3f), 0, .8f); }
        Stand("茶屋", Map.Tea + new Vector3(-.4f, 0, 12.4f), Map.Tea + new Vector3(-1.8f, 0, 0), 7); Raise("縁台", Map.Tea + new Vector3(-2.3f, 0, 6.2f), Map.Tea); Raise("縁台", Map.Tea + new Vector3(1.9f, 0, 5.4f), Map.Tea); Raise("野点傘", Map.Tea + new Vector3(-4.2f, 0, 6.3f), Map.Tea); Raise("縁台", Map.View + new Vector3(3.6f, 0, 3.4f), Map.View);
        Stand("蔵", TeaStore, TeaHouse, 5, .8f); Old3("sato_barrel", Map.Tea + new Vector3(5.2f, 0, 7.4f)); Old3("sato_firewood", Map.Tea + new Vector3(6.6f, 0, 9), 90); Raise("道しるべ", Map.Tea + new Vector3(-5.5f, 0, -3.6f), Map.Tea + new Vector3(0, 0, 9)); Raise("旗", Map.Tea + new Vector3(-7, 0, 7), Map.Start);
        Old3("jizo", Map.Dosojin + new Vector3(3.4f, 0, 1.2f), -110, .9f); Old3("jizo", Map.Dosojin + new Vector3(3.9f, 0, 2.2f), -100, .7f); Raise("道しるべ", Map.Dosojin + new Vector3(-3, 0, -1.5f), Map.Tea);

        // ---- 天狗の里 ----
        { var axis = (V2(Map.Below) - V2(Map.Gate)).normalized; var side = new Vector3(axis.y, 0, -axis.x); var o = new Vector3(axis.x, 0, axis.y); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { var p = Map.Gate + side * s * (6.9f + i * 5.3f) - o * (i * i * .35f); Raise("柵", p, p + o); } Stand("櫓", Map.Gate + side * 9 - o * 6, Map.Below, 4); }
        var bare = Stand("屋根なし", new Vector3(-17, 0, 18.5f), new Vector3(-12, 0, 4), 6); roofless = bare.transform;
        taken.Add((new Vector3(-12, 0, 4), 4)); Stand("屋敷", Map.Hall + new Vector3(0, 0, 3.5f), Map.Hall + new Vector3(.4f, 0, -20), 14); foreach (int s in new[] { -1, 1 }) Old3("lantern", Map.Hall + new Vector3(s * 3.8f, 0, -9), 0, .8f);
        string[] kinds = { "二階屋", "家", "三階屋", "高床", "家", "蔵", "二階屋", "高床" }; int k = 0;
        foreach (var (r, n, off) in new[] { (22.5f, 16, .2f), (31f, 21, .05f), (40f, 27, .3f), (49f, 32, .6f) }) for (int i = 0; i < n; i++)
        {
            float a = (i + off + Random.Range(-.14f, .14f)) * Mathf.PI * 2 / n; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (r + Random.Range(-1.6f, 1.6f)); string kind = kinds[k % kinds.Length]; if (RoadAt(V2(p)).bare < 5 || !Clear3(p, 4.3f, taken) || RiverAway(V2(p)) < 30) continue;
            float lo = 99, hi = -99; foreach (var c in new[] { new Vector3(3, 0, 3), new Vector3(-3, 0, 3), new Vector3(3, 0, -3), new Vector3(-3, 0, -3) }) { float y = Land3(p.x + c.x, p.z + c.z); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } if (hi - lo > 2.4f || Mathf.Abs(hi - 24) > 9) continue;
            var g = Stand(kind, p, new Vector3(p.x * .2f + Random.Range(-5f, 5f), 0, p.z * .2f), 4.6f, Random.Range(.92f, 1.1f)); g.transform.position = new Vector3(p.x, hi - .1f, p.z); k++;
            if (k % 2 == 0) { var q = p + g.transform.right * 5.0f + g.transform.forward * 2; if (RoadAt(V2(q)).bare > 1) Old3(k % 4 == 0 ? "sato_barrel" : k % 6 == 0 ? "sato_laundry" : "sato_firewood", q, Random.value * 360); }
        }
        Raise("櫓", new Vector3(-20, 0, -14), Vector3.zero); Raise("露店", new Vector3(12.5f, 0, -12), Vector3.zero); Raise("露店", new Vector3(17, 0, -3.8f), Vector3.zero); Raise("露店", new Vector3(-3.6f, 0, -14.5f), Vector3.zero); Raise("露店", new Vector3(-13.6f, 0, -9), Vector3.zero);
        Old3("sato_baskets", new Vector3(14.6f, 0, -11.2f), 40); for (int i = 0; i < 7; i++) { float a = i * .9f + .35f; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 15.6f; if (RoadAt(V2(p)).away > -12 && Clear3(p, .4f, taken)) Raise("旗", p, Vector3.zero); }

        // ---- 西: 川の橋と黄金平原 ----
        Bridge("西の橋", new Vector3(-93, 5.45f, -35.6f), new Vector3(-127, 5.45f, -48.4f), 3.6f, -1.1f, Wood, true, 12); Stand("水車小屋", new Vector3(-82, 0, -45), new Vector3(-76, 0, -30), 5);
        for (int i = 0; i < 26; i++) { var p = Map.Plain + new Vector3(Random.Range(-46f, 30f), 0, Random.Range(-52f, 42f)); if (Clear3(p, 2.6f, taken)) { Stand("稲架", p, p + Quaternion.Euler(0, 20 + Random.Range(-12f, 12f), 0) * Vector3.forward, 2.4f); } }
        foreach (var (p, form) in new[] { (new Vector3(-200, 0, -48), "家"), (new Vector3(-176, 0, -92), "家"), (new Vector3(-234, 0, -58), "高床") }) Stand(form, p, Map.Plain, 5); Raise("道しるべ", new Vector3(-150, 0, -52), Map.Plaza); Old3("hokora", new Vector3(-250, 0, -72), 90, .5f);

        // ---- 東: 緋竹林の庵。北: 黒鉄山 ----
        Stand("家", Map.Clearing + new Vector3(5, 0, 5), Map.Clearing, 5); Old3("jizo", Map.Bamboo + new Vector3(4, 0, -3), -40, .8f); foreach (var p in new[] { new Vector3(-6, 0, 6), new Vector3(3, 0, -7) }) Old3("lantern", Map.Clearing + p, 0, .6f);
        Stand("たたら場", Map.Mine + new Vector3(-14, 0, 2), Map.Mine, 8); Stand("坑口", Map.Mine + new Vector3(13, 0, 6), Map.Mine, 8); Stand("坑口", Map.Crater + new Vector3(-15, 0, 5), Map.Crater, 8); Stand("炉の穴", Map.Crater + new Vector3(4, 0, 8.5f), Map.Mine, 7, .82f); Stand("高床", Map.Mine + new Vector3(10, 0, -11), Map.Mine, 4);
        { var mouth = Map.Mine + new Vector3(9, 0, 4.2f); var d = (Map.Mine + new Vector3(13, 0, 6) - Map.Mine).normalized; for (int i = 0; i < 3; i++) Raise("鉱路", mouth - d * (i * 4 + 1), mouth); Raise("鉱車", mouth - d * 4, mouth, 1, .1f); Raise("鉱車", Map.Mine + new Vector3(-4, 0, -7.5f), Map.Gate); }

        // ---- 南: 天風峡の吊り橋。北西: 大橋と紅葉城、上の宮 ----
        Bridge("吊り橋", OnLand(new Vector3(-20.9f, 0, -158.6f), .06f), OnLand(new Vector3(-29.2f, 0, -219.5f), .06f), 2.2f, 3.2f, C(.40f, .27f, .16f), false, 22); foreach (var (p, q) in new[] { (new Vector3(-20.7f, 0, -157.4f), Map.GorgeSouth), (new Vector3(-29.4f, 0, -220.6f), Map.Gorge) }) { var d = Vector3.Cross(Vector3.up, (q - p).normalized); foreach (int s in new[] { -1, 1 }) { var g = Raise("道しるべ", p + d * s * 1.7f, q, 1); g.name = "吊り橋の柱"; } }
        Stand("高床", Map.Gorge + new Vector3(10, 0, 3), Map.Gorge, 5); Old3("hokora", new Vector3(-4, 0, -268), 0, .55f); Old3("torii", new Vector3(-9, 0, -256), 24, .55f);
        Bridge("大橋", OnLand(new Vector3(-95.5f, 0, 130), .06f), OnLand(new Vector3(-146.5f, 0, 130), .06f), 6.4f, -2.2f, Red, true, 16); Stand("城門", Map.CastleGate + new Vector3(-3, 0, 0), Map.BridgeEast, 11);
        for (int i = 0; i < 20; i++) { float a = i * Mathf.PI * 2 / 20; var p = Map.Castle + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 24.4f; if (RoadAt(V2(p)).bare < 3.2f) continue; if (i % 5 == 2) Stand("隅櫓", p, Map.Castle + (p - Map.Castle) * 2, 5, .9f).transform.position = new Vector3(p.x, 36, p.z); else { var g = Raise("城壁", p, Map.Castle + (p - Map.Castle) * 2); g.transform.position = new Vector3(p.x, 36, p.z); } }
        { var keep = Stand("天守", Map.Castle + new Vector3(12.5f, 0, 0), Map.Castle + new Vector3(12.5f, 0, -40), 13, .85f); keep.transform.position = new Vector3(keep.transform.position.x, 36, keep.transform.position.z); }
        { var g = Old3("shrine", Map.Shrine + new Vector3(-6, 0, 3), 118, .5f); Box(g, new Vector3(0, 6, 0), new Vector3(24, 14, 18)); Old3("torii", new Vector3(-231, 0, 226), 105, .6f); Old3("torii", new Vector3(-197, 0, 203.5f), 0, .55f); foreach (int s in new[] { -1, 1 }) { Old3("lantern", Map.Shrine + new Vector3(3, 0, s * 4), 0, .8f); Old3("lantern", Map.Shrine + new Vector3(6, 0, s * 4.4f), 0, .8f); } taken.Add((Map.Shrine, 12)); }

        // ---- 遠くの山 ----
        var far = Put("sato_mount", new Vector3(0, -8, 0), 0, 3.3f, town, false); far.GetComponent<MeshRenderer>().sharedMaterials = Wet("sato_mount");
        // 見えない壁は、地図のいちばん外側だけ
        foreach (var (c, s) in new[] { (new Vector3(-297, 60, 0), new Vector3(2, 220, 600)), (new Vector3(297, 60, 0), new Vector3(2, 220, 600)), (new Vector3(0, 60, -297), new Vector3(600, 220, 2)), (new Vector3(0, 60, 297), new Vector3(600, 220, 2)) }) { var w = Node("地図の端", town); w.layer = Layers.Unseen; w.transform.position = c; Box(w, Vector3.zero, s); }
    }
}
