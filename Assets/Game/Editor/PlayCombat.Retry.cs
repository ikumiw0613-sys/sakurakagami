// やり直しと設定画面の自動テスト (PlayCombat.Run -retry)。-shots で敗北・設定・やり直しを撮影
using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
public static partial class PlayCombat
{
    // 負けてからやり直し、何もせず立っている。画面が明けてから、敵が技を出すまでと、初めて傷つくまでの秒数を測る
    static IEnumerable<int> Again(string name, int seed, bool shots)
    {
        Random.InitState(seed);
        p.Combat.Health.TakeDamage(new Damage { amount = 999, source = fox.gameObject });
        yield return 110;
        if (shots) foreach (var w in Settings(name)) yield return w;
        duel.Again();
        float seen = -1, strike = -1, hurt = -1;
        for (int i = 0; i < 900 && hurt < 0; i++)
        {
            yield return 1;
            if (seen < 0) { if (duel.Now != Duel.Phase.Retry && duel.Now != Duel.Phase.Lost) { seen = Time.time; if (shots) Shot(name + "_again"); } continue; }
            bool act = false;
            foreach (var k in Herd.members) act |= k.Attacking;
            act |= fox.Now == FoxBoss.Act.Sweep || fox.Now == FoxBoss.Act.Charge || fox.Now == FoxBoss.Act.Fire;
            if (strike < 0 && act) strike = Time.time - seen;
            if (Hp < 100) hurt = Time.time - seen;
        }
        Check($"{name} {seed}: 画面が明けてから間があり、そのあとは攻めてくる", seen > 0 && strike > .8f && hurt > 1.3f, $"技まで {strike:F2}秒 被弾まで {hurt:F2}秒");
    }

    // 敗北の画面で止めると、戦いの表示だけが消え、再開すると戻る
    static IEnumerable<int> Settings(string name)
    {
        var hud = duel.hud;
        var front = hud.transform.Find("表示").GetComponent<CanvasGroup>();
        var word = Guide("言葉");
        Shot(name + "_lost");
        bool shown = front.alpha == 1 && Guide("案内").enabled && word.color.a > .5f && word.GetComponent<Outline>();
        float fade = hud.Fade;
        p.Session.Begin();
        yield return 2;
        p.Session.Pause();
        yield return 3;
        Shot(name + "_paused");
        Check(name + ": 敗北中に止めると、文字と体力が隠れる", shown && front.alpha == 0 && hud.Fade >= fade && duel.Now == Duel.Phase.Lost, $"{shown} {front.alpha} 暗転 {hud.Fade:F2} {duel.Now}");
        p.Session.Begin();
        bool settling = p.Session.Settling;
        yield return 3;
        Check(name + ": 再開すると戻り、勝手にやり直さない", front.alpha == 1 && duel.Now == Duel.Phase.Lost && settling, $"{front.alpha} {duel.Now} {settling}");
        for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < .5f;) yield return 1;   // 実時間で数える
        Check(name + ": 視点の読み捨ては、すぐ終わる", !p.Session.Settling, "");
    }

    static IEnumerator<int> Retry()
    {
        yield return 60;
        Find();
        yield return 20;
        Herd.Settle();
        p.Motor.Warp(new Vector3(-1.5f, .05f, -1.5f));
        for (int i = 0; i < 200 && duel.Now != Duel.Phase.Skirmish; i++) yield return 1;
        yield return 60;
        Check("小妖戦が始まる", duel.Now == Duel.Phase.Skirmish, $"{duel.Now}");
        for (int s = 1; s <= 4; s++) foreach (var w in Again("小妖", s, s == 1)) yield return w;
        p.Combat.Revive();
        p.Motor.Warp(new Vector3(-4, 20, 72));
        for (int i = 0; i < 500 && duel.Now != Duel.Phase.Quiet; i++) yield return 1;
        Herd.Dismiss();
        p.Motor.Warp(new Vector3(6, .1f, 9));
        for (int i = 0; i < 600 && duel.Now != Duel.Phase.Fight; i++) yield return 1;
        yield return 60;
        Check("妖狐戦が始まる", duel.Now == Duel.Phase.Fight, $"{duel.Now} {fox.Now}");
        for (int s = 1; s <= 6; s++) foreach (var w in Again("妖狐", s, s == 1)) yield return w;
    }
}
