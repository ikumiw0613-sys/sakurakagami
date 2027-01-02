using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第九幕から第十一幕までの、幕の対応と始まりの姿。Later と同じ役目で、第十二幕からは Fest へ渡す
public partial class HyakkiStory
{
    [Header("第九幕から")] public RasetsuBoss king;
    [Tooltip("澪の龍の姿")] public LongBody dragon;

    IEnumerator Onward9(Maku a) => a > Maku.Edge ? Onward12(a) : a switch
    {
        Maku.Rematch => Rematch(), Maku.Mud => Mud(), Maku.Pretend => Pretend(), Maku.Hearth => Hearth(), Maku.Eve => Eve(), Maku.Fan => Fan(),
        Maku.Courier => Courier(), Maku.Vanguard => Vanguard(), Maku.Lunch => Lunch(), Maku.Dragon => Ride(),
        Maku.Keep1 => Archers(), Maku.Keep2 => Fort(), Maku.Keep3 => Armor(),
        Maku.Table => Feast(), Maku.Club => Club(), Maku.Fists => Fists(), Maku.Beat => OneBeat(), _ => Edge(),
    };

    /// <summary>時刻。戦いの日は、朝から夕方へ、少しずつ傾く</summary>
    static float Dusk9(Maku a) => a > Maku.Edge ? Dusk12(a) : a switch { Maku.Pretend => .15f, Maku.Hearth or Maku.Eve => .9f, Maku.Fan => .4f, Maku.Courier => .1f, Maku.Keep2 => .06f, Maku.Keep3 => .12f, Maku.Table => .16f, >= Maku.Club and <= Maku.Beat => .2f, Maku.Edge => .5f, _ => 0 };

    static readonly Vector3 Out = new Vector3(-9, 0, 5);   // 門の内側の、子供たちが遊ぶ所
    static Vector3 Floor(int n, float x, float z) => Map.Keep[n] + new Vector3(x, 0, z);
    static Vector3 Top(float x, float z) => Map.Top5 + new Vector3(x, 0, z);
    static Vector3 OnBridge(float x, float z = 0) => new Vector3(x, 18.5f, 130 + z);

    (Vector3, Vector3) Opening9(Maku a) => a > Maku.Edge ? Opening12(a) : a switch
    {
        Maku.Rematch => (Map.Field + new Vector3(8, 0, -3), Map.Field),
        Maku.Mud => (Map.Field + new Vector3(1.5f, 0, -.6f), Map.Field + new Vector3(-4, 0, 1)),
        Maku.Pretend => (Map.Gate + new Vector3(5.5f, 0, -3), Map.Gate),
        Maku.Hearth => (Map.Irori + new Vector3(0, 0, -1.5f), Map.Irori),
        Maku.Eve => (Map.Loft + new Vector3(.2f, 0, -1.9f), Map.Loft),
        Maku.Fan => (T("地図").position + new Vector3(0, 0, -1.7f), T("地図").position),
        Maku.Courier => (T("蔵の前").position + T("蔵の前").forward * 2.6f, T("蔵の前").position),
        Maku.Vanguard => (T("蕎麦屋の角").position, Map.Soba),
        Maku.Lunch => (Map.Hut4 + new Vector3(1.6f, 0, 0), Map.Hut5),
        Maku.Dragon => (OnBridge(-108), Map.CastleGate),
        Maku.Keep1 => (Floor(0, 0, -7), Map.Keep[0]),
        Maku.Keep2 => (Floor(1, 0, -7.4f), Map.Keep[1]),
        Maku.Keep3 => (Floor(2, 0, -7), Map.Keep[2]),
        Maku.Table or Maku.Club or Maku.Fists or Maku.Beat => (Top(3.2f, -4.5f), Top(0, 2)),
        _ => (Map.Gate + new Vector3(-9, 0, 8), Map.Plaza),
    };

    static bool Inside9(Maku a) => a is Maku.Hearth or Maku.Keep1 or Maku.Keep2 or Maku.Keep3;
    /// <summary>天守の中では、つぐみはひとり。アトリもいない</summary>
    static bool Alone(Maku a) => a is >= Maku.Table and <= Maku.Beat;

