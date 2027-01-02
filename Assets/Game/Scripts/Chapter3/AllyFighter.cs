using UnityEngine;

/// <summary>
/// 一緒に戦う仲間。つぐみのそばを離れずに、近い敵を自分で斬る。倒れることはなく、操作もいらない。
/// 討った数は「仲間」として記録される(Damage の source が仲間なので、群れの側で見分けられる)。
/// </summary>
public class AllyFighter : MonoBehaviour
{
    public PuppetActor actor;
    public PlayerController player;
    [Header("強さ")] public float damage = 26, reach = 2.2f, pace = 5.5f;
    [Tooltip("次に斬るまでの間 (秒)")] public float rest = 1.15f;
    [Tooltip("一度に薙ぐ角度。山獄のように大きく払う者ほど広い")] public float wide = 70;
    [Tooltip("つぐみから離れてよい距離 (m)")] public float leash = 9;
    public string[] moves = { "Slash2", "Slash3", "Slash4" };

    public bool On { get; private set; }
    public int Hits { get; private set; }

    Foe foe;
    float time, wait;
    bool swinging, struck;
    int n;

    public void Fight(bool on)
    {
        if (on == On) return;
        On = on;
        swinging = false;
        foe = null;
        if (!actor.Shown) return;
        actor.Armed = on;
        actor.Idle();
        if (on) actor.Follow();
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    /// <summary>刃の届く高さか。屋根の上の射手を、下からは斬れない</summary>
    bool Level(Foe f) => Mathf.Abs(f.transform.position.y - transform.position.y) < 2.2f;

    void Update()
    {
        if (!On) return;
        float dt = Time.deltaTime * CombatTime.World;
        time += dt;
        wait -= dt;
        if (swinging)
        {
            if (!struck && time > .2f) { struck = true; Strike(); }
            if (time < .6f) return;
            swinging = false;
            wait = rest * Random.Range(.8f, 1.2f);
            actor.Idle(.15f);
        }
        if (!foe || !foe.Lockable || !Level(foe) || Flat(foe.transform.position - player.transform.position).magnitude > leash + 3)
            foe = Foe.Nearest(transform.position, 14, f => f is Grunt && f.Lockable && Level(f) && Flat(f.transform.position - player.transform.position).magnitude < leash);
        if (!foe) { if (actor.Now != Actor.Mode.Follow) actor.Follow(); return; }
        float d = foe.Distance(transform.position);
        if (d > reach * .8f) { var to = Flat(foe.transform.position - transform.position).normalized; actor.Walk(foe.transform.position - to * (reach * .6f), foe.transform.position, pace); return; }
        actor.Stay(foe.transform.position);
        if (wait > 0) return;
        swinging = true;
        struck = false;
        time = 0;
        actor.Play(moves[n++ % moves.Length], .06f);
        CombatSound.Play("swing", .3f);
    }

    void Strike()
    {
        var f = transform.forward;
        Trails.Slash(transform.position + Vector3.up * 1.1f * actor.tall, Quaternion.LookRotation(f), 1.5f * actor.tall, .7f, 20, -110, 110, .12f);
        var all = Foe.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var g = all[i];
            if (!(g is Grunt) || !g.Lockable || !Level(g) ||g.Distance(transform.position) > reach) continue;
            var to = Flat(g.transform.position - transform.position);
            if (to.magnitude > .5f && Vector3.Angle(f, to) > wide) continue;
            if (g.TakeDamage(new Damage { amount = damage, posture = 4, point = g.LockPoint, direction = to.normalized, source = gameObject })) Hits++;
        }
    }
}
