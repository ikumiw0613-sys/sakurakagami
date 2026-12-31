using UnityEngine;

/// <summary>参道の板戸。離れた縄を引くと上がり、すぐに下り始める。走っても間に合わず、戸の前に残した鏡影と入れ替われば通れる</summary>
public class Shutter : MonoBehaviour
{
    public Transform board, rope;
    public Hook pull, unbar;
    public PlayerController player;
    [Header("上がる秒数、開いている秒数、下りる秒数")] public float rise = .45f;
    public float stay = 1.5f, fall = 2.3f;
    public float height = 3.1f;

    const float Clear = 1.75f;   // つぐみが通れる高さ
    float time = 99, open;
    Vector3 closed, ropeAt;

    /// <summary>戸を抜けたか(抜けた側から閂を外すと、開いたままになる)</summary>
    public bool Unbarred { get; private set; }
    /// <summary>縄を引いた回数</summary>
    public int Pulls { get; private set; }
    public bool Moving => time < rise + stay + fall;
    public bool Passable => open * height >= Clear;
    /// <summary>縄を引いてから、くぐれなくなるまでの秒数</summary>
    public float Window => rise + stay + fall * (1 - Clear / height);

    void Awake()
    {
        closed = board.localPosition;
        ropeAt = rope.localPosition;
        pull.Ready = () => time > rise + stay + fall + .2f && !Unbarred;
        pull.Used += () => { time = 0; Pulls++; CombatSound.Play("garden_wood", .8f); };
        unbar.Ready = () => !Unbarred;
        unbar.Used += () => { Unbarred = true; CombatSound.Play("garden_door", .8f); };
    }

    /// <summary>閂を掛け直し、閉じた姿へ戻す(章を初めからやり直すとき)</summary>
    public void Bar()
    {
        Unbarred = false;
        time = 99;
        open = 0;
        board.localPosition = closed;
    }

    void Update()
    {
        time += Time.deltaTime;
        float want = Unbarred || time < rise + stay ? 1 : 0;
        float before = open;
        open = Mathf.MoveTowards(open, want, Time.deltaTime / (want > open ? rise : fall));
        // くぐっている最中には、頭の上へ下ろさない
        var d = transform.InverseTransformPoint(player.transform.position);
        if (open < before && Mathf.Abs(d.z) < .75f && Mathf.Abs(d.x) < 1.9f && before * height >= Clear) open = Mathf.Max(open, Mathf.Min(before, (Clear + .1f) / height));
        if (before > 0 && open <= 0) CombatSound.Play("garden_wood", .6f);
        board.localPosition = closed + Vector3.up * (open * height);
        rope.localPosition = ropeAt + Vector3.down * (.5f * Mathf.Clamp01(1 - (time - .15f) / 1.2f) * Mathf.Clamp01(time / .15f));
    }
}