    void Scenery9(Maku a)
    {
        chapter.Indoor = Inside9(a) || a is Maku.Home or Maku.Offday or Maku.Mats ? 1 : a == Maku.Table ? .6f : 0;
        atori.gameObject.SetActive(!Alone(a));
        foreach (var n in new[] { "座敷", "寝間", "城の間", "回想", "囲炉裏", "天守一", "天守二", "天守三", "最上階", "天守の屋根" }) Hide(n);
        foreach (Transform c in T("床板")) c.gameObject.SetActive(true);
        dragon.gameObject.SetActive(false);
        if (a > Maku.Edge) { Scenery12(a); return; }
        var gate = Map.Gate + Out;
        switch (a)
        {
            case Maku.Rematch:
                Show("畑"); Stand(sangoku, Map.Field + new Vector3(4, 0, -1.6f), Map.Field); Set(karasu, 1.3f, -1.7f); Stand(mio, Map.Gate + new Vector3(8, 0, -3), Map.Field);
                break;
            case Maku.Mud:
                Show("畑", "裂けた袖"); Stand(white, Map.Field + new Vector3(-2.2f, 0, .4f), P); white.Armed = true;
                Stand(mio, Map.Field + new Vector3(3, 0, .9f), white.transform.position); mio.Armed = false; Stand(sangoku, Map.Field + new Vector3(2.6f, 0, -2.6f), white.transform.position); sangoku.Play(PlayerAnimation.Sit, 0);
                break;
            case Maku.Pretend:
                Show("つぐみ役の桶"); Set(mio, .1f, .62f); mio.Armed = false; mio.gap = .75f;
                kotaro.Place(gate + new Vector3(1.6f, 0, -.9f), Map.Gate); Stand(R("影役"), gate + new Vector3(-2.6f, 0, 1.8f), Map.Gate); R("影役").Storky = true; Stand(R("女の子"), gate + new Vector3(.6f, 0, 1.7f), Map.Gate);
                Stand(R("藁の鳥の子"), gate + new Vector3(-.7f, 0, -2.4f), Map.Gate); Stand(R("子供"), gate + new Vector3(-3.4f, 0, -.8f), Map.Gate);
                break;
            case Maku.Hearth:
                Show("囲炉裏", "魚一", "魚二", "アトリの皿", "回想");
                break;
            case Maku.Eve:
                Show("寝間"); Stand(momiji, Map.Loft + new Vector3(-.4f, 1.62f, .3f), Map.Loft + new Vector3(3, 1.6f, .3f)); momiji.Play(PlayerAnimation.Lie, 0);
                break;
            case Maku.Fan:
                Show("地図", "扇西", "扇東", "扇北"); Stand(karasu, T("地図").position + new Vector3(0, 0, 1.5f), P); Stand(R("玄風"), T("地図").position + new Vector3(3.4f, 0, 1.6f), P); Stand(momiji, T("地図").position + new Vector3(-2.3f, 0, .3f), P);
                break;
            case Maku.Courier:
                {
                    var f = T("蔵の前"); Show("蔵の戸", "橋の図"); var at = f.position + f.forward * 1.5f;
                    Stand(karasu, at + f.right * .9f, at - f.right); Stand(chidori, at - f.right * .7f, karasu.transform.position); T("橋の図").position = G(at + f.right * .1f - f.forward * .3f) + Vector3.up * .03f; T("橋の図").rotation = f.rotation;
                }
                break;
            case Maku.Vanguard:
                Show("城下の荷"); Set(momiji, .5f, 1.4f); Set(R("平吉"), -1.6f, -1.6f); Set(R("玄風"), 2.1f, -.6f); Troop9(-3.2f);
                break;
            case Maku.Lunch:
                Show("白布一", "白布二", "白布三", "白布四"); Stand(R("橋番"), Map.Hut5 + new Vector3(2.1f, 0, 0), P); Stand(R("橋番二"), Map.Hut5 + new Vector3(2.1f, 0, 1.5f), P); Stand(bandits[1], Map.Hut5 + new Vector3(.7f, 0, .6f), P); bandits[1].Armed = true;
                Stand(chidori, Map.Hut5 + new Vector3(1.6f, 0, -1.3f), P);
                foreach (var k in new[] { R("橋番"), R("橋番二"), bandits[1], chidori }) k.Grounded = false;
                break;
            case Maku.Dragon:
                Show("白布一", "白布二", "白布三", "白布四", "白布五", "大橋の跳ね板", "城門の扉"); Set(momiji, .4f, 1.3f); Set(R("平吉"), -1.6f, -1); Troop9(-3);
                break;
            case Maku.Keep1:
                Show("天守一"); Set(momiji, .2f, 1.3f); Stand(bandits[0], Floor(0, .6f, -4.4f), P);
                break;
            case Maku.Keep2:
                Show("天守二"); Set(momiji, .2f, 1.3f);
                break;
            case Maku.Keep3:
                Show("天守三", "飾り鎧"); Set(momiji, .2f, 1.3f);
                break;
            case Maku.Table:
                Show("最上階", "天守の屋根", "王の膳", "湯呑み", "祭りの櫓"); King3(Top(0, 3.1f)); king.actor.Play(PlayerAnimation.Sit, 0); Stand(R("猪助"), Top(-1.5f, 3.5f), Top(0, 3));
                T("額の目").localScale = new Vector3(1, .08f, 1); T("肩当て").gameObject.SetActive(true);
                break;
            case Maku.Club:
                Show("最上階", "天守の屋根"); Cleared(); King3(Top(0, 1.5f)); king.actor.Armed = true; T("肩当て").gameObject.SetActive(true);
                break;
            case Maku.Fists:
                Show("最上階", "屋根の残り", "捨てた金棒"); Cleared(); King3(Top(0, 1.5f)); T("肩当て").gameObject.SetActive(true);
                break;
            case Maku.Beat:
                Show("最上階", "屋根の残り", "捨てた金棒"); Cleared(); King3(Top(0, 1.5f));
                break;
            case Maku.Edge:
                Show("祭りの櫓"); Set(mio, 1.8f, 1.6f); Set(chidori, 1.9f, -1); Set(karasu, 4, 2.4f); Set(momiji, 3.6f, -.6f); Stand(R("伊助"), new Vector3(8, 24, 8), P); Stand(R("平吉"), Map.Gate + new Vector3(-4, 0, 4.5f), Map.Gate); Stand(R("玄風"), new Vector3(-3, 24, 12), P); Stand(R("笛の老人"), new Vector3(5, 24, 11), P); Stand(R("猪助"), new Vector3(10, 24, 11), P);
                break;
        }
    }

