using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>第一章と戦いの進行: 桜に住む妖怪たちと出会い、小妖の群れ、すべて倒すと妖狐が目を覚ます。近づくと始まり、倒れたらやり直し、勝てば封が解けて桜がひらく</summary>
public class Duel : MonoBehaviour
{
    public enum Phase { Quiet, Fight, Won, Lost, Retry, Skirmish }

    public PlayerController player;
    public FoxBoss fox;
    public KoyoPack pack;
    [Tooltip("境内の外れにいる、一体だけの小妖")] public KoyoPack stray;
    public Story story;
    public Prologue prologue;
    public CombatHud hud;
    [Header("第一章: 桜の封と、桜に住む妖怪たち、討伐のあとの見せ場")] public Seal seal;
    public Folk folk;
    public FullBloom bloom;
    public Chapter chapter;
    [Header("妖狐に気づかれる距離と、離れて終わる距離 (m)")] public float wake = 12.5f;
    public float leave = 27;
    [Header("やり直しで立つ場所")] public Vector3 retryAt = new Vector3(0, .1f, -7);
    public Vector3 packRetryAt = new Vector3(-3.4f, .1f, -1.8f);

    [Header("戦いのあいだ消しておく、広場の狐火と光の筋")] public SakuraWorld world;
    public Renderer path;

    const float WakeAfter = 2.4f, LeaveTime = 5, RetryHint = 1.6f, FadeTime = .45f, Grace = 1;   // Grace: やり直しで、画面が明けてから攻撃を受けない秒数

    public Phase Now { get; private set; }
    public event Action<Phase> PhaseChanged;
    float time, away, lit = 1;
    bool begun, bloomed;       // 一度でも動き出したか / 勝ったあとの開花を始めたか
    bool early, stirring;      // いまの(負けた)戦いが小妖か / 小妖が片づいて、妖狐が目を覚ますところか
    KoyoPack troop;            // いま戦っている(最後に負けた)小妖の組
    float[] power;
    MaterialPropertyBlock pathLook;
    Color pathColor, pathCore;

    void Awake()
    {
        CombatTime.Clear();
        troop = pack;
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
        pack.Cleared += () => { if (Now != Phase.Skirmish) return; Go(Phase.Quiet); stirring = true; };
        stray.Cleared += () => { if (Now != Phase.Skirmish) return; Go(Phase.Quiet); chapter.Slain(); };
    }

    void OnDestroy() => FoxFire.ClearAll();

    void Go(Phase p)
    {
        Now = p;
        time = away = 0;
        hud.PromptAt = null;
        hud.Hint = null;
        if (p == Phase.Skirmish || p == Phase.Fight) player.Combat.PrepareFight();
        PhaseChanged?.Invoke(p);
    }

    void Win()
    {
        if (Now == Phase.Won || Now == Phase.Lost || player.Combat.Health.Dead) return;   // 先についた決着が勝敗になる
        Go(Phase.Won);
        bloomed = false;
        player.Combat.Health.Heal(999);
    }

    void Lose()
    {
        if (Now == Phase.Lost || Now == Phase.Retry || Now == Phase.Won) return;
        Go(Phase.Lost);
        player.Combat.Mirror.Clear(false);   // 鏡影は主とともに散る
    }

    /// <summary>境内の外れの小妖との、初めての戦いを始める</summary>
    public void Spar()
    {
        troop = stray;
        early = true;
        Go(Phase.Skirmish);
    }

