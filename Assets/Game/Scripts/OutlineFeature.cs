using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.RenderGraphModule; using UnityEngine.Rendering.Universal;
/// <summary>
/// MToon の輪郭線を描き、あわせてキャラクター領域へ Stencil 32 を書き込む。
/// これにより Sakura/Ink の深度輪郭線が細い髪へ二重に掛かるジャギーを防ぎ、背景側だけの輪郭線を保つ。
/// </summary>
public class OutlineFeature : ScriptableRendererFeature
{
    public Material stencilMat;

    class Pass : ScriptableRenderPass
    {
        class Data { public RendererListHandle outline, stencil; public TextureHandle color, depth; public bool hasStencil; }
        static readonly ShaderTagId OutlineTag = new ShaderTagId("MToonOutline");
        static readonly ShaderTagId ForwardTag = new ShaderTagId("UniversalForward");
        const int PlayerLayerMask = 1 << 9;   // SceneBuilder.PlayerL

        public Material stencilMat;

        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>();
            var rd = f.Get<UniversalRenderingData>();
            var camData = f.Get<UniversalCameraData>();
            var lightData = f.Get<UniversalLightData>();
            using var b = g.AddUnsafePass<Data>("Sakura Outline", out var d);

            var ds = RenderingUtils.CreateDrawingSettings(OutlineTag, rd, camData, lightData, SortingCriteria.CommonOpaque);
            d.outline = g.CreateRendererList(new RendererListParams(rd.cullResults, ds, new FilteringSettings(RenderQueueRange.all)));

            d.hasStencil = stencilMat != null;
            if (d.hasStencil)
            {
                var ss = RenderingUtils.CreateDrawingSettings(ForwardTag, rd, camData, lightData, SortingCriteria.CommonOpaque);
                ss.overrideMaterial = stencilMat;
                ss.overrideMaterialPassIndex = 0;
                d.stencil = g.CreateRendererList(new RendererListParams(rd.cullResults, ss, new FilteringSettings(RenderQueueRange.opaque, PlayerLayerMask)));
                b.UseRendererList(d.stencil);
            }

            d.color = res.activeColorTexture;
            d.depth = res.activeDepthTexture;
            b.UseRendererList(d.outline);
            b.UseTexture(d.color, AccessFlags.ReadWrite);
            b.UseTexture(d.depth, AccessFlags.ReadWrite);
            b.AllowPassCulling(false);
            b.SetRenderFunc((Data x, UnsafeGraphContext c) =>
            {
                c.cmd.SetRenderTarget(x.color, x.depth);
                c.cmd.DrawRendererList(x.outline);
                if (x.hasStencil) c.cmd.DrawRendererList(x.stencil);
            });
        }
    }

    Pass pass;
    public override void Create() => pass = new Pass { renderPassEvent = RenderPassEvent.AfterRenderingOpaques, stencilMat = stencilMat };
    public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
    {
        if (pass != null) pass.stencilMat = stencilMat;
        r.EnqueuePass(pass);
    }
}
