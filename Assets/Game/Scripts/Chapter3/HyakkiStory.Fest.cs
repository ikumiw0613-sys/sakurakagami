using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Map = HyakkiMap;

// 第十二幕と第十三幕の、幕の対応・始まりの姿・共通の道具。幕の中身は Festival(03-46・47)、Street(03-48〜52)、Parting(03-53〜55)、Upper(03-56)
public partial class HyakkiStory
{
    [Header("第十二幕から")] [Tooltip("祭りのあいだの、紅葉の浴衣姿")] public PuppetActor festive;
    [Tooltip("アトリの首の赤い紐")] public GameObject cord;

    /// <summary>祭りの寄り道の印。「初めから」で消える</summary>
    const string Fest = "ch3.fest.";
    /// <summary>もらった物と、章を終えた印。一度だけ付き、「初めから」でも消えない</summary>
    public const string Gift = "ch3.gift.", Done = "ch3.done";
    static bool Seen(string n) => Save != null && Save.HasFlag(Fest + n);
    /// <summary>もらった物を記録する。もう持っていれば false で、数は増えない</summary>
    static bool Receive(string n) => Save != null && Save.SetFlag(Gift + n);

    IEnumerator Onward12(Maku a) => a switch
    {
        Maku.Home => Home(), Maku.Offday => Offday(), Maku.Street => Street(), Maku.Wall => Wall(), Maku.Pin => Hairpin(), Maku.Dance => Dance(), Maku.Hill => Hill(),
        Maku.Mats => Mats(), Maku.Fee => Fee(), Maku.Crane => Crane(), Maku.Upper => Upper(), Maku.Steps => Steps(), _ => After(),
    };

    static float Dusk12(Maku a) => a switch { Maku.Home => .5f, Maku.Street => .8f, Maku.Wall or Maku.Pin => .86f, Maku.Dance => .95f, Maku.Hill => 1, _ => 0 };

    static Vector3 Kitchen(float x, float z, float up = 0) => Map.Council + new Vector3(x, up, z);
    static Vector3 Loft3(float x, float z, float up = 0) => Map.Loft + new Vector3(x, up, z);
    /// <summary>屋台の、客が立つ所</summary>
    static Vector3 Before(Vector3 stall, float away = 2.2f) => stall - Flat(stall).normalized * away;

    (Vector3, Vector3) Opening12(Maku a) => a switch
    {
        Maku.Home => (Kitchen(1.9f, -3), Kitchen(-1.6f, -5.4f)),
        Maku.Offday => (Loft3(-.5f, .3f, 1.66f), Loft3(3, .3f, 1.66f)),
        Maku.Street => (new Vector3(5, 24, -4), new Vector3(12, 24, -10)),
        Maku.Wall => (new Vector3(5, 24, -4), new Vector3(-5, 24, 0)),
        Maku.Pin => (Before(Map.PinShop, 5), Map.PinShop),
        Maku.Dance => (new Vector3(3, 24, 1), T("祭りの櫓").position),
        Maku.Hill => (T("丘").position + T("丘").forward * -7, T("丘").position),
        Maku.Mats => (Loft3(-.2f, .1f, 1.66f), Loft3(-.2f, -3)),
        Maku.Fee => (new Vector3(5, 24, -3), new Vector3(-8, 24, 3)),
        Maku.Crane => (new Vector3(-5, 24.3f, 12), new Vector3(-7, 30, 30)),
        Maku.Upper => (new Vector3(-204.5f, 36.2f, 183), Map.UpFoot),
        Maku.Steps => (Map.UpTorii + new Vector3(1.8f, 0, -2.2f), Map.UpTop),
        _ => (Map.UpTorii + new Vector3(1.8f, 0, -2.2f), Map.UpTop),
    };

