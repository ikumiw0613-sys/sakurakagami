// 第三章の自動テスト(第九幕〜第十一幕)。羅刹との戦い方と、しくじったときの道
//   siege … 再戦の二つの結末、弁当の失敗とやり直し、前夜の保存、前の段階の保存からの続き  king … 一拍(早い・遅い・合う)、倒れたとき、落ちたとき、必ず一騎打ち、討伐の記録
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
using Map = HyakkiMap; using Maku = HyakkiStory.Maku;
public static partial class HyakkiTest
{
    /// <summary>一拍で、二度目の鏡転を入れる時刻(秒)。負なら入れない</summary>
    static float second = 1.8f;
    static void Ogre(RasetsuBoss b, Vector3 away)
    {
        var c = p.Controls; var at = b.transform.position; string now = b.Doing.Split(' ').Last(); bool mirror = p.Combat.Mirror.Count > 0; float far = away.magnitude;
        if (b.Breath >= 0) { if (second >= 0 && b.Breath > second) c.script.flip = tick % 4 == 0; return; }
        if (b.Shape == RasetsuBoss.Form.Beat)
        {
            if (now == "影を待つ") { c.script.anchor = tick % 30 == 0; return; }
            if (now == "四つ目") { if (b.ActTime > .6f) c.script.flip = tick % 6 == 0; return; }
            if (now is "拳" or "殴る") { c.script.guardHeld = true; return; }
            var m = p.Combat.Mirror.Latest; if (m && Off(m.transform.position) < 3) Push(Map.Top5 - m.transform.position + Vector3.right * .1f, false); return;
        }
        if (b.Danger) { Push(away.magnitude < .3f ? Vector3.forward : Map.Top5 - P + away.normalized * 2, true); c.script.step = tick % 30 == 0; return; }
        bool big = now is "横薙ぎ" or "振り下ろし" or "四打目" or "刺さった金棒";
        if (big && mirror && b.ActTime > .45f && p.Combat.Mirror.Latest && Off(p.Combat.Mirror.Latest.transform.position) > 1.5f) { c.script.flip = tick % 6 == 0; return; }
        if (big || now is "拳" or "読む") { c.script.guardHeld = true; return; }
        if (!mirror && tick % 40 == 0) { c.script.anchor = true; return; }
        var own = p.Combat.Mirror.Latest; if (own && Off(own.transform.position) < 2.6f) { var side = Map.Top5 - own.transform.position; side.y = 0; if (side.magnitude < 1) side = Vector3.forward; Push(side, true); return; }   // 影から離れておくと、入れ替わりで避けられる
        if (far > 2.6f) Push(-away, far > 5); else Blade(at);
    }

    static bool Flagged(string n) => GameProgress.I.State.HasFlag("ch3.act." + n);
    /// <summary>幕を遊ぶ。done になるか、幕が変わるまで。act を渡すと、いつもの手の代わりに使う</summary>
    static IEnumerator<int> Acting(Func<bool> done, float most = 200, Func<bool> hold = null) { var a = o.Now; stuck = 0; for (float t = clock; !done() && o.Now == a && clock - t < most;) { tick++; Release(); p.Controls.script.finish = false; if (hold == null || !hold()) Act(); yield return 1; } Release(); p.Controls.script.finish = false; }

