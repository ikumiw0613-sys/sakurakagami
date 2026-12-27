using UnityEngine;

/// <summary>
/// 剣戟の時間。命中の瞬間に全体を止め(ヒットストップ)、見切ったときは敵と周囲だけを遅くする。
/// ポーズは Time.timeScale が受け持つので、ここでは触らない。敵や弾は Time.deltaTime * CombatTime.World で動かす。
/// </summary>
public static class CombatTime
{
    static float stopUntil, slowUntil, slowScale = 1;

    static bool Stopped => Time.time < stopUntil;
    /// <summary>つぐみの時間の速さ</summary>
    public static float Player => Stopped ? 0 : 1;
    /// <summary>敵・弾・舞う花びらの時間の速さ</summary>
    public static float World => Stopped ? 0 : Time.time < slowUntil ? slowScale : 1;
    public static bool Slowed => Time.time < slowUntil;

    public static void Stop(float seconds) => stopUntil = Mathf.Max(stopUntil, Time.time + seconds);

    public static void Slow(float seconds, float scale)
    {
        slowUntil = Time.time + seconds;
        slowScale = scale;
    }

    public static void Clear()
    {
        stopUntil = slowUntil = 0;
        slowScale = 1;
    }
}
