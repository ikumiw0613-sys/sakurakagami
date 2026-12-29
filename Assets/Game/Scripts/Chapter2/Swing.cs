using UnityEngine;

/// <summary>蝶番で動く物(跳ね橋、梯子段、桟橋、竹の戸)。一度動かしたら戻らない</summary>
public class Swing : MonoBehaviour
{
    [Tooltip("初めの傾き。0 が、下ろし終えた姿")] public Vector3 raised;
    public float seconds = 1.6f;
    public Hook[] hooks;
    [Tooltip("一緒に動く物")] public Swing also;
    [Tooltip("動く途中や上がっているあいだ、通れないようにふさぐ壁")] public Collider bar;
    [Tooltip("これが動き終わるまで使えない")] public Swing after;
    Quaternion rest;
    float t;

    public bool Moved { get; private set; }
    public bool Done => t >= 1;

    void Awake()
    {
        rest = transform.localRotation;
        foreach (var h in hooks) { h.Ready = () => !Moved && (!after || after.Done); h.Used += Go; }
        Pose();
    }

    public void Go()
    {
        if (Moved) return;
        Moved = true;
        CombatSound.Play("garden_wood", .8f);
        if (also) also.Go();
    }

    void Update()
    {
        if (!Moved || t >= 1) return;
        t = Mathf.MoveTowards(t, 1, Time.deltaTime / seconds);
        if (t >= 1) CombatSound.Play("garden_door", .6f);
        Pose();
    }

    void Pose()
    {
        float k = t * t * (2.2f - 1.2f * t);   // 終わりに向かって速く倒れる
        transform.localRotation = rest * Quaternion.Euler(raised * (1 - k));
        if (bar) bar.enabled = t < 1;
    }
}
