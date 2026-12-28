using System;
using UnityEngine;

/// <summary>
/// 収集物(記憶のひとひら等)を置くための軽量な受け皿。
/// 3D モデルや水鏡エフェクト(visual)は後から自由に取り付けられ、近づいて拾う・取得済みなら消す・保存する動きだけを受け持つ。
/// </summary>
public class RelicSpot : MonoBehaviour
{
    public string relicId;
    public float radius = 1.6f;
    [Tooltip("見た目用の子オブジェクト。未指定ならこの GameObject 自身を隠す")]
    public GameObject visual;
    public PlayerController player;

    public bool Collected { get; private set; }
    public event Action<RelicSpot> Picked;

    void Start() => Sync();

    /// <summary>現在のセーブ状態に合わせて表示をそろえる</summary>
    public void Sync()
    {
        Collected = GameProgress.I && GameProgress.I.State != null && GameProgress.I.State.HasRelic(relicId);
        Show(!Collected);
    }

    void Update()
    {
        if (Collected || string.IsNullOrEmpty(relicId)) return;
        if (!player) player = GameProgress.I ? GameProgress.I.player : FindFirstObjectByType<PlayerController>();
        if (!player || !CanPick()) return;
        var d = player.transform.position - transform.position;
        d.y = 0;
        if (d.magnitude > radius || Mathf.Abs(player.transform.position.y - transform.position.y) > 1.5f) return;
        Collect();
    }

    bool CanPick()
    {
        if (!(player.Session.Playing || player.Controls.scripted) || Time.timeScale <= 0) return false;
        if (player.Combat && player.Combat.Health && player.Combat.Health.Dead) return false;
        var p = GameProgress.I;
        if (p && p.story && p.story.Talking) return false;
        return true;
    }

    /// <summary>プログラムや外部ギミックから直接取得するときにも使える</summary>
    public bool Collect()
    {
        if (Collected || !GameProgress.I) return false;
        if (!GameProgress.I.CollectRelic(relicId)) return false;
        Collected = true;
        Show(false);
        SakuraWorld.Ripple(transform.position, 1.1f);
        CombatSound.Play("garden_bloom", .65f);
        Picked?.Invoke(this);
        return true;
    }

    void Show(bool on)
    {
        if (visual) visual.SetActive(on);
        else foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, .68f, .82f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
