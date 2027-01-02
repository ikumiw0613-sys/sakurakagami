using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>1フレーム分の操作。機器の違いはここで消え、以降の部品はこれだけを見る</summary>
public struct PlayerCommands
{
    public Vector2 move, look;
    public float zoom;
    public bool dash, slow, jump, wave;
    /// <summary>剣戟: 押した瞬間のもの(attack, guard, step, lockOn, sheathe)と、押し続けているか</summary>
    public bool attack, attackHeld, guard, guardHeld, step, lockOn, sheathe;
    /// <summary>鏡影(G)、鏡転(F)、断妖(E)、奥義(Q)</summary>
    public bool anchor, flip, finish, ultimate;
    /// <summary>E を押し続けているか(鏡を鎮める)</summary>
    public bool finishHeld;
    /// <summary>選ばれている表情(-1 はなし)</summary>
    public int face;
}

/// <summary>キーボード・マウス・ゲームパッドを PlayerCommands に直す。テストからは scripted と script で動かす</summary>
public class PlayerControls : MonoBehaviour
{
    public float sensitivity = .12f;
    [HideInInspector] public bool scripted;
    [HideInInspector] public PlayerCommands script = new PlayerCommands { face = -1 };
    /// <summary>戦わない場面。攻撃や技の入力を受け付けず、代わりに「調べる」として Touched に入れる(E は、戦いのある場面でも「調べる」になる)</summary>
    public bool Peaceful { get; set; }
    /// <summary>このフレームに「調べる」が押されたか(Peaceful のときだけ)</summary>
    public bool Touched { get; private set; }
    /// <summary>「調べる」を押し続けているか</summary>
    public bool Holding { get; private set; }
    /// <summary>その場から動けないようにする(鏡を鎮めているあいだ)</summary>
    public bool Rooted { get; set; }
    /// <summary>このフレームの移動の入力。Rooted のあいだも残る(橇の舵)</summary>
    public Vector2 Steer { get; private set; }
    int face = -1, muted = -9, mutedFace = -1, pad = -1;
    float rest;   // スティックがまん中にとどまった秒数
    const float Drift = .18f;   // これより小さい傾きは、軸のずれとみなす

    /// <summary>起動画面(HTML)の「視点の速さ」から呼ばれる</summary>
    public void SetSensitivity(float v) => sensitivity = v;

    /// <summary>会話などで、操作を受け付けていないか</summary>
    public bool Muted => Time.frameCount - muted <= 1;

    /// <summary>会話のあいだ、毎フレーム呼ぶ。操作を受け付けず、表情だけを変える。呼ばなくなった次のフレームから戻るので、会話を送ったクリックで斬らない</summary>
    public void Mute(int look)
    {
        muted = Time.frameCount;
        mutedFace = look;
    }

    /// <summary>操作を受け付けないあいだ、世界の向き way へ歩かせる。Mute と同じフレームに、続けて呼ぶ</summary>
    public void March(Vector3 way) { marched = Time.frameCount; march = way; }
    int marched = -9;
    Vector3 march;

    public PlayerCommands Read(GameSession session, float dt)
    {
        var c = Raw(session, dt);
        Touched = c.finish || Peaceful && c.attack;
        Holding = c.finishHeld;
        Steer = c.move;
        if (Rooted) { c.move = Vector2.zero; c.jump = c.wave = c.step = c.attack = c.attackHeld = c.guard = c.guardHeld = c.sheathe = c.anchor = c.flip = c.ultimate = false; }
        if (Peaceful) c.attack = c.attackHeld = c.guard = c.guardHeld = c.step = c.lockOn = c.sheathe = c.flip = c.finish = c.ultimate = false;
        return c;
    }

