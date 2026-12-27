Shader "Sakura/Mirror"
{   // 奥義で足もとから広がる水鏡。石畳の上にも、水面と同じ映り込みを重ねる
    Properties { [HDR]_Rim("縁の光", Color) = (1.9,.75,1.3,1) _Centre("中心と半径", Vector) = (0,0,0,10) _Show("濃さ", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Sakura.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_SkReflection); SAMPLER(sampler_SkReflection);
            CBUFFER_START(UnityPerMaterial) float4 _Rim, _Centre; float _Show; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float4 sp : TEXCOORD1; };
            V vert(float4 p : POSITION) { V o; o.wp = float3(_Centre.x + p.x * (_Centre.w + 1), .32, _Centre.z + p.z * (_Centre.w + 1)); o.cs = TransformWorldToHClip(o.wp); o.sp = ComputeScreenPos(o.cs); return o; }
            half4 frag(V i) : SV_Target
            {   // 画面の奥行きから床の位置を求め、床だけに描く
                float2 uv = i.sp.xy / i.sp.w; float raw = SampleSceneDepth(uv); float3 ray = i.wp - _WorldSpaceCameraPos; float3 p = _WorldSpaceCameraPos + ray * (LinearEyeDepth(raw, _ZBufferParams) / i.sp.w);
                if (p.y < 0) p = _WorldSpaceCameraPos + ray * (-_WorldSpaceCameraPos.y / ray.y);
                clip(.30 - p.y); float2 q = p.xz - _Centre.xz; float r = length(q), R = _Centre.w; float in_ = smoothstep(R, R - .5, r); clip(in_ - .001);
                float w = sin(r * 5 - _Time.y * 7) * .5 + .5; float2 rfl = float2(uv.x, 1 - uv.y) + q / max(r, .01) * (w - .5) * .004; float3 c = SAMPLE_TEXTURE2D(_SkReflection, sampler_SkReflection, rfl).rgb * float3(.95, .88, 1.08);
                float a = atan2(q.y, q.x), flower = r / max(R, .01) - (.50 + .16 * abs(cos(a * 2.5))); float edge = exp(-abs(r - R + .35) * 5), petal = exp(-abs(flower) * 60) * .55, ring = exp(-abs(r - R * .84) * 16) * .5;   // 桜の紋
                c += _Rim.rgb * (edge + petal + ring); return half4(c, saturate(.80 + edge) * in_ * _Show);
            }
            ENDHLSL
        }
    }
}
