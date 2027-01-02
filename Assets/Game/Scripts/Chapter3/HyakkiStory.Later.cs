using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Map = HyakkiMap;

// 第三幕からの、幕の始まりの姿: 立つ所(Opening)、時刻(Dusk)、人と小物(Scenery)。ここだけで、どの幕からでも同じ姿で始まる
public partial class HyakkiStory
{
    // make_story.py の、15番からの話す人
    static readonly string[] Names = { "玄風", "子供", "若い天狗", "羅刹", "猪助", "獄門", "白蛇", "夜叉鴉", "絡繰蜘蛛", "小太郎の母", "弥助", "弥一", "農夫", "平吉", "鍵番", "隊士", "笛の老人", "蜘蛛の母", "髷の男", "伊助", "職人の婆さん", "つぐみと紅葉", "女の子", "つぐみ・心", "澪の記憶", "おかみさん", "店主", "つぐみとアトリ" };
    readonly Dictionary<string, PuppetActor> cast3 = new Dictionary<string, PuppetActor>();
    PuppetActor R(string name) => cast3[name];
    Actor Later(int who) => who - 15 < Names.Length ? Role3(Names[who - 15]) : null;
    /// <summary>台本の名前から人物へ。髷の男は伊助と同じ人で、名を知るまで表示だけが違う</summary>
    Actor Role3(string n) => n switch { "若い天狗" => tengu, "鍵番" => bandits[0], "百鬼衆" => bandits[0], "髷の男" => R("伊助"), "つぐみと紅葉" => momiji, "おかみさん" when wife => wife, _ => cast3.TryGetValue(n, out var a) ? a : null };

    IEnumerator Onward3(Maku a) => a > Maku.Camp ? Onward9(a) : a switch
    {
        Maku.Supper => Supper(), Maku.Bunk => Bunk(), Maku.Raid => Raid(), Maku.Roof => Roof(), Maku.Sortie => Sortie(), Maku.Pardon => Pardon(),
        Maku.Castle => Castle(), Maku.Market => Market(), Maku.Chores => Chores(),
        Maku.Bridge => Bridge(), Maku.Flasks => Flasks(), Maku.Rapids => Rapids(), Maku.Serpent => Serpent(), Maku.Cart => Cart(),
        Maku.Bamboo => Bamboo(), Maku.Wagon => Wagon(), Maku.Stage => Stage(), Maku.Spider => Spider(), Maku.Watch => Watch(),
        Maku.Iron => Iron(), Maku.Furnace => Furnace(), Maku.Ox => Ox(), Maku.Reply => Reply(),
        Maku.Leftover => Leftover(), Maku.Wings => Wings(), Maku.Crow => Crow(), Maku.Tiles => Tiles(), _ => Camp(),
    };

    /// <summary>次の幕へ。暗いあいだに、その幕の初めの姿を作る(途中から始めたときと同じ)</summary>
    IEnumerator Turn3(Maku a) => a is Maku.Club or Maku.Fists or Maku.Beat ? Seam(a) : Dark(() => World(a), .55f);

    static float Dusk(Maku a) => a > Maku.Camp ? Dusk9(a) : a switch { >= Maku.Supper and <= Maku.Sortie => 1, Maku.Pardon => .85f, Maku.Castle => .35f, Maku.Watch => 1, Maku.Camp => .5f, _ => 0 };

    static readonly Vector3 RoofStreet = new Vector3(10, 24, -22);
    static readonly Vector3 Garden = new Vector3(-17, 30, 31.5f);   // 屋敷の庭の端

