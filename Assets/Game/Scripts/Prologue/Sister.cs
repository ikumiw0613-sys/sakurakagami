using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 妹のひわ(母も、同じ部品で立たせる)。つぐみと並んで歩き、狭い道では後ろにつく。前を行く・持ち場に立つ・手を振る、もここで動かす。
/// 体には当たりを持たせない(道をふさがない)。見た目は body の下のモデルだけなので、本番のモデルへは SceneBuilder.Prologue.cs の HiwaModel を置けば替わる。
/// </summary>
[DefaultExecutionOrder(130)]   // つぐみが動き終わったあとに追う
public class Sister : MonoBehaviour
{
    public enum Mode { Follow, Walk, Stay }

    public PlayerController player;
    public Village village;
    public Animator animator;
    [Header("専用のモデルなら、まばたきと口の動きがつく")] public UniVRM10.Vrm10Instance vrm;
    [Header("正座したときの目の高さ (0 なら、つぐみの体つきから決める)")] public float sitEye;
    [Header("モデルの背の高さ (つぐみを 1 として)")] public float tall = .77f;

    static readonly int MoveId = Animator.StringToHash("Move"), RateId = Animator.StringToHash("Rate");
    const float Behind = 1.15f, Far = 14;

    public Mode Now { get; private set; } = Mode.Stay;
    public float Speed { get; private set; }
    public bool Waving => waves > 0 || waveTime > 0;
    /// <summary>歩いて向かった先に着いたか</summary>
    public bool Arrived => Now != Mode.Walk || Flat(goal - transform.position).magnitude < .3f;
    public Vector3 Eye => transform.position + Vector3.up * (pose != PlayerAnimation.Sit ? 1.36f * tall : sitEye > 0 ? sitEye : (1.36f - PlayerAnimation.SitDrop) * tall);
    /// <summary>目を閉じて眠っている。姿勢を変えると覚める</summary>
    public bool Asleep { get; set; }
    /// <summary>話しているあいだ、毎フレーム呼ぶ</summary>
    public void Speak() => talk = .12f;
    /// <summary>袖をつかんで、ぴったり横を歩く</summary>
    public bool Close { get; set; }
    float Side => Close ? .52f : .95f;
    /// <summary>並んで歩いているか(狭い道や石段では false)</summary>
    public bool Abreast { get; private set; }
    /// <summary>はぐれて、画面の外で追いつかせた回数</summary>
    public int Recovered { get; private set; }

    readonly List<Vector3> trail = new List<Vector3>();
    Vector3 goal, ahead = Vector3.forward, last;
    Vector3? look;
    float side = 1, check, stuck, waveTime, pace, blink = 2, shut, talk, mouth;
    int waves;
    bool moving;
    string pose = PlayerAnimation.Locomotion;

    void Awake() { if (vrm) PlayerVisuals.Tidy(vrm); }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static int Ground => 1;   // 地面・橋・石段・家。見えない壁(Unseen)は含めない

