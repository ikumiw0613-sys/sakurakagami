using UnityEngine;

/// <summary>
/// 立つ・歩く・跳ぶ以外の「行動」1つ分(手を振る、斬る、受ける、避ける、のけぞる)。
/// 継承した部品をつぐみに付けると PlayerController が拾う。上に付いているものほど優先される。
/// 注意: Begin / Pause / SetLocked / SetSensitivity という名前の関数を作らないこと。起動画面(HTML)の SendMessage が、つぐみの全部品の同名の関数を呼んでしまう。
/// </summary>
public abstract class PlayerAction : MonoBehaviour
{
    protected PlayerController Player { get; private set; }
    /// <summary>行動中の表情(PlayerFace.Presets の番号。-1 は変えない)</summary>
    public virtual int Face => -1;

    protected virtual void Awake() => Player = GetComponent<PlayerController>();

    /// <summary>この入力と状態で始められるか</summary>
    public abstract bool CanStart(in PlayerCommands command);
    /// <summary>始まった瞬間。アニメの再生はここで行う</summary>
    public abstract void Enter();
    /// <summary>毎フレーム。続けるなら true、終わったら false を返す(終わると歩きの状態へ戻る)</summary>
    public abstract bool Tick(float dt);
    /// <summary>終わった瞬間。interrupted はジャンプや別の行動で中断されたとき true</summary>
    public virtual void Exit(bool interrupted) { }
    /// <summary>行動中に効かせない入力を消す。例: 斬っている間は command.move を弱め、command.jump を消す</summary>
    public virtual void Filter(ref PlayerCommands command) { }
    /// <summary>終わる前に next へ移ってよいか。連撃や回避での中断に使う</summary>
    public virtual bool CanBeReplacedBy(PlayerAction next) => false;
    /// <summary>now の側が許していなくても割り込めるか(鏡転や奥義)</summary>
    public virtual bool Overrides(PlayerAction now) => false;
}