    (Vector3, Vector3) Opening(Maku a) => a > Maku.Camp ? Opening9(a) : a switch
    {
        Maku.Supper => (Map.Zashiki + new Vector3(0, 0, -2.2f), Map.Zashiki),
        Maku.Bunk => (Map.Loft + new Vector3(.2f, 0, -1.9f), Map.Loft),
        Maku.Raid => (new Vector3(7, 24, -12), RoofStreet),
        Maku.Roof => (RoofStreet, T("低い屋根").position),
        Maku.Sortie => (Map.Gate + new Vector3(-10, 0, 6.5f), Map.Gate),
        Maku.Pardon => (Map.Gate + new Vector3(-3, 0, 2), Map.Gate + new Vector3(-8, 0, 5)),
        Maku.Castle => (Map.Council + new Vector3(0, 0, -17), Map.Council),
        Maku.Market => (Map.Plaza + new Vector3(5, 0, 6), T("地図").position),
        Maku.Chores => (Map.Plaza + new Vector3(2, 0, -2), TubSpot),
        Maku.Bridge => (new Vector3(-58, 16, -20), new Vector3(-94, 5.4f, -36)),
        Maku.Flasks => (new Vector3(-88, 6.4f, -33), new Vector3(-94, 5.4f, -36)),
        Maku.Rapids => (new Vector3(-128, 5.4f, -48.6f), new Vector3(-150, 5, -56)),
        Maku.Serpent => (Map.Plain + new Vector3(-12, 0, -7), Map.Camellia),
        Maku.Cart => (new Vector3(-154, 5, -57), new Vector3(-126, 5.4f, -48)),
        Maku.Bamboo => (new Vector3(164, 20.5f, 54), Map.Bamboo),
        Maku.Wagon => (Map.Bamboo + new Vector3(3, 0, 2), new Vector3(208, 22, 74)),
        Maku.Stage => (new Vector3(208, 22, 84), Map.Theater),
        Maku.Spider => (Map.Theater + new Vector3(-3, 0, -3), Map.Theater + new Vector3(0, 0, 1)),
        Maku.Watch => (Map.Gate + new Vector3(-7, 0, 5), Map.Plaza),
        Maku.Iron => (new Vector3(21, 55.4f, 157), Map.Mine),
        Maku.Furnace => (new Vector3(22.3f, 56.3f, 177), new Vector3(31, 63.6f, 195)),
        Maku.Ox => (Map.Crater + new Vector3(-4, 0, -9), Map.Crater),
        Maku.Reply => (Map.Mine + new Vector3(0, 0, -4), Map.Mine),
        Maku.Leftover => (Map.Hall + new Vector3(1, 0, -8), Garden),
        Maku.Wings => (new Vector3(-3, 26, -90), new Vector3(-13, 28, -128)),
        Maku.Crow => (Map.Gorge + new Vector3(2, 0, 7), Map.Gorge),
        Maku.Tiles => (Map.Gorge + new Vector3(0, 0, 4), Map.Gorge),
        _ => (Map.Gate + new Vector3(-9, 0, 8), Map.Plaza),
    };

    /// <summary>人を立たせる。at はつぐみから見た前と右</summary>
    void Set(Actor a, float ahead, float aside) => a.Place(By(ahead, aside), P);
    void Stand(Actor a, Vector3 at, Vector3 toward) => a.Place(at, toward);
    void Show(params string[] props3) { foreach (var n in props3) T(n).gameObject.SetActive(true); }
    void Hide(params string[] props3) { foreach (var n in props3) T(n).gameObject.SetActive(false); }

