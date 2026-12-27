Shader "Sakura/None"
{   // 何も描かない。割れて無くなった面に使う
    SubShader { Tags { "RenderPipeline"="UniversalPipeline" } Pass { Tags { "LightMode"="Never" } ColorMask 0 ZWrite Off HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 vert(float4 p : POSITION) : SV_POSITION { return float4(2, 2, 2, 1); }
        half4 frag() : SV_Target { return 0; }
        ENDHLSL } }
}
