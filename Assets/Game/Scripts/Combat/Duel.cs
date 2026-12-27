using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>戦いの進行: 近づくと始まり、倒れたらやり直し、勝てば妖狐が鎮まる</summary>
public class Duel : MonoBehaviour
{
    public enum Phase { Quiet, Fight, Won, Lost, Retry }

    public PlayerController player;
    public FoxBoss fox;
    public CombatHud hud;
    [Header("妖狐に気づかれる距離と、離れて終わる距離 (m)")] public float wake = 12.5f;
    public float leave = 27;
    [Header("やり直しで立つ場所")] public Vector3 retryAt = new Vector3(0, .1f, -7);

    [Header("戦いのあいだ消しておく、広場の狐火と光の筋")] public SakuraWorld world;
    public Renderer path;

    const float LeaveTime = 5, RetryHint = 1.6f, FadeTime = .45f;

    public Phase Now { get; private set; }
    float time, away, lit = 1;
    float[] power;
    MaterialPropertyBlock pathLook;
    Color pathColor, pathCore;

    void Awake()
    {
        CombatTime.Clear();
        power = (float[])world.firePower.Clone();
        pathLook = new MaterialPropertyBlock();
        pathColor = path.sharedMaterial.GetColor("_Color");
        pathCore = path.sharedMaterial.GetColor("_Core");
    }

    // 狐火の道は妖狐が置いたもの。戦いになると消え、静かになるとまた灯る
    void Light(float to)
    {
        if (lit == to) return;
        lit = Mathf.MoveTowards(lit, to, Time.deltaTime * .8f);
        for (int i = 0; i < world.fires.Length; i++)
        {
            world.fires[i].localScale = Vector3.one * lit;
            world.firePower[i] = power[i] * lit;
        }
        pathLook.SetColor("_Color", pathColor * lit);
        pathLook.SetColor("_Core", pathCore * lit);
        path.SetPropertyBlock(lit < 1 ? pathLook : null);
    }

    void Start()
    {
        player.Combat.Foe = fox;
        player.Combat.Health.Died += _ => Lose();
        fox.Defeated += Win;
    }

    void OnDestroy() => FoxFire.ClearAll();

    void Go(Phase p)
    {
        Now = p;
        time = away = 0;
        hud.Hint = null;
    }

    void Win()
    {
        if (Now == Phase.Won || Now == Phase.Lost || player.Combat.Health.Dead) return;   // 先についた決着が勝敗になる
        Go(Phase.Won);
        player.Combat.Health.Heal(999);
    }

    void Lose()
    {
        if (Now == Phase.Lost || Now == Phase.Retry || Now == Phase.Won) return;
        Go(Phase.Lost);
        player.Combat.Mirror.Clear(false);   // 鏡影は主とともに散る
    }

    /// <summary>倒れたところからやり直す</summary>
    public void Again()
    {
        if (Now == Phase.Lost) Go(Phase.Retry);
    }

    /// <summary>勝ったあと、もう一度戦う</summary>
    public void Rematch()
    {
        if (Now == Phase.Won) Go(Phase.Retry);
    }

    void Update()
    {
        float before = time;
        time += Time.deltaTime;
        bool playing = player.Session.Playing || player.Controls.scripted;
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool enter = playing && !player.Session.JustBegan && (k != null && k.enterKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame);
        var d = player.transform.position - fox.transform.position;
        d.y = 0;
        switch (Now)
        {
            case Phase.Quiet:
                if (!playing || d.magnitude > wake || player.transform.position.y > 1.5f) break;
                Go(Phase.Fight);
                fox.Rouse();
                break;
            case Phase.Fight:
                if (before < 1.5f && time >= 1.5f) player.Combat.LockOn();   // 跳んだところを自然に目で追う
                var off = player.transform.position - fox.arena;
                off.y = 0;
                away = off.magnitude > leave ? away + Time.deltaTime : 0;
                if (away > LeaveTime) { Go(Phase.Quiet); fox.Settle(); player.Combat.Health.Restore(); player.Combat.Mirror.Clear(false); }
                break;
            case Phase.Won:
                if (before < 1.3f && time >= 1.3f) { CombatHud.Say(CombatHud.Word.Win); CombatSound.Play("win", .9f); }
                if (time > 6) hud.Hint = hud.rematch;
                if (enter && time > 3) Rematch();
                break;
            case Phase.Lost:
                if (before < .7f && time >= .7f) CombatHud.Say(CombatHud.Word.Lose);
                hud.Fade = Mathf.MoveTowards(hud.Fade, .5f, Time.deltaTime * .5f);
                if (time < RetryHint) break;
                hud.Hint = hud.retry;
                if (enter || player.Combat.AttackWaiting) Again();
                break;
            case Phase.Retry:
                if (time < FadeTime) { hud.Fade = Mathf.MoveTowards(hud.Fade, 1, Time.deltaTime / FadeTime * 1.2f); break; }
                if (before < FadeTime) Restart();
                hud.Fade = Mathf.MoveTowards(hud.Fade, 0, Time.deltaTime * 1.6f);
                if (hud.Fade <= 0) Go(Phase.Fight);
                break;
        }
        Light(Now == Phase.Quiet ? 1 : 0);
        if (Now == Phase.Quiet || Now == Phase.Fight || Now == Phase.Won) hud.Fade = 0;
    }

    void Restart()
    {
        var foeAt = retryAt + new Vector3(1.5f, 0, 11);
        player.Motor.Warp(retryAt);
        player.transform.rotation = Quaternion.LookRotation(new Vector3(foeAt.x - retryAt.x, 0, foeAt.z - retryAt.z));
        player.View.yaw = player.transform.eulerAngles.y;
        player.View.pitch = 9;
        CombatHud.Quiet();
        player.Combat.Revive();
        fox.Ready(foeAt);
        player.Combat.LockOn();
    }
}
