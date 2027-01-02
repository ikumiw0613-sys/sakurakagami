using System.Collections;
using UnityEngine;
using Map = HyakkiMap;

// 第五幕 黄金平原: 橋を渡らずに(03-15)、一枚ずつ(03-16)、白い花のひと(03-17)、千鳥の手間賃(03-18)
public partial class HyakkiStory
{
    IEnumerator Bridge()
    {
        PuppetActor elder = R("弥助"), twin = R("弥一");
        var spot = new Vector3(-88.5f, 6.4f, -33.6f);
        yield return Along("bridge", 4, new Vector3(-74, 10.4f, -27.5f), spot);
        Beat = "双子";
        chidori.Place(By(1.2f, 1), elder.transform.position);
        elder.Place(By(2.7f, -.5f), P);
        twin.Place(By(2.9f, .8f), P);
        yield return Talk("c3_twins");
        yield return Talk("c3_mixed");
        // 手紙を開く
        var letter = T("手紙");
        Paper3(false, true);
        letter.gameObject.SetActive(true);
        letter.SetPositionAndRotation(P + player.transform.forward * .5f + Vector3.up * 1.12f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(24, 0, 0));
        yield return Film(1.8f, t => { var (at, look, fov) = Shots("手紙", t).Value; Shoot(at, look, fov); });
        yield return Talk("c3_lunch");
        // 千鳥の竿に鮒が上がる。飛沫がかかると、紙から緑の毛が伸び、文が変わる
        int step = 0;
        chidori.Play(PlayerAnimation.Reach, .2f);
        yield return Film(2.8f, t =>
        {
            if (Once(ref step, 1, t > .5f)) { CombatSound.Play("splash", .8f); CombatFx.Petals(chidori.transform.position + Vector3.up * 1.4f, Vector3.up, 16, 3); chidori.Play("Jump", .05f); }
            if (Once(ref step, 2, t > 1.2f)) { Paper3(true, true); CombatSound.Play("petal_drop", .8f); }
            if (t < 1) Shoot(chidori.Eye + chidori.Forward * 2.6f + Vector3.up * .3f, chidori.Eye - Vector3.up * .2f, 42); else { var (at, look, fov) = Shots("手紙", t).Value; Shoot(at, look, fov); }
        });
        chidori.Idle();
        yield return Talk("c3_fur");
        letter.gameObject.SetActive(false);
        var bank = T("水際").position;
        Aim("soak", bank);
        Place("水際", bank);
        yield return Use("水際");
        // 川に浸すと、印だけから、筋が流れる
        letter.gameObject.SetActive(true);
        letter.SetPositionAndRotation(P + player.transform.forward * .6f + Vector3.up * .12f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(80, 0, 0));
        player.Anim.Play(PlayerAnimation.Reach, .2f);
        step = 0;
        yield return Film(2.6f, t =>
        {
            if (Once(ref step, 1, t > .4f)) { CombatSound.Play("splash", .5f); atori.Ring(.4f); }
            if (Once(ref step, 2, t > 1.3f)) { Paper3(false, true); CombatFx.Petals(letter.position, Vector3.up, 10, 1); }
            Shoot(letter.position + player.transform.right * .7f + Vector3.up * .8f - player.transform.forward * .3f, letter.position, 34);
        });
        player.Anim.Play(PlayerAnimation.Locomotion, .3f);
        letter.SetPositionAndRotation(P + player.transform.forward * .5f + Vector3.up * 1.12f, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(24, 0, 0));
        elder.Place(By(1.9f, -1.1f), P);
        twin.Place(By(2.1f, 1.3f), P);
        chidori.Place(By(1.2f, .7f), P);
        yield return Talk("c3_seal");
        letter.gameObject.SetActive(false);
    }
    /// <summary>手紙の見た目: 術の毛が伸びているか、文が元のままか</summary>
    void Paper3(bool fur, bool seal) { foreach (Transform c in T("手紙")) c.gameObject.SetActive(c.name == "毛" ? fur : c.name != "印" || seal); }

