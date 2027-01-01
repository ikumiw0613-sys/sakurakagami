Shader "Sakura/Field"
{   // 里の地面: 草と土の道を混ぜ、散った花びらを重ねる。uv.x=土の濃さ uv.y=花びらの多さ
    Properties { [NoScaleOffset]_Turf("草", 2D) = "white" {} [NoScaleOffset]_Dirt("土", 2D) = "white" {} [NoScaleOffset]_Litter("花びら", 2D) = "black" {} _Shade("影の色", Color) = (.6,.7,.95,1) _Earth("崖の土", Color) = (.30,.24,.17,1) _Dried("uv.y を、花びらの代わりに干上がった泥として使う", Range(0,1)) = 0 _Mud("乾いた泥", Color) = (.62,.52,.40,1) _Autumn("草の色を、頂点の色で決める", Range(0,1)) = 0 _LeafA("散った葉の色 (リニア)", Vector) = (.86,.44,.56,0) _LeafB("散った葉の明るい色 (リニア)", Vector) = (.98,.74,.80,0) _LeafFar("遠くの散った葉の色 (リニア)", Vector) = (.92,.60,.68,0) }
    HLSLINCLUDE
    #include "Sakura.hlsl"
    TEXTURE2D(_Turf); SAMPLER(sampler_Turf); TEXTURE2D(_Dirt); TEXTURE2D(_Litter); CBUFFER_START(UnityPerMaterial) float4 _Shade, _Earth, _Mud, _LeafA, _LeafB, _LeafFar; float _Dried, _Autumn; CBUFFER_END float _SkShore;   // いまの湖面の高さ。その少し上までの泥は濡れて暗い
    // 干割れ: 近い2つの点までの距離の差が小さい所が、ひびになる
    float Crack(float2 p, float2 w) { p += w; float2 g = floor(p), f = frac(p); float a = 9, b = 9; [unroll] for (int j = -1; j <= 1; j++) [unroll] for (int i = -1; i <= 1; i++) { float2 o = float2(i, j), h = frac(sin(float2(dot(g + o, float2(127.1, 311.7)), dot(g + o, float2(269.5, 183.3)))) * 43758.5453); float d = length(o + h - f); if (d < a) { b = a; a = d; } else b = min(b, d); } return b - a; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float2 uv : TEXCOORD2; float2 q : TEXCOORD3; };
            V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.q = i.p.xz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 p = i.q; float d = distance(i.wp, _WorldSpaceCameraPos), far = saturate(d / 55); float4 a = Noise(p * .055), b = Noise(p * .43);
                float3 g = lerp(SAMPLE_TEXTURE2D(_Turf, sampler_Turf, p * .42).rgb, SAMPLE_TEXTURE2D(_Turf, sampler_Turf, p * .083 + .3).rgb, .25 + .55 * far); g = lerp(g, dot(g, float3(.3, .6, .1)) * float3(1.10, 1.0, .62), .30); g = lerp(g, dot(g, float3(.3, .6, .1)) * 2.4, _Autumn); g *= i.c.rgb * lerp(float3(.90, .92, .84), float3(1.26, 1.14, .96), a.r) * lerp(1.10, 1.42, far * far);
                float3 e = lerp(SAMPLE_TEXTURE2D(_Dirt, sampler_Turf, p * .36).rgb, SAMPLE_TEXTURE2D(_Dirt, sampler_Turf, p * .071).rgb, .30 + .4 * far); e = lerp(dot(e, float3(.3, .59, .11)), e, .82) * float3(.90, .87, .86) * (.90 + .18 * a.g);
                float k = smoothstep(.36, .62, i.uv.x + (b.g - .5) * .42 + (a.r - .5) * .16); float3 c = lerp(g, e, k); c *= 1 - .22 * smoothstep(.18, .45, k) * smoothstep(.95, .55, k);     // 道の縁は草の影で少し暗い
                float cliff = smoothstep(.80, .62, n.y + (b.r - .5) * .16) * (1 - far * .6); c = lerp(c, _Earth.rgb * (.55 + .9 * b.r) * 1.4, cliff); c = lerp(c, float3(.20, .20, .15) * (.6 + b.g), smoothstep(.25, -.25, i.wp.y) * .85);     // 川の底と水ぎわ
                float2 lt = SAMPLE_TEXTURE2D(_Litter, sampler_Turf, p * .60).rg, l2 = SAMPLE_TEXTURE2D(_Litter, sampler_Turf, p.yx * .43 + .37).rg; float dens = saturate(i.uv.y * (1 - _Dried) * (.62 + .75 * b.r)); float m = max(smoothstep(1.02 - dens, 1.06 - dens, lt.r), smoothstep(1.02 - dens, 1.06 - dens, l2.r)) * step(.12, i.wp.y); float3 pc = lerp(_LeafA.rgb, _LeafB.rgb, lt.g); c = lerp(c, pc, m * (1 - far * .4)); c = lerp(c, _LeafFar.rgb, dens * far * .30);
                if (_Dried > 0)
                {
                    float m2 = smoothstep(.25, .75, i.uv.y + (b.g - .5) * .5) * (1 - cliff * .7), k2 = Crack(p * .62, (a.rg - .5) * .8), near = 1 - saturate(d / 42); float3 mud = _Mud.rgb * (.74 + .34 * a.r + .22 * b.r); mud *= 1 - (.52 * smoothstep(.10, .02, k2) + .10 * smoothstep(.35, .05, k2)) * near; mud = lerp(mud, e * .92, .30 * k);
                    float wet = smoothstep(.55, .02, i.wp.y - _SkShore + (b.g - .5) * .3); mud = lerp(mud, mud * float3(.46, .47, .50), wet); c = lerp(c, mud, m2);
                }
                Toon s; s.albedo = c; s.n = normalize(n + float3(b.r - .5, 0, b.g - .5) * .16); s.p = i.wp; s.ao = i.c.a; s.rim = 0; s.spec = 0; s.gloss = 16; s.soft = .3; s.nlJitter = 0; s.shade = _Shade.rgb; return half4(Air(ToonLight(s, 0), i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            float4 vs(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); } half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
