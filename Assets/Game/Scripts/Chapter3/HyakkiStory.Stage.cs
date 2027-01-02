using System.Collections.Generic;
using UnityEngine;

// 会話の構図。台本(story3.txt)の3列目に書いた名前から、カメラの位置を作る。人物の寸法は Actor に聞くだけで、モデルの骨は使わない
public partial class HyakkiStory
{
    // make_story.py の、第三章の話す人の並び
    Actor Speaker(int who) => who switch { 1 => mio, 2 => white, 3 => rokuro, 5 => chidori, 6 => karasu, 7 => momiji, 8 => sangoku, 9 => kotaro, 10 => bandits[0], 13 => tengu, 14 => momiji, >= 15 => Later(who), _ => null };
    Actor Who(string n) => n switch { "澪" => mio, "白衣" => white, "六郎" => rokuro, "千鳥" => chidori, "烏丸" => karasu, "紅葉" => momiji, "山獄" => sangoku, "小太郎" => kotaro, _ => Role3(n) };

    (Vector3 eye, Vector3 front, float size) Of(string n)
    {
        var mine = P + Vector3.up * (player.State == PlayerAnimation.Sit ? 1.36f - PlayerAnimation.SitDrop : 1.36f);
        if (n == "つぐみ") return (mine, player.transform.forward, 1);
        if (n == "アトリ") { var d = Flat(P - atori.Eye); return (atori.Eye, d.sqrMagnitude > .01f ? d.normalized : player.transform.forward, .75f); }
        var a = Who(n);
        if (a == null) throw new System.ArgumentException("第三章にない構図の名前: " + n);
        var eye = a.Eye;
        if (a == chidori && T("吊り枝").gameObject.activeSelf) eye = a.transform.position + Vector3.up * (HungUp - a.eye);   // 逆さに吊られている
        if (upended.Contains(a)) eye = a.transform.position + Vector3.up * .28f * a.eye;
        if (a is PuppetActor p) eye.y -= p.Drop;
        return (eye, a.Forward, a == sangoku ? 1.7f : a is PuppetActor { tall: > 1.3f } big ? big.tall * 1.05f : 1);
    }

    // 間に物や人のない側から見る
    Vector3 Clear(Vector3 look, Vector3 a, Vector3 b, bool swing = true)
    {
        bool Blocked(Vector3 at)
        {
            bool In(Vector3 body, float wide)
            {
                var q = Flat(body - look); var d = Flat(at - look);
                float u = Vector3.Dot(q, d.normalized);
                return u > .45f && u < d.magnitude + .6f && (q - d.normalized * u).magnitude < wide;
            }
            foreach (var who in Everyone()) if (who.Shown && In(who.transform.position, who == karasu ? .85f : .55f)) return true;   // 烏丸は翼の分だけ広い
            return swing && In(P, .5f);
        }
        float Open(Vector3 at) => Blocked(at) ? .3f : Physics.SphereCast(look, .2f, (at - look).normalized, out var h, (at - look).magnitude, 1, QueryTriggerInteraction.Ignore) ? h.distance / (at - look).magnitude : 1;
        if (Open(b) > Open(a) + .1f) a = b;
        if (!swing || Open(a) >= .7f) return a;
        // どちら側もふさがっていれば、少しずつ回り込む
        var arm = a - look;
        float best = Open(a);
        foreach (int turn in new[] { 25, -25, 50, -50, 75, -75 })
        {
            var at = look + Quaternion.Euler(0, turn, 0) * arm;
            float open = Open(at);
            if (open > best + .1f) { best = open; a = at; }
        }
        return a;
    }

