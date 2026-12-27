// WebGL の書き出しのあいだだけ、WebGL2 で動かない URP 付属シェーダーの身代わりになる(WebBuild.cs)。描画には使われない
Shader "Hidden/Sakura/Unsupported"
{
    SubShader
    {
        Pass
        {
            ColorMask 0 ZWrite Off ZTest Never
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(uint id : SV_VertexID) : SV_POSITION { return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, 0, 1); }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
