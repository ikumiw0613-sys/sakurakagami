using UnityEngine;

/// <summary>
/// つぐみ・ひわの足元とピクニック小物に、シェーダー統合型の接地影(Contact AO)を送る。
/// 地面・木橋・石段・敷物の法線と高さ差を見て暗くするため、坂道や曲線橋でのめり込みや浮き・二重影が起きず、Draw Call も増えない。
/// </summary>
[DefaultExecutionOrder(250)]   // 移動・アニメ・Wardrobe のあと、描画の直前
public class ContactShadows : MonoBehaviour
{
    public const int Slots = 10;
    const int GroundMask = 1;   // Default レイヤー(地形・木橋・石段・敷物)。人物(PlayerL)や見えない壁(Unseen)は含めない

    public PlayerController player;
    public Sister sister;
    public Transform picnic;

    readonly Vector4[] pos = new Vector4[Slots];
    readonly Vector4[] param = new Vector4[Slots];

    Transform tLeft, tRight, sLeft, sRight;
    Animator lastTsugumi, lastSister;

    void OnDisable()
    {
        for (int i = 0; i < Slots; i++) pos[i] = param[i] = Vector4.zero;
        Shader.SetGlobalVectorArray("_SkContact", pos);
        Shader.SetGlobalVectorArray("_SkContactP", param);
    }

    void ResolveBones()
    {
        if (player && player.Anim && player.Anim.animator != lastTsugumi)
        {
            lastTsugumi = player.Anim.animator;
            tLeft = lastTsugumi ? lastTsugumi.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            tRight = lastTsugumi ? lastTsugumi.GetBoneTransform(HumanBodyBones.RightFoot) : null;
        }
        if (sister && sister.animator != lastSister)
        {
            lastSister = sister.animator;
            sLeft = lastSister ? lastSister.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            sRight = lastSister ? lastSister.GetBoneTransform(HumanBodyBones.RightFoot) : null;
        }
    }

    void LateUpdate()
    {
        ResolveBones();
        for (int i = 0; i < Slots; i++) pos[i] = param[i] = Vector4.zero;

        // 0..2: つぐみの左足・右足・体幹(裾まわりの柔らかい疑似AO)
        if (player && player.gameObject.activeInHierarchy)
        {
            WriteFoot(0, tLeft, player.transform.position, 1f);
            WriteFoot(1, tRight, player.transform.position, 1f);
            WriteBody(2, player.transform.position, 1f);
        }

        // 3..5: ひわ(序章のみ)
        if (sister && sister.gameObject.activeInHierarchy)
        {
            float sc = Mathf.Clamp(sister.tall, .55f, 1.1f);
            WriteFoot(3, sLeft, sister.transform.position, sc);
            WriteFoot(4, sRight, sister.transform.position, sc);
            WriteBody(5, sister.transform.position, sc);
        }

        // 6..8: 一本桜の下のピクニック小物(籠・お盆とおにぎり・湯呑み)
        if (picnic && picnic.gameObject.activeInHierarchy && player)
        {
            var d = picnic.position - player.transform.position;
            if (d.sqrMagnitude < 40f * 40f)
            {
                // village.py の sato_picnic ローカル配置に対応(Blender X,Y,Z → Unity X,Z,Y)
                Set(6, picnic.TransformPoint(new Vector3(.62f, .04f, .36f)), .34f, .62f, .075f, .45f);   // 籠
                Set(7, picnic.TransformPoint(new Vector3(-.03f, .04f, .09f)), .30f, .58f, .075f, .40f);  // お盆・おにぎり
                Set(8, picnic.TransformPoint(new Vector3(-.45f, .04f, .20f)), .12f, .52f, .065f, .35f);  // 湯呑み
            }
        }

        Shader.SetGlobalVectorArray("_SkContact", pos);
        Shader.SetGlobalVectorArray("_SkContactP", param);
    }

    void WriteFoot(int slot, Transform foot, Vector3 fallbackRoot, float scale)
    {
        if (!foot) return;
        // 足首ボーンから靴底(-0.11m)を基準に真下の地面を探す
        Vector3 fp = foot.position;
        float soleY = fp.y - .11f * scale;
        Vector3 origin = new Vector3(fp.x, Mathf.Max(fp.y, fallbackRoot.y) + .45f, fp.z);
        if (!Physics.Raycast(origin, Vector3.down, out var hit, 2.2f, GroundMask, QueryTriggerInteraction.Ignore)) return;

        float lift = Mathf.Max(0f, soleY - hit.point.y);
        // ジャンプや振り上げで足が地面から離れるほど、影を広く薄くして不自然な追従を防ぐ
        float fade = Mathf.Exp(-lift * 4.2f);
        if (fade < .03f) return;
        float radius = (.24f + lift * .35f) * scale;
        float strength = .88f * fade;
        float heightFalloff = .24f * scale;
        float softness = Mathf.Clamp01(.22f + lift * 1.4f);
        Set(slot, hit.point, radius, strength, heightFalloff, softness);
    }

    void WriteBody(int slot, Vector3 root, float scale)
    {
        Vector3 origin = root + Vector3.up * .75f;
        if (!Physics.Raycast(origin, Vector3.down, out var hit, 3.2f, GroundMask, QueryTriggerInteraction.Ignore)) return;

        float lift = Mathf.Max(0f, root.y - hit.point.y);
        float fade = Mathf.Exp(-lift * 1.45f);
        if (fade < .03f) return;
        float radius = (.54f + lift * .28f) * scale;
        float strength = .42f * fade;
        float heightFalloff = .34f * scale;
        float softness = .80f;
        Set(slot, hit.point, radius, strength, heightFalloff, softness);
    }

    void Set(int slot, Vector3 worldPos, float radius, float strength, float heightFalloff, float softness)
    {
        pos[slot] = new Vector4(worldPos.x, worldPos.y, worldPos.z, radius);
        param[slot] = new Vector4(strength, heightFalloff, softness, 0);
    }
}