    public override (Vector3 at, Vector3 look, float fov) Frame(string view, float slow)
    {
        var shot = Framed(view, slow);
        if (upended.Count > 0) shot.at.y = Mathf.Max(shot.at.y, G(shot.at).y + .55f);   // 逆立ちの人は目が低い。カメラは地面に潜らせず、線路ごしに見る
        return shot;
    }
    (Vector3 at, Vector3 look, float fov) Framed(string view, float slow)
    {
        if (view[0] == '@') return Fixed(view.Substring(1), slow);
        int two = view.IndexOf('&'), over = view.IndexOf('>');
        if (two > 0)
        {
            var (a, _, sa) = Of(view.Substring(0, two)); var (b, _, sb) = Of(view.Substring(two + 1));
            var mid = (a + b) / 2; var d = Flat(b - a); float w = Mathf.Max(d.magnitude, 1.1f);
            var n = Vector3.Cross(Vector3.up, d.sqrMagnitude < .01f ? Vector3.forward : d.normalized);
            float back = (1.4f + w * 1.05f) * Mathf.Max(1, Mathf.Max(sa, sb) * .8f) - slow * .02f;
            var look = mid - Vector3.up * .12f;
            var at = Clear(look, look + n * back + Vector3.up * .16f, look - n * back + Vector3.up * .16f);
            atori.Side = Vector3.Dot(at - P, player.transform.right) > 0 ? -1 : 1;
            return (at, look, 38);
        }
        if (over > 0)
        {
            var (a, _, _) = Of(view.Substring(0, over)); var (b, _, size) = Of(view.Substring(over + 1));
            var d = Flat(b - a).normalized; var r = Vector3.Cross(Vector3.up, d);
            var at = Clear(b, a - d * 1.35f + r * .62f + Vector3.up * .22f, a - d * 1.35f - r * .62f + Vector3.up * .22f, false);
            atori.Side = Vector3.Dot(at - a, player.transform.right) > 0 ? -1 : 1;   // 肩ごしに見るときは、鳥はカメラの反対側へ
            return (at, Vector3.Lerp(a, b, .7f), size > 1.2f ? 50 : 40);
        }
        bool full = view.EndsWith("*"), wide = view.EndsWith("+");
        var (eye, front, k) = Of(full || wide ? view.Substring(0, view.Length - 1) : view);
        var right = Vector3.Cross(Vector3.up, front);
        float dist = (full ? 3.6f : wide ? 2.1f : 1.28f) * k - slow * .012f;
        var to = eye - Vector3.up * ((full ? .55f : wide ? .28f : .06f) * k);
        if (view == "アトリ")
        {   // 鳥の顔の側から、つぐみと反対へ寄って撮る。つぐみの側から撮ると、髪が手前を覆う
            var bird = eye - Vector3.up * .03f;
            var ahead = Flat(atori.transform.forward).normalized * (1.15f - slow * .02f) + Vector3.up * .15f;
            var away = -front * .35f;
            return (Clear(bird, bird + ahead + away, bird + ahead - away), bird, 32);
        }
        var cam = Clear(to, to + front * dist + right * (.32f * dist) + Vector3.up * .06f * k, to + front * dist - right * (.32f * dist) + Vector3.up * .06f * k);
        Aside(cam, to);
        return (cam, to, 36);
    }

    // ほかの人を撮るとき、つぐみの横の鳥が手前をふさぐなら、反対側へ移らせる
    void Aside(Vector3 cam, Vector3 look)
    {
        float Off(int side)
        {
            var q = P + player.transform.right * (.6f * side) - player.transform.forward * .3f + Vector3.up * 1.1f - cam;
            var d = look - cam;
            return (q - d * Mathf.Clamp01(Vector3.Dot(q, d) / d.sqrMagnitude)).magnitude;
        }
        if (Off(atori.Side) < .7f && Off(-atori.Side) > Off(atori.Side) + .15f) atori.Side = -atori.Side;
    }

    // 場所の決まったカメラ
    (Vector3, Vector3, float) Fixed(string n, float slow)
    {
        Vector3 f = player.transform.forward, r = player.transform.right, me = P, up = Vector3.up;
        switch (n)
        {
            case "石段": return (HyakkiMap.StairTop + new Vector3(4.2f, 3.6f - slow * .03f, 3.4f), HyakkiMap.StairFoot + up * 4, 50);
            case "下の松": return (G(HyakkiMap.Top) + new Vector3(.6f, 2.2f, -1.6f), HyakkiMap.Pine + up, 24);
            case "包み": { var o = T("枝の荷").position; return (o + new Vector3(1.5f, .8f, -1.3f), o + up * .15f, 38); }
            case "空の鯉": { var o = T("空の鯉").position; var d = Flat(o - me).normalized; return (me - d * 2.4f + up * 1.3f + r * .8f, o, 40); }
            case "鯉": { var o = T("枝の荷").gameObject.activeSelf ? T("枝の荷").position : T("六郎の鯉").position; return (o + new Vector3(-1.7f, .5f, 1.5f), o, 36); }
            case "城": return (HyakkiMap.View + new Vector3(2.5f, 3.2f, -1.6f), HyakkiMap.Castle + up * 24, 30 - Mathf.Min(slow, 5));
            case "獣": { var o = T("並木の獣").position; return (o + new Vector3(1.8f, 1.5f, -1.9f), o + up * .25f, 42); }
            case "並木": { var o = white.transform.position; var d = Flat(me - o).normalized; return (me + d * 1.8f + up * 1.5f + Vector3.Cross(up, d) * 1.1f, o + up * 1.2f, 40); }
            case "川": { var o = T("川の切れ目").position; return (o + new Vector3(4.6f, 2.8f, -4.4f), o, 48); }
            case "鞘": return (me + f * 1.05f - r * .75f + up * 1.0f, me - r * .14f + up * .84f, 32);
            case "崖下": return Overlook(slow);
            case "吊り": { var o = chidori.transform.position; return (o + new Vector3(4.4f, 1.6f, -4.6f), (o + bandits[0].transform.position) / 2 + up * 1.0f, 46); }
            case "名札": return (me + f * .42f + up * 1.42f + r * .1f, me + f * .62f + up * 1.12f, 40);
            case "手形": { var o = T("手形").position; return (o - f * .12f + up * .42f + r * .1f, o, 40); }
            case "門": { var o = T("門の軸").position; var d = Flat(HyakkiMap.Below - o).normalized; return (o + d * (11 - slow * .1f) + Vector3.Cross(up, d) * 4 + up * 2.4f, o + up * 3.0f, 46); }
            case "桶": return (TubSpot + new Vector3(1.3f, 1.25f, -1.1f), TubSpot + up * .35f, 42);
            case "屋根のない家": { var o = T("屋根のない家").position; return (TubSpot + new Vector3(-1.6f, 1.9f, -2.2f), o + up * 1.6f, 34); }
            case "丸": { var o = T("丸").position; return (o + new Vector3(.8f, 1.5f, -1.2f), o, 42); }
        }
        if (Shots(n, slow) is { } shot) return shot;
        throw new System.ArgumentException("第三章にない構図: " + n);
    }