    /// <summary>その場に立たせる</summary>
    public void Place(Vector3 at, Vector3 toward)
    {
        transform.position = Snap(at, 3);
        var d = Flat(toward - at);
        if (d.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(d);
        Speed = 0;
        moving = false;
        stuck = 0;
        trail.Clear();
        Stay(toward);
    }

    public void Stay(Vector3? toward = null) { Now = Mode.Stay; look = toward; goal = transform.position; }
    public void Follow() { if (pose != PlayerAnimation.Locomotion) Pose(PlayerAnimation.Locomotion); if (Now != Mode.Follow) { Now = Mode.Follow; look = null; stuck = 0; } }

    /// <summary>そこへ歩く(着いたら toward の方を見る)。毎フレーム呼んで、行き先を動かしてもよい</summary>
    public void Walk(Vector3 to, Vector3? toward = null, float fastest = 4.6f)
    {
        Now = Mode.Walk;
        goal = to;
        look = toward;
        pace = fastest;
    }

    /// <summary>正座する・寝る。立つときは PlayerAnimation.Locomotion</summary>
    public void Pose(string state)
    {
        pose = state;
        Asleep = false;
        waves = 0;
        waveTime = 0;
        animator.Play(state, 0, .3f);
    }

    /// <summary>振りかけた手を下ろす</summary>
    public void Lower() { waves = 0; waveTime = Mathf.Min(waveTime, .01f); }

    /// <summary>大きく手を振る</summary>
    public void Wave(int times) { waves = times; waveTime = 0; }

    Vector3 Snap(Vector3 p, float reach) => Physics.Raycast(p + Vector3.up * Mathf.Min(reach, 1.1f), Vector3.down, out var hit, reach + 1.1f, Ground, QueryTriggerInteraction.Ignore) ? hit.point : p;

    // つぐみの横に、立てる場所があるか
    bool Room(Vector3 from, Vector3 at)
    {
        if (village.Narrow(at) || village.Narrow(from)) return false;
        var g = Snap(at, 1);
        if (Mathf.Abs(g.y - from.y) > .34f || g.y < .1f) return false;
        const int solid = 1 | 1 << Layers.Unseen;
        return !Physics.CheckCapsule(g + Vector3.up * .55f, g + Vector3.up * 1.0f, .2f, solid, QueryTriggerInteraction.Ignore)
            && !Physics.Linecast(from + Vector3.up * .8f, g + Vector3.up * .8f, solid, QueryTriggerInteraction.Ignore);
    }

    bool Seen(Vector3 p)
    {
        var v = player.View.cam.WorldToViewportPoint(p + Vector3.up * .6f);
        return v.z > 0 && v.x > -.12f && v.x < 1.12f && v.y > -.2f && v.y < 1.2f;
    }

    // 並んで歩くか、足あとをたどって後ろを歩くか
    Vector3 Beside(float dt)
    {
        var p = player.transform.position;
        if (trail.Count == 0 || Flat(p - trail[trail.Count - 1]).sqrMagnitude > .12f) { trail.Add(p); if (trail.Count > 90) trail.RemoveAt(0); }
        if (player.Speed > .5f) ahead = Vector3.Slerp(ahead, player.transform.forward, 1 - Mathf.Exp(-5 * dt)).normalized;
        var right = Vector3.Cross(Vector3.up, ahead);
        check -= dt;
        if (check <= 0)
        {
            check = .15f;
            bool here = Room(p, p + right * (Side * side)), there = !here && Room(p, p - right * (Side * side));
            if (there) side = -side;
            Abreast = here || there;
        }
        if (Abreast && Flat(p - transform.position).magnitude < 3.2f) return p + right * (Side * side) + ahead * .10f;
        // 足あとのうち、自分に近い点から先へ。遠回りの角も、つぐみと同じ所を曲がる
        int near = 0;
        float best = 1e9f;
        for (int i = 0; i < trail.Count; i++) { float d = Flat(trail[i] - transform.position).sqrMagnitude; if (d <= best) { best = d; near = i; } }
        float left = 0;
        int end = trail.Count - 1;
        while (end > 0 && left < Behind) { left += Flat((end == trail.Count - 1 ? p : trail[end + 1]) - trail[end]).magnitude; end--; }
        return trail[Mathf.Min(near + 2, Mathf.Max(end, 0))];
    }

    // 遠くはぐれたり、進めなくなったりしたら、画面に映っていない所で追いつかせる
    void Recover(float dt, float gap)
    {
        bool lost = Now == Mode.Follow && player.transform.position.y > .1f && (gap > Far || stuck > 2.5f);
        if (!lost) return;
        stuck += dt;
        if (Seen(transform.position) && stuck < 9) return;
        for (int i = trail.Count - 1; i >= 0; i--)
        {
            float d = Flat(trail[i] - player.transform.position).magnitude;
            if (d < 1.2f || d > Far || Seen(trail[i]) && stuck < 9) continue;
            transform.position = Snap(trail[i], 1);
            trail.RemoveRange(0, i);
            stuck = 0;
            Recovered++;
            return;
        }
        // 足あとが残っていなければ、つぐみの後ろの、映っていない所へ
        var me = player.transform.position;
        var back = -Flat(player.View.cam.transform.forward).normalized;
        for (int i = 0; i < 10; i++)
        {
            var g = Snap(me + Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? 24 : -24), 0) * back * 6, 2);
            if (Mathf.Abs(g.y - me.y) > 1.5f || g.y < .1f || Seen(g) || Physics.Linecast(me + Vector3.up * .8f, g + Vector3.up * .8f, 1 | 1 << Layers.Unseen, QueryTriggerInteraction.Ignore)) continue;
            transform.position = g;
            stuck = 0;
            Recovered++;
            return;
        }
        if (stuck < 9) return;
        transform.position = me - player.transform.forward * .8f;
        stuck = 0;
        Recovered++;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (vrm && vrm.enabled != dt > 0) vrm.enabled = dt > 0;   // ポーズ中は、髪と袖の揺れも止める
        if (dt <= 0) return;
        if (Now == Mode.Follow) goal = Beside(dt);
        var to = Flat(goal - transform.position);
        float left = to.magnitude, gap = Flat(player.transform.position - transform.position).magnitude;
        if (Now == Mode.Stay) left = 0;
        moving = left > (moving ? .10f : .38f);
        float most = Now == Mode.Walk ? pace : gap > 4 ? 6.2f : Mathf.Max(player.Speed + (Close ? 2.4f : 1.0f), 1.8f), want = moving && !Waving ? Mathf.Clamp(left * 3.2f, .5f, most) : 0;
        if (Now == Mode.Follow && !Abreast && moving && !Waving) want = Mathf.Max(want, Mathf.Clamp((gap - Behind) * 3.2f, 0, most));   // 後ろを歩くときは、目の前の足あとではなく、つぐみとの間で速さを決める
        Speed = Mathf.Lerp(Speed, want, 1 - Mathf.Exp(-(want > Speed ? 7 : 11) * dt));
        if (Speed < .03f) Speed = 0;
        if (left > .01f && Speed > 0) transform.position += to / left * Mathf.Min(Speed * dt, left);

