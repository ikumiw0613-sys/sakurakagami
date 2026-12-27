using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 水鏡: つぐみの直前の攻撃を覚えておき、見切ったときに鏡影として残す。鏡影は2体まで。
/// 入れ替わり(鏡転)は FlipAction が、ここの Swap を呼んで行う。
/// </summary>
public class MirrorSelf : MonoBehaviour
{
    public MirrorImage[] images;

    const float Memory = 2.0f, Most = .75f;
    static readonly Cut Plain = new Cut { state = "Iai", plane = -101, a0 = -100, a1 = 100, t0 = .045f, t1 = .135f, from = .05f, to = .15f, cancel = .4f, end = .62f, damage = 40, posture = 6, reach = 2.4f, angle = 85, lunge = 1.4f, stop = .05f, shake = 0, power = 1.1f };

    PlayerController player;
    readonly List<(float at, Cut cut)> past = new List<(float, Cut)>();
    readonly List<(Cut, float)> replay = new List<(Cut, float)>();
    float clock;

    /// <summary>奥義と断妖のあいだ、残っている鏡影をその場に止めておく(寿命も進まない)</summary>
    public bool Still { get; set; }
    public int Count { get { int n = 0; foreach (var i in images) if (i.Alive) n++; return n; } }
    /// <summary>入れ替わる相手: いちばん新しい鏡影</summary>
    public MirrorImage Latest
    {
        get
        {
            MirrorImage best = null;
            foreach (var i in images) if (i.Alive && (!best || i.Born > best.Born)) best = i;
            return best;
        }
    }
    /// <summary>歩ける物と壁の層。敵とつぐみは含まない</summary>
    public int Solid => ~((1 << gameObject.layer) | (1 << 2) | (1 << Cut.FoeLayer));

    void Awake() => player = GetComponent<PlayerController>();

    public void Tick(float dt) => clock += dt;

    public void Remember(in Cut c)
    {
        past.RemoveAll(p => clock - p.at > Memory);
        past.Add((clock, c));
    }

    /// <summary>at に鏡影を残し、直前2秒の攻撃を同じ間合いで再現させる。何もしていなければ居合を1つ</summary>
    public MirrorImage Leave(Vector3 at, Quaternion facing)
    {
        past.RemoveAll(p => clock - p.at > Memory);
        replay.Clear();
        for (int i = 0; i < past.Count; i++)
        {
            var c = past[i].cut;
            float wait = i + 1 < past.Count ? Mathf.Clamp(past[i + 1].at - past[i].at, c.to + .04f, Most) : c.end;
            replay.Add((c, wait));
        }
        if (replay.Count == 0) replay.Add((Plain, Plain.end));
        // 記憶は消さない。続けて見切ったときも、2体目が同じ2秒間をそろって再現する
        MirrorImage slot = null;
        foreach (var i in images) if (!i.Alive) { slot = i; break; }
        if (!slot)
        {
            slot = images[0];
            foreach (var i in images) if (i.Born < slot.Born) slot = i;
            slot.Scatter();
        }
        at.y = Floor(at, Solid);
        slot.Appear(at, facing, replay, player.Combat.Foe, this, Solid);
        SakuraWorld.Ripple(at, 1.6f);
        CombatSound.Play("mirror", .7f);
        return slot;
    }

    /// <summary>つぐみと鏡影の場所を入れ替える</summary>
    public void Swap(MirrorImage with)
    {
        Vector3 mine = transform.position, there = with.transform.position;
        mine.y = Floor(mine, Solid);
        Burst(mine, there - mine);
        Burst(there, mine - there);
        with.Move(mine, transform.rotation);
        player.Motor.Warp(there + Vector3.up * .03f);
    }

    static void Burst(Vector3 at, Vector3 toward)
    {
        CombatFx.Petals(at + Vector3.up * 1.0f, toward, 80, 6);
        CombatFx.Petals(at + Vector3.up * .5f, Vector3.up, 40, 3);
        CombatFx.Flash(at + Vector3.up * 1.1f, 1.6f);
        SakuraWorld.Ripple(at, 1.4f);
    }

    public void Clear(bool quiet)
    {
        Still = false;
        past.Clear();
        foreach (var i in images) i.Scatter(quiet);
    }

    /// <summary>足もとの高さ。床が見つからなければ、そのままの高さ</summary>
    public static float Floor(Vector3 p, int mask) => Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 8, mask, QueryTriggerInteraction.Ignore) ? h.point.y : p.y;
}
