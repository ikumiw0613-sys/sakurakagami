using System.Collections.Generic;
using UnityEngine;

/// <summary>小妖の体。浮いた体の傾き、両手の置き場所、裾と尾のなびきを作る。骨は作ったときの向きがすべて 0(顔は +Z)</summary>
public class KoyoRig : MonoBehaviour
{
    public Transform[] bones;

    [Header("姿勢(なめらかに追いかける)")] public Vector3 lean, turn, nod;
    public float sink;
    public Vector3 right, left;            // 手の位置(体から見て)
    public Vector3 blade = Vector3.forward, edge = Vector3.up;   // 切っ先の向きと、刃の背の向き
    public float response = 10;
    public Vector3 Velocity { get; set; }

    class Arm { public Transform upper, lower, hand; public Vector3 a, b, rest1, rest2, now; }
    Arm[] arms;
    Transform hip, chest, head;
    readonly Transform[] hem = new Transform[4], tail = new Transform[4];
    Vector3 hipRest, leanNow, turnNow, nodNow, drift;
    Quaternion bladeNow = Quaternion.identity;
    float sinkNow, clock;

    public static readonly Vector3 RestRight = new Vector3(.36f, .78f, .24f), RestLeft = new Vector3(-.34f, .74f, .18f);
    public Transform Head => head;
    public Vector3 Tip => arms[0].hand.position + arms[0].hand.rotation * new Vector3(0, .05f, .66f);
    public Vector3 Palm => arms[1].hand.position;

    Transform F(string n) { foreach (var b in bones) if (b.name == n) return b; return null; }

    void Awake()
    {
        hip = F("hip"); chest = F("chest"); head = F("head");
        hipRest = hip.localPosition;
        for (int i = 0; i < 4; i++) { hem[i] = F("hem" + i); tail[i] = F("tail" + i); }
        arms = new Arm[2];
        for (int i = 0; i < 2; i++)
        {
            var n = i == 0 ? "R" : "L";
            var a = arms[i] = new Arm { upper = F("upper" + n), lower = F("lower" + n), hand = F("hand" + n) };
            a.rest1 = a.lower.localPosition;
            a.rest2 = a.hand.localPosition;
        }
        clock = Random.value * 10;
        Snap();
    }

    /// <summary>構えに戻す</summary>
    public void Snap()
    {
        Relax();
        leanNow = turnNow = nodNow = drift = Vector3.zero;
        sinkNow = 0;
        arms[0].now = right;
        arms[1].now = left;
    }

    public void Relax()
    {
        lean = turn = nod = Vector3.zero;
        sink = 0;
        right = RestRight;
        left = RestLeft;
        blade = new Vector3(-.35f, .45f, .8f);
        edge = Vector3.up;
        response = 10;
    }

    public void Pose(float dt)
    {
        clock += dt;
        float k = 1 - Mathf.Exp(-response * dt);
        leanNow = Vector3.Lerp(leanNow, lean, k);
        turnNow = Vector3.Lerp(turnNow, turn, k);
        nodNow = Vector3.Lerp(nodNow, nod, k);
        sinkNow = Mathf.Lerp(sinkNow, sink, k);
        drift = Vector3.Lerp(drift, Vector3.ClampMagnitude(Velocity, 9), 1 - Mathf.Exp(-6 * dt));
        float breath = Mathf.Sin(clock * 2.1f);
        hip.localPosition = hipRest + new Vector3(0, .05f + breath * .035f - sinkNow, 0);
        hip.localRotation = Quaternion.Euler(leanNow + new Vector3(drift.z * 2.6f, 0, -drift.x * 2.6f));
        chest.localRotation = Quaternion.Euler(turnNow + new Vector3(breath * 1.5f, 0, 0));
        head.localRotation = Quaternion.Euler(nodNow + new Vector3(-drift.z * 1.6f, -turnNow.y * .7f, Mathf.Sin(clock * 1.3f) * 5));
        for (int i = 0; i < 4; i++)
        {
            // 裾は動きと反対へなびく
            float s = Mathf.Sin(clock * 3.1f + i * 1.7f) * 5;
            hem[i].localRotation = Quaternion.Euler(drift.z * 5 + s, 0, -drift.x * 5 + s * .6f);
            float w = Mathf.Sin(clock * 2.3f - i * .8f);
            tail[i].localRotation = Quaternion.Euler(w * 4 + drift.z * 1.5f, Mathf.Sin(clock * 1.7f - i * .7f) * 9 + drift.x * 3, 0);
        }
        bladeNow = Quaternion.Slerp(bladeNow, Quaternion.LookRotation(blade, edge), 1 - Mathf.Exp(-response * 1.6f * dt));
        Bend(arms[0], right + new Vector3(0, -sinkNow, 0), 1, k);
        Bend(arms[1], left + new Vector3(0, -sinkNow, 0), -1, k);
        arms[0].hand.rotation = transform.rotation * bladeNow;
    }

    // 肩から手まで2本の骨で届かせる。ひじは外と下へ逃がす
    void Bend(Arm a, Vector3 goal, float side, float k)
    {
        a.now = Vector3.Lerp(a.now, goal, k);
        var s = a.upper.position;
        float l1 = a.rest1.magnitude, l2 = a.rest2.magnitude;
        var to = transform.TransformPoint(a.now) - s;
        float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .995f);
        to = to.normalized;
        float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
        var pole = Vector3.ProjectOnPlane(transform.rotation * new Vector3(side, -.5f, -.3f), to).normalized;
        var elbow = s + to * x + pole * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        var root = transform.rotation;
        a.upper.rotation = Quaternion.FromToRotation(root * a.rest1, elbow - s) * root;
        a.lower.rotation = Quaternion.FromToRotation(root * a.rest2, s + to * d - elbow) * root;
    }
}