    IEnumerator Flasks()
    {
        var hang = T("瓢箪");
        var shade = T("橋の陰").position;
        var near = G(hang.position + new Vector3(1.2f, 0, .4f));
        bandits[0].Show(false);
        bandits[1].Show(false);
        while (true)
        {
            // 先に、番所のそばへ鏡影を残しておく
            Aim("anchorFlask", near, "flask");
            yield return Until(() => Left(near, 4));
            Aim("hide", shade);
            yield return Until(() => Far(P, shade) < 2.2f || !Left(near, 4));
            if (Left(near, 4)) break;
        }
        Beat = "陰";
        bandits[0].Place(G(hang.position + new Vector3(-.9f, 0, .9f)), chidori.transform.position);
        bandits[1].Place(G(hang.position + new Vector3(-1.7f, 0, -.4f)), chidori.transform.position);
        bandits[0].Armed = bandits[1].Armed = false;
        chidori.Place(G(hang.position + new Vector3(2.2f, 0, .9f)), bandits[0].transform.position);
        Face(hang.position);
        yield return Talk("c3_fake");
        // 合図を待つ。早すぎる鏡転は、千鳥が首を振って、陰へ押し戻す
        yield return Hush3(shade, near, hang);
        yield return Talk("c3_now");
        Beat = "合図";
        Aim("flipFlask", null, "return", 8);
        var from = P;
        for (float t = 0; t < 12 && Far(P, near) > 4.5f; t += Time.deltaTime) yield return null;   // 鏡転しなくても、駆けつければよい
        if (Far(P, near) > 4.5f) { Aim("flipFlask", near); yield return Reach(near, 4.5f); }
        foreach (var b in new[] { bandits[0], bandits[1] }) b.Play("Hurt", .1f, .3f);
        // 三つの瓢箪を断つ。もたつくと煙が吹く。風下の線の上にいなければ当たらない
        for (int i = 0; i < hang.childCount; i++)
        {
            Beat = "瓢箪" + (i + 1);
            var gourd = hang.GetChild(i);
            while (true)
            {
                yield return Slash("flasks", gourd, 1.1f, 7, i == 0 ? "flasks" : null);
                if (sliced) break;
                if (P.y < near.y - 2.5f) { yield return Dark(() => Put(near, hang.position), .35f); continue; }   // 急な川岸を滑り落ちると、瓢箪に手が届かない
                yield return Smoke(gourd.position);
            }
            gourd.gameObject.SetActive(false);
            CombatFx.Petals(gourd.position, Vector3.up, 24, 3);
            CombatSound.Play("break", .6f);
        }
        Beat = "仲間割れ";
        foreach (var b in new[] { bandits[0], bandits[1] }) b.Idle();
        bandits[0].Stay(bandits[1].transform.position);
        bandits[1].Stay(bandits[0].transform.position);
        yield return Pause(.5f);   // 立ち上がりきってから、顔を撮る
        yield return Talk("c3_mad");
        // 棚の下から出し、橋と反対の側に立たせる。棹や欄干が、顔の前を横切らないように
        var off = new Vector3(-.35f, 0, .94f);
        yield return Dark(() =>
        {
            Put(hang.position + off * 2.6f, hang.position + off * 5);
            R("弥一").Place(G(P + off * 2.2f + Vector3.left * .5f), P);
            chidori.Place(G(P + off * 1.2f + Vector3.right * 1.3f), P);
        }, .35f);
        yield return Talk("c3_ford");
    }
    IEnumerator Hush3(Vector3 shade, Vector3 near, Transform hang)
    {
        Aim("signal", null);
        for (float t = 0; t < 2.6f; t += Time.deltaTime)
        {
            if (Far(P, shade) > 4)
            {
                CombatSound.Play("whine", .4f);
                yield return Dark(() => { Put(shade, hang.position); Mirror.images[0].Appear(near, Quaternion.LookRotation(Flat(hang.position - near)), null, null, Mirror, Mirror.Solid); }, .35f);
                t = 0;
            }
            yield return null;
        }
    }
    /// <summary>毒の煙。先に風向きの線を見せてから吹く</summary>
    IEnumerator Smoke(Vector3 from)
    {
        var line = T("風の線");
        var at = G(from);
        var d = Flat(P - from).normalized;
        line.gameObject.SetActive(true);
        line.SetPositionAndRotation(at + Vector3.up * .08f, Quaternion.LookRotation(d));
        CombatSound.Play("danger", .5f);
        yield return Pause(1.1f);
        bool hit = false;
        for (float t = 0; t < .9f; t += Time.deltaTime)
        {
            CombatFx.Petals(at + d * (t * 6) + Vector3.up * .8f, d, 2, 2);
            var q = Flat(P - at);
            if (!hit && Vector3.Dot(q, d) is > 0 and < 5.5f && Vector3.Cross(d, q).magnitude < .9f) { hit = true; player.Combat.Receive(new Damage { amount = 9, point = P + Vector3.up, direction = d, source = gameObject, unblockable = true }); }
            yield return null;
        }
        line.gameObject.SetActive(false);
    }

