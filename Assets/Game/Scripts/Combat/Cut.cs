using System.Collections.Generic;
using UnityEngine;

/// <summary>ひと振り分の決まりごと。時間はモーション(MotionForge.Keys.cs)と合わせてある</summary>
public struct Cut
{
    public string state;
    public float from, to, cancel, end;        // 当たり始め・終わり、次へ移れる時刻、終わりの時刻 (秒)
    public float plane, a0, a1, t0, t1;         // 剣閃の面と角度、出し始め・終わりの時刻
    public float damage, posture, reach, angle; // 角度は正面から片側
    public float lunge, stop, shake, power;

    public const int FoeLayer = 10;
    static readonly Collider[] found = new Collider[32];

    /// <summary>body の正面の扇の中にいる相手へ当てる。hit に入っている相手には当てない。当たった場所を hits に入れて返す</summary>
    public void Sweep(Transform body, GameObject source, float scale, HashSet<IDamageable> hit, List<Vector3> hits, float postureScale = -1, bool echo = false)
    {
        hits.Clear();
        var center = body.position + Vector3.up * 1.1f;
        Physics.SyncTransforms();
        int n = Physics.OverlapSphereNonAlloc(center, reach, found, 1 << FoeLayer, QueryTriggerInteraction.Collide);
        float pScale = postureScale < 0 ? scale : postureScale;
        for (int i = 0; i < n; i++)
        {
            var target = found[i].GetComponentInParent<IDamageable>();
            if (target == null || hit.Contains(target)) continue;
            var p = found[i].ClosestPoint(center);
            var to = p - body.position;
            to.y = 0;
            if (to.magnitude > .7f && Vector3.Angle(body.forward, to) > angle) continue;
            hit.Add(target);
            if (target.TakeDamage(new Damage { amount = damage * scale, posture = posture * pScale, point = p, direction = body.forward, source = source, echo = echo })) hits.Add(p);
        }
    }
}
