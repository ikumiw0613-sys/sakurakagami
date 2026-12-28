using UnityEngine;

/// <summary>桜に住む小さな妖怪。眠る・うとうとする・見つめる・仲間を揺り起こす・はしゃぐ、の動きをここで作る。戦いには加わらない</summary>
public class Kodama : MonoBehaviour
{
    public enum Mode { Sleep, Drowsy, Idle, Shake, Cheer, Peek }

    public Transform[] bones;   // 体 頭 左手 右手 開いた目 閉じた目 頭の飾り 左足 右足
    [Header("もとの形(高さ1前後)に対する大きさ")] public float size = .6f;
    [Header("眠るときの寄りかかり (度)")] public Vector3 lean = new Vector3(-14, 0, 0);

    public Mode Now { get; private set; } = Mode.Idle;
    /// <summary>目を開けているか</summary>
    public bool EyesOpen => eyes > .5f;
    public Vector3 Eye => transform.TransformPoint(0, .64f, .1f);
    /// <summary>見つめる相手。なければ正面</summary>
    public Transform Gaze { get; set; }

    Quaternion[] rest;
    Vector3 bodyRest, home;
    Quaternion homeTurn;
    float clock, eyes = 1, blink = 2, wake, talk, hop;
    Vector3 body, head, left, right;

    void Awake()
    {
        rest = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
        bodyRest = bones[0].localPosition;
        transform.localScale = Vector3.one * size;
        home = transform.position;
        homeTurn = transform.rotation;
        clock = Random.value * 20;
    }

    public void Be(Mode m)
    {
        if (Now == Mode.Sleep && m != Mode.Sleep) wake = 1.6f;   // 起きぬけに、伸びをする
        Now = m;
    }

    /// <summary>台詞を話しているあいだ、毎フレーム呼ぶ</summary>
    public void Speak() => talk = .15f;

    public void Stand(Vector3 at, Vector3 toward)
    {
        toward -= at;
        toward.y = 0;
        transform.SetPositionAndRotation(at, toward.sqrMagnitude < .001f ? transform.rotation : Quaternion.LookRotation(toward));
    }

    public void Home() => transform.SetPositionAndRotation(home, homeTurn);

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (dt <= 0) return;
        clock += dt;
        talk -= dt;
        wake = Mathf.MoveTowards(wake, 0, dt);
        float t = clock, breath = Mathf.Sin(t * 1.9f), up = 0;
        Vector3 b = Vector3.zero, h = Vector3.zero, l = Vector3.zero, r = Vector3.zero;
        bool open = true;
        switch (Now)
        {
            case Mode.Sleep:
                open = false;
                b = lean + new Vector3(Mathf.Sin(t * 1.1f) * 1.6f, 0, 0);
                h = new Vector3(17 + Mathf.Sin(t * 1.1f) * 2, 0, 13);
                l = new Vector3(18, 0, -8);
                r = new Vector3(18, 0, 8);
                break;
            case Mode.Drowsy:
                // こくり、と落ちて、はっと戻る
                float nod = Mathf.Repeat(t * .23f, 1), drop = Mathf.SmoothStep(0, 1, nod / .8f) * (1 - Mathf.SmoothStep(0, 1, (nod - .84f) / .06f));
                open = nod < .45f || nod > .88f || talk > 0;
                h = new Vector3(20 * drop + 3, 0, 5 * drop);
                b = new Vector3(5 * drop + breath, 0, 0);
                break;
            case Mode.Idle: b = new Vector3(breath * 1.2f, 0, Mathf.Sin(t * .8f) * 2); h = new Vector3(-6, 0, Mathf.Sin(t * .9f) * 5); break;
            case Mode.Shake:
                float s = Mathf.Sin(t * 9) * Mathf.Clamp01(Mathf.Sin(t * 1.3f) * 3 + 1);
                b = new Vector3(13 + s * 4, 0, 0);
                h = new Vector3(6 - s * 4, 0, s * 3);
                l = new Vector3(-62 + s * 14, 0, 0);
                r = new Vector3(-62 + s * 14, 0, 0);
                break;
            case Mode.Cheer:
                float j = Mathf.Abs(Mathf.Sin(t * 4.6f));
                up = j * .20f;
                h = new Vector3(-12, 0, Mathf.Sin(t * 4.6f) * 8);
                l = new Vector3(0, 0, -128 + Mathf.Sin(t * 13) * 16);
                r = new Vector3(0, 0, 128 + Mathf.Sin(t * 13 + 1) * 16);
                break;
            case Mode.Peek: b = new Vector3(5, 0, -11 + breath); h = new Vector3(0, 0, -8); break;
        }
        if (wake > 0)
        {
            float w = Mathf.Sin(Mathf.Clamp01(1 - wake / 1.6f) * Mathf.PI);
            l = Vector3.Lerp(l, new Vector3(0, 0, -140), w);
            r = Vector3.Lerp(r, new Vector3(0, 0, 140), w);
            h.x -= 16 * w;
        }
        if (talk > 0) { h.x += Mathf.Sin(t * 12) * 3.5f; hop = Mathf.Abs(Mathf.Sin(t * 6)) * .02f; } else hop = Mathf.MoveTowards(hop, 0, dt);
        if (Gaze && Now != Mode.Sleep && Now != Mode.Drowsy)
        {
            var d = transform.InverseTransformPoint(Gaze.position + Vector3.up * 1.25f) - new Vector3(0, .6f, 0);
            h.y += Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -36, 36);
            h.x -= Mathf.Clamp(Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg * .6f, -8, 24);
        }
        float k = 1 - Mathf.Exp(-9 * dt);
        body = Vector3.Lerp(body, b, k);
        head = Vector3.Lerp(head, h, k);
        left = Vector3.Lerp(left, l, k);
        right = Vector3.Lerp(right, r, k);
        bones[0].localPosition = bodyRest + Vector3.up * (up + hop);
        bones[0].localRotation = rest[0] * Quaternion.Euler(body);
        bones[1].localRotation = rest[1] * Quaternion.Euler(head);
        bones[2].localRotation = rest[2] * Quaternion.Euler(left);
        bones[3].localRotation = rest[3] * Quaternion.Euler(right);
        bones[6].localRotation = rest[6] * Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4, 0, Mathf.Sin(t * 1.7f) * 5);
        bones[7].localPosition = new Vector3(bones[7].localPosition.x, .06f + up, bones[7].localPosition.z);
        bones[8].localPosition = new Vector3(bones[8].localPosition.x, .06f + up, bones[8].localPosition.z);
        blink -= dt;
        if (blink < -.12f) blink = Random.Range(1.6f, 4.6f);
        eyes = Mathf.MoveTowards(eyes, open ? 1 : 0, dt * 7);
        bool lit = eyes > .5f && blink > 0;
        bones[4].localScale = lit ? Vector3.one : Vector3.zero;
        bones[5].localScale = lit ? Vector3.zero : Vector3.one;
    }
}
