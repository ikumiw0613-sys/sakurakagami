using System;
using System.Linq;
using UnityEngine;

// 城へ向かう前夜の、別の保存。ここから始めても、ふだんの保存のうち第三章の進み具合だけが前夜へ戻る
public partial class HyakkiStory
{
    const string EveKey = "sk_save_ch3eve";
    static ISaveStore eve;
    static ISaveStore EveStore => eve ??= Application.isBatchMode ? new MemoryStore() : (ISaveStore)new PrefsStore(EveKey);
    /// <summary>自動テスト用: 前夜の保存先を差し替える。null なら、元の保存先へ戻す</summary>
    public static void UseEveStore(ISaveStore store) => eve = store;
    /// <summary>城へ向かう前夜の保存があり、そこから始められるか</summary>
    public static bool HasEve => ReadEve(EveStore.Load(), out _);

    /// <summary>前夜の保存として読む。空、破損、前夜の印がないもの、前夜より先の幕の印があるものは false</summary>
    public static bool ReadEve(string raw, out SaveData kept)
    {
        if (!SaveData.TryParse(raw, out kept) || kept.version > SaveData.CurrentVersion) return false;
        var flags = kept.flags;
        return Furthest(f => flags.Contains(f)) == Maku.Eve;
    }

    /// <summary>印の付いた、いちばん先の幕</summary>
    static Maku Furthest(Func<string, bool> has)
    {
        for (var a = Maku.End; a > Maku.Stairs; a--) if (has(Flag + a)) return a;
        return Maku.Stairs;
    }

    void KeepEve()
    {
        if (Save == null) return;
        var raw = Save.Export().ToJson();
        if (!ReadEve(raw, out _)) return;   // 確認用に幕を飛び越えたときなど、前夜として読めないもので、前の控えを消さない
        EveStore.Save(raw);
        SkEve(1);
    }

    /// <summary>
    /// 起動画面から: 城へ向かう前夜に残した保存で始める。
    /// 前夜へ戻すのは、第三章の幕・祭りの寄り道・討伐の記録だけ。ほかの章、もらった物、章を終えた印、衣装と戦績は、ふだんの保存のまま残す。
    /// 前夜の保存を読めなければ、何も変えずに、起動画面へ「ない」と知らせる
    /// </summary>
    public void FromEve()
    {
        if (!waiting || Save == null) return;
        if (!ReadEve(EveStore.Load(), out var kept)) { SkEve(0); return; }
        fresh = false;
        Save.Rewind(kept, Flag, Fest);
        Now = Saved();
        if (things.Count > 0) World(Now);
        SkResume((int)Now);
    }
}
