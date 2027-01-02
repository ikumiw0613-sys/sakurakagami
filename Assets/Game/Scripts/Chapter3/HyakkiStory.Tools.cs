using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 流れを書くための道具。場面の中身は Pass / White / Letters / Village にある
public partial class HyakkiStory
{
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude;
    static Vector3 G(Vector3 p) => Actor.Snap(p);

    // 入れ子の流れを1本にして動かす。止めたときに、内側だけが動き続けることがない
    static IEnumerator Unfold(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            if (!top.MoveNext()) { stack.Pop(); continue; }
            if (top.Current is IEnumerator inner) stack.Push(inner);
            else yield return top.Current;
        }
    }

    IEnumerator Until(Func<bool> done) { while (!done()) yield return null; }
    IEnumerator Reach(Vector3 at, float r) => Until(() => Far(P, at) < r && Mathf.Abs(P.y - at.y) < 5 && player.Motor.OnGround && !chapter.Rescuing);
    IEnumerator Pause(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

    void Aim(string goal, Vector3? at = null, string tip = null, float seconds = 9) { Goal = goal; Target = at; Tip = tip; TipFor = seconds; }

    /// <summary>仕掛けが使われるまで待つ</summary>
    IEnumerator Use(string hook) { want = hook; while (want == hook) yield return null; }
    void Place(string hook, Vector3 at) => hung[hook].transform.position = at;

    // ---- 置いたままの鏡影。会話は鏡影を消すので、話が始まったあとに置き直す ----
    (Vector3 at, Quaternion to)? keep;
    void Remember() { var m = Mirror.Latest; keep = m && m.Anchored ? (m.transform.position, m.transform.rotation) : ((Vector3, Quaternion)?)null; }
    void Recall() { if (keep.HasValue) Mirror.images[0].Appear(keep.Value.at, keep.Value.to, null, null, Mirror, Mirror.Solid); }
    /// <summary>at のそばに、鏡影が置いてあるか</summary>
    bool Left(Vector3 at, float r = 5) { var m = Mirror.Latest; return m && m.Anchored && Far(m.transform.position, at) < r && Mathf.Abs(m.transform.position.y - at.y) < 5; }

    IEnumerator Talk(string scene)
    {
        while (chapter.Rescuing || story.Talking || !player.Motor.OnGround && !player.Motor.Path.HasValue) yield return null;
        Remember();
        if (!story.Tell(scene)) yield break;
        while (story.Talking) yield return null;
    }

    static bool Pressed()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return k != null && k.enterKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame;
    }

    /// <summary>操作を止めて見せる場面。frame には 0 から始まる秒数が毎フレーム渡り、飛ばしても、終わりの姿で必ず一度は呼ばれる</summary>
    IEnumerator Film(float seconds, Action<float> frame, int face = -1)
    {
        Filming = hud.Hidden = true;
        PressSkip = false;
        player.CancelAction();
        player.View.Cut();
        float t = 0;
        while (t < seconds)
        {
            player.Controls.Mute(face);
            player.Combat.Protect(.6f);
            frame(t);
            yield return null;
            if (!player.Session.Playing && !player.Controls.scripted) continue;
            t += Time.deltaTime;
            if (t > .3f && (PressSkip || Pressed())) break;
        }
        PressSkip = false;
        frame(seconds);
        player.Controls.Mute(face);
        Filming = hud.Hidden = false;
        player.View.Behind();
    }

    void Shoot(Vector3 at, Vector3 look, float fov = 40) { if ((look - at).magnitude > 4) look = at + (look - at).normalized * 1.3f; player.View.Stage(at, look, fov, 99); }

    /// <summary>who を前から撮る向き。正面に人がいて隠れるなら、間の空いた斜めへ回る。立ち位置は遊ぶ人しだいなので、撮り始めに選ぶ</summary>
    Vector3 Front(Actor who, float away)
    {
        var o = who.transform.position;
        foreach (float turn in new[] { 0f, 30, -30, 50, -50, 70, -70 })
        {
            var d = Quaternion.Euler(0, turn, 0) * who.Forward;
            bool Hides(Vector3 p) { var q = Flat(p - o); return (q - d * Mathf.Clamp(Vector3.Dot(q, d), 0, away)).magnitude < 1; }
            bool hidden = Hides(P);
            foreach (var a in Everyone()) hidden |= a != who && a.Shown && Hides(a.transform.position);
            if (!hidden) return d;
        }
        return who.Forward;
    }

    /// <summary>秒数 t が at を過ぎた最初の1回だけ true</summary>
    bool Once(ref int step, int mine, bool now) { if (step >= mine || !now) return false; step = mine; return true; }

    /// <summary>暗くして、そのあいだに場面を替え、明ける</summary>
    IEnumerator Dark(Action change, float slow = .7f)
    {
        Filming = true;
        for (float t = 0; t < 1; t += Time.deltaTime / slow) { player.Controls.Mute(-1); player.Combat.Protect(.6f); hud.Fade = t; yield return null; }
        hud.Fade = 1;
        change();
        for (int i = 0; i < 3; i++) { player.Controls.Mute(-1); yield return null; }
        for (float t = 1; t > 0; t -= Time.deltaTime / slow) { player.Controls.Mute(-1); hud.Fade = t; yield return null; }
        hud.Fade = 0;
        Filming = false;
    }

    IEnumerator Dawn()
    {
        yield return Pause(.6f);
        for (float t = 1; t > 0; t -= Time.deltaTime / 1.6f) { hud.Fade = t; yield return null; }
        hud.Fade = 0;
    }

    void Put(Vector3 at, Vector3 toward)
    {
        var d = Flat(toward - at);
        chapter.Move(G(at), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        if (atori.Now == Atori.Mode.Follow) atori.Follow(true);
    }

    void Face(Vector3 to) { var d = Flat(to - P); if (d.sqrMagnitude > .01f) player.transform.rotation = Quaternion.LookRotation(d); }

    /// <summary>つぐみから見て、前へ ahead、右へ aside の地面</summary>
    Vector3 By(float ahead, float aside) => G(P + player.transform.forward * ahead + player.transform.right * aside);

    /// <summary>つぐみの近くに a を立たせる。離れていて見えない所からなら、そこへ移してから歩かせる</summary>
    void Come(Actor a, Vector3 to, Vector3 toward, float speed = 3.4f)
    {
        if (!a.Shown || Far(a.transform.position, to) > 14) { var from = Flat(to - P).normalized; a.Place(G(to + from * 2), toward); }
        a.Walk(to, toward, speed);
    }

    /// <summary>物を、つぐみの腕の中へ</summary>
    void Carry(Transform t, float up = .95f) => t.SetPositionAndRotation(P + player.transform.forward * .34f + Vector3.up * up, player.transform.rotation);
}
