using System;
using System.Collections.Generic;

/// <summary>だれが討ったか</summary>
public enum Slayer { Self, Echo, Ally }

/// <summary>ひとつの戦いの場(幕、または拠点)で討った数。幹部は、だれが討ったかの数にも入れたうえで、別に数える</summary>
[Serializable]
public sealed class WarRow
{
    public string id = "";
    public int self, echo, ally, officers;
    /// <summary>幹部のうち、鏡影と仲間が討った数。残りが本人</summary>
    public int officersEcho, officersAlly;

    public int Total => self + echo + ally;
    /// <summary>幹部を除いた、雑兵の数</summary>
    public int Grunts => Math.Max(0, Total - officers);
    public int OfficersSelf => Math.Max(0, officers - officersEcho - officersAlly);

    public static WarRow[] Clean(WarRow[] rows)
    {
        if (rows == null) return Array.Empty<WarRow>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<WarRow>();
        foreach (var r in rows)
        {
            if (r == null || string.IsNullOrWhiteSpace(r.id) || !seen.Add(r.id)) continue;
            r.self = Math.Max(0, r.self);
            r.echo = Math.Max(0, r.echo);
            r.ally = Math.Max(0, r.ally);
            r.officers = Math.Min(Math.Max(0, r.officers), r.Total);
            r.officersEcho = Math.Min(Math.Max(0, r.officersEcho), Math.Min(r.echo, r.officers));
            r.officersAlly = Math.Min(Math.Max(0, r.officersAlly), Math.Min(r.ally, r.officers - r.officersEcho));
            list.Add(r);
        }
        return list.ToArray();
    }
}

/// <summary>
/// 討伐の記録。場に入ると控え(Open)を作り、終わったときに、場の名前ごとに確定する。
/// 途中でやり直せば控えを捨てる。同じ場をもう一度終えたときは、足さずに、多く討ったほうの記録だけを残す。
/// こうしておけば二重に数えることも、遊び直しで記録(と影の成長)が減ることもない。
/// </summary>
public sealed class WarRecord
{
    readonly Dictionary<string, WarRow> rows = new Dictionary<string, WarRow>(StringComparer.Ordinal);
    public WarRow Open { get; private set; }

    public void Begin(string id) => Open = new WarRow { id = id };
    public void Drop() => Open = null;
    /// <summary>寄り道から戻って、途中だった場の控えを続ける。null なら、控えのない状態へ戻す</summary>
    public void Resume(WarRow row) => Open = row;

    public void Add(Slayer by, bool officer)
    {
        if (Open == null) return;
        if (by == Slayer.Self) Open.self++;
        else if (by == Slayer.Echo) Open.echo++;
        else Open.ally++;
        if (!officer) return;
        Open.officers++;
        if (by == Slayer.Echo) Open.officersEcho++;
        else if (by == Slayer.Ally) Open.officersAlly++;
    }

    /// <summary>控えを確定する。誰も討っていない場と、前より少ない場は残さない</summary>
    public bool Commit()
    {
        var r = Open;
        Open = null;
        if (r == null || r.Total == 0 || Find(r.id) is { } old && old.Total > r.Total) return false;
        rows[r.id] = r;
        return true;
    }

    /// <summary>確定した分に、いまの控えを合わせた合計。同じ場は、多いほうだけを数える</summary>
    public WarRow Sum()
    {
        var s = new WarRow { id = "合計" };
        var mine = Open;
        if (mine != null && Find(mine.id) is { } old && old.Total > mine.Total) mine = null;
        foreach (var r in rows.Values) if (mine == null || r.id != mine.id) Plus(s, r);
        if (mine != null) Plus(s, mine);
        return s;
    }
    static void Plus(WarRow s, WarRow r)
    {
        s.self += r.self;
        s.echo += r.echo;
        s.ally += r.ally;
        s.officers += r.officers;
        s.officersEcho += r.officersEcho;
        s.officersAlly += r.officersAlly;
    }

    public WarRow Find(string id) => rows.TryGetValue(id, out var r) ? r : null;
    public WarRow[] Export()
    {
        var list = new List<WarRow>(rows.Values);
        list.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        return list.ToArray();
    }
    public void Load(WarRow[] from) { rows.Clear(); Open = null; foreach (var r in WarRow.Clean(from)) rows[r.id] = r; }
    public void Clear() { rows.Clear(); Open = null; }
}
