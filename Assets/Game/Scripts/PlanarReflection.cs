using UnityEngine; using UnityEngine.Rendering.Universal;
/// <summary>水面(y=0)の映り込み。水面で折り返した位置のカメラで描き、上下を返して使う。昼の里では川が視界にないフレームの二重描画を省く</summary>
[DefaultExecutionOrder(300)]
public class PlanarReflection : MonoBehaviour
{
    public Camera view, mirror; [Range(.2f, 1)] public float scale = .6f; [Tooltip("何フレームに1回描き直すか")] public int every = 1; public LayerMask mask = ~0;
    [Header("昼の里の川の範囲(視界外なら映り込みを休む)")] public Vector3 riverCenter = new Vector3(1500, 0, 0); public Vector3 riverSize = new Vector3(160, 2, 32);
    RenderTexture rt;
    readonly Plane[] planes = new Plane[6];

    /// <summary>いま水面がカメラに映り得るか</summary>
    public bool Needed()
    {
        if (!view || !mirror) return false;
        if (SakuraWorld.I && SakuraWorld.I.Place != null)
        {
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            var b = new Bounds(riverCenter, riverSize);
            if (!GeometryUtility.TestPlanesAABB(planes, b)) return false;
            if (b.SqrDistance(view.transform.position) > 75f * 75f) return false;
        }
        return true;
    }

    public void Refresh()
    {
        if (!view || !mirror) return; int w = Mathf.Max(64, (int)(view.pixelWidth * scale)), h = Mathf.Max(64, (int)(view.pixelHeight * scale));
        if (!rt || rt.width != w || rt.height != h) { if (rt) { mirror.targetTexture = null; rt.Release(); DestroyImmediate(rt); } rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "SkReflection", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; rt.Create(); mirror.targetTexture = rt; }
        var p = view.transform.position; p.y = -p.y; var d = view.transform.forward; d.y = -d.y; mirror.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d, Vector3.up)); mirror.fieldOfView = view.fieldOfView; mirror.aspect = view.aspect; mirror.nearClipPlane = view.nearClipPlane; mirror.farClipPlane = view.farClipPlane; mirror.cullingMask = mask; mirror.ResetProjectionMatrix();
        var m = mirror.worldToCameraMatrix; var n = m.MultiplyVector(Vector3.up); var q = m.MultiplyPoint(new Vector3(0, -.02f, 0)); mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(q, n))); Shader.SetGlobalTexture("_SkReflection", rt);
    }
    void LateUpdate()
    {
        bool active = Needed();
        bool now = active && (every <= 1 || Time.frameCount % every == 0);
        if (mirror) mirror.enabled = now;
        if (now) Refresh();
    }
    void OnDestroy() { if (rt) rt.Release(); }
}
