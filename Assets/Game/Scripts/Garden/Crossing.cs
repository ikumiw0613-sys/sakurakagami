/// <summary>
/// 橋を自分の足で渡ったかの判定。橋の長さを3つに分け、入口から順に踏んだ区間だけを数える。
/// 位置の読み取りは Garden が行い、ここは橋に沿った距離 s と、足が着いているかだけを見る。
/// </summary>
public class Crossing
{
    public enum Event { None, Start, Advance, Fell, Resume, Finish }

    public const int Sections = 3;
    const float Entrance = .9f, Exit = .7f;   // 入口・出口とみなす端からの長さ (m)

    readonly float length;
    bool joined;                              // 前のフレームから、足を離さずに橋の上にいるか

    /// <summary>踏み終えた区間の数。0 は、まだ入口から乗っていない</summary>
    public int Reached { get; private set; }
    /// <summary>いま、数えてよい状態か。落ちたり、区間を飛ばしたりすると外れる</summary>
    public bool Valid { get; private set; }
    public bool Done { get; private set; }
    /// <summary>最後に踏んだ、数えられた位置</summary>
    public float Last { get; private set; }

    public Crossing(float length) => this.length = length;

    int Section(float s) => s < length / Sections ? 1 : s < length * 2 / Sections ? 2 : 3;

    /// <summary>歩かずに位置が飛んだ、話や戦いが始まったなど。前の位置とはつなげない</summary>
    public void Drop() => Valid = joined = false;

    /// <summary>保存データの復元などで、橋を渡り終えた状態へそろえる</summary>
    public void ForceDone()
    {
        Reached = Sections;
        Done = Valid = true;
    }

    /// <param name="s">入口からの距離</param>
    /// <param name="on">橋の床に立っているか</param>
    /// <param name="aground">橋でなくても、どこかに立っているか(空中なら false)</param>
    public Event Step(float s, bool on, bool aground)
    {
        if (Done) return Event.None;
        if (!on)
        {
            joined = false;
            if (!aground || !Valid) return Event.None;   // 空中のあいだは決めない
            Valid = false;
            if (s <= .3f) { Reached = 0; return Event.None; }                       // 入口から岸へ戻った
            return s >= length - Exit && Reached == Sections ? Finish() : Event.Fell;   // 終わりの一歩を跳んで、向こう岸に着いた
        }
        bool walked = joined;
        joined = true;
        if (s < Entrance)
        {
            bool fresh = Reached == 0;
            Reached = 1;
            Valid = true;
            Last = s;
            return fresh ? Event.Start : Event.None;
        }
        if (Reached == 0) return Event.None;             // 途中や出口から乗った
        var e = Event.None;
        int k = Section(s);
        if (!Valid)
        {
            if (k > Reached) return Event.None;          // 落ちた所より先に乗っても、飛ばした分は埋まらない
            Valid = true;
            e = Event.Resume;
        }
        else if (k > Reached)
        {
            if (!walked && k > Reached + 1) { Valid = false; return Event.Fell; }   // 跳んで区間を丸ごと飛び越した
            Reached = k;                                 // 足を着けたままなら、1フレームで区間をまたいでいてもよい
            e = Event.Advance;
        }
        Last = s;
        return Reached == Sections && s >= length - Exit ? Finish() : e;
    }

    Event Finish()
    {
        Done = Valid = true;
        return Event.Finish;
    }
}
