Shader "Sakura/Stencil"
{
    // キャラクター領域に Stencil 32 を書き込み、全画面深度輪郭線(Sakura/Ink)の二重掛けによる髪のジャギーを防ぐ
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "CharacterStencil"
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Cull Back
            Stencil { Ref 32 WriteMask 32 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; };
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
