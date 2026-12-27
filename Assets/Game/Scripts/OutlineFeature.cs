using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.RenderGraphModule; using UnityEngine.Rendering.Universal;
/// <summary>MToon の輪郭線を描く。輪郭線なしの材質は PlayerController がこのパスから外す(外さないと WebGL2 で描画エラーになる)</summary>
public class OutlineFeature : ScriptableRendererFeature
{
    class Pass : ScriptableRenderPass
    {
        class Data { public RendererListHandle list; public TextureHandle color, depth; } static readonly ShaderTagId Tag = new ShaderTagId("MToonOutline");
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); var rd = f.Get<UniversalRenderingData>(); using var b = g.AddUnsafePass<Data>("Sakura Outline", out var d); var ds = RenderingUtils.CreateDrawingSettings(Tag, rd, f.Get<UniversalCameraData>(), f.Get<UniversalLightData>(), SortingCriteria.CommonOpaque);
            d.list = g.CreateRendererList(new RendererListParams(rd.cullResults, ds, new FilteringSettings(RenderQueueRange.all))); d.color = res.activeColorTexture; d.depth = res.activeDepthTexture; b.UseRendererList(d.list); b.UseTexture(d.color, AccessFlags.ReadWrite); b.UseTexture(d.depth, AccessFlags.ReadWrite); b.AllowPassCulling(false);
            b.SetRenderFunc((Data x, UnsafeGraphContext c) => { c.cmd.SetRenderTarget(x.color, x.depth); c.cmd.DrawRendererList(x.list); });
        }
    }
    Pass pass; public override void Create() => pass = new Pass { renderPassEvent = RenderPassEvent.AfterRenderingOpaques }; public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d) => r.EnqueuePass(pass);
}
