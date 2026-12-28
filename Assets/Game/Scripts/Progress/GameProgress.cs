using System;
using UnityEngine;

/// <summary>
/// シーン内の進行・報酬・セーブを束ねる部品。
/// 純C#の ProgressState を持ち、水庭・戦い・物語・体力・剣戟・着せ替えとつなぐ。
/// 3D モデルや UI は、この部品のイベントや State を購読するだけで後付けできる。
/// </summary>
[DefaultExecutionOrder(120)]   // Garden(110) などの Start 完了後にセーブ状態をシーンへ復元する
public class GameProgress : MonoBehaviour
{
    public static GameProgress I { get; private set; }

    public PlayerController player;
    public Duel duel;
    public Garden garden;
    public Story story;
    public Wardrobe wardrobe;
    [Tooltip("false にすると保存先へ読み書きせず、メモリ上だけで動かす")]
    public bool persist = true;
    [Tooltip("加護・衣装の解放・収集物を使うか。false なら、進み具合と戦績の保存だけが働く")]
    public bool rewards = false;

    public ProgressState State { get; private set; }
    public float FightTime { get; private set; }
    public int FightHits { get; private set; }

    float baseMaxHealth = 100;
    bool trackingFight, subscribed;

    void Awake()
    {
        I = this;
        if (player && player.GetComponent<Health>() is Health h) baseMaxHealth = h.max;
        bool usePrefs = persist && !Application.isBatchMode;
        Bind(Fresh(usePrefs ? (ISaveStore)new PrefsStore() : new MemoryStore()), load: usePrefs);
    }

    void Start()
    {
        Subscribe();
        ApplyToScene(restoreWorld: true, healDelta: true);
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (I == this) I = null;
    }

    void Update()
    {
        if (!trackingFight) return;
        if (story && story.Talking) return;
        if (Time.timeScale <= 0) return;
        FightTime += Time.deltaTime;
    }

    /// <summary>このゲームで使う設定の、まっさらな状態。報酬を使わないときは、定義を空にして何も付かないようにする</summary>
    public ProgressState Fresh(ISaveStore store) => new ProgressState(store, rewards ? null : new ProgressCatalog());

    /// <summary>保存先や状態を差し替える(自動テストやセーブスロット切替用)</summary>
    public void Bind(ProgressState next, bool load = false)
    {
        if (State != null) State.StatsChanged -= OnStatsChanged;
        State = next ?? Fresh(new MemoryStore());
        State.StatsChanged += OnStatsChanged;
        if (load) State.Load();
        if (subscribed) ApplyToScene(restoreWorld: load, healDelta: load);
    }

    /// <summary>自動テスト用: 実セーブを汚さず、メモリ上の初期状態で始め直す</summary>
    public void UseMemoryStore(bool reset = true)
    {
        persist = false;
        Bind(Fresh(new MemoryStore()), load: false);
        if (reset) ResetFightTracking();
        ApplyToScene(restoreWorld: false, healDelta: false);
    }

    /// <summary>収集物を取得する(RelicSpot や外部スクリプトから呼ぶ)</summary>
    public bool CollectRelic(string id) => State != null && State.CollectRelic(id);

    /// <summary>現在の進行状態をシーン内の各部品へ反映する</summary>
    public void ApplyToScene(bool restoreWorld, bool healDelta)
    {
        if (State == null) return;
        ApplyStats(State.Stats, healDelta);
        if (restoreWorld && garden)
        {
            var stage = SavedGardenStage();
            if (stage > garden.Now) garden.RestoreStage(stage);
        }
        if (wardrobe && !wardrobe.CanWear(wardrobe.worn))
        {
            for (int i = 0; i < wardrobe.looks.Length; i++)
                if (wardrobe.CanWear(i)) { wardrobe.SetOutfit(i); break; }
        }
        foreach (var spot in FindObjectsByType<RelicSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            spot.Sync();
    }

    Garden.Stage SavedGardenStage()
    {
        if (State.HasFlag(ProgressCatalog.FlagGardenLit)) return Garden.Stage.Lit;
        if (State.HasFlag(ProgressCatalog.FlagGardenSolved)) return Garden.Stage.Solved;
        if (State.HasFlag(ProgressCatalog.FlagGardenCrossed)) return Garden.Stage.Crossed;
        return Garden.Stage.Unmet;
    }

    void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;
        if (garden) garden.StageChanged += OnGardenStage;
        if (duel) duel.PhaseChanged += OnDuelPhase;
        if (duel && duel.pack) duel.pack.Cleared += OnKoyoCleared;
        if (story) story.SceneFinished += OnStoryFinished;
        if (player && player.Combat) player.Combat.Received += OnCombatReceived;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (State != null) State.StatsChanged -= OnStatsChanged;
        if (garden) garden.StageChanged -= OnGardenStage;
        if (duel) duel.PhaseChanged -= OnDuelPhase;
        if (duel && duel.pack) duel.pack.Cleared -= OnKoyoCleared;
        if (story) story.SceneFinished -= OnStoryFinished;
        if (player && player.Combat) player.Combat.Received -= OnCombatReceived;
    }

    void OnStatsChanged(PlayerStats stats) => ApplyStats(stats, healDelta: true);

    void ApplyStats(in PlayerStats stats, bool healDelta)
    {
        if (!player) return;
        var combat = player.Combat ? player.Combat : player.GetComponent<PlayerCombat>();
        if (combat) combat.ApplyStats(stats);
        var health = combat && combat.Health ? combat.Health : player.GetComponent<Health>();
        if (health) health.SetMax(baseMaxHealth + stats.maxHealthBonus, healDelta);
    }

    void OnGardenStage(Garden.Stage stage)
    {
        if (State == null) return;
        if (stage >= Garden.Stage.Crossed) State.SetFlag(ProgressCatalog.FlagGardenCrossed);
        if (stage >= Garden.Stage.Solved) State.SetFlag(ProgressCatalog.FlagGardenSolved);
        if (stage >= Garden.Stage.Lit) State.SetFlag(ProgressCatalog.FlagGardenLit);
    }

    void OnKoyoCleared() => State?.SetFlag(ProgressCatalog.FlagKoyoCleared);

    void OnStoryFinished(string scene)
    {
        if (!string.IsNullOrEmpty(scene)) State?.SetFlag("story." + scene);
    }

    void OnDuelPhase(Duel.Phase phase)
    {
        if (phase == Duel.Phase.Fight)
        {
            FightTime = 0;
            FightHits = 0;
            trackingFight = true;
            return;
        }
        if (phase == Duel.Phase.Won && trackingFight)
        {
            trackingFight = false;
            State?.RecordVictory(FightTime, FightHits);
            return;
        }
        if (phase == Duel.Phase.Quiet || phase == Duel.Phase.Lost || phase == Duel.Phase.Retry)
            trackingFight = false;
    }

    void OnCombatReceived(HitResult result)
    {
        if (trackingFight && result == HitResult.Hit) FightHits++;
    }

    void ResetFightTracking()
    {
        trackingFight = false;
        FightTime = 0;
        FightHits = 0;
    }
}
