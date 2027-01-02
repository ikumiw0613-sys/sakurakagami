using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 進行・収集・加護・衣装解放・戦績と保存の純粋なロジック。
/// Unity のシーンに依存しないため、単体でも結合でも同じ規則で検証できる。
/// </summary>
public sealed class ProgressState
{
    readonly ISaveStore store;
    readonly ProgressCatalog catalog;
    readonly HashSet<string> flags = new HashSet<string>(StringComparer.Ordinal);
    readonly HashSet<string> relics = new HashSet<string>(StringComparer.Ordinal);
    readonly HashSet<string> blessings = new HashSet<string>(StringComparer.Ordinal);
    readonly HashSet<string> outfits = new HashSet<string>(StringComparer.Ordinal);

    public ProgressCatalog Catalog => catalog;
    public PlayerStats Stats { get; private set; } = PlayerStats.Base;
    public int Wins { get; private set; }
    public float BestTime { get; private set; }
    public int BestHits { get; private set; } = -1;
    public bool AutoSave { get; set; } = true;
    /// <summary>第三章の討伐の記録。画面には出さない</summary>
    public WarRecord Wars { get; } = new WarRecord();
    /// <summary>いまの場の討伐を確定して保存する</summary>
    public void CommitWar() { if (Wars.Commit()) Notify(save: true); }

    public int FlagCount => flags.Count;
    public int RelicCount => relics.Count;
    public int BlessingCount => blessings.Count;
    public int OutfitCount => outfits.Count;

    public event Action Changed;
    public event Action<string> FlagSet;
    public event Action<RelicDef> RelicCollected;
    public event Action<RewardDef> BlessingGranted;
    public event Action<string> OutfitUnlocked;
    public event Action<PlayerStats> StatsChanged;

    public ProgressState(ISaveStore store, ProgressCatalog catalog = null)
    {
        this.store = store ?? new MemoryStore();
        this.catalog = catalog ?? ProgressCatalog.CreateDefault();
    }

    /// <summary>この文字で始まる印を消す(章を初めからやり直すとき)</summary>
    public void ClearFlags(string prefix)
    {
        if (flags.RemoveWhere(f => f.StartsWith(prefix, StringComparison.Ordinal)) > 0) Notify(save: true);
    }

    public bool HasFlag(string id) => !string.IsNullOrWhiteSpace(id) && flags.Contains(id);
    public bool HasRelic(string id) => !string.IsNullOrWhiteSpace(id) && relics.Contains(id);
    public bool HasBlessing(string id) => !string.IsNullOrWhiteSpace(id) && blessings.Contains(id);
    public bool IsOutfitUnlocked(string id) => string.IsNullOrWhiteSpace(id) || outfits.Contains(id);

    /// <summary>進行フラグを立てる。初めて立ったときだけ true を返し、対応する報酬条件も評価する</summary>
    public bool SetFlag(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        id = id.Trim();
        if (!flags.Add(id)) return false;
        FlagSet?.Invoke(id);
        EvaluateMilestones(saveLater: true);
        Notify(save: true);
        return true;
    }

    /// <summary>収集物(記憶のひとひら等)を拾う。未知IDや取得済みは false</summary>
    public bool CollectRelic(string id)
    {
        if (!catalog.TryGetRelic(id, out var def)) return false;
        if (!relics.Add(def.Id)) return false;
        RelicCollected?.Invoke(def);
        EvaluateMilestones(saveLater: true);
        Notify(save: true);
        return true;
    }

    /// <summary>加護(報酬)を付与する。紐づく衣装があれば同時に解放し、能力補正を再計算する</summary>
    public bool GrantBlessing(string id) => GrantBlessingInternal(id, saveNow: true);

    bool GrantBlessingInternal(string id, bool saveNow)
    {
        if (!catalog.TryGetReward(id, out var def)) return false;
        if (!blessings.Add(def.Id)) return false;
        if (!string.IsNullOrEmpty(def.UnlockOutfitId) && outfits.Add(def.UnlockOutfitId)) OutfitUnlocked?.Invoke(def.UnlockOutfitId);
        RecalculateStats();
        BlessingGranted?.Invoke(def);
        if (saveNow) Notify(save: true);
        return true;
    }

    /// <summary>衣装IDを解放する</summary>
    public bool UnlockOutfit(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        id = id.Trim();
        if (!outfits.Add(id)) return false;
        OutfitUnlocked?.Invoke(id);
        Notify(save: true);
        return true;
    }

