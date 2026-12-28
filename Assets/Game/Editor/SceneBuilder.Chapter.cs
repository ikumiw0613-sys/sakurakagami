// 第一章の進行と、その小物(薬草・玩具・父の刀・朽ちた祠・大鏡)を置く
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class SceneBuilder
{
    static void FirstChapter(PlayerController pc)
    {
        var duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        var folk = duel.folk;
        var c = new GameObject("Chapter").AddComponent<Chapter>();
        var home = c.transform;
        c.player = pc;
        c.duel = duel;
        c.story = duel.story;
        c.hud = duel.hud;
        c.folk = folk;
        c.atori = duel.story.atori;
        c.seal = duel.seal;
        c.fox = duel.fox;
        c.stray = duel.stray;
        duel.chapter = duel.story.chapter = c;

        // 場所: 目覚める所、咲かない桜(南の sakura0)、朽ちた祠(南西の隅)、大鏡(大桜の北東の水面)
        c.begin = new Vector3(2.0f, 0, -7.5f);
        c.beginYaw = 12;
        c.bareTree = new Vector3(9, 0, -21.5f);
        c.bareAt = new Vector3(6.6f, 0, -17.4f);
        c.bladeAt = new Vector3(-24.4f, 0, -20.8f);
        c.quay = new Vector3(-5.2f, 0, 2.6f);

        // 朽ちた祠: 少し傾き、東を向いて石段の上に立つ
        var step = Put("old_steps", new Vector3(-27.4f, 0, -20.8f), -90, 1, home);
        step.AddComponent<MeshCollider>().sharedMesh = Me("old_steps");
        var shrine = Put("hokora", new Vector3(-28.4f, .26f, -20.8f), -90, .46f, home);
        shrine.transform.rotation = Quaternion.Euler(0, -90, 0) * Quaternion.Euler(-3, 0, 4);
        Box(shrine, new Vector3(0, 3, 0), new Vector3(5, 7, 5));

        // お願いの品
        c.herbs = new[] { new Vector3(12.4f, 0, -7.4f), new Vector3(-15.5f, 0, -13.2f), new Vector3(-1.6f, 0, -20.5f) }.Select((at, i) => Put("herb", at, i * 70, 1.35f, home).transform).ToArray();
        c.toy = Put("toy_fox", new Vector3(-23.6f, 0, -12.9f), 130, 1.15f, home).transform;
        var glow = mats["glow"];
        var lamps = pc.GetComponent<PlayerEffects>().lamps;
        c.lanterns = new[] { new Vector3(-19, 0, -9), new Vector3(-7, 0, -16), new Vector3(8, 0, -14) }.Select(at => lamps.OrderBy(l => new Vector2(l.position.x - at.x, l.position.z - at.z).sqrMagnitude).First()).ToArray();
        c.lampLooks = c.lanterns.Select(l => (Renderer)l.GetComponent<MeshRenderer>()).ToArray();
        c.lampLit = glow;
        c.lampOut = Mat("lamp_out", "Environment", ("_Tint", C(.34f, .36f, .46f)), ("_Rim", .3f), ("_Emit", .02f));
        if (c.lampLooks.Any(r => !r.sharedMaterials.Contains(glow))) throw new Exception("灯籠の火の材質が見つかりません");

        // 父の刀: 地面や水面に落ちているときの姿
        c.fallen = Node("落ちた刀", home).transform;
        var blade = Put("katana", Vector3.zero, 0, 1, c.fallen);
        blade.transform.localPosition = Vector3.zero;
        // 椀: 左手に持つ
        var hand = pc.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
        c.cup = Put("cup", hand.position, 0, 1.1f, hand);
        c.cup.transform.position = hand.position - pc.transform.right * .10f + pc.transform.forward * .01f;
        c.cup.transform.rotation = pc.transform.rotation * Quaternion.Euler(0, 0, -90);
        c.cup.layer = PlayerL;

        // 水底の大鏡。面には、向こう側の昼の里が映る
        c.great = Node("大鏡", home).transform;
        c.great.position = new Vector3(-5.2f, 0, 5.4f);
        var frame = Put("great_mirror", c.great.position, 0, 1, c.great);
        const int N = 64;
        var m = new Mesh { vertices = Enumerable.Range(0, N).Select(i => new Vector3(Mathf.Cos(i * Mathf.PI * 2 / N), Mathf.Sin(i * Mathf.PI * 2 / N), 0) * 1.74f).Append(Vector3.zero).ToArray() };
        m.uv = m.vertices.Select(q => new Vector2(q.x / 1.74f * .48f + .5f, q.y / 1.74f * .48f + .5f)).ToArray();
        m.normals = m.vertices.Select(_ => Vector3.back).ToArray();
        m.colors = m.vertices.Select(_ => Color.white).ToArray();
        m.triangles = Enumerable.Range(0, N).SelectMany(i => new[] { N, (i + 1) % N, i }).ToArray();
        var face = MeshObj("大鏡の面", Save(m, "great_face"), Mat("great_face", "Environment", ("_MainTex", Tex("beyond_mirror")), ("_Emit", .9f), ("_Rim", 0f), ("_Spec", 0f), ("_Cull", 0f), ("_Tint", C(.92f, 1, 1.1f))));
        face.transform.SetParent(c.great, false);
        c.greatFace = face.GetComponent<Renderer>();
        // 砕けた破片
        var tri = new Mesh { vertices = new[] { new Vector3(-.15f, -.10f, 0), new Vector3(.17f, -.05f, 0), new Vector3(.02f, .19f, 0) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back }, colors = new[] { Color.white, Color.white, Color.white }, uv = new[] { new Vector2(.3f, .3f), new Vector2(.7f, .35f), new Vector2(.5f, .7f) }, triangles = new[] { 0, 2, 1 } };
        var piece = Save(tri, "great_shard");
        c.shards = Enumerable.Range(0, 34).Select(i => { var g = MeshObj("鏡の破片", piece, c.greatFace.sharedMaterial); g.transform.SetParent(home, true); return g.transform; }).ToArray();
        // 大桜の、目に見える部分だけ。当たりと影はそのまま
        var big = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name == "sakura2").OrderBy(g => (g.transform.position - folk.tree).sqrMagnitude).First();
        c.reflected = big.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).Select(r => r.gameObject).ToArray();

        c.branch = Tex("beyond_water");
        c.keyHerb = Tex("ui_key_herb");
        c.keyLight = Tex("ui_key_light");
        c.keyPick = Tex("ui_key_pick");
        c.keyGive = Tex("ui_key_give");
        c.keyQuell = Tex("ui_key_quell");
    }
}