    // 川筋を駆けながらの連戦。畦にいる農夫たちは、狙われない
    IEnumerator Rapids()
    {
        var flags = new[] { T("戦旗一"), T("戦旗二"), T("戦旗三") };
        foreach (var f in flags) f.gameObject.SetActive(true);
        for (int i = 0; i < 3; i++)
        {
            var flag = flags[i];
            Beat = "旗へ" + (i + 1);
            Aim("rapids", flag.position, i == 0 ? "rapids" : null);
            Side(Shout3(i));
            yield return Until(() => Far(P, flag.position) < 15);
            // 槍隊は旗の前に並び、追手は後ろから来る。正面と背中の両方から湧く
            var back = Flat(P - flag.position).normalized;
            horde.Call(i == 2 ? 24 : 18, 8,i == 0 ? 0 : 1, flag.position, flag.position + Quaternion.Euler(0, 70, 0) * back * 8, flag.position - Quaternion.Euler(0, 60, 0) * back * 8);
            Beat = "戦い";
            yield return Pause(.5f);
            player.Combat.LockOn();
            yield return Until(() => horde.Done);
            horde.Settle();
            yield return Banner("banner", flag);
        }
        player.Combat.Mirror.LeaveCombat();
        yield return Pause(.8f);
    }
    IEnumerator Shout3(int i)
    {
        R("農夫").Place(G(i == 0 ? new Vector3(-147, 5, -43) : i == 1 ? new Vector3(-176, 5, -58) : new Vector3(-206, 5.4f, -70)), P);
        R("農夫").Play(PlayerAnimation.Wave, .1f);
        foreach (var (scene, rest) in i == 0 ? new[] { ("c3_run1", 2.4f), ("c3_run2", 3f) } : i == 1 ? new[] { ("c3_run3", 3.6f), ("c3_run4", 1.6f) } : new[] { ("c3_run5", 3f) }) { story.Note(scene, rest); yield return Pause(rest + .4f); }
    }

    IEnumerator Serpent()
    {
        var stone = T("白い石").position;
        var maid = R("白蛇");
        maid.Armed = false;
        // 先に、石の上へ鏡影を残す
        while (!Left(stone, 2.4f))
        {
            Aim("anchorStone", stone, "stone");
            yield return null;
        }
        Aim("maiden", maid.transform.position);
        yield return Reach(maid.transform.position, 5);
        Beat = "白い花";
        yield return Talk("c3_hakuja");
        // 櫛が止まる。見渡すかぎりの稲田は、幻。偽の声のほうへ尾が来て、鞘ごと水へ落ちる
        var rice = T("幻の稲田");
        int step = 0;
        yield return Film(3.4f, t =>
        {
            if (Once(ref step, 1, t > .4f)) { rice.gameObject.SetActive(true); maid.Show(false); CombatSound.Play("mirror", .6f); CombatFx.Petals(P + Vector3.up, Vector3.up, 50, 4); }
            if (Once(ref step, 2, t > 2)) { player.Anim.Play("GuardHit", .05f); CombatSound.Play("guard", 1); CombatSound.Play("splash", 1); player.View.Shake(.18f); CombatFx.Petals(P + Vector3.up, Vector3.up, 40, 5); }
            Shoot(P + player.transform.forward * (3.4f - t * .2f) + player.transform.right * 1.5f + Vector3.up * 1.2f, P + Vector3.up * .9f, 44);
        }, 4);
        player.Motor.Path = null;
        yield return Talk("c3_false");
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        // 水面を斬って、幻を破る
        var surface = T("水の面");
        surface.gameObject.SetActive(true);
        surface.position = By(2.2f, 0) + Vector3.up * .05f;
        player.Combat.Draw(true);
        yield return Slash("surface", surface, 1.6f, 0, "surface");
        surface.gameObject.SetActive(false);
        rice.gameObject.SetActive(false);
        CombatSound.Play("break", .9f);
        CombatFx.Flash(P + player.transform.forward * 2 + Vector3.up, 3);
        player.View.Shake(.14f);
        maid.Place(By(5, .5f), P);
        yield return Talk("c3_hurts");
        story.Forget("c3_left");
        // 決着の爪は、つぐみではなく、残した影へ向かう
        snake.Decoy = () => { if (!Mirror.Latest) Mirror.images[0].Appear(G(stone), Quaternion.LookRotation(Flat(P - stone).sqrMagnitude > .1f ? Flat(P - stone) : Vector3.forward), null, null, Mirror, Mirror.Solid); return Mirror.Latest.transform.position; };
        yield return Duel(snake, "hakuja", "hakuja");
        yield return Talk("c3_covers");
        // 影に指が届く前に、ほどける。櫛だけが落ちる
        var comb = T("櫛");
        var gone = maid.transform.position;
        step = 0;
        yield return Film(3.2f, t =>
        {
            if (t < 1.4f && Mathf.Repeat(t, .1f) < Time.deltaTime) CombatFx.Petals(gone + Vector3.up * (t + .3f), Vector3.up, 5, 1.5f);
            if (Once(ref step, 1, t > 1.2f)) { maid.Show(false); comb.gameObject.SetActive(true); }
            if (t > 1.2f) comb.position = G(gone) + Vector3.up * (Mathf.Max(0, 1.1f - (t - 1.2f) * (t - 1.2f) * 5) + .04f);
            if (Once(ref step, 2, t > 1.7f)) CombatSound.Play("petal_drop", 1);
            Shoot(gone + new Vector3(1.5f, .8f, -2.2f), gone + Vector3.up * Mathf.Lerp(1, .1f, t / 1.8f), 40);
        });
        atori.Follow();
    }

