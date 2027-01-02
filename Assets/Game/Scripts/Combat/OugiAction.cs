using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 奥義「千本夜桜」(Q、桜の紋が5枚)。納刀して時を止め、水鏡を広げ、無数の鏡影とともに斬る。
/// 斬撃が効くのは、最後に刀を鞘へ収めた音と同時。
/// </summary>
public class OugiAction : PlayerAction
{
    public const float Amount = 640, Posture = 35;
    const float Spread = .35f, Gather = .55f, Release = 1.45f, SlashEnd = 1.98f, Sheathe = 2.06f, Click = 2.65f, End = 3.0f;
    const float SheatheSkip = .74f;   // 納刀の動きは、切っ先を鞘に当てたところから使う
    const int Count = 7;
    const float Circle = 10;          // 効く範囲 (m)

    public MirrorImage model;         // 姿を写し取るための鏡影
    public Material ghost;
    public Renderer disc;
    static readonly (string state, float at)[] Poses = { ("IaiStance", .3f), ("Iai", .10f), ("Slash1", .16f), ("Slash3", .17f), ("Slash5", .37f) };

    PlayerCombat combat;
    readonly List<Mesh> shapes = new List<Mesh>();
    MaterialPropertyBlock look, plate;
    Foe fox;
    Vector3 centre;
    float time, angle0;
    int slashes, step, worn;

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
        look = new MaterialPropertyBlock();
        plate = new MaterialPropertyBlock();
        disc.enabled = false;
    }

    void OnDestroy() { foreach (var m in shapes) Destroy(m); }

    /// <summary>いま押せば出るか。画面の案内も、同じ条件で出す</summary>
    public bool Ready => combat.Crest >= PlayerCombat.CrestMost && combat.Foe && combat.Foe.Lockable && Player.Motor.OnGround && Player.Allows(this);
    public override bool CanStart(in PlayerCommands c) => c.ultimate && Ready;
    public override bool Overrides(PlayerAction now) => !(now is HurtAction || now is DownAction || now is ExecuteAction || now is RendAction);

    public override void Enter()
    {
        combat.UseUltimate();
        if (worn != model.Worn) { worn = model.Worn; foreach (var m in shapes) Destroy(m); shapes.Clear(); }   // 着替えていたら写し直す
        combat.Mirror.Still = true;   // 残っていた鏡影も止まり、納刀のあとに続きを斬る
        fox = combat.Foe;
        time = 0;
        slashes = step = 0;
        centre = fox.transform.position;
        centre.y = centre.y > 12 ? MirrorSelf.Floor(centre, combat.Mirror.Solid) : 0;   // 第三章の高い土地では、足もとの高さで。低い土地は、これまでどおり水面
        combat.Protect(End + .6f);
        combat.LockOn();
        Player.Motor.Settle();
        Player.Motor.Face(centre - transform.position, 999, 1);
        angle0 = Random.value * 360;
        CombatTime.Slow(Click + 3, 0);   // 納刀の瞬間に Strike が戻す
        CombatSound.Hush();
        if (combat.Armed) combat.Sheathe(false);
        combat.Sword.ToSaya();
        Player.Anim.Play("IaiStance", .22f);
        CombatSound.Play("charge", .5f);
        CombatHud.Say(CombatHud.Word.Ougi);
        disc.enabled = true;
    }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    // 写し取りは重いので、1フレームに1つずつ。2回目からは使い回す
    void Capture()
    {
        if (shapes.Count >= Poses.Length) return;
        shapes.Add(model.Capture(Poses[shapes.Count].state, Poses[shapes.Count].at));
    }

    public override bool Tick(float dt)
    {
        float before = time;
        time += dt;
        Capture();
        if (before < Spread && time >= Spread) CombatSound.Play("mirror", 1);
        if (before < Release && time >= Release)
        {
            Player.Anim.Armed = true;
            combat.Sword.ToHand();
            Player.Anim.Play("Iai", .03f);
            CombatSound.Play("ougi", 1);
            Trails.Cut(transform, false, 1.8f, -101, -100, 100, .10f);
            Player.View.Shake(.12f);
        }
        while (slashes < 18 && time >= Release + (SlashEnd - Release) * slashes / 18f)
        {
            float a = angle0 + slashes * 137.5f;
            var facing = Quaternion.Euler(Random.Range(-25f, 25f), a, 0);
            Trails.Slash(centre + Vector3.up * Random.Range(1.2f, 3.4f), facing, Random.Range(1.9f, 3.1f), 1.3f, Random.Range(0f, 360f), -100, 100, .09f);
            slashes++;
        }
        if (before < Sheathe && time >= Sheathe) Player.Anim.Play("Sheathe", .10f, SheatheSkip);
        if (before < Click && time >= Click) Strike();
        Watch();
        Draw();
        return time < End;
    }

    void Strike()
    {
        combat.Sheathe(true);
        var at = fox.LockPoint;
        for (int i = 0; i < Count; i++) CombatFx.Petals(Seat(i) + Vector3.up, Vector3.up, 26, 5);
        CombatFx.Petals(at, Vector3.up, 180, 9);
        CombatFx.Flash(at, 7);
        CombatFx.Hit(at, Vector3.up, true);
        CombatSound.Play("hit2", 1);
        CombatSound.Play("break", .7f);
        Player.View.Shake(.3f);
        CombatTime.Slow(0, 1);
        combat.Mirror.Still = false;
        // 水鏡の中にいる相手すべてに効く
        foreach (var f in new List<Foe>(Foe.All))
            if (f.Lockable && f.Distance(centre) < Circle) f.TakeDamage(new Damage { amount = Amount, posture = Posture, point = f.LockPoint, direction = f == fox ? transform.forward : f.transform.position - centre, source = gameObject });
    }

    Vector3 Seat(int i)
    {
        float a = (angle0 + i * 360f / Count) * Mathf.Deg2Rad;
        var p = centre + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (5.0f + (i % 2) * .9f);
        p.y = MirrorSelf.Floor(p + Vector3.up * .5f, combat.Mirror.Solid);
        return p;
    }

    void Draw()
    {
        float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Spread, Spread + .75f, time)) * 15, fade = 1 - Mathf.InverseLerp(Click, End, time);
        plate.SetVector("_Centre", new Vector4(Mathf.Lerp(transform.position.x, centre.x, .6f), 0, Mathf.Lerp(transform.position.z, centre.z, .6f), open));
        plate.SetFloat("_Show", fade);
        disc.SetPropertyBlock(plate);
        if (time > Click || shapes.Count < Poses.Length) return;
        for (int i = 0; i < Count; i++)
        {
            float t = time - Gather - i * .09f;
            if (t <= 0) continue;
            var seat = Seat(i);
            var to = centre - seat;
            to.y = 0;
            var q = Quaternion.LookRotation(to);
            bool strike = time > Release + .02f * i;
            if (strike) seat += to.normalized * (1.6f * Mathf.Clamp01((time - Release - .02f * i) * 9));
            look.SetFloat("_Show", Mathf.Clamp01(t * 5));
            look.SetFloat("_Foot", seat.y);
            Graphics.DrawMesh(shapes[strike ? 1 + i % (Poses.Length - 1) : 0], Matrix4x4.TRS(seat, q, Vector3.one), ghost, 0, null, 0, look, false, false);
        }
    }

    // 横から全体を見せ、納刀のときだけつぐみに寄る
    void Watch()
    {
        var to = centre - transform.position;
        to.y = 0;
        var dir = to.sqrMagnitude < .1f ? transform.forward : to.normalized;
        var side = Vector3.Cross(Vector3.up, dir);
        if (time < Sheathe - .02f)
        {
            float u = Mathf.SmoothStep(0, 1, time / Sheathe);
            Player.View.Stage(transform.position - dir * Mathf.Lerp(3.4f, 6.5f, u) + side * Mathf.Lerp(1.6f, 4.2f, u) + Vector3.up * Mathf.Lerp(1.0f, 3.2f, u), Vector3.Lerp(transform.position + Vector3.up * 1.2f, centre + Vector3.up * 1.6f, Mathf.Lerp(.3f, .7f, u)), 50);
        }
        else Player.View.Stage(transform.position - dir * -2.0f + side * 1.5f + Vector3.up * 1.05f, transform.position + Vector3.up * 1.1f - side * .35f, 46, 30);
    }

    public override void Exit(bool interrupted)
    {
        disc.enabled = false;
        combat.Mirror.Still = false;
        if (time < Click) { CombatTime.Slow(0, 1); combat.Sheathe(false); }
        Player.View.Behind();
    }

    public override bool CanBeReplacedBy(PlayerAction n) => time > Click + .12f;
}
