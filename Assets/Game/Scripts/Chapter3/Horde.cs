using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 百鬼衆の群れ。決まった人数の体を使い回し、複数の方角から波のように湧かせる。
/// 一度に出る数と、同時に斬りかかる数を抑えて、囲まれても理不尽にならず、WebGL でも重くならないようにする。
/// </summary>
public class Horde : MonoBehaviour
{
    public PlayerController player;
    public Grunt[] pool;
    [Tooltip("画面に出す数の上限")] public int most = 14;
    [Tooltip("同時に斬りかかる数")] public int blades = 2;
    [Tooltip("次の攻め手を選ぶまでの間 (秒)")] public float beat = .55f;
    [Tooltip("湧く間隔 (秒)")] public float gap = .22f;
    [Tooltip("つぐみから湧く所までの距離 (m)")] public float ring = 11;

    /// <summary>討たれた。だれが討ったか、幹部か</summary>
    public event Action<Slayer, bool> Slain;

    public int Waiting { get; private set; }
    public int Standing { get; private set; }
    public int Left => Waiting + Standing;
    public int Felled { get; private set; }
    public bool Active { get; private set; }
    /// <summary>呼んだ者を、すべて退けたか</summary>
    public bool Done => Active && Left == 0;

    /// <summary>次に呼ぶ群れを、この者たちだけにする。null なら、いろいろ混ぜる</summary>
    public Func<Grunt.Kind, bool> Only { get; set; }
    /// <summary>射手が持ち場を動かないか</summary>
    public bool Still { get; set; }
    /// <summary>部屋や橋の上で、ここから外へは出ない(水平の範囲だけを見る)</summary>
    public Bounds? Pen { get; set; }

    Vector3[] gates;
    int atOnce, captains, turn;
    float spawn, token;

    /// <summary>total 人を呼ぶ。gates は湧く所(なければ、つぐみの周りのいろいろな方角)</summary>
    public void Call(int total, int atOnce, int captains = 0, params Vector3[] gates)
    {
        var (only, still, pen) = (Only, Still, Pen);
        Settle();
        (Only, Still, Pen) = (only, still, pen);
        Active = true;
        Waiting = total;
        Felled = 0;
        this.atOnce = Mathf.Min(atOnce, Mathf.Min(most, pool.Length));
        this.captains = captains;
        this.gates = gates;
        spawn = token = 0;
        player.Combat.PrepareFight();
        player.Combat.Draw(false);
    }
    /// <summary>戦いの途中で、さらに呼ぶ</summary>
    public void More(int n) { Waiting += n; Active = true; }

    public void Settle()
    {
        foreach (var g in pool) { g.Pack = this; g.Away(); }
        Active = false;
        Waiting = Standing = 0;
        Only = null;
        Still = false;
        Pen = null;
    }

    public void Fell(Grunt g, in Damage d)
    {
        Felled++;
        CombatSound.Play("down", .35f);
        if (d.echo || d.source == player.gameObject) player.Combat.Gain(.12f);
        Slain?.Invoke(By(d, player.gameObject), g.Officer);
    }
    /// <summary>その一撃が、本人・鏡影・仲間のだれのものか</summary>
    public static Slayer By(in Damage d, GameObject self) => d.echo ? Slayer.Echo : d.source == self ? Slayer.Self : Slayer.Ally;

    void Update()
    {
        if (!Active) return;
        float dt = Time.deltaTime * CombatTime.World;
        Standing = 0;
        int busy = 0;
        foreach (var g in pool)
        {
            if (!g.Alive) continue;
            Standing++;
            if (g.Turn) busy++;
            // はぐれて追いつけない者と、川へ入ってしまった者は、いったん引かせて湧き直す
            if ((g.transform.position - player.transform.position).sqrMagnitude > 34 * 34 || g.transform.position.y < -.5f) { g.Away(); Standing--; Waiting++; if (g.Officer) captains++; }
        }
        if ((spawn -= dt) <= 0 && Waiting > 0 && Standing < atOnce && !player.Controls.Muted) { spawn = gap; if (Bring()) { Waiting--; Standing++; } }
        if ((token -= dt) <= 0 && busy < blades) Pick();
        Part();
        if (Pen is { } room)
            foreach (var g in pool)
            {
                if (!g.Alive) continue;
                var p = g.transform.position;
                var q = new Vector3(Mathf.Clamp(p.x, room.min.x, room.max.x), p.y, Mathf.Clamp(p.z, room.min.z, room.max.z));
                if (q != p) g.transform.position = q;
            }
    }

    void Pick()
    {
        Grunt best = null;
        float near = 1e9f;
        foreach (var g in pool)
        {
            if (!g.Alive || !g.Ready || g.Turn) continue;
            float d = g.Distance(player.transform.position) + UnityEngine.Random.value * 2;
            if (d < near) { near = d; best = g; }
        }
        if (!best) return;
        best.Attack();
        token = beat;
    }

    Grunt Spare(bool captain)
    {
        for (int i = 0; i < pool.Length; i++)
        {
            var g = pool[(i + turn) % pool.Length];
            if (g.Alive || g.gameObject.activeSelf || g.Officer != captain || !captain && (Only == null ? g.kind == Grunt.Kind.Shield : !Only(g.kind))) continue;
            turn = (turn + i + 1) % pool.Length;
            return g;
        }
        return null;
    }

    bool Bring()
    {
        bool lead = captains > 0 && Waiting <= Mathf.Max(captains, 1);   // 頭は、いちばん後から出てくる
        var g = Spare(lead) ?? (lead ? null : Spare(false));
        if (!g) return false;
        var me = player.transform.position;
        for (int i = 0; i < 6; i++)
        {
            Vector3 at;
            if (gates != null && gates.Length > 0) at = gates[UnityEngine.Random.Range(0, gates.Length)] + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * (UnityEngine.Random.value * 2.2f);
            else at = me + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * (ring + UnityEngine.Random.Range(-2f, 2.5f));
            if (!Ground(ref at, me.y)) continue;
            g.Rise(at, UnityEngine.Random.value * 360);
            if (lead) captains--;
            return true;
        }
        return false;
    }

    /// <summary>立てる所か。急な斜面、水の中、壁の中には湧かせない</summary>
    static bool Ground(ref Vector3 at, float level)
    {
        if (!Physics.Raycast(new Vector3(at.x, level + 4.5f, at.z), Vector3.down, out var hit, 9, 1, QueryTriggerInteraction.Ignore) || hit.normal.y < .72f || hit.point.y < -.5f) return false;
        at = hit.point;
        return !Physics.CheckCapsule(at + Vector3.up * .7f, at + Vector3.up * 1.5f, .3f, 1, QueryTriggerInteraction.Ignore);
    }

    void Part()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            if (!pool[i].Alive) continue;
            for (int j = i + 1; j < pool.Length; j++)
            {
                if (!pool[j].Alive) continue;
                var d = pool[i].transform.position - pool[j].transform.position;
                d.y = 0;
                float m = d.magnitude;
                if (m > 1.1f || m < .001f) continue;
                d *= (1.1f - m) / m * .12f;
                pool[i].Nudge(d);
                pool[j].Nudge(-d);
            }
        }
    }
}