    static IEnumerator<int> Siege9()
    {
        pump = true;
        // 再戦: 合図に合わせた結末と、遅れた結末。どちらも同じ敗北へ進む
        foreach (bool good in new[] { true, false })
        {
            GameProgress.I.State.ClearFlags("ch3.act.sleeve."); o.Jump("Rematch"); yield return 5; yield return Do(Acting(() => false, 260, () => !good && o.Goal == "flipSleeve")); yield return 5;
            Check($"再戦({(good ? "間に合う" : "間に合わない")})は、どちらでも次へ進む", o.Now == Maku.Mud && Flagged("sleeve.reached") == good && Flagged("sleeve.caught") == !good && o.Retries == 0, $"{o.Now}");
        }
        // 弁当: 影を受け止める所に置かないと、やり直しになる
        o.Jump("Lunch"); yield return 5; int r = o.Retries; yield return Do(Acting(() => o.Retries > r, 90, () => { if (o.Goal == "anchorLunch" && !o.Busy) { p.Controls.script.anchor = tick % 30 == 0; return true; } return false; })); Check("影の場所が違うと、網に掛かってやり直し", o.Retries == r + 1 && o.Now == Maku.Lunch);
        yield return Do(Until(() => o.Goal == "anchorLunch" && !Busy, 20)); yield return Do(Acting(() => false, 200)); Check("置き直せば、五つとも届いて進む", o.Now == Maku.Dragon, o.Now.ToString());
        // 城へ向かう前夜の、別の保存
        var flags = GameProgress.I.State; flags.ClearFlags("ch3.act."); foreach (Maku a in Enum.GetValues(typeof(Maku))) if (a < Maku.Eve) flags.SetFlag("ch3.act." + a);   // 上で遊んだ先の幕の印が、前夜の保存に混ざらないように
        Wars.Clear(); Wars.Begin("ch3.act.Sortie"); Wars.Add(Slayer.Self, false); Wars.Commit();
        o.Jump("Eve"); yield return 5; yield return Do(Acting(() => false, 200)); Check("前夜を過ぎると、別の保存が残る", o.Now == Maku.Fan && HyakkiStory.HasEve);
        o.Jump("Keep2"); yield return 30; Wars.Begin("ch3.act.Keep2"); Wars.Add(Slayer.Self, false); Wars.Commit(); string json = GameProgress.I.State.Export().ToJson();
        yield return Do(Reload(json, null)); Check("ふだんの保存は、進んだ所から続く", o.Now == Maku.Keep2 && Wars.Sum().Total == 2, $"{o.Now} 討伐 {Wars.Sum().Total}");
        yield return Do(Reload(json, () => o.FromEve())); Check("前夜の保存から始められる", o.Now is Maku.Eve or Maku.Fan && !Flagged("Keep2") && Wars.Sum().Total == 1, $"{o.Now} 討伐 {Wars.Sum().Total} {P}"); Check("始めた所に立っている", p.Motor.OnGround && ch.Rescues == 0);
        // 前の段階の終わり(Camp)まで進めた保存は、再戦から続く
        var old = GameProgress.I.State; old.ClearFlags("ch3.act."); foreach (Maku a in Enum.GetValues(typeof(Maku))) if (a <= Maku.Camp) old.SetFlag("ch3.act." + a); old.Wars.Clear(); old.Wars.Begin("ch3.act.Sortie"); old.Wars.Add(Slayer.Self, false); old.Wars.Commit();
        yield return Do(Reload(old.Export().ToJson(), null)); Check("前の段階の終わりの保存は、再戦から続く", o.Now == Maku.Rematch && Wars.Sum().Total == 1, $"{o.Now} 討伐 {Wars.Sum().Total}");
    }
    /// <summary>この保存で、シーンを開き直す。begin があれば、起動画面で待っているあいだに呼ぶ</summary>
    static IEnumerator<int> Reload(string json, Action begin) { var store = new MemoryStore(); store.Save(json); return Reopen(store, begin); }
    /// <summary>この保存先(メモリ)につないで、シーンを開き直す。遊んだ分も、同じ保存先へ書かれる</summary>
    static IEnumerator<int> Reopen(MemoryStore store, Action begin)
    {
        void Restore(Scene s, LoadSceneMode m) => GameProgress.I.Bind(GameProgress.I.Fresh(store), load: true);
        pump = false; o = null; SceneManager.sceneLoaded += Restore; SceneManager.LoadScene("Hyakki"); yield return 30; SceneManager.sceneLoaded -= Restore;
        if (begin != null) { o = UnityEngine.Object.FindFirstObjectByType<HyakkiStory>(); p = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); ch = UnityEngine.Object.FindFirstObjectByType<Hyakki>(); begin(); }
        Find(); yield return 20; pump = true;
    }

    static IEnumerator<int> King9()
    {
        pump = true; var k = o.king;
        // 一騎打ち: 仲間も群れもいない
        o.Jump("Club"); yield return 5; yield return Do(Acting(() => k.Fighting && k.ActTime > .3f, 60)); Check("羅刹とは、必ず一対一", k.Fighting && !o.horde.Active && o.allies.All(a => !a.On && !a.actor.Shown) && !o.atori.gameObject.activeSelf, string.Join(",", o.allies.Where(a => a.actor.Shown).Select(a => a.name)));
        // 床が抜けても、梁へ引き上げられる
        int fell = ch.Rescues; var tile = k.tiles.First(t => t.gameObject.activeSelf); tile.gameObject.SetActive(false); p.Combat.Health.invulnerable = true; p.Motor.Warp(tile.position + Vector3.up * .1f); yield return 150; p.Combat.Health.invulnerable = false; Check("割れた床から落ちると、梁の上へ戻る", ch.Rescues == fell + 1 && P.y > Map.Top5.y - .4f && o.Now == Maku.Club && o.Retries == 0, $"{P} 引き上げ {ch.Rescues - fell}");
        // 倒れると、その形の初めから。三度くり返しても、床は元どおり
        foreach (var a in new[] { "Club", "Fists", "Beat" })
        {
            o.Jump(a); yield return 5; yield return Do(Acting(() => k.Fighting && k.ActTime > .2f, 90)); for (int n = 0; n < 2; n++) { int r = o.Retries; Fell(); yield return Do(Until(() => o.Retries == r + 1 && !p.Combat.Health.Dead, 15)); yield return 5; Check($"{a} で倒れると、同じ形の初めから({n + 1}度目)", o.Retries == r + 1 && o.Now.ToString() == a && k.tiles.All(t => t.gameObject.activeSelf) && P.y > Map.Top5.y - .4f, $"{o.Now} {P}"); yield return Do(Acting(() => k.Fighting && k.ActTime > .2f, 90)); }
        }
        // 一拍: 早い・遅い → 直前の構えへ。体力は減らない。合えば終わる
        Wars.Clear(); o.Jump("Beat"); yield return 5;
        foreach (var (name, when) in new[] { ("早すぎる", .6f), ("遅すぎる", -1f) })
        {
            second = when; int m0 = k.Missed, r = o.Retries; yield return Do(Acting(() => k.Missed > m0 && !k.Rewind, 120)); Check($"一拍({name})は、倒れずに構えへ戻る", k.Missed == m0 + 1 && o.Now == Maku.Beat && o.Retries == r && !p.Combat.Health.Dead && p.Combat.Mirror.Count == 1, $"しくじり {k.Missed} 体力 {p.Combat.Health.Current:F0}"); Check("影の働きが、元に戻っている", o.will.enabled);
        }
        second = 1.8f; yield return Do(Acting(() => false, 200)); yield return 10; var row = Wars.Find("ch3.act.Beat"); Check("一拍が合えば、自分の刃で決着する", o.Now == Maku.Home && row != null && row.officers == 1 && row.OfficersSelf == 1, $"{o.Now} 幹部 {row?.officers} 本人 {row?.OfficersSelf}"); Check("決着の印が残る", Flagged("foe.ch3_rasetsu"));
        yield return Do(Acting(() => false, 200)); Check("決着のあと、城の台所から次の幕へ続く", o.Now == Maku.Offday && p.Motor.OnGround, $"{o.Now} {P}"); Snap("home");
    }
}
