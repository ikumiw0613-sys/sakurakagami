using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>1フレーム分の操作。機器の違いはここで消え、以降の部品はこれだけを見る</summary>
public struct PlayerCommands
{
    public Vector2 move, look;
    public float zoom;
    public bool dash, slow, jump, wave;
    /// <summary>選ばれている表情(-1 はなし)</summary>
    public int face;
}

/// <summary>キーボード・マウス・ゲームパッドを PlayerCommands に直す。テストからは scripted と script で動かす</summary>
public class PlayerControls : MonoBehaviour
{
    public float sensitivity = .12f;
    [HideInInspector] public bool scripted;
    [HideInInspector] public PlayerCommands script = new PlayerCommands { face = -1 };
    int face = -1;

    /// <summary>起動画面(HTML)の「視点の速さ」から呼ばれる</summary>
    public void SetSensitivity(float v) => sensitivity = v;

    public PlayerCommands Read(GameSession session, float dt)
    {
        if (scripted)
        {
            var s = script;
            script.jump = script.wave = false;
            return s;
        }
        var c = new PlayerCommands();
        if (session.Playing)
        {
            ReadKeys(ref c, Keyboard.current);
            ReadMouse(ref c, Mouse.current, session.PointerLocked);
            ReadPad(ref c, Gamepad.current, dt);
            if (session.JustBegan) c.jump = c.wave = false;   // 始める・再開するために押したキーで跳ばない
        }
        c.face = face;
        return c;
    }

    void ReadKeys(ref PlayerCommands c, Keyboard k)
    {
        if (k == null) return;
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        c.move = new Vector2(x, y);
        if (c.move.sqrMagnitude > 1) c.move.Normalize();
        c.dash = k.shiftKey.isPressed;
        c.slow = k.cKey.isPressed;
        c.jump = k.spaceKey.wasPressedThisFrame;
        c.wave = k.rKey.wasPressedThisFrame;
        if (k.digit0Key.wasPressedThisFrame) face = -1;
        for (int i = 0; i < PlayerFace.Presets.Length; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) face = i;
    }

    void ReadMouse(ref PlayerCommands c, Mouse m, bool locked)
    {
        if (m == null) return;
        if (locked || m.leftButton.isPressed) c.look = m.delta.ReadValue() * sensitivity;   // 固定できない環境ではドラッグで見回す
        c.zoom = Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
    }

    static void ReadPad(ref PlayerCommands c, Gamepad g, float dt)
    {
        if (g == null) return;
        var s = g.leftStick.ReadValue();
        if (s.sqrMagnitude > .03f) c.move = s;
        c.dash |= g.rightTrigger.isPressed;
        c.jump |= g.buttonSouth.wasPressedThisFrame;
        c.look += g.rightStick.ReadValue() * 150 * dt;
    }
}
