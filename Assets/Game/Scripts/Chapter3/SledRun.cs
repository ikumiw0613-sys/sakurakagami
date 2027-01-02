using System;
using UnityEngine;

/// <summary>
/// 崩れ道の斜面を、板に乗って下る。左右の入力で寄せ、左端の太鼓の橇に届いたら E で台を斬る。
/// 下りきるまでに斬れなければ失敗で、始めからやり直す。速さと幅はここで調整する。
/// </summary>
[DefaultExecutionOrder(90)]   // つぐみが動く前に、このフレームの位置を決める
public class SledRun : MonoBehaviour
{
    public PlayerController player;
    public Transform board, passenger;
    [Tooltip("前を行く百鬼衆の橇。左端が太鼓の橇")] public Transform[] rivals;
    public Transform drumStand;
    [Header("速さ (m/s) と、寄せられる幅 (m)")] public float speed = 9;
    public float steer = 5.2f, half = 5.4f;
    [Tooltip("前の橇との、始めの間 (m)")] public float lead = 15;
    [Tooltip("太鼓の台に届く間 (m)")] public float reach = 2.6f;

    public enum Step { Idle, Ride, Cut, Over }
    public Step Now { get; private set; }
    /// <summary>斬れて終わったか</summary>
    public bool Won { get; private set; }
    /// <summary>坂をどこまで下ったか(0〜1)</summary>
    public float Along => way / length;
    public float Side { get; private set; }
    /// <summary>いま E で斬れるか</summary>
    public bool Near => Now == Step.Ride && Mathf.Abs(Side - Lane(0)) < reach && gap < reach + .8f;
    public Vector3 Drum => rivals[0].position + Vector3.up * 1.1f;

    float way, length, gap, after;
    readonly float[] cut = new float[HyakkiMap.Slide.Length];

    void Awake()
    {
        for (int i = 1; i < cut.Length; i++) cut[i] = cut[i - 1] + (HyakkiMap.Slide[i] - HyakkiMap.Slide[i - 1]).magnitude;
        length = cut[^1];
    }

    float Lane(int i) => -half * .72f + i * half * .72f;

    /// <summary>坂の上の位置。along は上からの距離、side は下りに向かって右が正</summary>
    public (Vector3 at, Vector3 ahead) On(float along, float side)
    {
        along = Mathf.Clamp(along, 0, length);
        int i = 1;
        while (i < cut.Length - 1 && cut[i] < along) i++;
        Vector3 a = HyakkiMap.Slide[i - 1], b = HyakkiMap.Slide[i];
        var d = (b - a).normalized;
        var p = Vector3.Lerp(a, b, (along - cut[i - 1]) / (cut[i] - cut[i - 1])) + Vector3.Cross(Vector3.up, d).normalized * side;
        return (Actor.Snap(p + Vector3.up), d);
    }

    public void Hide()
    {
        Now = Step.Idle;
        board.gameObject.SetActive(false);
        foreach (var r in rivals) r.gameObject.SetActive(false);
    }

    public void Ride(Transform rider)
    {
        passenger = rider;
        Now = Step.Ride;
        Won = false;
        way = Side = after = 0;
        gap = lead;
        board.gameObject.SetActive(true);
        foreach (var r in rivals) r.gameObject.SetActive(true);
        drumStand.localPosition = Vector3.zero;
        drumStand.localRotation = Quaternion.identity;
        Pose();
        var (_, d) = On(0, 0);
        player.View.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        player.View.pitch = 16;
    }

    public void Strike()
    {
        if (!Near) return;
        Now = Step.Cut;
        Won = true;
        CombatSound.Play("swing2", .9f);
        CombatSound.Play("crack", .9f);
        CombatFx.Sparks(Drum, Vector3.up, 30, 1.2f);
        Trails.Slash(player.transform.position + Vector3.up * 1.1f, Quaternion.LookRotation(Drum - player.transform.position), 2, .8f, 20, -108, 104, .14f);
        player.View.Shake(.15f);
        player.Anim.Play("Slash1", .05f);
    }

    void Update()
    {
        if (Now == Step.Idle || Now == Step.Over || Time.deltaTime <= 0) return;
        float dt = Mathf.Min(Time.deltaTime, .05f), rush = Mathf.Lerp(.45f, 1, Mathf.Clamp01(way / 12));
        way += speed * rush * dt;
        Side = Mathf.Clamp(Side + player.Controls.Steer.x * steer * dt, -half, half);
        gap = Mathf.MoveTowards(gap, 1.2f, dt * (lead / (length / speed) * 2.1f));
        if (Now == Step.Cut)
        {
            after += dt;
            drumStand.localPosition += new Vector3(-3, 2 - after * 5, -2) * dt;
            drumStand.Rotate(new Vector3(260, 90, 140) * dt, Space.Self);
            gap += dt * 5;
        }
        Pose();
        if (way >= length - .5f || after > 2.4f) Now = Step.Over;
    }

    void Pose()
    {
        var (at, ahead) = On(way, Side);
        player.Motor.Path = at + Vector3.up * .16f;
        var flat = new Vector3(ahead.x, 0, ahead.z).normalized;
        player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-6 * Time.deltaTime));
        board.SetPositionAndRotation(at + Vector3.up * .06f, Quaternion.LookRotation(ahead) * Quaternion.Euler(0, player.Controls.Steer.x * 8, -player.Controls.Steer.x * 6));
        if (passenger) passenger.SetPositionAndRotation(board.TransformPoint(0, .1f, -.75f), Quaternion.LookRotation(flat));
        for (int i = 0; i < rivals.Length; i++)
        {
            bool spun = Now == Step.Cut && i > 0;   // 太鼓を失うと、ほかの橇は向きをそろえられない
            var (p, d) = On(way + gap + i * .9f, Lane(i) + .35f * Mathf.Sin(way * .22f + i * 2) + (spun ? after * (i == 1 ? 1.6f : 2.4f) : 0));
            rivals[i].SetPositionAndRotation(p + Vector3.up * .06f, Quaternion.LookRotation(d) * Quaternion.Euler(0, spun ? after * 320 : 0, 0));
        }
        if (Time.frameCount % 6 == 0) SakuraDust(at - flat * .8f);
    }

    static void SakuraDust(Vector3 at) => CombatFx.Petals(at + Vector3.up * .1f, Vector3.up, 3, 1.6f);
}
