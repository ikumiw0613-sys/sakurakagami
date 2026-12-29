using UnityEngine;

/// <summary>通水後に使える仮の舟。乗ると向こう岸まで運び、そこで待つ。どちらの岸からでも呼べる</summary>
public class Ferry : MonoBehaviour
{
    public PlayerController player;
    public SuikyoWater water;
    public Transform oar;
    [Tooltip("水の上の道")] public Vector3[] way;
    [Tooltip("降りて立つ場所。始まり側と、終わり側")] public Vector3[] land;
    public Hook[] hooks;
    public float speed = 5.2f;

    float length, at, rowed;
    int to = -1, side;          // 向かっている側(-1 は止まっている) / いま着いている側
    bool aboard;

    public bool Busy => to >= 0;
    public bool Aboard => aboard;

    void Awake()
    {
        for (int i = 0; i + 1 < way.Length; i++) length += (way[i + 1] - way[i]).magnitude;
        for (int i = 0; i < 2; i++)
        {
            int me = i;
            hooks[i].Ready = () => water.Flooded && !Busy;
            hooks[i].Used += () => Call(me);
        }
        Pose();
    }

    // こちらの岸にいれば乗る。向こうにいれば、こちらへ呼び寄せてから乗る
    void Call(int me)
    {
        if (side != me) { side = me; at = me == 0 ? 0 : length; }
        to = 1 - me;
        aboard = true;
        player.Controls.Rooted = true;
        CombatSound.Play("splash", .5f);
    }

    Vector3 On(float s, out Vector3 dir)
    {
        for (int i = 0; i + 1 < way.Length; i++)
        {
            var d = way[i + 1] - way[i];
            float l = d.magnitude;
            if (s <= l || i + 2 == way.Length) { dir = d / l; return way[i] + dir * Mathf.Clamp(s, 0, l); }
            s -= l;
        }
        dir = Vector3.forward;
        return way[0];
    }

    void Update()
    {
        if (to >= 0)
        {
            float goal = to == 0 ? 0 : length, left = Mathf.Abs(goal - at), gone = length - left;
            at = Mathf.MoveTowards(at, goal, Time.deltaTime * speed * Mathf.Clamp01(.25f + Mathf.Min(left, gone) * .35f));
            rowed += Time.deltaTime;
            if (at == goal)
            {
                side = to;
                to = -1;
                aboard = false;
                player.Motor.Path = null;
                player.Motor.Warp(land[side]);
                player.Controls.Rooted = false;
            }
        }
        Pose();
    }

    void Pose()
    {
        var p = On(at, out var dir);
        p.y = water ? water.Lake + .04f * Mathf.Sin(Time.time * 1.3f) : p.y;
        if (water && !water.Flooded) p.y = Mathf.Max(p.y, way[side == 0 ? 0 : way.Length - 1].y);   // 渇いた底に座っている
        var face = Quaternion.LookRotation(to == 0 ? -dir : dir);
        transform.SetPositionAndRotation(p, Quaternion.Slerp(transform.rotation, face * Quaternion.Euler(0, 0, 1.5f * Mathf.Sin(Time.time * 1.1f)), to >= 0 ? 1 - Mathf.Exp(-2.5f * Time.deltaTime) : 1));
        if (oar) oar.localRotation = Quaternion.Euler(28 + (Busy ? 12 * Mathf.Sin(rowed * 3) : 0), Busy ? 18 * Mathf.Cos(rowed * 3) : 0, 0);
        if (aboard) { player.Motor.Path = p + Vector3.up * .10f; player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 0), 1 - Mathf.Exp(-4 * Time.deltaTime)); }
    }
}