    void Scenery(Maku a)
    {
        if (a > Maku.Camp) { Scenery9(a); return; }
        chapter.Indoor = a is Maku.Supper or Maku.Bunk or Maku.Castle ? 1 : 0;
        atori.gameObject.SetActive(a != Maku.Castle);
        foreach (var n in new[] { "座敷", "寝間", "城の間", "回想" }) Hide(n);
        switch (a)
        {
            case Maku.Supper:
                Show("座敷", "膳", "軍配", "回想", "四本の刃");
                Stand(R("玄風"), Map.Zashiki + new Vector3(0, 0, 2.2f), P); R("玄風").Play(PlayerAnimation.Sit, 0);
                Stand(chidori, Map.Zashiki + new Vector3(-2.4f, 0, .6f), Map.Zashiki); chidori.Play(PlayerAnimation.Sit, 0);
                Stand(sangoku, Map.Zashiki + new Vector3(3.2f, 0, .9f), Map.Zashiki); sangoku.Play(PlayerAnimation.Sit, 0);
                Stand(mio, Map.Zashiki + new Vector3(2.2f, 0, -1.8f), Map.Zashiki);
                Stand(momiji, Map.Zashiki + new Vector3(-2.6f, 0, -1.4f), Map.Zashiki); momiji.Play(PlayerAnimation.Sit, 0);
                break;
            case Maku.Bunk:
                Show("寝間", "寝床", "棚板");
                Stand(momiji, Map.Loft + new Vector3(.75f, 1.6f, .3f), P); momiji.Play(PlayerAnimation.Sit, 0);
                break;
            case Maku.Raid:
                Show("火の手");
                Set(momiji, 2.4f, 1.1f); Stand(posts[2].who, T("櫓の番").position, P); Stand(mio, new Vector3(-9, 24, -13), P);
                break;
            case Maku.Roof:
                Show("火の手"); Set(momiji, 1.6f, 1.1f); Stand(R("子供"), T("低い屋根").position, P);
                break;
            case Maku.Sortie:
                Show("火の手"); Gateway(0f); Hide("門"); Set(momiji, 1.7f, .9f); Set(sangoku, 2.2f, -2.2f);
                break;
            case Maku.Pardon:
                Hide("門"); Set(momiji, 1.1f, 1.3f); Set(tengu, 2.1f, .1f); Stand(R("玄風"), Map.Gate + new Vector3(-16, 0, 10), P);
                break;
            case Maku.Castle:
                Show("城の間", "釜", "膳五つ");
                Stand(R("猪助"), Map.Council + new Vector3(-.9f, 0, -5.2f), Map.Council + new Vector3(0, 0, -6));
                Stand(R("羅刹"), Map.Council + new Vector3(.8f, 0, -4.8f), Map.Council + new Vector3(0, 0, -6)); R("羅刹").Armed = false;
                Stand(R("獄門"), Map.Council + new Vector3(3.4f, 0, -4.2f), Map.Council + new Vector3(0, 0, -6));
                Stand(R("夜叉鴉"), Map.Council + new Vector3(-3.6f, 0, -3.8f), Map.Council + new Vector3(0, 0, -6));
                Stand(R("白蛇"), Map.Council + new Vector3(-2.2f, 0, -2.6f), Map.Council + new Vector3(-.9f, 0, -5.2f));
                break;
            case Maku.Market:
                Show("地図"); Stand(karasu, T("地図").position + new Vector3(0, 0, 1.5f), P); Stand(chidori, T("地図").position + new Vector3(-1.5f, 0, .5f), P);
                Stand(momiji, T("地図").position + new Vector3(2.1f, 0, .9f), P); Stand(sangoku, T("地図").position + new Vector3(-3, 0, 2.2f), P); Stand(mio, Map.Plaza + new Vector3(11, 0, 3), P);
                break;
            case Maku.Chores:
                Show("湯桶", "落ち瓦", "地図"); foreach (Transform c in T("落ち瓦")) c.gameObject.SetActive(true);
                Stand(karasu, T("地図").position + new Vector3(0, 0, 1.5f), P); Stand(R("小太郎の母"), T("湯桶").position + new Vector3(1.2f, 0, .3f), P);
                Stand(momiji, T("井戸").position + new Vector3(1.9f, 0, .9f), T("井戸").position); Stand(mio, T("井戸").position + new Vector3(-1.9f, 0, .6f), T("井戸").position);
                Stand(chidori, T("地図").position + new Vector3(-1.5f, 0, .5f), P);
                break;
            case Maku.Bridge:
                Set(chidori, 1.3f, .8f); chidori.Follow(); Stand(R("弥助"), new Vector3(-92.4f, 5.4f, -33.2f), P); Stand(R("弥一"), new Vector3(-90.2f, 5.4f, -37.4f), P);
                break;
            case Maku.Flasks:
                Show("瓢箪"); foreach (Transform c in T("瓢箪")) c.gameObject.SetActive(true);
                Stand(chidori, new Vector3(-90.5f, 5.8f, -34.6f), T("瓢箪").position); Stand(bandits[0], T("瓢箪").position, chidori.transform.position); Stand(bandits[1], T("瓢箪").position + new Vector3(-1.4f, 0, .9f), chidori.transform.position);
                Stand(R("弥一"), new Vector3(-86, 7, -30), P);
                break;
            case Maku.Rapids:
                Show("戦旗一", "戦旗二", "戦旗三"); Stand(R("農夫"), new Vector3(-149, 5, -44), P);
                break;
            case Maku.Serpent:
                Show("白い石", "河原");
                Stand(R("白蛇"), Map.Camellia + new Vector3(-5.5f, 0, -2.5f), Map.Camellia);
                break;
            case Maku.Cart:
                Show("牛車"); var seat = T("牛車").position; Put(seat + new Vector3(.9f, .1f, -1.8f), seat + new Vector3(9, 0, 3)); Stand(chidori, seat + new Vector3(1.0f, 0, -3.0f), P); chidori.Play(PlayerAnimation.Sit, 0);
                break;
            case Maku.Bamboo:
                Set(momiji, 1.4f, .8f); Stand(R("平吉"), Map.Bamboo + new Vector3(5, 0, 2), P); R("平吉").curious = false;
                break;
            case Maku.Wagon:
                Show("荷車", "車の戸"); Set(momiji, 1.3f, -1); Set(R("平吉"), 1.5f, .9f); Troop();
                Stand(bandits[0], T("荷車").position + new Vector3(2.4f, 0, -1.2f), P);
                break;
            case Maku.Stage:
                Show("舞台", "大糸車", "荷車"); Set(momiji, 1.1f, 1.2f); Stand(R("笛の老人"), Map.Theater + new Vector3(-5.5f, 0, -3), P); Stand(R("絡繰蜘蛛"), Map.Theater + new Vector3(0, 0, 4.2f), P); R("絡繰蜘蛛").curious = false;
                break;
            case Maku.Spider:
                Show("舞台"); Set(momiji, .4f, 1.7f); Stand(R("絡繰蜘蛛"), Map.Theater + new Vector3(.6f, 0, 2), P); R("絡繰蜘蛛").Play("Hurt", 0, .02f);
                break;
            case Maku.Watch:
                Set(R("平吉"), 1.8f, -.6f); Set(momiji, 1.5f, 1.2f);
                break;
            case Maku.Iron:
                Show("鉄扉", "栗", "兜の枝"); Stand(sangoku, Map.Mine + new Vector3(1, 0, 1), P);
                break;
            case Maku.Furnace:
                Show("倒れた扉", "札", "押す鉱車", "足枷の鍵", "炉の橋"); Set(sangoku, 1.2f, 2.4f); Stand(R("伊助"), new Vector3(24.5f, 57.5f, 184), P); Stand(R("職人の婆さん"), new Vector3(28, 62.4f, 194.5f), P);
                break;
            case Maku.Ox:
                Stand(sangoku, Map.Crater + new Vector3(-6.5f, 0, -3), Map.Crater); Stand(R("獄門"), Map.Crater + new Vector3(-1, 0, 0), P);
                break;
            case Maku.Reply:
                Show("倒れた扉"); Set(sangoku, 1.2f, 2.8f); Set(R("伊助"), 7, .5f); Set(R("職人の婆さん"), 8, -2);
                break;
            case Maku.Leftover:
                Set(karasu, 1.9f, .4f); Set(momiji, 1.7f, -1.4f);
                break;
            case Maku.Wings:
                Show("荷車の列"); Set(karasu, 1.4f, 1.7f); Set(momiji, 1.3f, -1.4f); karasu.Follow(); momiji.Follow(); Stand(R("子供"), T("荷車の列").position + new Vector3(1.4f, 0, -1), P); Stand(R("夜叉鴉"), Map.Gorge + new Vector3(1, 0, -1), new Vector3(-13, 28, -128));
                break;
            case Maku.Crow:
                Set(karasu, 0, 2); Set(momiji, 1.2f, -1.6f); Stand(R("夜叉鴉"), Map.Gorge + new Vector3(0, 0, -.5f), P);
                break;
            case Maku.Tiles:
                Show("花の瓦"); T("花の瓦").position = G(Map.Gorge + new Vector3(-1.4f, 0, 2.2f)) + Vector3.up * .04f; Set(karasu, 2.3f, 1.1f); Set(momiji, 1.9f, -1); Stand(R("夜叉鴉"), Map.Gorge + new Vector3(.3f, 0, .9f), P); R("夜叉鴉").Play(PlayerAnimation.Sit, 0);
                break;
            case Maku.Camp:
                Set(mio, 1.8f, 1.6f); Set(chidori, 1.9f, -1); Set(karasu, 4, 2.4f); Set(momiji, 3.6f, -.6f); Set(sangoku, 5, -3); Stand(R("伊助"), new Vector3(8, 24, 8), P); Stand(R("平吉"), Map.Gate + new Vector3(-4, 0, 4.5f), Map.Gate); Stand(R("笛の老人"), new Vector3(5, 24, 11), P);
                break;
        }
    }

    /// <summary>竹林で操られている隊士たち。助けた数は、やり直しても減らない</summary>
    PuppetActor[] Troops => new[] { R("隊士"), R("隊士2"), R("隊士3"), R("隊士4"), R("隊士5") };
    void Troop()
    {
        var at = T("荷車").position;
        for (int i = 0; i < 5; i++) Stand(Troops[i], at + Quaternion.Euler(0, i * 72 + 20, 0) * Vector3.forward * 4.2f, at);
        foreach (var t in Troops) t.curious = false;
    }

    // ---- 幕のあとの遊びで使う、短い道具 ----
    /// <summary>暗転して、場所と人を替える</summary>
    IEnumerator Cutaway(System.Action change, float slow = .5f) => Dark(change, slow);

    /// <summary>前を指しながら、つぐみをその場所まで導く</summary>
    IEnumerator Go(string goal, Vector3 at, float r = 4, string tip = null) { Aim(goal, at, tip); yield return Reach(G(at), r); }
    /// <summary>道の曲がり角をたどって導く。案内の鳥が、崖や川の方へ飛ばないように</summary>
    IEnumerator Along(string goal, float r, params Vector3[] way) { foreach (var w in way) { Aim(goal, w); yield return Reach(G(w), r); } }
}
