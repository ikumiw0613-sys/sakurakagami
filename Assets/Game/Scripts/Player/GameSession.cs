using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 始める・止める・再開する、とマウスの固定。Begin / Pause / SetLocked は起動画面(HTML)から SendMessage で呼ばれる。
/// ポーズ中は Time.timeScale を 0 にするので、敵や弾も Time.deltaTime で動かせば一緒に止まる。
/// </summary>
public class GameSession : MonoBehaviour
{
    public bool Playing { get; private set; }
    /// <summary>一度でも始めたか(起動画面の構図から離れたか)</summary>
    public bool Started { get; private set; }
    public bool Paused => Started && !Playing;
    /// <summary>このフレームに始めた・再開したか</summary>
    public bool JustBegan => beganFrame == Time.frameCount;
    public bool PointerLocked { get; private set; }
    public event Action<bool> PausedChanged;

    /// <summary>始めた・再開した直後や、マウスが固定された直後か。ブラウザはこのとき、ボタンの位置からの大きな動きを届けることがあるので、視点に使わない</summary>
    public bool Settling => Time.unscaledTime < settleUntil;

    const float BeginSettle = .30f, LockSettle = .12f;
    float settleUntil = -1;
    int beganFrame = -1;
    bool hidden;

    public void Begin()
    {
        if (Playing) return;
        bool resumed = Paused;
        Playing = Started = true;
        beganFrame = Time.frameCount;
        Settle(BeginSettle);
        Time.timeScale = 1;
        LockPointer(true);
        if (resumed) PausedChanged?.Invoke(false);
    }

    public void Pause()
    {
        if (!Playing) return;
        Playing = false;
        Time.timeScale = 0;
        LockPointer(false);
        PausedChanged?.Invoke(true);
    }

    /// <summary>ブラウザがマウスを固定した・放したときに HTML から届く</summary>
    public void SetLocked(int on)
    {
        if (on != 0 && !PointerLocked) Settle(LockSettle);
        PointerLocked = on != 0;
    }

    void Settle(float seconds) => settleUntil = Mathf.Max(settleUntil, Time.unscaledTime + seconds);

    // 止めたまま再生を終えても、時間とマウスを必ず元へ戻す
    void OnDisable()
    {
        Time.timeScale = 1;
        LockPointer(false);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // ブラウザではマウスの固定も「始める」ボタンも HTML 側が受け持つ。Unity から固定を頼むと、断られたときにエラーの窓が出てしまうため
    void LockPointer(bool on) { }
    public void Tick(bool scripted) { }
#else
    void LockPointer(bool on)
    {
        PointerLocked = on;
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }

    /// <summary>Unity の再生では「始める」ボタンがないので、クリックかキーで始め、Esc で止める</summary>
    public void Tick(bool scripted)
    {
        hidden = scripted;
        if (scripted) return;
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        bool esc = k != null && k.escapeKey.wasPressedThisFrame, click = m != null && m.leftButton.wasPressedThisFrame;
        if (Playing)
        {
            if (esc) Pause();
            else if (click && (!PointerLocked || Cursor.lockState != CursorLockMode.Locked)) LockPointer(true);   // 別の窓へ移って外れたら、クリックで固定し直す
            return;
        }
        bool key = AnyKeyPressed(k), pad = g != null && (g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame);
        if (!esc && (key || click || pad)) Begin();
    }

    // anyKey は別のキーを押したままだと反応しないので、1つずつ見る
    static bool AnyKeyPressed(Keyboard k)
    {
        if (k == null) return false;
        foreach (var key in k.allKeys) if (key != null && key.wasPressedThisFrame) return true;
        return false;
    }

    GUIStyle hint;

    void OnGUI()
    {
        if (hidden || Time.timeSinceLevelLoad < .5f) return;
        float s = Screen.height / 900f;
        hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter };
        hint.fontSize = Mathf.Max(12, Mathf.RoundToInt((Playing ? 16 : 26) * s));
        string t = Playing ? "WASD 移動　Shift 瞬歩・ダッシュ　Space ジャンプ　左クリック 斬る・長押しで居合　右クリック 防御・弾き　ホイール押し ロックオン　Esc 止める" : "この画面をクリックすると" + (Started ? "再開します" : "始まります");
        var r = new Rect(0, 0, Screen.width, Screen.height - 22 * s);
        hint.normal.textColor = new Color(.02f, .03f, .15f, .8f);
        GUI.Label(new Rect(2, 2, r.width, r.height), t, hint);
        hint.normal.textColor = new Color(1, .95f, 1);
        GUI.Label(r, t, hint);
    }
#endif
}