    /// <summary>妖狐戦の勝利を記録する(撃破数・最速時間・最少被弾・初回報酬)</summary>
    public void RecordVictory(float clearSeconds, int hitsTaken)
    {
        Wins++;
        if (clearSeconds > 0 && !float.IsNaN(clearSeconds) && !float.IsInfinity(clearSeconds))
            BestTime = BestTime <= 0 ? clearSeconds : Math.Min(BestTime, clearSeconds);
        if (hitsTaken >= 0)
            BestHits = BestHits < 0 ? hitsTaken : Math.Min(BestHits, hitsTaken);

        bool firstFlag = flags.Add(ProgressCatalog.FlagFoxBeaten);
        if (firstFlag) FlagSet?.Invoke(ProgressCatalog.FlagFoxBeaten);
        EvaluateMilestones(saveLater: true);
        Notify(save: true);
    }

    /// <summary>進行や収集の達成条件を評価し、未取得の加護を自動で付与する</summary>
    void EvaluateMilestones(bool saveLater)
    {
        if (flags.Contains(ProgressCatalog.FlagGardenLit))
            GrantBlessingInternal(ProgressCatalog.BlessingOldMirror, saveNow: !saveLater);
        if (flags.Contains(ProgressCatalog.FlagFoxBeaten))
            GrantBlessingInternal(ProgressCatalog.BlessingFoxPromise, saveNow: !saveLater);
        if (catalog.Relics.Count > 0 && AllDefaultRelicsCollected())
            GrantBlessingInternal(ProgressCatalog.BlessingMemoryBloom, saveNow: !saveLater);
    }

    bool AllDefaultRelicsCollected()
    {
        foreach (var r in catalog.Relics) if (!relics.Contains(r.Id)) return false;
        return true;
    }

    void RecalculateStats()
    {
        var next = PlayerStats.Base;
        foreach (var def in catalog.Rewards)
            if (blessings.Contains(def.Id)) next = next.Add(def.Bonus);
        Stats = next;
        StatsChanged?.Invoke(Stats);
    }

    void Notify(bool save)
    {
        if (save && AutoSave) Save();
        Changed?.Invoke();
    }

    public SaveData Export() => new SaveData
    {
        version = SaveData.CurrentVersion,
        flags = flags.OrderBy(s => s, StringComparer.Ordinal).ToArray(),
        relics = relics.OrderBy(s => s, StringComparer.Ordinal).ToArray(),
        blessings = blessings.OrderBy(s => s, StringComparer.Ordinal).ToArray(),
        outfits = outfits.OrderBy(s => s, StringComparer.Ordinal).ToArray(),
        wins = Wins,
        bestTime = BestTime,
        bestHits = BestHits,
        wars = Wars.Export(),
    };

    public void Save() => store.Save(Export().ToJson());

    /// <summary>保存先から読み込む。定義にない古いIDや破損データがあっても落ちない</summary>
    public void Load()
    {
        var data = SaveData.FromJson(store.Load());
        flags.Clear();
        relics.Clear();
        blessings.Clear();
        outfits.Clear();
        foreach (var f in data.flags) flags.Add(f);
        foreach (var r in data.relics) if (catalog.TryGetRelic(r, out _)) relics.Add(r);
        foreach (var b in data.blessings) if (catalog.TryGetReward(b, out _)) blessings.Add(b);
        foreach (var o in data.outfits) outfits.Add(o);
        Wins = data.wins;
        BestTime = data.bestTime;
        BestHits = data.bestHits;
        Wars.Load(data.wars);

        // 解放済みの加護に紐づく衣装や達成済みマイルストーンの整合性を合わせる
        foreach (var b in blessings.ToArray())
            if (catalog.TryGetReward(b, out var def) && !string.IsNullOrEmpty(def.UnlockOutfitId)) outfits.Add(def.UnlockOutfitId);
        EvaluateMilestones(saveLater: true);
        RecalculateStats();
        Changed?.Invoke();
    }

    /// <summary>
    /// prefixes のどれかで始まる印と討伐の記録だけを、from の内容へ戻す。
    /// ほかの印、収集物、加護、衣装、戦績には触れない。保存は、戻し終えてから一度だけ
    /// </summary>
    public void Rewind(SaveData from, params string[] prefixes)
    {
        if (from == null || prefixes == null || prefixes.Length == 0) return;
        bool Mine(string id) => prefixes.Any(p => id.StartsWith(p, StringComparison.Ordinal));
        flags.RemoveWhere(Mine);
        foreach (var f in from.flags.Where(Mine)) flags.Add(f);
        Wars.Load(Wars.Export().Where(r => !Mine(r.id)).Concat(from.wars.Where(r => Mine(r.id))).ToArray());
        Notify(save: true);
    }

    /// <summary>保存データを消して初期状態へ戻す</summary>
    public void Reset(bool clearStore = true)
    {
        flags.Clear();
        relics.Clear();
        blessings.Clear();
        outfits.Clear();
        Wins = 0;
        BestTime = 0;
        BestHits = -1;
        Wars.Clear();
        if (clearStore) store.Clear();
        RecalculateStats();
        Changed?.Invoke();
    }
}
