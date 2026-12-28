using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>加護1つ分の補正値(すべて加算。0 が変化なし)</summary>
[Serializable]
public struct BlessingBonus
{
    public float maxHealth;     // 最大体力の加算
    public float damageRate;    // 斬撃ダメージ倍率の加算 (0.10 = +10%)
    public float postureRate;   // 霊障削り倍率の加算 (0.15 = +15%)
    public float startCrest;    // 戦闘開始・やり直し時の初期桜の紋
    public float crestGainRate; // 桜の紋のたまりやすさ倍率の加算 (0.20 = +20%)
    public float parryWindow;   // 弾き受付時間の延長 (秒)
    public float healBonus;     // 完全弾き・見切り時の回復量加算
}

/// <summary>獲得済みの加護を合算した、つぐみの現在補正。未獲得時はすべて既定値(等倍・加算0)になる</summary>
[Serializable]
public struct PlayerStats
{
    public float maxHealthBonus;
    public float damageScale;
    public float postureScale;
    public float startCrest;
    public float crestGainScale;
    public float parryBonus;
    public float healBonus;

    public static PlayerStats Base => new PlayerStats
    {
        maxHealthBonus = 0,
        damageScale = 1,
        postureScale = 1,
        startCrest = 0,
        crestGainScale = 1,
        parryBonus = 0,
        healBonus = 0,
    };

    public PlayerStats Add(in BlessingBonus b) => new PlayerStats
    {
        maxHealthBonus = Mathf.Max(0, maxHealthBonus + b.maxHealth),
        damageScale = Mathf.Max(.25f, damageScale + b.damageRate),
        postureScale = Mathf.Max(.25f, postureScale + b.postureRate),
        startCrest = Mathf.Clamp(startCrest + b.startCrest, 0, PlayerCombat.CrestMost),
        crestGainScale = Mathf.Max(.25f, crestGainScale + b.crestGainRate),
        parryBonus = Mathf.Clamp(parryBonus + b.parryWindow, 0, .20f),
        healBonus = Mathf.Max(0, healBonus + b.healBonus),
    };
}

/// <summary>加護・報酬の定義</summary>
public sealed class RewardDef
{
    public string Id { get; }
    public string Title { get; }
    public string Summary { get; }
    public BlessingBonus Bonus { get; }
    /// <summary>同時に解放する衣装ID(なければ空)</summary>
    public string UnlockOutfitId { get; }

    public RewardDef(string id, string title, string summary, BlessingBonus bonus, string unlockOutfitId = null)
    {
        Id = id;
        Title = title;
        Summary = summary;
        Bonus = bonus;
        UnlockOutfitId = unlockOutfitId ?? "";
    }
}

/// <summary>収集物(記憶のひとひら等)の定義。3D見た目や配置は RelicSpot 側で自由に差し替えられる</summary>
public sealed class RelicDef
{
    public string Id { get; }
    public string Title { get; }
    public string Line { get; }
    public string StoryScene { get; }

    public RelicDef(string id, string title, string line, string storyScene = null)
    {
        Id = id;
        Title = title;
        Line = line;
        StoryScene = storyScene ?? "";
    }
}

/// <summary>
/// 進行フラグ・収集物・報酬の定義一覧。
/// 3D モデルや新エリアが増えたときは、ここに ID と定義を足すだけでセーブ・強化・解放が連動する。
/// </summary>
public sealed class ProgressCatalog
{
    // 進行フラグの標準ID
    public const string FlagGardenCrossed = "garden.crossed";
    public const string FlagGardenSolved = "garden.solved";
    public const string FlagGardenLit = "garden.lit";
    public const string FlagKoyoCleared = "koyo.cleared";
    public const string FlagFoxBeaten = "fox.beaten";

    // 加護の標準ID
    public const string BlessingOldMirror = "blessing.old_mirror";
    public const string BlessingFoxPromise = "blessing.fox_promise";
    public const string BlessingMemoryBloom = "blessing.memory_bloom";

    // 収集物(記憶のひとひら)の標準ID
    public const string RelicTorii = "memory.torii";
    public const string RelicGarden = "memory.garden";
    public const string RelicShrine = "memory.shrine";

    // 追加衣装の解放ID(0=旅の服・1=桜の和装は初期解放。2着目以降の解放条件に使える)
    public const string OutfitFoxGrace = "outfit.fox_grace";

    readonly Dictionary<string, RewardDef> rewards = new Dictionary<string, RewardDef>(StringComparer.Ordinal);
    readonly Dictionary<string, RelicDef> relics = new Dictionary<string, RelicDef>(StringComparer.Ordinal);
    readonly List<RewardDef> rewardOrder = new List<RewardDef>();
    readonly List<RelicDef> relicOrder = new List<RelicDef>();

    public IReadOnlyList<RewardDef> Rewards => rewardOrder;
    public IReadOnlyList<RelicDef> Relics => relicOrder;

    public ProgressCatalog Register(RewardDef def)
    {
        if (def == null || string.IsNullOrWhiteSpace(def.Id)) return this;
        if (!rewards.ContainsKey(def.Id)) rewardOrder.Add(def);
        rewards[def.Id] = def;
        return this;
    }

    public ProgressCatalog Register(RelicDef def)
    {
        if (def == null || string.IsNullOrWhiteSpace(def.Id)) return this;
        if (!relics.ContainsKey(def.Id)) relicOrder.Add(def);
        relics[def.Id] = def;
        return this;
    }

    public bool TryGetReward(string id, out RewardDef def)
    {
        if (string.IsNullOrWhiteSpace(id)) { def = null; return false; }
        return rewards.TryGetValue(id, out def);
    }

    public bool TryGetRelic(string id, out RelicDef def)
    {
        if (string.IsNullOrWhiteSpace(id)) { def = null; return false; }
        return relics.TryGetValue(id, out def);
    }

    public static ProgressCatalog CreateDefault()
    {
        var c = new ProgressCatalog();
        c.Register(new RewardDef(
            BlessingOldMirror,
            "古鏡の加護",
            "忘れられた参道の祠を灯した証。最大体力+20、霊障削り+15%、初期の桜の紋+1。",
            new BlessingBonus { maxHealth = 20, postureRate = .15f, startCrest = 1 }
        ));
        c.Register(new RewardDef(
            BlessingFoxPromise,
            "白面の約束",
            "白面の妖狐を鎮めた証。攻撃力+10%、完全弾き・見切り時の回復+4。",
            new BlessingBonus { damageRate = .10f, healBonus = 4 },
            OutfitFoxGrace
        ));
        c.Register(new RewardDef(
            BlessingMemoryBloom,
            "桜記憶の開花",
            "記憶のひとひらをすべて集めた証。桜の紋のたまりやすさ+20%、弾き受付+0.03秒、初期の桜の紋+1。",
            new BlessingBonus { crestGainRate = .20f, parryWindow = .03f, startCrest = 1 }
        ));

        c.Register(new RelicDef(RelicTorii, "大鳥居の記憶", "赤い柱の下で、誰かの袖を引いた気がする。"));
        c.Register(new RelicDef(RelicGarden, "水庭の記憶", "水面だけの橋を、怖がらずに渡った夜があった。"));
        c.Register(new RelicDef(RelicShrine, "本殿の記憶", "約束は、桜が散りきる前に交わしたはずだ。"));
        return c;
    }
}
