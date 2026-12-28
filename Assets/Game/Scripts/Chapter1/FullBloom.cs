using UnityEngine;

/// <summary>
/// 討伐のあとの見せ場: 妖狐が光になって消え、封の縄がほどけ、社じゅうの桜が一斉にひらいて、眠っていた妖怪たちが目を覚ます。
/// 見せる(film)なら、つぐみは動けず、カメラが追う。Enter で最後まで飛ばせる。もう一戦で勝ったときは、カメラを取らずに同じことが起きる。
/// </summary>
public class FullBloom : MonoBehaviour
{
    public PlayerController player;
    public FoxBoss fox;
    public Story story;
    public Seal seal;
    public Folk folk;

    const float FadeFox = 2.8f, UntieAt = 2.9f, WideAt = 5.4f, WakeAt = 8.6f, SkyAt = 11.2f, End = 14.2f;

    /// <summary>カメラを取っているあいだ</summary>
    public bool Running { get; private set; }
    /// <summary>花がひらき、みんなが起きたか</summary>
    public bool Finished { get; private set; }

    float time, shower;
    int cut;
    bool going, film;
    Vector3 body, from;

    public void Reset()
    {
        going = Running = Finished = false;
    }

    public void Begin(bool show)
    {
        going = true;
        film = Running = show;
        Finished = false;
        time = shower = 0;
        cut = -1;
        body = fox.LockPoint;
        from = player.transform.position - body;
        from.y = 0;
        from = Quaternion.Euler(0, 38, 0) * (from.sqrMagnitude < .1f ? Vector3.back : from.normalized);
        if (fox.Fading) time = UntieAt - .01f;   // 会話の中で、もう光になりはじめている
        else fox.Vanish(FadeFox);
    }

    void Update()
    {
        if (!going || story.Talking) return;
        float dt = Time.deltaTime, was = time;
        time += dt;
        if (was < UntieAt && time >= UntieAt) seal.Open();
        if (was < WakeAt && time >= WakeAt) folk.Wake();
        SakuraWorld.I.Blossom = Mathf.MoveTowards(SakuraWorld.I.Blossom, time > UntieAt + 1.6f ? 1 : 0, dt * .3f);
        shower -= dt;
        if (time > WideAt && time < End && shower < 0)
        {
            // 満開の枝から、花びらと光の粒が降る
            shower = .07f;
            var c = player.View.cam.transform;
            var at = c.position + c.forward * Random.Range(3f, 13f) + c.right * Random.Range(-6f, 6f);
            CombatFx.Petals(new Vector3(at.x, Mathf.Max(at.y, 0) + Random.Range(1f, 4f), at.z), Vector3.up, 5, 1.6f);
            CombatFx.Mote(new Vector3(at.x, Random.Range(.1f, 2.2f), at.z));
        }
        if (Running) Film();
        if (time >= End) { going = Running = false; Finished = true; }
    }

    void Film()
    {
        player.Controls.Mute(time > WakeAt ? 0 : time > WideAt ? 4 : -1);
        player.Combat.Protect(.6f);
        int now = time < UntieAt ? 0 : time < WideAt ? 1 : time < WakeAt ? 2 : time < SkyAt ? 3 : 4;
        if (now != cut)
        {
            cut = now;
            player.View.Cut();
            if (now == 1) folk.Gather();   // つぐみが写っていないあいだに、みんなの前へ
            if (now == 2) CombatSound.Play("win", .8f);
        }
        float t = time;
        var tree = folk.tree;
        switch (now)
        {
            case 0: Look(body + from * (6.4f + t * .15f) + Vector3.up * (.9f + t * .1f), body + Vector3.up * (.1f + t * .18f), 44); break;
            case 1: { var (at, look, fov) = folk.Frame(Story.Shot.Rope, t - UntieAt); Look(at, look + Vector3.up * ((t - UntieAt) * .25f), fov + (t - UntieAt) * 4); break; }
            case 2: { float u = t - WideAt; Look(new Vector3(-2.3f - u * .25f, 1.05f + u * .35f, -8.0f - u * .5f), new Vector3(-1.5f, 2.75f + u * .2f, 6), 54); break; }
            case 3: { var (at, look, fov) = folk.Frame(Story.Shot.Mame, t - WakeAt); Look(at, look, fov + 6); break; }
            default: { float u = t - SkyAt; Look(folk.stand + new Vector3(1.6f, .75f, -3.4f + u * .2f), tree + new Vector3(0, 4.2f + u * .5f, 1.0f), 56); break; }
        }
    }

    void Look(Vector3 at, Vector3 look, float fov) => player.View.Stage(at, look, fov, 99);

    /// <summary>最後まで飛ばす。次の会話まで一呼吸おき、同じ Enter で会話まで飛ばさないようにする</summary>
    public void Skip()
    {
        if (!Running || time > End - .2f) return;
        if (time < UntieAt) folk.Gather();
        fox.Vanish(0);
        seal.Finish();
        folk.Wake();
        SakuraWorld.I.Blossom = 1;
        cut = 4;
        player.View.Cut();
        time = End - .15f;
    }
}
