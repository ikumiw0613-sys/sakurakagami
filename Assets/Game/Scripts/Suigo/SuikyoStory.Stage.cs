using UnityEngine;

// 会話の構図。台本(story2.txt)の3列目に書いた名前から、カメラの位置を作る。人物の寸法は Actor に聞くだけで、モデルの骨は使わない
public partial class SuikyoStory
{
    Actor Who(string n) => n switch { "澪" => mio, "ナギ" => nagi, "シズク" => shizuku, _ => null };

    // その人の目の位置と、正面の向き
    (Vector3 eye, Vector3 front, float size) Of(string n)
    {
        switch (n)
        {
            case "つぐみ": return (P + Vector3.up * (player.State == PlayerAnimation.Sit ? 1.36f - PlayerAnimation.SitDrop : player.State == PlayerAnimation.Lie ? .3f : 1.36f), player.transform.forward, 1);
            case "アトリ": return (atori.Eye, Flat(P - atori.Eye).sqrMagnitude > .01f ? Flat(P - atori.Eye).normalized : player.transform.forward, .75f);
            case "大蛇": return (orochi.body.Head.position, Flat(orochi.body.Head.forward).normalized, 4.2f);
            case "龍": return (ryu.Head.position, Flat(ryu.Head.forward).normalized, 4.6f);
            case "手下": return (thieves.members[0].LockPoint, thieves.members[0].transform.forward, 1.2f);
        }
        var a = Who(n);
        return (a.Eye, a.Forward, a == mio ? 1 : .95f);
    }

    // 間に物のない側から見る
    Vector3 Clear(Vector3 look, Vector3 a, Vector3 b)
    {
        // カメラの前に、ほかの人物が立ちふさがっていないか
        bool Blocked(Vector3 at)
        {
            foreach (var who in new Actor[] { nagi, shizuku, mio })
            {
                if (!who.Shown) continue;
                var q = Flat(who.transform.position - look); var d = Flat(at - look);
                float u = Vector3.Dot(q, d.normalized);
                if (u > .45f && u < d.magnitude + .6f && (q - d.normalized * u).magnitude < .55f) return true;
            }
            return false;
        }
        float Open(Vector3 at) => Blocked(at) ? .3f : Physics.SphereCast(look, .2f, (at - look).normalized, out var h, (at - look).magnitude, 1, QueryTriggerInteraction.Ignore) ? h.distance / (at - look).magnitude : 1;
        return Open(b) > Open(a) + .1f ? b : a;
    }

    public override (Vector3 at, Vector3 look, float fov) Frame(string view, float slow)
    {
        if (view[0] == '@') return Fixed(view.Substring(1), slow);
        int two = view.IndexOf('&'), over = view.IndexOf('>');
        if (two > 0)
        {
            var (a, _, sa) = Of(view.Substring(0, two)); var (b, _, sb) = Of(view.Substring(two + 1));
            var mid = (a + b) / 2; var d = Flat(b - a); float w = Mathf.Max(d.magnitude, 1.1f);
            var n = Vector3.Cross(Vector3.up, d.sqrMagnitude < .01f ? Vector3.forward : d.normalized);
            float back = 1.4f + w * 1.05f - slow * .02f;
            var look = mid - Vector3.up * .12f;
            return (Clear(look, look + n * back + Vector3.up * .16f, look - n * back + Vector3.up * .16f), look, 38);
        }
        if (over > 0)
        {
            var (a, _, _) = Of(view.Substring(0, over)); var (b, _, size) = Of(view.Substring(over + 1));
            var d = Flat(b - a).normalized; var r = Vector3.Cross(Vector3.up, d);
            var at = Clear(b, a - d * 1.35f + r * .62f + Vector3.up * .22f, a - d * 1.35f - r * .62f + Vector3.up * .22f);
            atori.Side = Vector3.Dot(at - a, player.transform.right) > 0 ? -1 : 1;   // 肩ごしに見るときは、鳥はカメラの反対側へ
            return (at, Vector3.Lerp(a, b, .7f), size > 2 ? 52 : 40);
        }
        bool full = view.EndsWith("*"), wide = view.EndsWith("+");
        var (eye, front, k) = Of(full || wide ? view.Substring(0, view.Length - 1) : view);
        var right = Vector3.Cross(Vector3.up, front);
        var other = view[0] == 'ナ' ? shizuku : view[0] == 'シ' ? nagi : null;   // 並んだ姉弟は、相手のいない側から、少し引いて
        if (other && other.Shown && Vector3.Dot(other.transform.position - eye, right) > 0) right = -right;
        if (other) k *= 1.45f;
        float dist = (full ? 3.4f : wide ? 2.1f : 1.28f) * k - slow * .012f;
        var to = eye - Vector3.up * ((full ? .55f : wide ? .28f : .06f) * Mathf.Min(k, 1.4f));
        if (view == "アトリ")
        {   // つぐみの袖ごしにならないよう、ふたりの間から横へ外す
            var side = Vector3.Cross(Vector3.up, front); bool sit = player.State == PlayerAnimation.Sit;
            var at = eye + front * ((sit ? .66f : .95f) - slow * .02f) + side * (sit ? .74f : .62f) + Vector3.up * .16f;
            return (at, eye - Vector3.up * .03f, 32);
        }
        return (Clear(to, to + front * dist + right * (.32f * dist) + Vector3.up * .06f * k, to + front * dist - right * (.32f * dist) + Vector3.up * .06f * k), to, 36);
    }