    /// <summary>崖の上から、縁ごしに足場の千鳥を見下ろす。縁の地面に隠れない所まで、前へ出る</summary>
    (Vector3, Vector3, float) Overlook(float slow)
    {
        var look = (chidori.Grounded ? HyakkiMap.Ledge : Hang) + Vector3.up * .5f;
        var d = Flat(look - HyakkiMap.CliffTop);
        var at = HyakkiMap.CliffTop + Vector3.up * 3;
        for (int i = 0; i < 18; i++, at += d.normalized * .6f) if (!Physics.Linecast(at, look - Vector3.up * .9f, 1, QueryTriggerInteraction.Ignore)) break;
        return (at + Vector3.up * (slow * .06f), look, 36 - Mathf.Min(slow, 5));
    }

    // ---- 会話のあいだの向きと口 ----
    readonly List<int> cast = new List<int>();
    int before = -1, last = -1;

    public override void Begin(string scene)
    {
        Recall();
        cast.Clear();
        foreach (var l in story.script.lines) if (l.scene == scene && !cast.Contains(l.who)) cast.Add(l.who);
        before = last = -1;
        if (player.Anim.Posed || player.Motor.Path.HasValue) return;
        foreach (int w in cast)   // つぐみは、話す相手の方を向く
            if (Speaker(w) is { } a && a.Shown && Far(a.transform.position, P) < 9) { Face(a.transform.position); break; }
    }

    public override void Act(Story.Line line, bool speaking)
    {
        Act12(line);
        if (speaking && Speaker(line.who) is { } s && s.Shown) s.Speak();
        // 手に持つ小物は、それを見せる構図のときだけ出す。ほかの人の顔にかからないように
        foreach (var n in new[] { "名札", "手形" }) T(n).localScale = line.view == "@" + n ? Vector3.one : Vector3.zero;
        if (line.view == "@名札")   // 烏丸の台詞では、裏へ返す
        {
            bool over = Speaker(line.who) == karasu;
            T("名札").SetPositionAndRotation(P + player.transform.forward * .58f + Vector3.up * 1.14f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(over ? -28 : 28, over ? 180 : 0, 0));
        }
        if (line.view == "@手形") T("手形").SetPositionAndRotation(P + player.transform.forward * .5f + Vector3.up * .96f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(35, 0, 0));   // 向き直ったあとの手元へ
        if (line.who != before && before >= 0) last = before;
        before = line.who;
        foreach (int w in cast)
        {
            if (Speaker(w) is not { } me || !me.Shown) continue;
            int see = w == line.who ? (last >= 0 && last != w ? last : 0) : line.who;
            me.Gaze = Speaker(see) is { } other ? other.Eye : see == 4 ? atori.Eye : P + Vector3.up * 1.36f;
            if (me.Now == Actor.Mode.Stay && w == line.who && !(me is PuppetActor { State: not PlayerAnimation.Locomotion })) me.Stay(me.Gaze.Value);
        }
        // 手形の持ち主を話すあいだ、千鳥はつぐみの手の中の布を見る
        if (line.scene == "c3_hand" && line.view == "千鳥" && story.Index >= 5) chidori.Gaze = T("手形").position;
    }

    public override void Leave(string scene) { atori.Side = -1; last = -1; keep = null; }

    // ---- つぐみが、手元や腰の刀へ目を落とす ----
    /// <summary>目を落としている度合い(0〜1)</summary>
    public float Bowed { get; private set; }
    Vector2 bow;            // 頭を向ける角度。x は右へ、y は下へ
    bool bowing;
    Quaternion bowBase, bowWrote;
    void Bow(float aside, float down) { bow = new Vector2(aside, down); bowing = true; }
    void Unbow(bool now = false) { bowing = false; if (now) Bowed = 0; }
    void Nod()
    {
        Bowed = Mathf.MoveTowards(Bowed, bowing ? 1 : 0, Time.deltaTime * 2.4f);
        if (Bowed <= 0) return;
        var head = Crown;
        if (head.localRotation != bowWrote) bowBase = head.localRotation;   // Animator が休んだフレームに、傾きを重ねない
        head.localRotation = bowBase;
        float k = Mathf.SmoothStep(0, 1, Bowed);
        head.rotation = Quaternion.AngleAxis(bow.x * k, Vector3.up) * Quaternion.AngleAxis(bow.y * k, player.transform.right) * head.rotation;
        bowWrote = head.localRotation;
    }
}
