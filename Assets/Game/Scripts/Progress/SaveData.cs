using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>セーブデータの保存先。通常は PlayerPrefs、自動テストではメモリ上に差し替える</summary>
public interface ISaveStore
{
    string Load();
    void Save(string raw);
    void Clear();
}

/// <summary>自動テスト・一時実行用のメモリ保存</summary>
public sealed class MemoryStore : ISaveStore
{
    public string Raw { get; private set; }
    public int Saves { get; private set; }
    public string Load() => Raw;
    public void Save(string raw) { Raw = raw; Saves++; }
    public void Clear() => Raw = null;
}

/// <summary>Unity 標準の PlayerPrefs による保存(Editor / Standalone / WebGL 共通)</summary>
public sealed class PrefsStore : ISaveStore
{
    public const string DefaultKey = "sk_save_v1";
    readonly string key;
    public PrefsStore(string key = DefaultKey) => this.key = string.IsNullOrEmpty(key) ? DefaultKey : key;
    public string Load() => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key, null) : null;
    public void Save(string raw)
    {
        PlayerPrefs.SetString(key, raw ?? "");
        PlayerPrefs.Save();
    }
    public void Clear()
    {
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
}

/// <summary>進行・収集・報酬・戦績の保存形式。壊れた JSON や欠けた項目も安全に既定値へ丸める</summary>
[Serializable]
public sealed class SaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public string[] flags = Array.Empty<string>();
    public string[] relics = Array.Empty<string>();
    public string[] blessings = Array.Empty<string>();
    public string[] outfits = Array.Empty<string>();
    public int wins;
    public float bestTime;
    public int bestHits = -1;
    /// <summary>戦いの場ごとの、討伐の記録。画面には出さない。古い保存には無く、そのときは空になる</summary>
    public WarRow[] wars = Array.Empty<WarRow>();

    public string ToJson() => JsonUtility.ToJson(this);

    /// <summary>JSON から復元する。空文字や破損データの場合は初期データを返す</summary>
    public static SaveData FromJson(string raw)
    {
        return TryParse(raw, out var data) ? data : new SaveData();
    }

    /// <summary>JSON から復元する。空文字や破損データなら、初期データで代えずに false を返す</summary>
    public static bool TryParse(string raw, out SaveData data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        try { data = JsonUtility.FromJson<SaveData>(raw); }
        catch { data = null; }
        if (data == null) return false;
        data.Sanitize();
        return true;
    }

    public void Sanitize()
    {
        if (version <= 0) version = CurrentVersion;
        flags = Clean(flags);
        relics = Clean(relics);
        blessings = Clean(blessings);
        outfits = Clean(outfits);
        wars = WarRow.Clean(wars);
        if (wins < 0) wins = 0;
        if (float.IsNaN(bestTime) || float.IsInfinity(bestTime) || bestTime < 0) bestTime = 0;
        if (bestHits < -1) bestHits = -1;
    }

    static string[] Clean(string[] items)
    {
        if (items == null || items.Length == 0) return Array.Empty<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<string>(items.Length);
        foreach (var raw in items)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var s = raw.Trim();
            if (seen.Add(s)) list.Add(s);
        }
        return list.Count == 0 ? Array.Empty<string>() : list.ToArray();
    }
}