    // 場所の決まったカメラ
    (Vector3, Vector3, float) Fixed(string n, float slow)
    {
        Vector3 f = player.transform.forward, r = player.transform.right, me = P;
        switch (n)
        {
            case "参道": return (me - f * 3.6f + r * 1.1f + Vector3.up * 1.7f, me + f * 5 + Vector3.up * 1.6f, 46);
            case "地蔵": { var j = T("地蔵").position; var d = Flat(me - j).normalized; var s = Vector3.Cross(Vector3.up, d); return (j + d * 1.9f + s * .9f + Vector3.up * (1.0f - slow * .01f), j + Vector3.up * .66f, 34); }
            case "分水路": { var c = Divide; return (c + new Vector3(-3.4f, 2.0f + slow * .03f, -3.0f), c + new Vector3(.4f, .5f, .6f), 46); }
            case "柄": return (me + f * .95f - r * .62f + Vector3.up * 1.02f, me - r * .10f + Vector3.up * .86f, 32);
            case "取水口": return (Arena + new Vector3(-9.5f, 3.4f, -7.5f), Arena + new Vector3(4, 1.6f, 1), 50);
            case "喉元": { var (e, front, _) = Of("つぐみ"); var s = Vector3.Cross(Vector3.up, front); return (e + s * 1.5f + front * .5f - Vector3.up * .12f, e + front * .45f - Vector3.up * .16f, 38); }
            case "牙": { var m = mio.transform.position; var to = Flat(orochi.Neck - m).normalized; var s = Vector3.Cross(Vector3.up, to); return (m - s * (2.7f - slow * .02f) - to * 1.5f + Vector3.up * 1.35f, m + to * .75f + Vector3.up * 1.35f, 46); }
            case "組みつき": { var o = orochi.Seat; return (o + new Vector3(3.4f + slow * .03f, 2.5f, 9.2f), o + new Vector3(1.6f, 2.3f, .9f), 42); }
            case "炉端": return (Fire + new Vector3(-.4f, 1.15f, -3.3f + slow * .02f), Fire + new Vector3(0, .55f, .3f), 44);
            case "絵図": { var z = T("絵図").position; return (z + new Vector3(-.25f, 1.35f, -.75f), z, 40); }
            case "鏡獺": { var o = otter.transform.position; return (o - otter.Forward * 2.2f + Vector3.up * 1.5f + Vector3.Cross(Vector3.up, otter.Forward) * .8f, o + otter.Forward * 6 + Vector3.up * .5f, 44); }
            case "三日月": return (new Vector3(-25.5f, 5.2f, 71.5f), new Vector3(-25.5f, 13.5f + slow * .05f, 83), 54);
        }
        return Frame("つぐみ", slow);
    }

    // ---- 会話のあいだの向きと口 ----
    static readonly string[] Names = { "つぐみ", "澪", "大蛇", "ナギ", "アトリ", "シズク" };
    readonly System.Collections.Generic.List<int> cast = new System.Collections.Generic.List<int>();
    int before = -1;

    public override void Begin(string scene)
    {
        cast.Clear();
        foreach (var l in story.script.lines) if (l.scene == scene && l.who < Names.Length && !cast.Contains(l.who)) cast.Add(l.who);
        before = -1;
        if (player.Anim.Posed || player.Motor.Path.HasValue) return;
        // つぐみは、話す相手の方を向く
        foreach (int w in cast)
        {
            var a = w is 1 or 3 or 5 ? Who(Names[w]) : null;
            if (a && a.Shown && scene != "pupil") { story.Face(a.transform.position - P); if (Flat(a.transform.position - P).sqrMagnitude > .01f) Face(a.transform.position); break; }
            if (w == 2) { Face(orochi.body.Head.position); break; }
        }
    }

    public override void Act(Story.Line line, bool speaking)
    {
        if (speaking && line.who < Names.Length) { if (Who(Names[line.who]) is { } a && a.Shown) a.Speak(); if (line.who == 2) orochi.Jaw(.35f + .3f * Mathf.Sin(Time.time * 7)); }
        else orochi.Jaw(0);
        if (line.who < Names.Length && line.who != before && before >= 0) last = before;
        before = line.who;
        foreach (int w in cast)
        {
            if (Who(Names[w]) is not { } me || !me.Shown) continue;
            int see = w == line.who ? (last >= 0 && last != w ? last : 0) : line.who;
            me.Gaze = see < Names.Length ? Of(Names[see]).eye : (Vector3?)null;
        }
    }
    int last = -1;

    public override void Leave(string scene) { atori.Side = -1; orochi.Jaw(0); last = -1; }
}