        // 足もとの高さへなめらかに
        var ground = Snap(transform.position, 1.4f);
        if (ground.y - transform.position.y < .7f) { var q = transform.position; q.y = Mathf.Lerp(q.y, ground.y, 1 - Mathf.Exp(-16 * dt)); transform.position = q; }

        var face = Speed > .4f ? to : Flat((look ?? player.transform.position) - transform.position);
        if (face.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-(Speed > .4f ? 10 : 5) * dt));

        bool still = Flat(transform.position - last).magnitude < .25f * dt * Mathf.Max(want, .01f);
        stuck = Now == Mode.Follow && gap > 3 && (gap > Far || still) ? stuck + dt : Mathf.Max(0, stuck - dt * 2);
        last = transform.position;
        Recover(dt, gap);
        Animate(dt);
    }

    // まばたきと口。眠っているあいだは目を閉じる
    void Face(float dt)
    {
        if (!vrm || vrm.Runtime == null) return;
        blink -= dt;
        if (blink < -.16f) blink = Random.Range(1.8f, 5.3f);
        shut = Asleep ? Mathf.MoveTowards(shut, 1, dt * 2.5f) : blink < 0 ? Mathf.Sin(-blink / .16f * Mathf.PI) : Mathf.MoveTowards(shut, 0, dt * 6);
        vrm.Runtime.Expression.SetWeight(UniVRM10.ExpressionKey.Blink, shut);
        talk -= dt;
        mouth = Mathf.Lerp(mouth, talk > 0 ? Mathf.Abs(Mathf.Sin(Time.time * 11) * Mathf.Sin(Time.time * 6.3f)) * .75f : 0, 1 - Mathf.Exp(-24 * dt));
        vrm.Runtime.Expression.SetWeight(UniVRM10.ExpressionKey.Aa, mouth);
    }

    void Animate(float dt)
    {
        Face(dt);
        if (waveTime > 0) { waveTime -= dt; if (waveTime <= 0 && waves == 0) animator.CrossFadeInFixedTime(PlayerAnimation.Locomotion, .25f, 0); }
        if (waveTime <= 0 && waves > 0) { waves--; waveTime = 1.9f; animator.CrossFadeInFixedTime(PlayerAnimation.Wave, .18f, 0, .15f); }
        float s = Speed / (tall * PlayerAnimation.Leg);   // 背が低いぶん、同じ速さでも足を速く運ぶ
        animator.SetFloat(MoveId, s <= PlayerAnimation.WalkClip ? s : Mathf.Lerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, Mathf.InverseLerp(PlayerAnimation.WalkClip, PlayerAnimation.RunClip, s)));
        animator.SetFloat(RateId, s <= PlayerAnimation.RunClip ? 1 : Mathf.Lerp(1, s / PlayerAnimation.RunClip, .8f));
    }
}
