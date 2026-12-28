using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>小妖の群れ。攻める順番を配り、同時に攻めるのは1体までにする。カメラに映っている者と、近い者から攻める</summary>
public class KoyoPack : MonoBehaviour
{
    public Koyo[] members;
    public PlayerController player;
    [Header("気づかれる距離 (m) と、動ける範囲")] public float wake = 7.5f;
    public Vector3 arena = new Vector3(3, 0, 1.5f);
    public float arenaRadius = 12;

    public event Action Cleared;
    /// <summary>全員たおされたか(離れても元には戻らない)</summary>
    public bool Done { get; private set; }
    public bool Fighting { get { foreach (var k in members) if (k.Fighting) return true; return false; } }
    public int Left { get { int n = 0; foreach (var k in members) if (k.Fighting) n++; return n; } }
    /// <summary>自動テスト用: 攻めさせない</summary>
    public bool Passive { get; set; }
    /// <summary>会話のあいだ、構えたまま待たせる</summary>
    public bool Hushed { get; set; }

    float gap;
    [Tooltip("やり直しで、つぐみのこの近さに現れる。0 なら持ち場に")] public float beside;

    void Awake() { foreach (var k in members) k.pack = this; }

    /// <summary>つぐみから、いちばん近い持ち場までの距離</summary>
    public float Near(Vector3 from)
    {
        float best = 999;
        foreach (var k in members)
        {
            var d = k.Home - from;
            d.y = 0;
            best = Mathf.Min(best, d.magnitude);
        }
        return best;
    }

    /// <param name="first">最初に攻めてくるまでの秒数</param>
    public void Rouse(float first = 1.6f)
    {
        Done = false;
        gap = first;
        for (int i = 0; i < members.Length; i++) members[i].Appear(beside > 0 ? player.transform.position + player.transform.forward * beside : members[i].Home, i * .22f);
    }

    /// <summary>姿を消して、また近づくのを待つ</summary>
    public void Settle()
    {
        foreach (var k in members) k.Hide();
        FoxFire.ClearAll();
        Done = false;
    }

    /// <summary>もう現れないようにする</summary>
    public void Dismiss()
    {
        Settle();
        Done = true;
    }

    public void Fallen(Koyo k)
    {
        gap = Mathf.Max(gap, .7f);
        if (Fighting) return;
        Done = true;
        FoxFire.ClearAll();
        CombatTime.Slow(.7f, .3f);
        Cleared?.Invoke();
    }

    void Update()
    {
        if (Passive || Hushed || Done || !player.Combat || player.Combat.Health.Dead) return;
        foreach (var k in members) if (k.Attacking) return;
        gap -= Mathf.Min(Time.deltaTime, .05f) * CombatTime.World;
        if (gap > 0) return;
        Koyo best = null;
        float least = 99;
        var eye = player.View.cam.transform;
        foreach (var k in members)
        {
            if (k.Now != Koyo.Act.Stalk || k.ActTime < .35f) continue;
            var to = k.LockPoint - eye.position;
            float score = k.Distance(player.transform.position) + (Vector3.Angle(eye.forward, to) > 42 ? 6 : 0) + Random.value * 2.5f;
            if (score >= least) continue;
            least = score;
            best = k;
        }
        if (!best) return;
        float far = best.Distance(player.transform.position);
        best.Attack(far > 6.5f || far > 3 && Random.value < .35f);
        gap = Random.Range(.45f, 1.0f);
    }
}