    void Scenery12(Maku a)
    {
        held12.Clear();
        dancing = false;
        wife = null;
        Dress(a is >= Maku.Street and <= Maku.Hill);
        cord.SetActive(a > Maku.Offday);
        hung["上の松"].key = Key("tie");
        bool feast = a is >= Maku.Street and <= Maku.Hill;
        if (feast) Show("祭りの櫓", "提灯の柱","提灯一", "提灯二", "提灯三", "団子の店", "蕎麦の店", "金魚の店", "髪飾りの店", "石垣", "金魚");
        fishy = false;
        if (feast && Seen("goldfish")) Show("お断りの札");
        if (a >= Maku.Fee) Show("新しい梁");
        if (a >= Maku.Upper) Show("上の宮の鏡", "鏡の桜", "池の紅葉", "右の坂");
        switch (a)
        {
            case Maku.Home:
                Show("城の間", "釜", "厨の夜", "手桶", "大鍋");
                Stand(R("玄風"), Kitchen(.1f, -3.2f), Kitchen(-1.6f, -5)); Stand(R("猪助"), Kitchen(-4.2f, -3.4f), Kitchen(-1.6f, -5)); Stand(momiji, Kitchen(3.1f, -2.2f), P);
                for (int i = 0; i < 4; i++) { var w = R(Wives4[i]); w.curious = false; Stand(w, Hidden[i], Kitchen(0, -4)); w.Play(PlayerAnimation.Sit, 0); }
                break;
            case Maku.Offday:
                Show("寝間", "寝床", "棚板", "踏み台", "赤飯の椀");
                break;
            case Maku.Street:
                Hide("提灯一", "提灯二", "提灯三"); Set(mio, .3f, 1.5f); Merchants();
                break;
            case Maku.Wall:
                {
                    // 縁に腰かけ、膝から下を石垣の前へ垂らす
                    var w = T("石垣"); Merchants();
                    momiji.Grounded = karasu.Grounded = false; momiji.curious = karasu.curious = false;
                    Vector3 mine = w.position + w.right * .62f - w.forward * .12f + Vector3.up * 1.02f, his = mine - w.right * 1.24f;
                    Stand(momiji, mine, mine + w.forward * 9); Stand(karasu, his, his + w.forward * 9);
                    momiji.Ledge = karasu.Ledge = w.forward;
                }
                break;
            case Maku.Pin:
                Show("髪飾り"); Merchants(); Stand(mio, Before(Map.Goldfish, 3), Map.Goldfish);
                break;
            case Maku.Dance:
                Show("座布団"); Set(mio, -.4f, 1.5f); kotaro.Grounded = false; Stand(kotaro, T("祭りの櫓").position + Vector3.up * 2.86f, P); Merchants();
                break;
            case Maku.Hill:
                Show("丘の池", "大鯉", "小鯉"); Set(mio, .6f, 1.7f);
                break;
            case Maku.Mats:
                Show("寝間", "寝床", "棚板", "帳面"); Stand(momiji, Loft3(.5f, -2), Loft3(-2, -2)); momiji.curious = false;
                break;
            case Maku.Fee:
                Show("土産"); Stand(mio, new Vector3(-8, 24, 3), P); Stand(R("伊助"), new Vector3(-13, 24, 12.5f), T("新しい梁").position); Stand(R("平吉"), Map.Gate + new Vector3(-4, 0, 4.5f), Map.Gate); Pack();
                break;
            case Maku.Crane:
                Show("土産", "物干し竿", "竿の手拭い", "花の瓦"); Pack(); Stand(karasu, T("物干し竿").position + new Vector3(1.5f, 0, -.9f), P); Stand(chidori, Map.Gate + new Vector3(-1.2f, 0, 1.4f), Map.Plaza); Stand(mio, new Vector3(-10, 24, 9), T("新しい梁").position);
                T("花の瓦").position = G(Map.Gate + new Vector3(-6.5f, 0, 4.2f)) + Vector3.up * .04f;
                break;
            case Maku.Upper:
                Show("土産", "縁の曇り", "鏡の灯"); Pack();
                break;
            case Maku.Steps:
                Show("土産", "金の鶴"); Pack(); Hang12(); Stand(mio, Map.UpFoot + new Vector3(-.6f, 0, -1), Map.UpA);
                break;
            default:
                Stand(mio, new Vector3(-10, 24, 9), T("新しい梁").position); Stand(R("伊助"), new Vector3(-13, 24, 12.5f), T("新しい梁").position); Stand(karasu, new Vector3(-3, 24, 5), Map.Plaza); Stand(momiji, new Vector3(-1.6f, 24, 4.4f), karasu.transform.position); Stand(chidori, Map.Gate + new Vector3(-3, 0, 2), Map.Below); Stand(R("玄風"), new Vector3(-3, 24, 12), Map.Plaza);
                break;
        }
    }

    void Quiet12()
    {
        held12.Clear();
        dancing = false;
        wife = null;
        Dress(false);
        if (cord) cord.SetActive(false);
    }

    // ---- 人 ----
    static readonly string[] Wives4 = { "おかみさん", "おかみさん二", "おかみさん三", "おかみさん四" };
    /// <summary>四人の隠れていた所: 水瓶の陰、縁の下に二人、かまどの前</summary>
    static readonly Vector3[] Hidden = { Kitchen(-4.5f, -8.2f), Kitchen(4.9f, -7), Kitchen(4.9f, -5.7f), Kitchen(1.5f, -8) };
    PuppetActor wife;
    PuppetActor plain;

    /// <summary>紅葉の着替え。体は二つあり、出すのはいつも片方だけ</summary>
    void Dress(bool on)
    {
        if (!festive) return;
        if (!plain) plain = momiji;
        var next = on ? festive : plain;
        if (next == momiji) return;
        momiji.Show(false);
        momiji = next;
    }

