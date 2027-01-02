using System;
using UnityEngine;

/// <summary>
/// 広いマップの草木。1本を8バイト(x z y 向き 大きさ)に詰めた並びを、始まるときにほどいて Scatter へ渡す。
/// 行列をシーンへそのまま書くと、第三章の広さでは読み込みが重くなるため。
/// </summary>
[RequireComponent(typeof(Scatter)), DefaultExecutionOrder(-50)]
public class Meadow : MonoBehaviour
{
    [Serializable]
    public class Kind
    {
        public string name;
        public Mesh mesh;
        public Material[] mats;
        public TextAsset data;
        public float maxDist = 120, cell = 24;
        public bool shadow;
        public int layer;
        [Tooltip("幹や岩の当たりの半径 (m)。0 なら素通り")] public float solid;
        [Tooltip("当たりを丸い岩にする(false なら、立った幹)")] public bool round;
    }

    public const float Half = 320, Low = -20, Span = 180;   // 詰めた座標の範囲
    public Kind[] kinds;

    void Awake() => Unpack();

    public void Unpack()
    {
        var sets = new Scatter.Set[kinds.Length];
        for (int k = 0; k < kinds.Length; k++)
        {
            var d = kinds[k];
            var b = d.data.bytes;
            var m = new Matrix4x4[b.Length / 8];
            for (int i = 0; i < m.Length; i++)
            {
                int o = i * 8;
                var at = new Vector3(BitConverter.ToUInt16(b, o) / 65535f * Half * 2 - Half, BitConverter.ToUInt16(b, o + 4) / 65535f * Span + Low, BitConverter.ToUInt16(b, o + 2) / 65535f * Half * 2 - Half);
                float size = b[o + 7] / 255f * 4;
                m[i] = Matrix4x4.TRS(at, Quaternion.Euler(0, b[o + 6] / 256f * 360, 0), Vector3.one * size);
                if (d.solid > 0 && Application.isPlaying) Solid(d, at, size);
            }
            sets[k] = new Scatter.Set { mesh = d.mesh, mats = Veiled(d.mats), m = m, maxDist = d.maxDist, cell = d.cell, shadow = d.shadow, layer = d.layer };
        }
        var s = GetComponent<Scatter>();
        s.sets = sets;
        s.enabled = false;
        s.enabled = true;
    }

    /// <summary>カメラの間近や、つぐみの手前に来た幹と枝を、社の桜の幹と同じ網目で透かす。false なら元のまま</summary>
    public static bool VeilBark = true;
    static Material thin;
    static Material[] Veiled(Material[] mats)
    {
        if (!VeilBark || !Application.isPlaying) return mats;
        var all = (Material[])mats.Clone();
        for (int i = 0; i < all.Length; i++)
        {
            if (!all[i] || all[i].name != "bark2") continue;
            if (!thin) { thin = new Material(all[i]) { name = "bark2_veil" }; thin.EnableKeyword("_VEIL"); }   // 素材そのものは第二章も使うので、写しを変える
            all[i] = thin;
        }
        return all;
    }

    // 幹の当たり。カメラは避けない層に置く
    Transform solids;
    void Solid(Kind d, Vector3 at, float size)
    {
        if (!solids) { solids = new GameObject("草木の当たり") { layer = Layers.Unseen }.transform; solids.SetParent(transform, false); }
        if (d.round) { var s = solids.gameObject.AddComponent<SphereCollider>(); s.center = at; s.radius = d.solid * size; return; }
        var c = solids.gameObject.AddComponent<CapsuleCollider>();
        c.center = at + Vector3.up * 1.6f;
        c.radius = d.solid * size;
        c.height = 5;
    }

    /// <summary>1本を詰める(シーンを組み立てるとき)</summary>
    public static void Pack(System.IO.BinaryWriter w, Vector3 at, float yaw, float size)
    {
        w.Write((ushort)Mathf.RoundToInt(Mathf.Clamp01((at.x + Half) / (Half * 2)) * 65535));
        w.Write((ushort)Mathf.RoundToInt(Mathf.Clamp01((at.z + Half) / (Half * 2)) * 65535));
        w.Write((ushort)Mathf.RoundToInt(Mathf.Clamp01((at.y - Low) / Span) * 65535));
        w.Write((byte)(Mathf.RoundToInt(Mathf.Repeat(yaw, 360) / 360 * 256) & 255));
        w.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(size / 4) * 255));
    }
}
