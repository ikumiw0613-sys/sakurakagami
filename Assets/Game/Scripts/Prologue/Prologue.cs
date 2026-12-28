using System;
using UnityEngine;

/// <summary>
/// 序章「鈴の音」。夕暮れの社の石段の上から始まり、羽根をたどって下り、アトリを助け、水に沈んで第一章へつながる。
/// 舞台は第一章と同じ社で、光と置き物の見え方だけを変える。終わると、すべて第一章の姿へ戻す。
/// 起動画面(HTML)が Choose で、どちらの章から始めるかを決める。
/// </summary>
public class Prologue : MonoBehaviour
{
    public enum Step { Off, Open, Search, Bird, Lead, Water, Sink }

    [Serializable] public class Feather { public Transform at; public string scene; [NonSerialized] public bool found; }

    public PlayerController player;
    public Duel duel;
    public Story story;
    public CombatHud hud;
    public Atori atori;
    public SakuraWorld world;
    public Garden garden;
    [Header("0 = 序章から、1 = 第一章から")] public int chapter;
    [Header("道順")] public Vector3 begin = new Vector3(-4, 16.6f, 71);
    public Feather[] feathers;
    public Transform stone;            // アトリが絡まっている石
    public Vector3 brink, lookFrom;    // のぞきこむ水辺と、そのときアトリが止まる所
    [Header("水の中にだけ見せる、第一章の狐火")] public Renderer[] fires;
    [Header("夕暮れのあいだ消す、月の光の筋")] public Renderer[] moonlit;
    [Header("夕暮れのあいだだけの壁")] public GameObject walls;
    public Material dusk;
    public Texture2D touchKey;

    const float Reach = 1.9f, BellEvery = 7;

    public Step Now { get; private set; }
    /// <summary>序章のあいだ。第一章の戦いと水庭は動かない</summary>
    public bool Running => Now != Step.Off;
    public bool Finished { get; private set; }

    float time, bell;
    int[] layers;
    float[] power;
    Quaternion moonAt;
    float moonPower;
    Material night;
    Vector3 startAt;
    float startYaw;
    bool chosen;

    /// <summary>起動画面から: どの章から始めるか。始めたあとは変えられない</summary>
    public void Choose(int n)
    {
        if (!player.Session.Started && !chosen) chapter = n;
    }

    void Start()
    {
        startAt = player.transform.position;
        startYaw = player.transform.eulerAngles.y;
        walls.SetActive(false);
        foreach (var f in feathers) f.at.gameObject.SetActive(false);
        atori.Follow(true);
        atori.gameObject.SetActive(false);   // 起動画面には出さない
    }

    void Go(Step s) { Now = s; time = 0; }

    /// <summary>始める。Duel が、第一章の最初の会話より先に呼ぶ。序章を遊ぶなら true</summary>
    public bool Begin()
    {
        if (chosen) return Running;
        chosen = true;
        atori.gameObject.SetActive(true);
        atori.Follow(true);
        if (chapter > 0) return false;
        Evening(true);
        duel.fox.Hide();
        player.Controls.Peaceful = true;
        Stand(begin, 180);
        atori.Perch(stone.position, stone.position + new Vector3(-.6f, 0, 1));
        atori.Tangled = true;
        foreach (var f in feathers) f.at.gameObject.SetActive(true);
        hud.Fade = 0;
        Go(Step.Open);
        story.Tell("pro_open", () => CombatHud.Say(CombatHud.Word.Prologue));
        return true;
    }

    void Stand(Vector3 at, float yaw)
    {
        player.Motor.Warp(at);
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        player.View.yaw = yaw;
        player.View.pitch = 9;
    }

