#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// <summary>攻撃を足すときの見本。自動テスト(PlayTest)だけが使い、ゲームには入らない</summary>
[AddComponentMenu("")]
public class SampleAttack : PlayerAction
{
    const float HitFrom = .15f, HitTo = .30f, Length = .55f, Reach = .9f, Radius = .7f;
    readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();
    float time;

    public override bool CanStart(in PlayerCommands command) => false;   // 本番では攻撃の入力と、立っているかを見る

    public override void Enter()
    {
        time = 0;
        hit.Clear();
    }

    public override void Filter(ref PlayerCommands command)
    {
        command.move = Vector2.zero;
        command.jump = false;
    }

    public override bool Tick(float dt)
    {
        time += dt;
        if (time >= HitFrom && time <= HitTo) Strike();
        return time < Length;
    }

    void Strike()
    {
        var center = transform.position + Vector3.up + transform.forward * Reach;
        foreach (var c in Physics.OverlapSphere(center, Radius, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore))
        {
            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || !hit.Add(target)) continue;   // ひと振りで同じ相手に当たるのは1回
            target.TakeDamage(new Damage { amount = 40, point = c.ClosestPoint(center), direction = transform.forward, source = gameObject });
        }
    }
}
#endif
