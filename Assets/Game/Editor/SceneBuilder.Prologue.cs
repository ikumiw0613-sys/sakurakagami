// 序章「鈴の音」の舞台: 第一章の社に、羽根・石・アトリ・夕暮れの空・通れない所の壁を足す
using System; using System.Linq; using UnityEngine;
public static partial class SceneBuilder
{
    static void Opening(PlayerController pc, SakuraWorld world, Renderer rays)
    {
        Physics.SyncTransforms();
        var o = new GameObject("Prologue").AddComponent<Prologue>();   // 起動画面(HTML)が、この名前で呼ぶ
        var home = Node("序章").transform;
        Vector3 On(float x, float z)   // 石段の坂や床の上
        {
            var hits = Physics.RaycastAll(new Vector3(x, 40, z), Vector3.down, 60).Where(h => h.collider is MeshCollider && h.collider.name is "ramp" or "walk" or "terrain").ToArray();
            if (hits.Length == 0) throw new Exception($"序章: 足場がない ({x}, {z})");
            return new Vector3(x, hits.Max(h => h.point.y), z);
        }
        // 羽根。淡い金の火をまとわせて、遠くからでも見えるようにする
        var glow = Mat("feather_glow", "Fx", ("_Mode", 0f), ("_Color", C(1.5f, .72f, .12f)), ("_Core", C(1.9f, 1.5f, .8f)), ("_Speed", .5f));
        var halo = Save(Cards(new[] { (new Vector3(0, -.22f, 0), new Vector2(.34f, .52f), .3f, 1f) }), "feather_glow");
        halo.bounds = new Bounds(Vector3.zero, Vector3.one * 2);
        Prologue.Feather Feather(float x, float z, string scene)
        {
            var f = Node("羽根", home).transform;
            f.position = On(x, z) + Vector3.up * .95f;
            Put("feather", f.position, 0, 1.5f, f, false);
            var g = MeshObj("羽根の光", halo, glow);
            g.transform.SetParent(f, false);
            return new Prologue.Feather { at = f, scene = scene };
        }
        o.feathers = new[] { Feather(-3.0f, 65.2f, "pro_feather1"), Feather(-6.4f, 52.4f, "pro_feather2"), Feather(-2.4f, 45.0f, "pro_feather3") };
        // 夕暮れのあいだだけある物: 石と、見えない壁
        var only = o.walls = Node("序章の壁", home);
        Transform Rock(string model, float x, float z, float height, float turn)
        {
            var b = Me(model).bounds;
            float s = height / b.max.y;
            var at = On(x, z);
            Put(model, at, turn, s, only.transform).AddComponent<SphereCollider>().radius = Mathf.Min(b.extents.x, b.extents.z) * .9f;
            var top = Node("とまる所", only.transform).transform;
            top.position = at + Vector3.up * height;
            return top;
        }
        o.stone = Rock("rock1", -1.4f, 40.0f, .75f, 40);
        o.brink = new Vector3(-4, 0, 24.6f);
        var rest = Rock("rock2", -4.6f, 21.6f, .6f, 110);
        o.lookFrom = rest.position;
        void Wall(Vector3 at, Vector3 size) { var w = Node("壁", only.transform); w.layer = Layers.Unseen; w.transform.position = at; Box(w, Vector3.zero, size); }
        Wall(new Vector3(-8.3f, 4, 25), new Vector3(.5f, 10, 11));
        Wall(new Vector3(.3f, 4, 25), new Vector3(.5f, 10, 11));
        Wall(new Vector3(-4, 4, 20), new Vector3(11, 10, .5f));
        Wall(new Vector3(-23.5f, 22, 63.9f), new Vector3(29, 14, .5f));   // 上の広場から、石段のほかへ降りないように
        Wall(new Vector3(14.6f, 22, 63.9f), new Vector3(27, 14, .5f));

        var (g_, bones, skin) = Skinned("atori", "アトリ", new Bounds(new Vector3(0, .5f, 0), Vector3.one * 2.6f));
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g_.transform.position = pc.transform.position + new Vector3(-.6f, 1.4f, 0);
        var bird = o.atori = g_.AddComponent<Atori>();
        bird.bones = bones;
        bird.player = pc;

        var duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        duel.prologue = o;
        duel.story.atori = bird;
        bird.story = o.story = duel.story;
        o.player = pc;
        o.duel = duel;
        o.hud = duel.hud;
        o.world = world;
        o.garden = UnityEngine.Object.FindFirstObjectByType<Garden>();
        o.fires = world.fires.Select(f => f.GetComponent<Renderer>()).Append(duel.path).ToArray();
        o.moonlit = new[] { rays };
        o.begin = On(-4, 69) + Vector3.up * .08f;
        o.dusk = Mat("dusk", "Sky", ("_Top", C(.10f, .12f, .36f)), ("_Mid", C(.52f, .30f, .50f)), ("_Low", C(1.05f, .52f, .30f)), ("_Glow", C(1.25f, .50f, .16f)), ("_CloudLit", C(1.15f, .62f, .46f)), ("_CloudDark", C(.40f, .24f, .42f)));
    }
}
