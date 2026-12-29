using UnityEngine;

/// <summary>乗っていると沈む飛び石。離れてしばらくすると浮き上がる</summary>
public class SinkStone : MonoBehaviour
{
    const float Hold = 1.0f, Down = 1.1f, Depth = 1.75f, Wait = 2.2f, Up = 1.4f;   // 沈み始めるまで / 沈む速さ (m/s) / 深さ / 戻り始めるまで / 戻る速さ
    float top, sunk, stood, left;
    bool under;

    void Awake() => top = transform.position.y;

    /// <summary>このフレームに、つぐみが乗っている</summary>
    public void Step() => under = true;

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (under) { stood += dt; left = 0; } else { stood = 0; left += dt; }
        if (stood > Hold) sunk = Mathf.MoveTowards(sunk, Depth, Down * dt);
        else if (left > Wait) sunk = Mathf.MoveTowards(sunk, 0, Up * dt);
        float shiver = stood > 0 && stood < Hold ? .025f * Mathf.Sin(stood * 40) : 0;
        var p = transform.position;
        p.y = top - sunk + shiver;
        transform.position = p;
        under = false;
    }
}
