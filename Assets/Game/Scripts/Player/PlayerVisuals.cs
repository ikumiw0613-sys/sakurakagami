using UniGLTF.SpringBoneJobs.Blittables;
using UnityEngine;
using UniVRM10;

/// <summary>つぐみのモデルの見た目: 輪郭線の設定、髪と服に当たる風</summary>
public class PlayerVisuals : MonoBehaviour
{
    public Vrm10Instance vrm;

    bool paused;

    void Awake() => Tidy(vrm);

    public static void Tidy(Vrm10Instance vrm)
    {
        // 輪郭線なしの材質は輪郭線パスで描かない(WebGL2 で描画エラーになるため)
        foreach (var r in vrm.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m && !m.IsKeywordEnabled("_MTOON_OUTLINE_WORLD") && !m.IsKeywordEnabled("_MTOON_OUTLINE_SCREEN")) m.SetShaderPassEnabled("MToonOutline", false);
    }

    public void Tick()
    {
        if (!vrm || vrm.Runtime == null || !SakuraWorld.I) return;
        vrm.Runtime.SpringBone.SetModelLevel(vrm.transform, new BlittableModelLevel(SakuraWorld.I.Wind * (.10f + .24f * Mathf.PerlinNoise(Time.time * 1.1f, 3))));
    }

    /// <summary>揺れものは時間を止めても惰性で動き続けるので、ポーズ中は計算ごと止める</summary>
    public void SetPaused(bool on)
    {
        paused = on;
        vrm.enabled = !on;
    }

    /// <summary>着ている服のモデルを替える。着ていない方は揺れの計算も止まる</summary>
    public void Dress(Vrm10Instance next)
    {
        if (vrm && vrm != next) vrm.enabled = false;
        vrm = next;
        vrm.enabled = !paused;
    }
}
