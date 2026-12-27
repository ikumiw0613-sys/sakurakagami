using UnityEngine;

/// <summary>
/// 断妖(E)・妖狐。霊障が崩れた妖狐の前足を駆け上がり、頭の上で身をひるがえして、面を斬り裂く。
/// 通り道は妖狐の体に合わせて毎回決めるので、どこから始めてもつながる。
/// </summary>
public class ExecuteAction : PlayerAction
{
    public const float Amount = 520;
    const float Range = 7.5f, Climb = .34f, Leap = .78f, Dive = 1.40f, Hit = 1.52f, Down = 1.62f, End = 2.15f;

    PlayerCombat combat;
    FoxBoss fox;
    Vector3 start, paw, shoulder, top, land;
    float time, side;
    bool leapt, cut, landed;

    public override int Face => 3;

    protected override void Awake()
    {
        base.Awake();
        combat = GetComponent<PlayerCombat>();
    }

    /// <summary>いま押せば出るか。画面の案内も、同じ条件で出す</summary>
    public bool Ready => combat.Foe is FoxBoss f && f.CanExecute && Player.Motor.OnGround && Player.Allows(this) && (f.Closest(transform.position) - transform.position).magnitude < Range;
    public override bool CanStart(in PlayerCommands c) => c.finish && Ready;
    public override bool Overrides(PlayerAction now) => !(now is HurtAction || now is DownAction || now is OugiAction || now is RendAction);

    public override void Enter()
    {
        combat.UseFinish();
        fox = (FoxBoss)combat.Foe;
        fox.Hold(true);
        combat.Mirror.Still = true;   // 斬るまでは、鏡影も手を出さない
        time = 0;
        leapt = cut = landed = false;
        combat.Protect(End + .5f);
        combat.Draw(false);
        Player.Motor.Settle();
        start = transform.position;
        var local = fox.transform.InverseTransformPoint(start);
        side = local.x > 0 ? 1 : -1;
        var head = fox.LockPoint + Vector3.up * .35f;
        var forward = -fox.transform.forward;
        var right = fox.transform.right * side;
        paw = fox.Paw(side > 0 ? 0 : 1) + right * .35f + forward * .25f;
        paw.y = Mathf.Max(.05f, paw.y - .1f);
        shoulder = new Vector3(0, head.y + .15f, 0) + Flat(fox.transform.position + forward * 1.9f + right * .85f);
        top = head + Vector3.up * 1.7f + forward * .9f;
        land = Flat(head + forward * 2.6f);
        land.y = MirrorSelf.Floor(land + Vector3.up, GetComponent<MirrorSelf>().Solid);
        Player.Anim.Play("Climb", .06f);
        CombatFx.Step(start, paw - start);
        CombatSound.Play("step", .8f);
        CombatHud.Say(CombatHud.Word.Execute);
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    public override void Filter(ref PlayerCommands c)
    {
        c.move = Vector2.zero;
        c.jump = false;
    }

    public override bool Tick(float dt)
    {
        float before = time;
        time += dt;
        Vector3 p;
        var toFox = fox.LockPoint - land;
        toFox.y = 0;
        var look = Quaternion.LookRotation(toFox);
        Quaternion q;
        if (time < Climb)
        {
            float u = time / Climb;
            p = Vector3.Lerp(start, paw, u);
            q = Heading(paw - start, look);
        }
        else if (time < Leap)
        {
            float u = (time - Climb) / (Leap - Climb);
            p = Vector3.Lerp(paw, shoulder, u);
            q = Heading(shoulder - paw, look) * Quaternion.Euler(-58 * Mathf.Clamp01(u * 5), 0, 0);   // 脚に沿って体を起こす
        }
        else if (time < Dive)
        {
            if (!leapt)
            {
                leapt = true;
                Player.Anim.Play("Execute", .10f);
                CombatFx.Petals(transform.position, Vector3.up, 40, 4);
                CombatSound.Play("evade", .6f);
            }
            float u = (time - Leap) / (Dive - Leap), e = 1 - (1 - u) * (1 - u);
            p = Vector3.Lerp(shoulder, top, e) + Vector3.up * (.35f * Mathf.Sin(u * Mathf.PI));
            float spin = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u * 1.15f));
            q = Quaternion.Slerp(Heading(shoulder - paw, look), look, Mathf.Clamp01(u * 2)) * Quaternion.Euler(-360 * spin, 0, 0);
        }
        else
        {
            float u = Mathf.Clamp01((time - Dive) / (Down - Dive));
            p = Vector3.Lerp(top, land, u * u);
            q = look;
        }
        // 宙返りは腰を中心に回す
        var pivot = Vector3.up * .95f;
        Player.Motor.Path = p + pivot - q * pivot;
        transform.rotation = q;
        if (before < Dive && time >= Dive) Trails.Cut(transform, false, 2.2f, 2, -130, 60, .18f);
        if (!cut && time >= Hit) Strike();
        if (!landed && time >= Down)
        {
            landed = true;
            CombatFx.Slam(land + toFox.normalized * .6f, toFox.normalized);
            CombatSound.Play("land", .7f);
        }
        Watch();
        return time < End;
    }

    static Quaternion Heading(Vector3 d, Quaternion or)
    {
        d.y = 0;
        return d.sqrMagnitude < .02f ? or : Quaternion.LookRotation(d);
    }

    void Strike()
    {
        cut = true;
        var at = fox.LockPoint + Vector3.up * .2f - fox.transform.forward * .8f;
        CombatFx.Hit(at, Vector3.down, true);
        CombatFx.Flash(at, 5);
        CombatFx.Petals(at, Vector3.up, 120, 8);
        CombatSound.Play("hit2", 1);
        CombatSound.Play("perfect", .7f);
        CombatTime.Stop(.14f);
        Player.View.Shake(.28f);
        fox.Hold(false);
        combat.Mirror.Still = false;
        fox.Execute(new Damage { amount = Amount, point = at, direction = Vector3.down, source = gameObject });
    }

    // 妖狐の顔の斜め前から、駆け上がって斬り下ろすまでを1枚に収める
    void Watch()
    {
        var forward = -fox.transform.forward;
        var right = fox.transform.right * side;
        var centre = Flat(fox.transform.position) + forward * 2.6f;
        var at = centre + forward * 5.6f + right * 3.2f + Vector3.up * Mathf.Lerp(.9f, 1.5f, time / End);
        var focus = Vector3.Lerp(centre + Vector3.up * 1.7f, transform.position + Vector3.up, .45f);
        Player.View.Stage(at, focus, 46);
    }

    public override void Exit(bool interrupted)
    {
        fox.Hold(false);
        combat.Mirror.Still = false;
        if (Player.Motor.Path.HasValue) Player.Motor.Path = null;
        if (interrupted) Player.Motor.Warp(new Vector3(land.x, land.y + .03f, land.z));
        transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        Player.View.Behind();
    }
}