    IEnumerator Cart()
    {
        var cart = T("牛車");
        chidori.Grounded = false;
        chidori.Play(PlayerAnimation.Sit, 0);
        Sit(true);
        Side(Rolling(cart));
        yield return Pause(1.2f);
        yield return Talk("c3_cart");
        // 「臼を貸してくれ」「もうそっちの納屋にある」。二通を並べる
        var two = T("二通");
        two.gameObject.SetActive(true);
        Side(Two(two));
        yield return Film(2.2f, t => { var (at, look, fov) = Shots("二通", t).Value; Shoot(at, look, fov); });
        yield return Talk("c3_next");
        two.gameObject.SetActive(false);
        yield return Talk("c3_nap");
        // 里の門。烏丸が、片足を鳴らしている
        yield return Dark(() =>
        {
            cart.SetPositionAndRotation(G(Map.Gate + new Vector3(-9, 0, 3)), Quaternion.LookRotation(Map.Plaza - Map.Gate));
            Beat = "門前";
            Ride3(cart);
            karasu.Place(cart.position + cart.forward * 2.6f + cart.right * 1.9f, cart.position);
        }, .7f);
        int step = 0;
        var front = Front(karasu, 2.4f);
        yield return Film(1.8f, t =>
        {
            if (Once(ref step, 1, t > .2f) || Once(ref step, 2, t > .7f) || Once(ref step, 3, t > 1.2f)) CombatSound.Play("step_soil", .7f);
            Shoot(karasu.Eye + front * 2.4f + Vector3.up * .1f, karasu.Eye - Vector3.up * .3f, 40);
        });
        yield return Talk("c3_nap2");
        // 二人の寝息。赤い襟巻きが、膝を覆う
        yield return Film(3, t => Shoot(P + player.transform.forward * (2.6f - t * .1f) + player.transform.right * .5f + Vector3.up * 1.3f, P + player.transform.right * .4f + Vector3.up * .75f, 40), 1);
        player.Motor.Path = null;
        chidori.Grounded = true;
        Sit(false);
    }
    /// <summary>二通の手紙を、揺れる荷台の膝の上に</summary>
    IEnumerator Two(Transform two) { while (two.gameObject.activeSelf) { two.SetPositionAndRotation(P + player.transform.forward * .55f + Vector3.up * .5f, player.transform.rotation * Quaternion.Euler(58, 0, 0)); yield return null; } }
    void Ride3(Transform cart)
    {
        player.Motor.Path = cart.TransformPoint(new Vector3(-.35f, .78f, -.3f));
        player.transform.SetPositionAndRotation(player.Motor.Path.Value, cart.rotation);
        chidori.transform.SetPositionAndRotation(cart.TransformPoint(new Vector3(.5f, .78f, -.35f)), cart.rotation * Quaternion.Euler(0, -18, 0));
    }
    // 夕方の道を、牛車がゆっくり行く
    IEnumerator Rolling(Transform cart)
    {
        Vector3 from = cart.position, to = G(new Vector3(-130, 5.4f, -49.6f));
        var d = Flat(to - from);
        float long3 = d.magnitude, at = 0;
        while (Now == Maku.Cart && Beat != "門前")
        {
            at = Mathf.Min(at + Time.deltaTime * .55f, long3);
            cart.SetPositionAndRotation(G(from + d.normalized * at), Quaternion.LookRotation(d));
            Ride3(cart);
            if (at < long3 && Mathf.Repeat(Time.time, 1.5f) < Time.deltaTime) CombatSound.Play("step_wood", .15f);
            yield return null;
        }
    }
}
