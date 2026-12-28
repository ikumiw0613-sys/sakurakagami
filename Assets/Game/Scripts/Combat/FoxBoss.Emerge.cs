using UnityEngine;

/// <summary>妖狐の登場。小妖が片づくまで隠れていて、まず水の映り込みにだけ現れ、それから水を割って出てくる</summary>
public partial class FoxBoss
{
    const float RiseAt = 2.3f, RiseTake = 1.0f, EmergeEnd = 4.3f, KeepAway = 9;

    /// <summary>まだ姿を現していないか</summary>
    public bool Hidden { get; private set; }
    public bool Emerging => Now == Act.Emerge;
    /// <summary>登場のうち、水の中にだけ映っている間か</summary>
    public bool Reflected => Emerging && time < RiseAt;
    /// <summary>登場し終えたか</summary>
    public bool Risen => Emerging && time > EmergeEnd;

    public void Hide() => Show(false);

    void Show(bool on)
    {
        Hidden = !on;
        foreach (var b in bodies) b.SetActive(on);
        if (on) Whole();
    }

    public void Emerge()
    {
        Settle();
        Show(true);
        Mirrored(true);
        Go(Act.Emerge);
        CombatSound.Play("gather", .7f);
        // 出てくる場所に立っていたら、離しておく
        var d = ToPlayer();
        if (d.magnitude < KeepAway) player.Motor.Nudge((d.magnitude < .5f ? Forward : d.normalized) * (KeepAway - d.magnitude));
    }

    /// <summary>登場を終えて、待つ姿に戻る</summary>
    public void Rest() => Go(Act.Rest);

    void DoEmerge()
    {
        float up = Mathf.Clamp01((time - RiseAt) / RiseTake), rise = 1 - (1 - up) * (1 - up);
        if (time >= RiseAt)
        {
            if (!glinted)
            {
                glinted = true;
                Mirrored(false);
                CombatSound.Play("splash", 1);
                CombatSound.Play("growl", 1);
                player.View.Shake(.16f);
                for (int i = -1; i < 3; i++) CombatFx.Slam(transform.position + Forward * (1.6f * i), Forward);
                CombatFx.Petals(transform.position + Vector3.up, Vector3.up, 120, 8);
            }
            SetHeight(Mathf.Lerp(Deep, Ground, rise));
            if (up < 1) Stir(.06f, 1.6f);
        }
        if (!landed && up >= 1)
        {
            landed = true;
            CombatSound.Play("land", .8f);
            CombatFx.Petals(LockPoint, Vector3.up, 60, 5);
        }
        float shake = S(RiseAt + RiseTake * .8f, RiseAt + RiseTake + .3f, time) * (1 - S(EmergeEnd - .5f, EmergeEnd, time));
        rig.bodyTilt = new Vector3(up > 0 ? 16 * (1 - rise) : 0, 0, 0);
        rig.neckTilt = new Vector3(14 * shake, Mathf.Sin(time * 26) * 7 * shake, 0);
        rig.tailLift = Mathf.Max(1 - rise, shake) * (up > 0 ? 1 : 0);
        // 低い所から、誰もいない鳥居と水の中の姿を見せ、出てくるのに合わせて見上げる
        var side = transform.right;
        float look = S(RiseAt, RiseAt + RiseTake, time);
        player.View.Stage(transform.position - Vector3.up * transform.position.y + Forward * Mathf.Lerp(12.5f, 10.5f, S(0, EmergeEnd, time)) + side * 1.2f + Vector3.up * Mathf.Lerp(2.0f, 1.3f, look),
            new Vector3(transform.position.x, Mathf.Lerp(-1.1f, 2.2f, look), transform.position.z), Mathf.Lerp(50, 46, look), 4);
    }
}
