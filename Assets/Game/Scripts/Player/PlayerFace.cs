using UnityEngine;
using UniVRM10;

/// <summary>表情の切り替えとまばたき</summary>
public class PlayerFace : MonoBehaviour
{
    public static readonly ExpressionPreset[] Presets = { ExpressionPreset.happy, ExpressionPreset.relaxed, ExpressionPreset.sad, ExpressionPreset.angry, ExpressionPreset.surprised };
    public Vrm10Instance vrm;

    readonly float[] weight = new float[Presets.Length];
    static readonly ExpressionKey Resolve = ExpressionKey.CreateCustom("resolve");
    const int Angry = 3;
    float blink = 2, mouth, talk, resolve;
    bool resolute;

    /// <summary>着ている服のモデルを替える</summary>
    public void Dress(Vrm10Instance next)
    {
        vrm = next;
        resolute = next.Runtime.Expression.GetWeights().ContainsKey(Resolve);
    }

    /// <summary>話している間、毎フレーム呼ぶ。口を動かす</summary>
    public void Speak() => talk = .12f;

    /// <param name="fighting">行動が決めた表情か。戦う顔を持つモデルなら、怒り顔の代わりにそれを使う</param>
    public void Tick(float dt, int face, bool fighting = false)
    {
        if (!vrm || vrm.Runtime == null) return;
        var expression = vrm.Runtime.Expression;
        float k = 1 - Mathf.Exp(-14 * dt);
        bool fierce = resolute && fighting && face == Angry;
        if (fierce) face = -1;
        resolve += ((fierce ? 1 : 0) - resolve) * k;
        if (resolute) expression.SetWeight(Resolve, resolve);
        for (int i = 0; i < Presets.Length; i++)
        {
            weight[i] += ((i == face ? 1 : 0) - weight[i]) * k;
            expression.SetWeight(ExpressionKey.CreateFromPreset(Presets[i]), weight[i]);
        }
        talk -= dt;
        float open = talk > 0 ? Mathf.Abs(Mathf.Sin(Time.time * 11) * Mathf.Sin(Time.time * 6.3f)) * .75f : 0;
        if (open > 0 || mouth > .001f)
        {
            mouth = Mathf.Lerp(mouth, open, 1 - Mathf.Exp(-24 * dt));
            expression.SetWeight(ExpressionKey.CreateFromPreset(ExpressionPreset.aa), mouth);
        }
        blink -= dt;
        if (blink < -.16f) blink = Random.Range(1.8f, 5.3f);
        expression.SetWeight(ExpressionKey.CreateFromPreset(ExpressionPreset.blink), blink < 0 ? Mathf.Sin(-blink / .16f * Mathf.PI) : 0);
    }
}
