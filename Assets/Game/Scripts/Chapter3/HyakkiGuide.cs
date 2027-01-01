using System;
using UnityEngine;

/// <summary>第三章の案内: いまの目的とひとこと。しばらく近づいていなければ、アトリが行き先へ先を飛ぶ</summary>
[DefaultExecutionOrder(120)]
public class HyakkiGuide : MonoBehaviour
{
    [Serializable] public class Note { public string name; public Texture2D text; }

    public HyakkiStory story;
    public Note[] goals, tips;
    [Tooltip("この秒数、行き先へ近づいていなければ、アトリが道を示す")] public float patience = 10;
    [Tooltip("行き先がこれより近ければ、先導しない (m)")] public float near = 7;

    string now;
    float best = 1e9f, idle, tipTime;
    string tip;
    /// <summary>アトリが先を飛んでいるか</summary>
    public bool Leading { get; private set; }

    static Texture2D Find(Note[] list, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var n in list) if (n.name == name) return n.text;
        throw new ArgumentException("第三章にない案内: " + name);
    }

    void Update()
    {
        var player = story.player;
        var hud = story.hud;
        bool playing = player.Session.Playing || player.Controls.scripted, quiet = !playing || !story.Active || story.Busy || story.chapter.Rescuing;
        if (!story.Active) return;
        if (story.Goal != now) { now = story.Goal; best = 1e9f; idle = 0; Lead(null); }
        hud.Goal = playing ? Find(goals, story.Goal) : null;
        if (story.Tip != tip) { tip = story.Tip; tipTime = 0; }
        tipTime += Time.deltaTime;
        hud.Tip = quiet || tipTime > story.TipFor ? null : Find(tips, tip);
        if (quiet) return;
        if (!story.Target.HasValue || Foe.AnyFighting) { Lead(null); return; }
        var d = story.Target.Value - player.transform.position;
        d.y = 0;
        float far = d.magnitude;
        if (far < near) { Lead(null); idle = 0; best = far; return; }
        if (far < best - 3) { best = far; idle = 0; } else idle += Time.deltaTime;
        if (idle > patience) Lead(story.Target);
    }

    void Lead(Vector3? to)
    {
        if (to.HasValue == Leading) { if (Leading) story.atori.Ahead = to; return; }
        Leading = to.HasValue;
        if (Leading) story.atori.Ring(.4f);
        if (story.atori.Now == Atori.Mode.Follow) story.atori.Ahead = to;
    }
}
