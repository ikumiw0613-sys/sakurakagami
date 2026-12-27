using UnityEngine;

/// <summary>
/// 主人公つぐみのまとめ役。1フレームの順番だけを決め、中身は各部品に任せる。
/// 入力 PlayerControls / 移動 PlayerMotor / アニメ PlayerAnimation / カメラ PlayerCamera / 表情 PlayerFace / 髪と輪郭 PlayerVisuals / 水しぶきと灯り PlayerEffects / 開始と停止 GameSession。
/// 手を振る・攻撃などの「行動」は PlayerAction を継承した部品を足すだけで増やせる(このファイルは直さなくてよい)。
/// </summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(GameSession), typeof(PlayerControls), typeof(PlayerMotor))]
[RequireComponent(typeof(PlayerAnimation), typeof(PlayerCamera), typeof(PlayerFace))]
[RequireComponent(typeof(PlayerVisuals), typeof(PlayerEffects), typeof(WaveAction))]
public class PlayerController : MonoBehaviour
{
    public GameSession Session { get; private set; }
    public PlayerControls Controls { get; private set; }
    public PlayerMotor Motor { get; private set; }
    public PlayerAnimation Anim { get; private set; }
    public PlayerCamera View { get; private set; }
    public PlayerFace Face { get; private set; }
    public PlayerVisuals Visuals { get; private set; }
    public PlayerEffects Effects { get; private set; }
    /// <summary>剣戟のまとめ役(付いていなければ null)</summary>
    public PlayerCombat Combat { get; private set; }

    /// <summary>いま行っている行動(なければ null)</summary>
    public PlayerAction Action { get; private set; }
    public string State => Anim.State;
    public float Speed => Motor.Speed;

    PlayerAction[] actions;
    PlayerCommands command;

    void Awake()
    {
        Session = GetComponent<GameSession>();
        Controls = GetComponent<PlayerControls>();
        Motor = GetComponent<PlayerMotor>();
        Anim = GetComponent<PlayerAnimation>();
        View = GetComponent<PlayerCamera>();
        Face = GetComponent<PlayerFace>();
        Visuals = GetComponent<PlayerVisuals>();
        Effects = GetComponent<PlayerEffects>();
        Combat = GetComponent<PlayerCombat>();
        RefreshActions();
        Motor.TookOff += Effects.TakeOff;
        Motor.Landed += Effects.Land;
        Session.PausedChanged += Visuals.SetPaused;
    }

    /// <summary>行動の部品を集め直す。武器を替えて部品を付け外ししたあとに呼ぶ</summary>
    public void RefreshActions() => actions = GetComponents<PlayerAction>();

    void Update()
    {
        Session.Tick(Controls.scripted);
        if (Session.Paused) return;

        float dt = Mathf.Min(Time.deltaTime, .05f) * CombatTime.Player;
        command = Controls.Read(Session, dt);
        if (Combat) Combat.Tick(dt, ref command);
        if (Action) Action.Filter(ref command);

        Motor.Drive(dt, command, View.Heading);
        Anim.Tick(dt);
        Motor.Fall(dt);
        TickJump(dt);
        TickAction(dt);
        if (Anim.State == PlayerAnimation.Land && (Anim.StateTime > .54f || (Motor.Speed > .35f && Anim.StateTime > .10f))) Anim.Play(PlayerAnimation.Locomotion, .2f);
        Motor.Move(dt);

        Anim.SetSpeed(Motor.Speed);
        Face.Tick(dt, command.face >= 0 ? command.face : Action ? Action.Face : -1, command.face < 0);
        Visuals.Tick();
    }

    void LateUpdate()
    {
        if (Session.Paused) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        Effects.Tick(dt, Motor);
        View.Look(command.look, command.zoom);
        View.Rig(dt, Motor.Speed, Motor.dashSpeed, Session.Started || Controls.scripted);
    }

    void TickJump(float dt)
    {
        if (Motor.TryStartJump(Anim.State != PlayerAnimation.Jump))
        {
            CancelAction();
            Anim.Play(PlayerAnimation.Jump, .07f);
        }
        if (!Motor.TickTakeOff(dt) && Anim.State == PlayerAnimation.Jump && Motor.OnGround && Anim.StateTime > .25f)
            Anim.Play(Motor.Speed < 1.6f ? PlayerAnimation.Land : PlayerAnimation.Locomotion, .10f);
    }

    void TickAction(float dt)
    {
        foreach (var next in actions)
        {
            if (!next || !next.isActiveAndEnabled || next == Action || !next.CanStart(command)) continue;
            if (!Allows(next)) continue;
            Do(next);
            break;
        }
        if (Action && !Action.Tick(dt))
        {
            var done = Action;
            Action = null;
            done.Exit(false);
            Anim.Play(PlayerAnimation.Locomotion, .2f);
        }
    }

    /// <summary>いまの行動の途中から next へ移れるか</summary>
    public bool Allows(PlayerAction next) => !Action || Action != next && (Action.CanBeReplacedBy(next) || next.Overrides(Action));

    /// <summary>行動を始める。被弾のけぞりのように、入力によらず外から始めるときにも使う</summary>
    public void Do(PlayerAction next)
    {
        CancelAction();
        Action = next;
        next.Enter();
    }

    /// <summary>いまの行動を途中でやめる。続きのアニメは呼んだ側が決める</summary>
    public void CancelAction()
    {
        if (!Action) return;
        var old = Action;
        Action = null;
        old.Exit(true);
    }
}