    // 夕暮れの光。狐火は現世にはない
    void Evening(bool on)
    {
        if (on)
        {
            night = RenderSettings.skybox;
            moonAt = world.moon.transform.rotation;
            moonPower = world.moon.intensity;
            power = (float[])world.firePower.Clone();
            layers = Array.ConvertAll(fires, f => f.gameObject.layer);
        }
        world.Evening = on;
        RenderSettings.skybox = on ? dusk : night;
        world.moon.transform.rotation = on ? Quaternion.LookRotation(-new Vector3(-.74f, .40f, -.30f)) : moonAt;
        world.moon.intensity = on ? 1.55f : moonPower;
        for (int i = 0; i < fires.Length; i++) { fires[i].enabled = !on; fires[i].gameObject.layer = on ? Layers.MirrorOnly : layers[i]; }
        for (int i = 0; i < power.Length; i++) world.firePower[i] = on ? 0 : power[i];
        foreach (var m in moonlit) m.enabled = !on;
        walls.SetActive(on);
        garden.enabled = !on;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    /// <summary>Duel が毎フレーム呼ぶ。会話のあいだは呼ばれない</summary>
    public void Tick()
    {
        float dt = Time.deltaTime;
        bool playing = player.Session.Playing || player.Controls.scripted;
        hud.PromptAt = null;
        if (!playing) return;
        time += dt;
        var p = player.transform.position;
        if (Now != Step.Sink && p.z < 19) { Stand(new Vector3(-4, .1f, 27), 180); return; }   // 万一、壁の外へ出たら石段の下へ
        switch (Now)
        {
            case Step.Open:
                Go(Step.Search);
                bell = 2.5f;
                break;
            case Step.Search:
                Chime(dt);
                for (int i = 0; i < feathers.Length; i++)
                {
                    var f = feathers[i];
                    if (f.found) continue;
                    f.at.localRotation = Quaternion.Euler(20, Time.time * 50 + i * 90, 12);
                    if (!Near(f.at.position, p)) continue;
                    hud.PromptAt = f.at.position + Vector3.up * .8f;
                    if (!Touched()) return;
                    f.found = true;
                    f.at.gameObject.SetActive(false);
                    CombatFx.Petals(f.at.position, Vector3.up, 24, 2);
                    CombatSound.Play("garden_bloom", .5f);
                    story.Tell(f.scene);
                    return;
                }
                if (!Near(stone.position, p)) break;
                hud.PromptAt = stone.position + Vector3.up * .8f;
                if (!Touched()) return;
                Go(Step.Bird);
                atori.Perch(stone.position, p);
                story.Tell("pro_atori", Freed);
                break;
            case Step.Bird:   // 話を出さないテストでも、先へ進む
                if (atori.Tangled) Freed();
                break;
            case Step.Lead:
                Chime(dt);
                foreach (var f in fires) f.enabled = true;   // ここから、水の中にだけ火が灯る
                if (p.z > brink.z + 1.2f || p.y > 1) break;   // 横のどこを歩いてきても、水辺に着けば始まる
                Go(Step.Water);
                story.Tell("pro_water", Fall);
                break;
            case Step.Water:
                Fall();
                break;
            case Step.Sink:
                Sink();
                break;
        }
    }

    bool Near(Vector3 a, Vector3 p) => Flat(a, p) < Reach && Mathf.Abs(a.y - p.y) < 2.2f;
    bool Touched() => player.Controls.Touched;

    void Freed()
    {
        atori.Tangled = false;
        atori.FlyTo(lookFrom, brink);
        foreach (var f in feathers) f.at.gameObject.SetActive(false);
        bell = 4;
        Go(Step.Lead);
    }

    // 鈴の音で、行き先を知らせる。近いほど大きい
    void Chime(float dt)
    {
        bell -= dt;
        if (bell > 0) return;
        bell = BellEvery;
        float d = Vector3.Distance(player.transform.position, atori.transform.position);
        atori.Ring(Mathf.Lerp(.75f, .14f, Mathf.InverseLerp(4, 70, d)));
        if (d < 30) SakuraWorld.Ripple(atori.transform.position, .7f);
    }

    void Fall()
    {
        if (Now == Step.Sink) return;
        Go(Step.Sink);
        startSink = player.transform.position;
        CombatSound.Play("sink", .9f);
        CombatSound.Play("mirror", .8f);
        for (int i = 0; i < 4; i++) SakuraWorld.Ripple(startSink, 1.8f);
        CombatFx.Petals(startSink + Vector3.up * .3f, Vector3.up, 60, 3);
    }
    Vector3 startSink;

    void Sink()
    {
        const float Down = 1.7f, Dark = 2.6f;
        player.Controls.Mute(4);
        float u = Mathf.Clamp01(time / Down);
        player.Motor.Path = startSink + Vector3.down * (1.75f * u * u);
        var f = player.transform.forward;
        player.View.Stage(startSink - f * 1.7f + Vector3.up * (1.9f - .5f * u), startSink + f * .5f + Vector3.up * .1f, 50, 99);
        hud.Fade = Mathf.Clamp01((time - .8f) / 1.3f);
        if (time < Dark) return;
        Close();
    }

    /// <summary>第一章へ。光と置き物を戻し、いつもの出発点に立たせる</summary>
    void Close()
    {
        Evening(false);
        Stand(startAt, startYaw);
        player.Motor.Settle();
        player.Controls.Peaceful = false;
        hud.PromptAt = null;
        if (story.Off) hud.Fade = 0;   // いつもは、第一章の最初の会話が暗転から始まって明ける
        atori.Follow(true);
        Finished = true;
        Go(Step.Off);
        SkChapter(1);
    }

    void OnDestroy()
    {
        if (night) RenderSettings.skybox = night;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SkChapter(int n);
#else
    static void SkChapter(int n) { }
#endif
}
