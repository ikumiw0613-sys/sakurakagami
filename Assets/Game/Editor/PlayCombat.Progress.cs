// 進行・報酬・セーブ土台の自動テスト (PlayCombat.Run -progress)
using System.Collections.Generic;
using UnityEngine;

public static partial class PlayCombat
{
    static IEnumerator<int> Progress()
    {
        // ---- Part A: 純C#ロジックの単体テスト
        UnitProgress();

        // ---- Part B: シーン結合テスト
        yield return 60;
        Find();
        var gp = GameProgress.I;
        garden = Object.FindFirstObjectByType<Garden>();
        var w = p.GetComponent<Wardrobe>();
        if (!p.Session.Playing) p.Session.Begin();
        yield return 20;

        Check("シーンに GameProgress が配線されている", gp && gp.player == p && gp.duel == duel && gp.garden == garden && gp.wardrobe == w, $"{gp != null}");
        Check("初期状態の能力は既定値どおり", p.Combat.Health.max == 100 && p.Combat.DamageScale == 1 && p.Combat.PostureScale == 1 && p.Combat.StartCrest == 0, $"hp {p.Combat.Health.max} dmg {p.Combat.DamageScale}");

        // いまのゲームは報酬なし: 水庭も妖狐も果たした保存を読んでも、強さと衣装は変わらず、進み具合と戦績だけが戻る
        var plainStore = new MemoryStore();
        var earned = new ProgressState(plainStore);   // 報酬ありだったころの保存
        earned.SetFlag(ProgressCatalog.FlagGardenCrossed);
        earned.CollectRelic(ProgressCatalog.RelicTorii);
        earned.RecordVictory(40, 2);
        var plain = gp.Fresh(plainStore);
        gp.Bind(plain, load: true);
        plain.SetFlag(ProgressCatalog.FlagGardenLit);
        plain.RecordVictory(30, 1);
        Check("報酬は切ってあり、加護・収集物・能力の変化がない",
            !gp.rewards && plain.BlessingCount == 0 && plain.RelicCount == 0 && !plain.CollectRelic(ProgressCatalog.RelicGarden) &&
            p.Combat.Health.max == 100 && p.Combat.DamageScale == 1 && p.Combat.PostureScale == 1 && p.Combat.StartCrest == 0 && p.Combat.HealBonus == 0 && p.Combat.ParryBonus == 0 && p.Combat.CrestGainScale == 1,
            $"加護 {plain.BlessingCount} hp {p.Combat.Health.max} dmg {p.Combat.DamageScale}");
        var again = gp.Fresh(plainStore);
        again.Load();
        Check("報酬なしでも、進み具合と戦績は保存される", again.Wins == 2 && again.BestHits == 1 && Mathf.Abs(again.BestTime - 30) < .01f && again.HasFlag(ProgressCatalog.FlagGardenLit) && again.HasFlag(ProgressCatalog.FlagFoxBeaten), $"wins {again.Wins} hits {again.BestHits}");
        Check("保存から水庭の姿が戻る", garden.Now == Garden.Stage.Crossed && garden.Bridge.Done, $"{garden.Now}");

        // ここから下は、報酬の仕組みそのものの確認(いまのゲームでは使わない)
        // 水庭クリア → 古鏡の加護 → 最大体力+20・霊障+15%・初期紋+1
        var store = new MemoryStore();
        gp.Bind(new ProgressState(store), load: false);
        p.Combat.Health.TakeDamage(new Damage { amount = 25 });
        float hpBefore = p.Combat.Health.Current;
        garden.RestoreStage(Garden.Stage.Solved);   // 祠の手前まで進め、祠だけ正規に踏んで発火を見る
        Check("RestoreStage で橋・灯籠・結び紐とプレイヤー灯りが復元される",
            garden.Now == Garden.Stage.Solved && garden.Bridge.Done && garden.far[0].lit == 1 && !garden.cord.gameObject.activeSelf &&
            System.Array.IndexOf(p.Effects.lamps, garden.far[0].at) >= 0,
            $"{garden.Now} {garden.Bridge.Done} {garden.far[0].lit}");
        p.Motor.Warp(garden.shrineFront + new Vector3(2.4f, .05f, 0));
        yield return 15;
        foreach (var x in Go(garden.shrineFront.x, garden.shrineFront.z)) yield return x;
        yield return 10;
        Check("水庭の祠でフラグと古鏡の加護が付く", garden.Now == Garden.Stage.Lit && gp.State.HasFlag(ProgressCatalog.FlagGardenLit) && gp.State.HasBlessing(ProgressCatalog.BlessingOldMirror), $"{garden.Now} blessings {gp.State.BlessingCount}");
        Check("最大体力が増え、増えた分だけ現在体力も伸びる", Mathf.Abs(p.Combat.Health.max - 120) < .01f && Mathf.Abs(p.Combat.Health.Current - (hpBefore + 20)) < .01f, $"max {p.Combat.Health.max} cur {p.Combat.Health.Current}");
        Check("霊障倍率と初期紋が剣戟へ反映される", Mathf.Abs(p.Combat.PostureScale - 1.15f) < .001f && Mathf.Abs(p.Combat.StartCrest - 1) < .001f, $"posture {p.Combat.PostureScale:F2} crest {p.Combat.StartCrest}");

        // やり直し・戦闘開始時に初期桜の紋が灯る
        p.Combat.Revive();
        Check("Revive で初期の桜の紋が灯る", Mathf.Abs(p.Combat.Crest - 1) < .001f && Mathf.Abs(p.Combat.Health.Current - 120) < .01f, $"crest {p.Combat.Crest} hp {p.Combat.Health.Current}");

        // RelicSpot: 近づいて拾う・取得済みは非表示・3つ揃うと桜記憶の開花
        var spotObj = new GameObject("TestRelic");
        var visual = new GameObject("Visual");
        visual.transform.SetParent(spotObj.transform, false);
        var spot = spotObj.AddComponent<RelicSpot>();
        spot.relicId = ProgressCatalog.RelicTorii;
        spot.visual = visual;
        spot.radius = 1.6f;
        spot.transform.position = new Vector3(-4, .05f, -6);
        p.Motor.Warp(new Vector3(-4, .05f, -9));
        yield return 10;
        Check("遠い間は拾われない", !spot.Collected && visual.activeSelf && !gp.State.HasRelic(ProgressCatalog.RelicTorii), $"{spot.Collected}");
        p.Motor.Warp(new Vector3(-4, .05f, -6.2f));
        yield return 6;
        Check("近づくと RelicSpot が自動取得され見た目が消える", spot.Collected && !visual.activeSelf && gp.State.HasRelic(ProgressCatalog.RelicTorii), $"{spot.Collected} active {visual.activeSelf}");
        gp.CollectRelic(ProgressCatalog.RelicGarden);
        gp.CollectRelic(ProgressCatalog.RelicShrine);
        Check("記憶3つで桜記憶の開花が発動し戦闘補正へ反映", gp.State.HasBlessing(ProgressCatalog.BlessingMemoryBloom) && Mathf.Abs(p.Combat.StartCrest - 2) < .001f && Mathf.Abs(p.Combat.CrestGainScale - 1.2f) < .001f && Mathf.Abs(p.Combat.ParryBonus - .03f) < .001f, $"crest {p.Combat.StartCrest} gain {p.Combat.CrestGainScale:F2} parry {p.Combat.ParryBonus:F3}");
        Object.Destroy(spotObj);

        // 妖狐撃破 → 戦績・白面の約束・衣装解放・ダメージ倍率の実測
        Face(1.0f);
        duel.Rematch();   // Phase.Quiet からは始まらないので普通に近づいて開始する
        p.Motor.Warp(new Vector3(6, .1f, 9));
        fox.Passive = true;
        for (int i = 0; i < 180 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        yield return 75;   // Revive 直後の1秒無敵が明けてから被弾を計測する
        Check("戦闘開始時に初期紋が灯る", duel.Now == Duel.Phase.Fight && p.Combat.Crest >= 2, $"{duel.Now} crest {p.Combat.Crest}");
        // 被弾を1回入れてから撃破
        var hitRes = p.Combat.Receive(new Damage { amount = 10, point = P + Vector3.up, direction = Vector3.back, source = fox.gameObject });
        Check("戦闘中の被弾が記録対象になる", hitRes == HitResult.Hit && gp.FightHits == 1, $"{hitRes} hits {gp.FightHits}");
        yield return 10;
        for (int i = 0; i < 1500 && duel.Now != Duel.Phase.Won; i++)
        {
            p.Combat.Protect(1);
            fox.TakeDamage(new Damage { amount = 99999, point = fox.LockPoint, direction = Vector3.forward, source = p.gameObject });
            yield return 1;
        }
        yield return 10;
        Check("妖狐撃破で勝利数・被弾数・白面の約束・衣装解放が保存される",
            gp.State.Wins == 1 && gp.State.BestHits == 1 && gp.State.BestTime > 0 &&
            gp.State.HasBlessing(ProgressCatalog.BlessingFoxPromise) &&
            gp.State.IsOutfitUnlocked(ProgressCatalog.OutfitFoxGrace) &&
            store.Saves > 0,
            $"wins {gp.State.Wins} hits {gp.State.BestHits} time {gp.State.BestTime:F2} saves {store.Saves}");

        // 攻撃+10%・霊障+15% が実際の斬撃に効いているか確かめる
        Face(1.0f);
        yield return 10;
        p.Combat.Draw(false);
        float foxHp = fox.Health, foxPos = fox.Posture;
        p.Controls.script.attack = true;
        yield return 1;
        p.Controls.script.attack = false;
        yield return 25;
        float dmgDone = foxHp - fox.Health, posDone = foxPos - fox.Posture;
        Check("加護の攻撃・霊障倍率が斬撃へ実反映される", Mathf.Abs(dmgDone - 22f) < .2f && Mathf.Abs(posDone - 3.45f) < .2f, $"dmg {dmgDone:F2} posture {posDone:F2}");

        // Wardrobe の解放ロック連携
        var savedIds = w.unlockIds;
        w.unlockIds = new[] { "", "outfit.test_locked" };
        w.SetOutfit(0);
        w.SetOutfit(1);
        bool blocked = w.worn == 0 && !w.CanWear(1);
        gp.State.UnlockOutfit("outfit.test_locked");
        w.SetOutfit(1);
        bool unlocked = w.worn == 1 && w.CanWear(1);
        w.unlockIds = savedIds;
        Check("Wardrobe が解放状態に従って着替えを制御する", blocked && unlocked, $"blocked {blocked} unlocked {unlocked}");

        // セーブ読み込みによる水庭・能力・最大体力の満タン復元確認
        gp.UseMemoryStore(true);
        p.Combat.Health.Restore();   // 100/100 に戻してから、古鏡の加護ありセーブを読み込む
        var reloaded = new ProgressState(store);
        gp.Bind(reloaded, load: true);
        Check("保存データから再読込しても進行・能力・満タン体力が復元される",
            gp.State.Wins == 1 && gp.State.HasFlag(ProgressCatalog.FlagGardenLit) &&
            gp.State.HasBlessing(ProgressCatalog.BlessingOldMirror) &&
            gp.State.HasBlessing(ProgressCatalog.BlessingFoxPromise) &&
            gp.State.HasBlessing(ProgressCatalog.BlessingMemoryBloom) &&
            Mathf.Abs(p.Combat.Health.max - 120) < .01f &&
            Mathf.Abs(p.Combat.Health.Current - 120) < .01f &&
            Mathf.Abs(p.Combat.DamageScale - 1.10f) < .001f,
            $"wins {gp.State.Wins} hp {p.Combat.Health.Current}/{p.Combat.Health.max} dmg {p.Combat.DamageScale:F2}");
    }

    static void UnitProgress()
    {
        var store = new MemoryStore();
        var s = new ProgressState(store);

        Check("単体: 初期補正は等倍・加算0",
            s.Stats.maxHealthBonus == 0 && s.Stats.damageScale == 1 && s.Stats.postureScale == 1 &&
            s.Stats.startCrest == 0 && s.Stats.crestGainScale == 1 && s.Stats.parryBonus == 0 && s.Stats.healBonus == 0,
            $"dmg {s.Stats.damageScale}");

        bool f1 = s.SetFlag(ProgressCatalog.FlagGardenCrossed);
        bool f2 = s.SetFlag(ProgressCatalog.FlagGardenCrossed);
        Check("単体: フラグは冪等で重複保存しない", f1 && !f2 && s.HasFlag(ProgressCatalog.FlagGardenCrossed) && store.Saves == 1, $"{f1} {f2} saves {store.Saves}");

        Check("単体: 未知の収集物・加護は安全に拒否する", !s.CollectRelic("memory.unknown") && !s.GrantBlessing("blessing.unknown"), "");

        int blessingEvents = 0;
        s.BlessingGranted += _ => blessingEvents++;
        s.SetFlag(ProgressCatalog.FlagGardenLit);
        Check("単体: 水庭クリアで古鏡の加護が自動付与される",
            s.HasBlessing(ProgressCatalog.BlessingOldMirror) && blessingEvents == 1 &&
            Mathf.Abs(s.Stats.maxHealthBonus - 20) < .001f && Mathf.Abs(s.Stats.postureScale - 1.15f) < .001f && Mathf.Abs(s.Stats.startCrest - 1) < .001f,
            $"events {blessingEvents} max+{s.Stats.maxHealthBonus}");

        s.CollectRelic(ProgressCatalog.RelicTorii);
        s.CollectRelic(ProgressCatalog.RelicGarden);
        bool before3 = s.HasBlessing(ProgressCatalog.BlessingMemoryBloom);
        s.CollectRelic(ProgressCatalog.RelicShrine);
        Check("単体: 記憶3つで桜記憶の開花が自動付与され合算される",
            !before3 && s.HasBlessing(ProgressCatalog.BlessingMemoryBloom) &&
            Mathf.Abs(s.Stats.startCrest - 2) < .001f && Mathf.Abs(s.Stats.crestGainScale - 1.2f) < .001f && Mathf.Abs(s.Stats.parryBonus - .03f) < .001f,
            $"crest {s.Stats.startCrest} gain {s.Stats.crestGainScale:F2}");

        s.RecordVictory(42.5f, 3);
        s.RecordVictory(60.0f, 5);
        s.RecordVictory(31.2f, 0);
        Check("単体: 勝利記録はベスト値だけ更新し報酬・衣装を解放する",
            s.Wins == 3 && Mathf.Abs(s.BestTime - 31.2f) < .01f && s.BestHits == 0 &&
            s.HasBlessing(ProgressCatalog.BlessingFoxPromise) && s.IsOutfitUnlocked(ProgressCatalog.OutfitFoxGrace),
            $"wins {s.Wins} time {s.BestTime:F1} hits {s.BestHits}");

        var s2 = new ProgressState(store);
        s2.Load();
        Check("単体: JSON 保存と復元が完全一致する",
            s2.Wins == 3 && Mathf.Abs(s2.BestTime - 31.2f) < .01f && s2.BestHits == 0 &&
            s2.FlagCount == s.FlagCount && s2.RelicCount == 3 && s2.BlessingCount == 3 &&
            Mathf.Abs(s2.Stats.damageScale - 1.10f) < .001f && Mathf.Abs(s2.Stats.healBonus - 4) < .001f,
            $"b {s2.BlessingCount} r {s2.RelicCount} dmg {s2.Stats.damageScale:F2}");

        // 破損データ・不正値の耐性
        var badStore = new MemoryStore();
        badStore.Save("{broken json!!!");
        var sBad = new ProgressState(badStore);
        sBad.Load();
        Check("単体: 破損JSONでも落ちず初期状態へ丸める", sBad.Wins == 0 && sBad.BestHits == -1 && sBad.BlessingCount == 0, "");

        badStore.Save("{\"version\":0,\"flags\":[\"garden.lit\",\"garden.lit\",\"\"],\"relics\":[\"unknown\"],\"wins\":-5,\"bestTime\":-10,\"bestHits\":-9}");
        sBad.Load();
        Check("単体: 不正値・重複・未知IDを正規化して整合を保つ",
            sBad.Wins == 0 && sBad.BestTime == 0 && sBad.BestHits == -1 && sBad.FlagCount == 1 && sBad.RelicCount == 0 && sBad.HasBlessing(ProgressCatalog.BlessingOldMirror),
            $"flags {sBad.FlagCount} blessings {sBad.BlessingCount}");

        s2.Reset(clearStore: true);
        Check("単体: Reset で全状態と保存先が消える", s2.Wins == 0 && s2.FlagCount == 0 && s2.Stats.damageScale == 1 && store.Load() == null, "");

        // 実 PlayerPrefs (テスト専用キー) での往復確認
        const string TestKey = "sk_save_test_progress";
        var prefs = new PrefsStore(TestKey);
        prefs.Clear();
        try
        {
            var p1 = new ProgressState(prefs);
            p1.SetFlag(ProgressCatalog.FlagGardenLit);
            p1.CollectRelic(ProgressCatalog.RelicTorii);
            var p2 = new ProgressState(prefs);
            p2.Load();
            Check("単体: PlayerPrefs 保存と復元が動く", p2.HasFlag(ProgressCatalog.FlagGardenLit) && p2.HasRelic(ProgressCatalog.RelicTorii) && p2.HasBlessing(ProgressCatalog.BlessingOldMirror), "");
        }
        finally
        {
            prefs.Clear();
        }
    }
}