    PlayerCommands Raw(GameSession session, float dt)
    {
        if (Muted)
        {
            script.jump = script.wave = script.attack = script.guard = script.step = script.lockOn = script.sheathe = script.anchor = script.flip = script.finish = script.ultimate = false;
            var still = new PlayerCommands { face = mutedFace };
            if (Time.frameCount - marched > 1) return still;
            var w = Quaternion.Euler(0, -GetComponent<PlayerCamera>().Heading, 0) * march;
            still.move = new Vector2(w.x, w.z);
            still.slow = true;
            return still;
        }
        if (scripted)
        {
            var s = script;
            script.jump = script.wave = script.attack = script.guard = script.step = script.lockOn = script.sheathe = script.anchor = script.flip = script.finish = script.ultimate = false;
            return s;
        }
        var c = new PlayerCommands();
        if (session.Playing)
        {
            ReadKeys(ref c, Keyboard.current);
            ReadMouse(ref c, Mouse.current);
            if (session.Settling) c.look = Vector2.zero;
            ReadPad(ref c, Gamepad.current, dt);
            if (session.JustBegan) c.jump = c.wave = c.attack = c.guard = c.step = c.lockOn = c.sheathe = c.anchor = c.flip = c.finish = c.ultimate = false;   // 始める・再開するために押したキーで跳んだり斬ったりしない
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
        c.step = k.shiftKey.wasPressedThisFrame;
        c.attack = k.jKey.wasPressedThisFrame;      // J と K は、マウスのボタンが使いにくい環境のための代わり
        c.attackHeld = k.jKey.isPressed;
        c.guard = k.kKey.wasPressedThisFrame;
        c.guardHeld = k.kKey.isPressed;
        c.lockOn = k.tabKey.wasPressedThisFrame;
        c.sheathe = k.xKey.wasPressedThisFrame;
        c.anchor = k.gKey.wasPressedThisFrame;
        c.flip = k.fKey.wasPressedThisFrame;
        c.finish = k.eKey.wasPressedThisFrame;
        c.finishHeld = k.eKey.isPressed;
        c.ultimate = k.qKey.wasPressedThisFrame;
        if (k.digit0Key.wasPressedThisFrame) face = -1;
        for (int i = 0; i < PlayerFace.Presets.Length; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) face = i;
    }

    void ReadMouse(ref PlayerCommands c, Mouse m)
    {
        if (m == null) return;
        c.look = Vector2.ClampMagnitude(m.delta.ReadValue(), 400) * sensitivity;   // 固定できない環境でも、動かした分だけ見回す。ブラウザが止まった後にまとめて届く動きで、視点が飛ばないようにする
        c.attack |= m.leftButton.wasPressedThisFrame;
        c.attackHeld |= m.leftButton.isPressed;
        c.guard |= m.rightButton.wasPressedThisFrame;
        c.guardHeld |= m.rightButton.isPressed;
        c.lockOn |= m.middleButton.wasPressedThisFrame;
        c.zoom = Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
    }

    void ReadPad(ref PlayerCommands c, Gamepad g, float dt)
    {
        if (g == null) return;
        // 軸がずれた機器や、つないだ時から倒れたままの機器で、視点が回り続けないようにする。両方のスティックがまん中に 0.2 秒とどまるまでは使わない(つないだ直後の1コマは、倒れていても 0 と届く)
        Vector2 s = g.leftStick.ReadValue(), r = g.rightStick.ReadValue();
        if (pad != g.deviceId) { pad = g.deviceId; rest = 0; }
        if (rest < .2f) rest = s.magnitude < Drift && r.magnitude < Drift ? rest + Mathf.Min(dt, .04f) : 0;
        if (rest < .2f) s = r = Vector2.zero;
        if (s.sqrMagnitude > .03f) c.move = s;
        c.dash |= g.rightTrigger.isPressed;
        c.step |= g.rightTrigger.wasPressedThisFrame;
        c.attack |= g.buttonWest.wasPressedThisFrame;
        c.attackHeld |= g.buttonWest.isPressed;
        c.guard |= g.leftShoulder.wasPressedThisFrame;
        c.guardHeld |= g.leftShoulder.isPressed;
        c.lockOn |= g.rightStickButton.wasPressedThisFrame;
        c.sheathe |= g.dpad.down.wasPressedThisFrame;
        c.anchor |= g.dpad.up.wasPressedThisFrame;
        c.flip |= g.buttonEast.wasPressedThisFrame;
        c.finish |= g.buttonNorth.wasPressedThisFrame;
        c.finishHeld |= g.buttonNorth.isPressed;
        c.ultimate |= g.leftTrigger.wasPressedThisFrame;
        c.jump |= g.buttonSouth.wasPressedThisFrame;
        if (r.magnitude > Drift) c.look += r.normalized * ((r.magnitude - Drift) / (1 - Drift) * 150 * dt);
    }
}
