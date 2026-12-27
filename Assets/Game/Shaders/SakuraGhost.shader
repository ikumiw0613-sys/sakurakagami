Shader "Sakura/Ghost"
{   // 鏡影: 水でできた、透きとおる体。縁が光り、波の筋が上へ流れる
    Properties { [HDR]_Color("体の色", Color) = (.16,.55,1.05,1) [HDR]_Rim("縁の色", Color) = (.9,1.9,2.8,1) [HDR]_Petal("差し色", Color) = (2.2,.9,1.5,1) _Body("体の濃さ", Range(0,1)) = .52 _Show("現れ具合", Range(0,1)) = 1 _Foot("足もとの高さ", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Sakura.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color, _Rim, _Petal; float _Body, _Show, _Foot; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(float4 p : POSITION, float3 n : NORMAL) { V o; o.wp = TransformObjectToWorld(p.xyz); o.n = TransformObjectToWorldNormal(n); o.cs = TransformWorldToHClip(o.wp); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.wp); float h = i.wp.y - _Foot, f = pow(1 - saturate(abs(dot(normalize(i.n), v))), 2.2); float n = Noise(i.wp.xy * .55 + float2(0, -_Time.y * .35)).r, m = Noise(i.wp.zy * .9 + float2(.3, -_Time.y * .5)).g;
                clip(_Show * 2.3 - h - (n - .5) * .5 + .02);   // 足もとから満ち、頭から引いていく
                float line_ = smoothstep(.10, 0, _Show * 2.3 - h - (n - .5) * .5) * step(_Show, .999), wave = smoothstep(.60, .72, n * .6 + m * .4); float a = saturate(_Body + f * .65 + wave * .18 + line_);
                float3 c = _Color.rgb * (.55 + .5 * m) + lerp(_Rim.rgb, _Petal.rgb, smoothstep(.45, .7, m)) * f + _Rim.rgb * (wave * .22 + line_ * 1.5); return half4(c * a, a * .92);
            }
            ENDHLSL
        }
    }
}
