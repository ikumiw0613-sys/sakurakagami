using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UniVRM10;

/// <summary>
/// 着せ替え。動き・当たり・刀はつぐみ本体が1つだけ持ち、服は見た目だけを取り替える。
/// 本体と違う服は、同じ骨組みを持つ別のモデルとして本体の外に置き、体の骨の姿勢を毎フレーム写す(髪や袖の揺れは、それぞれの服が自分で計算する)。
/// 服を増やすには、骨組みの寸法が同じ VRM を SceneBuilder の Outfits に足す。
/// </summary>
[DefaultExecutionOrder(10900)]   // 本体の姿勢が決まったあと、VRM の揺れ(11000)の前
public class Wardrobe : MonoBehaviour
{
    /// <summary>服ごとのモデル。0 は本体そのもの</summary>
    public Vrm10Instance[] looks;
    /// <summary>服ごとの解放ID(空なら最初から着られる)</summary>
    public string[] unlockIds;
    public int worn;
    public MirrorImage[] images;
    /// <summary>水の中のつぐみの体。服ごとに1組</summary>
    public SkinSet[] twin;

    [Serializable] public class SkinSet { public Renderer[] skins; }

    static readonly ExpressionKey Gauge = ExpressionKey.CreateCustom("gauge");
    PlayerController player;
    Renderer[][] bodies;
    Transform[][] bones;
    float gauge;

    public Vrm10Instance Now => looks[worn];
    /// <summary>物語の都合で、着替えを止めているあいだ入れておく。その間に選ばれた服は Wish に残る</summary>
    public bool Locked { get; set; }
    public int Wish { get; private set; } = -1;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        bodies = new Renderer[looks.Length][];
        bones = new Transform[looks.Length][];
        for (int i = 0; i < looks.Length; i++)
        {
            var _ = looks[i].Runtime;   // 揺れの計算は最初の姿勢を基準にするので、動き出す前に作っておく
            PlayerVisuals.Tidy(looks[i]);
            bodies[i] = looks[i].GetComponentsInChildren<SkinnedMeshRenderer>(true);
            bones[i] = new Transform[(int)HumanBodyBones.LastBone];
            for (int b = 0; b < bones[i].Length; b++) if (looks[i].TryGetBoneTransform((HumanBodyBones)b, out var t)) bones[i][b] = t;
        }
    }

    void Start() => SetOutfit(worn);

    /// <summary>番号 n の服が解放済みか(解放IDが未設定なら常に true)</summary>
    public bool CanWear(int n)
    {
        if (looks == null || n < 0 || n >= looks.Length) return false;
        if (unlockIds == null || n >= unlockIds.Length || string.IsNullOrEmpty(unlockIds[n])) return true;
        return !GameProgress.I || GameProgress.I.State == null || GameProgress.I.State.IsOutfitUnlocked(unlockIds[n]);
    }

    /// <summary>服を替える。起動画面(HTML)の SendMessage からも呼ばれる</summary>
    public void SetOutfit(int n)
    {
        n = Mathf.Clamp(n, 0, looks.Length - 1);
        if (!CanWear(n)) return;
        if (Locked) { Wish = n; return; }
        Wish = -1;
        bool changed = n != worn;
        worn = n;
        for (int i = 0; i < looks.Length; i++)
        {
            if (i > 0) looks[i].gameObject.SetActive(i == n);
            foreach (var r in bodies[i]) r.enabled = i == n;
        }
        if (changed) Now.Runtime.SpringBone.RestoreInitialTransform();
        Pose();
        player.Visuals.Dress(Now);
        player.Face.Dress(Now);
        foreach (var m in images) if (m) m.Dress(n);
        for (int i = 0; i < twin.Length; i++) foreach (var r in twin[i].skins) r.enabled = i == n;
        if (changed && player.Session.Playing) CombatFx.Petals(transform.position + Vector3.up, Vector3.up, 60, 3);
    }

    void LateUpdate()
    {
        Pose();
        if (player.Session.Paused) return;
        // 背中の水鏡の花びらは、たまった桜の紋の数だけ灯る
        float full = player.Combat ? player.Combat.Crest / PlayerCombat.CrestMost : 0;
        gauge = Mathf.Lerp(gauge, full, 1 - Mathf.Exp(-9 * Time.deltaTime));
        if (Mathf.Abs(gauge - full) < .002f) gauge = full;
        Now.Runtime.Expression.SetWeight(Gauge, gauge);
    }

    void Pose()
    {
        if (worn == 0) return;
        looks[worn].transform.SetPositionAndRotation(transform.position, transform.rotation);
        var from = bones[0];
        var to = bones[worn];
        to[0].localPosition = from[0].localPosition;
        for (int b = 0; b < to.Length; b++) if (to[b] && from[b]) to[b].localRotation = from[b].localRotation;
    }

#if UNITY_EDITOR || !UNITY_WEBGL
    // ブラウザでは T キーも HTML が受け持つ(選んだ服を覚えるため)
    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.tKey.wasPressedThisFrame && !player.Controls.scripted)
        {
            for (int i = 1; i <= looks.Length; i++)
            {
                int next = (worn + i) % looks.Length;
                if (CanWear(next)) { SetOutfit(next); break; }
            }
        }
    }
#endif
}
