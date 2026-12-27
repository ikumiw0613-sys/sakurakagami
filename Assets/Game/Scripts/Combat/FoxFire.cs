using System.Collections.Generic;
using UnityEngine;

/// <summary>追いかけてくる狐火。斬るか弾くと、放った相手へ跳ね返る</summary>
public class FoxFire : MonoBehaviour, IDamageable
{
    static readonly List<FoxFire> all = new List<FoxFire>();
    public static int Count => all.Count;

    const float Speed = 10.5f, Back = 24, Life = 4.5f, Radius = .62f, Homing = 62;

    Foe owner;
    PlayerController player;
    Transform from;
    Vector3 seat, velocity;
    float hold, age, damage, size;
    bool returned, passed;

    public static void ClearAll()
    {
        foreach (var f in all.ToArray()) if (f) Destroy(f.gameObject);
        all.Clear();
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>尾の上(seat)でふくらんでから、wait 秒後に飛び出す</summary>
    public void Launch(Foe fox, PlayerController target, Transform root, Vector3 at, float wait, float amount)
    {
        owner = fox;
        player = target;
        from = root;
        seat = at;
        hold = wait;
        damage = amount;
        transform.position = root.TransformPoint(at);
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f) * CombatTime.World;
        if (dt <= 0) return;
        age += dt;
        size = Mathf.MoveTowards(size, 1, dt * 2.4f);
        transform.localScale = Vector3.one * size;
        var aim = player.transform.position + Vector3.up * 1.0f;
        if (hold > 0)
        {
            hold -= dt;
            transform.position = from.TransformPoint(seat);
            if (hold > 0) return;
            velocity = (aim - transform.position).normalized * Speed;
            CombatSound.Play("fire", .6f);
        }
        if (returned)
        {
            var to = owner.LockPoint - transform.position;
            velocity = to.normalized * Back;
            transform.position += velocity * dt;
            CombatFx.Ember(transform.position);
            if (to.magnitude > 1.1f) return;
            owner.TakeDamage(new Damage { amount = owner.FireDamage, posture = owner.FirePosture, point = transform.position, direction = velocity.normalized, source = player.gameObject });
            Burst();
            return;
        }
        var want = aim - transform.position;
        passed |= want.magnitude < 5 && Vector3.Dot(velocity, want) < 0;   // 通り過ぎたら追うのをやめる
        if (!passed) velocity = Vector3.RotateTowards(velocity, want, Homing * Mathf.Deg2Rad * dt, 0);
        transform.position += velocity * dt;
        CombatFx.Ember(transform.position);
        if (want.magnitude < Radius)
        {
            var r = player.Combat.Receive(new Damage { amount = damage, point = transform.position, direction = velocity.normalized, source = gameObject });
            if (r == HitResult.Parried || r == HitResult.Perfect) { Return(); return; }
            if (r == HitResult.Dodged || r == HitResult.None) return;
            Burst();
            return;
        }
        if (age > Life || transform.position.y < .05f) Burst();
    }

    /// <summary>放たれる前に、溜めている手もとで消える</summary>
    public void Fizzle()
    {
        if (hold > 0) Burst();
    }

    void Return()
    {
        returned = true;
        CombatFx.Flash(transform.position, 1.2f);
        CombatSound.Play("fire", .8f);
    }

    /// <summary>刀が当たった: 打ち返す</summary>
    public bool TakeDamage(in Damage d)
    {
        if (returned || hold > 0) return false;
        Return();
        return true;
    }

    void Burst()
    {
        CombatFx.FireBurst(transform.position);
        CombatSound.Play("burst", .5f);
        Destroy(gameObject);
    }
}