    void Merchants()
    {
        Stand(R("店主"), Before(Map.Goldfish, -1.3f), Map.Plaza);
        Stand(R("おかみさん"), Before(Map.DangoShop, -1.3f), Map.Plaza);
        Stand(R("おかみさん二"), Before(Map.SobaShop, -1.3f), Map.Plaza);
        Stand(R("職人の婆さん"), Before(Map.PinShop, -1.3f), Map.Plaza);
    }

    /// <summary>台詞に合わせて変える物: 四人のおかみさんの誰が話すか、寝転んだ二人が起き上がる所</summary>
    void Act12(Story.Line line)
    {
        if (line.who == 15 + Array.IndexOf(Names, "おかみさん"))
            foreach (var n in Wives4) if (line.view.TrimEnd('+', '*') == n) wife = R(n);
        if (line.scene == "c3_nice" && line.view == "紅葉+" && momiji.State == PlayerAnimation.Lie) { momiji.Play(PlayerAnimation.Sit, .3f); player.Anim.Play(PlayerAnimation.Sit, .3f); }
    }

    // ---- 手や背に持つ物 ----
    readonly Dictionary<Transform, Func<Pose>> held12 = new Dictionary<Transform, Func<Pose>>();
    void Hold12(string n, Func<Pose> at) { T(n).gameObject.SetActive(true); held12[T(n)] = at; }
    void Drop12(string n, bool hide = true) { held12.Remove(T(n)); if (hide) T(n).gameObject.SetActive(false); }
    /// <summary>背中の土産の包み</summary>
    void Pack() => Hold12("土産", () => new Pose(P - player.transform.forward * .24f + Vector3.up * .98f, player.transform.rotation));
    /// <summary>鞄に下げた金の鶴</summary>
    void Hang12() => Hold12("金の鶴", () => new Pose(P - player.transform.forward * .2f + player.transform.right * .26f + Vector3.up * .86f, player.transform.rotation));
    Vector3 Palm => player.Anim.animator.GetBoneTransform(HumanBodyBones.RightHand).position;
    Transform Crown => player.Anim.animator.GetBoneTransform(HumanBodyBones.Head);

    void LateUpdate()
    {
        if (!Active) return;
        Nod();
        Cradle();
        foreach (var h in held12) { var p = h.Value(); h.Key.SetPositionAndRotation(p.position, p.rotation); }
        if (T("金魚").gameObject.activeSelf && !fishy) School(0);
        if (T("池の紅葉").gameObject.activeSelf) Drift();
        if (T("小鯉").gameObject.activeSelf) Shoal();
    }

    /// <summary>池の紅葉と、鏡の中の桜が、同じ位置を流れる</summary>
    void Drift()
    {
        Transform pond = T("池の紅葉"), face = T("鏡の桜");
        for (int i = 0; i < pond.childCount; i++)
        {
            float u = Mathf.Repeat(Time.time * .035f + i * .37f, 1) * 2 - 1, v = Mathf.Sin(i * 2.4f + Time.time * .11f) * .62f * Mathf.Sqrt(Mathf.Max(.05f, 1 - u * u));
            pond.GetChild(i).localPosition = new Vector3(u * 1.7f, .01f, v * 1.7f);
            pond.GetChild(i).localRotation = Quaternion.Euler(0, Time.time * 9 + i * 70, 0);
            face.GetChild(i).localPosition = new Vector3(u * .62f, v * .62f, 0);
            face.GetChild(i).localRotation = Quaternion.Euler(0, 0, Time.time * 9 + i * 70);
        }
    }
    /// <summary>大鯉と小鯉が、風に泳ぐ</summary>
    void Shoal()
    {
        T("大鯉").rotation = homes["大鯉"].rotation * Quaternion.Euler(Mathf.Sin(Time.time * .7f) * 4, Mathf.Sin(Time.time * .5f) * 9, 0);
        foreach (Transform c in T("小鯉")) c.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + c.GetSiblingIndex()) * 7, Mathf.Sin(Time.time * .8f + c.GetSiblingIndex() * 1.3f) * 16, 0);
    }

    /// <summary>花火。k は 0 で打ち上げ、1 で消える</summary>
    void Burst12(string n, float k)
    {
        var t = T(n);
        t.gameObject.SetActive(k > 0 && k < 1);
        t.localScale = Vector3.one * (Mathf.Sqrt(Mathf.Clamp01(k)) * (1 - .15f * k));
        t.position = homes[n].position - Vector3.up * (2.5f * k * k);
    }
    /// <summary>三つの花火を、seconds のあいだ続けて上げる。Film の中から、毎フレーム呼ぶ</summary>
    void Sky12(float t, ref int step)
    {
        string[] names = { "花火一", "花火二", "花火三" };
        for (int i = 0; i < 3; i++)
        {
            float at = .3f + i * 1.1f;
            Burst12(names[i], (t - at) / 1.9f);
            if (Once(ref step, i + 1, t > at)) { CombatSound.Play("burst", .35f); CombatFx.Flash(homes[names[i]].position, 5); }
        }
    }
}
