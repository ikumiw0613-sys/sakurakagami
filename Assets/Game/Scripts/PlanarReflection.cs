using System.Collections.Generic;
using UnityEngine; using UnityEngine.Rendering.Universal;
/// <summary>水面(ふつうは y=0)の映り込み。水面で折り返した位置のカメラで描き、上下を返して使う。水面が視界外のフレームは描画を省く</summary>
[DefaultExecutionOrder(300)]
public class PlanarReflection : MonoBehaviour
{
    public Camera view, mirror; [Range(.2f, 1)] public float scale = .6f; [Tooltip("何フレームに1回描き直すか")] public int every = 1; public LayerMask mask = ~0; [Tooltip("映す水面の高さ")] public float height; RenderTexture rt;
    const int WaterLayer = 4;
    readonly Plane[] frustum = new Plane[6];
    Renderer[] waters;

    bool WaterVisible()
    {
        if (!view || view.transform.position.y < height - .15f) return false;
        if (waters == null)
        {
            var list = new List<Renderer>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r && r.gameObject.layer == WaterLayer) list.Add(r);
            waters = list.ToArray();
        }
        if (waters.Length == 0) return true;
        GeometryUtility.CalculateFrustumPlanes(view, frustum);
        for (int i = 0; i < waters.Length; i++)
        {
            var r = waters[i];
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            var b = r.bounds;
            b.Expand(new Vector3(0, .6f, 0));
            if (GeometryUtility.TestPlanesAABB(frustum, b)) return true;
        }
        return false;
    }

    public void Refresh()
    {
        if (!view || !mirror) return; int w = Mathf.Max(64, (int)(view.pixelWidth * scale)), h = Mathf.Max(64, (int)(view.pixelHeight * scale));
        if (!rt || rt.width != w || rt.height != h) { if (rt) { mirror.targetTexture = null; rt.Release(); DestroyImmediate(rt); } rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "SkReflection", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; rt.Create(); mirror.targetTexture = rt; }
        var p = view.transform.position; p.y = 2 * height - p.y; var d = view.transform.forward; d.y = -d.y; mirror.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d, Vector3.up)); mirror.fieldOfView = view.fieldOfView; mirror.aspect = view.aspect; mirror.nearClipPlane = view.nearClipPlane; mirror.farClipPlane = view.farClipPlane; mirror.cullingMask = mask; mirror.ResetProjectionMatrix();
        var m = mirror.worldToCameraMatrix; var n = m.MultiplyVector(Vector3.up); var q = m.MultiplyPoint(new Vector3(0, height - .02f, 0)); mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(q, n))); Shader.SetGlobalTexture("_SkReflection", rt);
    }
    void LateUpdate() { bool now = (every <= 1 || Time.frameCount % every == 0) && WaterVisible(); if (mirror) mirror.enabled = now; if (now) Refresh(); }
    void OnDestroy() { if (rt) rt.Release(); }
}