    /// <summary>羅刹を立たせる。床が割れても、王は梁の上にいる</summary>
    void King3(Vector3 at) { var k = R("羅刹"); k.Grounded = false; k.curious = false; Stand(k, at, P); k.Armed = false; Show("額の目"); T("額の目").localScale = Vector3.one; T("肩当て").GetComponent<Worn>().enabled = true; }
    /// <summary>戦いの邪魔にならないよう、膳は壁ぎわへ、湯呑みは隅へ寄せてある</summary>
    void Cleared() { Show("王の膳", "湯呑み", "祭りの櫓"); T("王の膳").position = Map.Top5 + new Vector3(0, 0, 4.4f); T("湯呑み").position = Top(-5.9f, 5.8f) + Vector3.up * .05f; }
    void Troop9(float back) { for (int i = 0; i < 4; i++) Set(Troops[i], back - i / 2 * 1.4f, i % 2 == 0 ? -1.3f : 1.3f); }

    /// <summary>途中で止めたとき、第九幕からの仕掛けを元へ戻す</summary>
    void Quiet9()
    {
        mio.gap = 1.7f;
        Quiet12();
        foreach (var r in roles) r.who.Storky = false;
        will.enabled = true;
        executioner.winds = firstWinds ??= executioner.winds;
        executioner.limit = 34;
        chapter.Fell = null;
        if (dragon) dragon.gameObject.SetActive(false);
        if (king) king.Carrying = null;
        horde.ring = 11;
    }
    float[] firstWinds;

    // ---- 城へ向かう前の、別の保存 ----
    const string EveKey = "sk_save_ch3eve";
    static ISaveStore eve;
    static ISaveStore EveStore => eve ??= Application.isBatchMode ? new MemoryStore() : (ISaveStore)new PrefsStore(EveKey);
    /// <summary>城へ向かう前夜の保存があるか</summary>
    public static bool HasEve => !string.IsNullOrEmpty(EveStore.Load());

    void KeepEve()
    {
        if (Save == null) return;
        EveStore.Save(Save.Export().ToJson());
        SkEve(1);
    }

    /// <summary>起動画面から: 城へ向かう前夜に残した保存で始める。ふだんの保存は、この内容で置き換わる</summary>
    public void FromEve()
    {
        if (!waiting || !HasEve || !GameProgress.I) return;
        ISaveStore main = Application.isBatchMode || !GameProgress.I.persist ? new MemoryStore() : new PrefsStore();
        main.Save(EveStore.Load());
        GameProgress.I.Bind(GameProgress.I.Fresh(main), load: true);
        Now = Saved();
        if (things.Count > 0) World(Now);
        SkResume((int)Now);
    }

    // ---- 暗転しない幕の切り替え ----
    /// <summary>最上階では、つぐみと王の立ち位置をそのままに、次の形へ移る</summary>
    IEnumerator Seam(Maku a)
    {
        var (at, turn, yaw, pitch) = (P, player.transform.rotation, player.View.yaw, player.View.pitch);
        var (kat, kturn) = (king.transform.position, king.transform.rotation);
        World(a);
        if (Inner(at)) { chapter.Move(at, yaw); player.transform.rotation = turn; player.View.yaw = yaw; player.View.pitch = pitch; }
        if (Inner(kat)) king.actor.Place(kat, kat + kturn * Vector3.forward * 3);
        yield return null;
    }
    /// <summary>最上階の、床の上か</summary>
    static bool Inner(Vector3 p) => Mathf.Abs(p.x - Map.Top5.x) < 7.5f && Mathf.Abs(p.z - Map.Top5.z) < 7.5f && Mathf.Abs(p.y - Map.Top5.y) < .6f;
}