    // 狐火の道が灯っているのは、戦いのない静かなあいだだけ。第一章では、妖狐に会いに行くときまで灯らない
    float Road => Now == Phase.Quiet && !stirring && !chapter.Before ? 1 : 0;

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
        if (story.Talking)
        {
            if (!(prologue && prologue.Running)) Light(Road);
            return;   // 会話のあいだ、戦いの時計は進まない
        }
        story.Tips(Now == Phase.Skirmish && troop == pack || Now == Phase.Fight);
        float before = time;
        time += Time.deltaTime;
        bool playing = player.Session.Playing || player.Controls.scripted;
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool enter = playing && !story.JustEnded && !player.Session.JustBegan && (k != null && k.enterKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame);
        var d = player.transform.position - fox.transform.position;
        d.y = 0;
        switch (Now)
        {
            case Phase.Quiet:
                if (!playing) break;
                if (!begun)
                {
                    begun = true;
                    seal.Close();
                    if (!pack.Done) fox.Hide();   // 起動画面の絵にはいるが、小妖をすべて倒すまで姿を現さない
                }
                if (prologue && prologue.Begin()) { prologue.Tick(); return; }   // 序章のあいだ、戦いは始まらない
                if (chapter.Lead()) break;   // 妖狐に会いに行くまでは、第一章の進行が受け持つ。見張りも妖狐も現れない
                if (!stirring) folk.Tick();
                if (story.Talking) return;
                if (!pack.Done)
                {
                    // 小妖が残っている間は、妖狐に近づいても先に小妖が出てくる
                    if (player.transform.position.y > 1.5f || pack.Near(player.transform.position) > pack.wake && d.magnitude > wake) break;
                    Go(Phase.Skirmish);
                    early = true;
                    troop = pack;
                    pack.Rouse();
                    break;
                }
                if (fox.Hidden && time >= WakeAfter) { fox.Emerge(); hud.Hidden = true; }
                if (fox.Emerging)
                {
                    player.Controls.Mute(-1);
                    hud.Hidden = !fox.Risen;
                    if (!fox.Risen) break;
                    fox.Rest();
                }
                if (stirring ? time < WakeAfter : d.magnitude > wake || player.transform.position.y > 1.5f) break;
                if (story.Tell("fox")) return;   // 話し終えると、もう一度ここへ来る
                Go(Phase.Fight);
                if (stirring) player.Combat.Health.Restore();   // 妖狐とは、万全の体で向き合う
                early = stirring = false;
                fox.Rouse();
                break;
            case Phase.Skirmish:
                if (before < 1.3f && time >= 1.3f)
                {
                    if (troop == pack && story.Pending("note_guard")) story.Note("note_guard");
                    player.Combat.LockOn();
                }
                if (troop == stray) { chapter.Train(); break; }   // 一体だけの小妖は、どこまでも追ってくる
                var gone = player.transform.position - pack.arena;
                gone.y = 0;
                away = gone.magnitude > leave ? away + Time.deltaTime : 0;
                if (away > LeaveTime) { Go(Phase.Quiet); pack.Settle(); player.Combat.Health.Restore(); player.Combat.Mirror.LeaveCombat(); }
                break;
            case Phase.Fight:
                if (chapter.Disarm(time)) return;
                if (fox.Unveiled && story.Tell("unmask", () => story.Note("note_sink"))) return;
                if (before < 1.5f && time >= 1.5f) player.Combat.LockOn();   // 跳んだところを自然に目で追う
                var off = player.transform.position - fox.arena;
                off.y = 0;
                away = off.magnitude > leave ? away + Time.deltaTime : 0;
                if (away > LeaveTime) { Go(Phase.Quiet); fox.Settle(); player.Combat.Health.Restore(); player.Combat.Mirror.LeaveCombat(); }
                break;
            case Phase.Won:
                if (before < 1.3f && time >= 1.3f) { CombatHud.Say(CombatHud.Word.Win); CombatSound.Play("win", .9f); }
                if (time > 4.4f && story.Tell("fall")) return;
                if (time > 4.4f && !bloomed) { bloomed = true; bloom.Begin(story.Pending("thanks")); }
                if (bloom.Running) { hud.Hidden = true; if (enter) bloom.Skip(); break; }
                if (bloom.Finished && story.Tell("thanks", () => { time = 5; })) return;
                if (story.Pending("thanks")) break;
                if (chapter.After()) { time = 5; break; }   // 鏡を鎮めて旅立つまで、もう一戦はできない
                folk.Tick();
                if (story.Talking) return;
                if (time > 9) hud.Hint = hud.rematch;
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
                player.Combat.Protect(Grace);
                if (hud.Fade <= 0) Go(early ? Phase.Skirmish : Phase.Fight);
                break;
        }
        Light(Road);
        if (chapter.Fading) return;
        if (Now == Phase.Quiet || Now == Phase.Fight || Now == Phase.Skirmish || Now == Phase.Won) hud.Fade = 0;
    }

    void Restart()
    {
        if (early)
        {
            troop.Settle();
            Stand(troop == stray ? chapter.bladeAt : packRetryAt, troop == stray ? stray.members[0].Home : pack.arena);
            troop.Rouse(2.6f);
            return;
        }
        if (!seal.Closed || seal.Opening) { seal.Close(); folk.Sleep(); }   // もう一戦: 桜を閉じ直して、妖狐の前から
        bloom.Reset();
        var foeAt = retryAt + new Vector3(1.5f, 0, 11);
        Stand(retryAt, foeAt);
        fox.Ready(foeAt);
        player.Combat.LockOn();
    }

    void Stand(Vector3 at, Vector3 toward)
    {
        player.Motor.Warp(at);
        player.transform.rotation = Quaternion.LookRotation(new Vector3(toward.x - at.x, 0, toward.z - at.z));
        player.View.yaw = player.transform.eulerAngles.y;
        player.View.pitch = 9;
        CombatHud.Quiet();
        player.Combat.Revive();
    }
}
