Shader "Sakura/Ink"
{   // 奥行きの段差に細い線を引き、絵のような輪郭にする
    Properties { _Width("太さ", Float) = 1 _Strength("濃さ", Range(0,1)) = .55 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off Stencil { Ref 32 ReadMask 32 Comp NotEqual }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _Width, _Strength; float D(float2 u) { return LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams); }
            half4 frag(Varyings i) : SV_Target
            {
                float2 u = i.texcoord; float4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, u); float d = D(u); float2 p = _Width * max(1, _ScreenParams.y / 1080) / _ScreenParams.xy;
                float l = D(u - float2(p.x, 0)), r = D(u + float2(p.x, 0)), b = D(u - float2(0, p.y)), t = D(u + float2(0, p.y)); float e = max(l + r - 2 * d, b + t - 2 * d) / d;     // 手前側の縁だけに線が乗る
                e = smoothstep(.035, .12, e) * _Strength * saturate(1.15 - d / 75); return half4(c.rgb * lerp(1, float3(.20, .17, .34), e), c.a);
            }
            ENDHLSL
        }
    }
}
