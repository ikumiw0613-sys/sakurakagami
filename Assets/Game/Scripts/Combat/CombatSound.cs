using System.Collections.Generic;
using UnityEngine;

/// <summary>剣戟の効果音。音は Tools/make_sounds.py で作る</summary>
public class CombatSound : MonoBehaviour
{
    public AudioClip[] clips;
    static CombatSound I;
    readonly Dictionary<string, AudioClip> byName = new Dictionary<string, AudioClip>();
    AudioSource[] voices;
    int next;

    void Awake()
    {
        I = this;
        foreach (var c in clips) if (c) byName[c.name] = c;
        voices = new AudioSource[12];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
    }
    void OnDestroy() { if (I == this) I = null; }

    /// <summary>名前で音を取り出す(流し続ける環境音のため)</summary>
    public static AudioClip Clip(string name) => I && I.byName.TryGetValue(name, out var c) ? c : null;

    /// <summary>鳴っている音をすべて消す(奥義の静けさ)</summary>
    public static void Hush()
    {
        if (I) foreach (var v in I.voices) v.Stop();
    }

    public static void Play(string name, float volume)
    {
        if (!I) return;
        if (!I.byName.TryGetValue(name, out var clip)) { Debug.LogWarning("効果音がない: " + name); return; }
        var v = I.voices[I.next];
        I.next = (I.next + 1) % I.voices.Length;
        v.clip = clip;
        v.volume = volume * .8f;
        v.pitch = Random.Range(.95f, 1.06f);
        v.Play();
    }
}
