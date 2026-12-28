Shader "Sakura/Petals"
{   // 花びら: 舞うもの(カメラの周りで循環)と、水面に浮かぶもの。動きはすべて頂点で計算
    Properties { [NoScaleOffset]_MainTex("花びら", 2D) = "white" {} _Tint("色", Color) = (1,1,1,1) _Float("水面", Float) = 0 _Box("範囲", Vector) = (30,13,30,0) _At("置き場所", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off ZWrite On Stencil { Ref 32 WriteMask 32 Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Sakura.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _SkRipple[16]; float4 _SkCam; float _SkFall, _SkSeal; float4 _SkBloom;
            CBUFFER_START(UnityPerMaterial) float4 _Tint, _Box, _At; float _Float; CBUFFER_END
            struct A { float4 p : POSITION; float4 r : COLOR; float2 uv : TEXCOORD0; float2 sz : TEXCOORD1; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float s : TEXCOORD3; };
            V vert(A i)
            {   // p=基準位置 r=乱数 sz=(角の番号, 大きさ)
                V o; float t = _Time.y; float2 c = (i.uv - .5) * i.sz.y; float3 P = i.p.xyz, X, Y;
                if (_Float > .5)
                {
                    if (_At.w < 0) { float u = frac((P.x - _At.x) / _Box.x + .5 + t * _Box.w * (.7 + i.r.y * .6) / _Box.x) - .5; P.x = u * _Box.x + _At.x; P.z += _At.z - 2.5 * sin(u * _Box.x / 13); c *= smoothstep(.5, .47, abs(u)); }   // 川を流れ下る(曲がりは village_plan.py の river と同じ)
                    float a = i.r.x * 6.283 + sin(t * .13 + i.r.y * 9) * .5; P.xz += float2(sin(t * .11 + P.z * .4 + i.r.x * 3), cos(t * .09 + P.x * .4)) * .16; P.y += sin(t * 1.1 + P.x * 1.3 + P.z) * .004;
                    [unroll] for (int k = 0; k < 16; k++) { float4 r = _SkRipple[k]; float g = t - r.z; float2 q = P.xz - r.xy; float l = length(q) + .001; float e = exp(-g * 1.5) * r.w * step(0, g) * step(g, 4) * exp(-pow(abs(l - g * .95) * 4, 2)); P.y += sin((l - g * .95) * 20) * e * .02; P.xz += q / l * e * .05; }
                    X = float3(cos(a), sin(t + i.r.z * 9) * .05 + (i.r.y - .5) * .22, sin(a)); Y = float3(-sin(a), (i.r.z - .5) * .3, cos(a));
                }
                else
                {
                    t = _SkFall; float3 b = _Box.xyz; P = P * b; P += float3(_SkWind.x, 0, _SkWind.z) * t * (.55 + i.r.x * .7) * 1.3; P.y -= t * (.42 + i.r.y * .38); float ph = i.r.z * 6.283; P += float3(sin(t * 1.1 + ph), .3 * sin(t * 1.7 + ph), cos(t * .9 + ph * 1.7)) * (.35 + i.r.x * .4);
                    float3 ce = _SkCam.xyz; ce.y = b.y * .5 + max(ce.y - 4, 0); if (_At.w > 0) ce = _At.xyz; P = frac((P - ce) / b + .5) * b + ce - b * .5; float a = t * (1.2 + i.r.x * 2) + ph, q = t * (.9 + i.r.y * 1.6) + ph * 2; X = float3(cos(a), sin(q) * .7, sin(a)); Y = cross(normalize(X), float3(sin(q), cos(q), cos(a * .7)));
                }
                if (_Float > 1.5) { o.wp = TransformObjectToWorld(i.p.xyz); o.n = normalize(_WorldSpaceCameraPos - o.wp + float3(0, .4, 0)); o.cs = TransformWorldToHClip(o.wp); o.uv = i.uv; o.s = frac(i.p.x * 7); return o; }   // 粒として出した花びら
                if (_Float < .5) c *= smoothstep(.5, 2.0, distance(P, _WorldSpaceCameraPos)) * 1; if (_Float < 1.5 && P.x < 700 && _SkSeal > .01 && frac(i.r.w * 7.31) < .92) c *= smoothstep(-1, 5, _SkBloom.w - distance(P.xz, _SkBloom.xz));      // 桜が閉じているあいだは、ほとんど散らない
                X = normalize(X); Y = normalize(Y - X * dot(X, Y)); o.wp = P + X * c.x + Y * c.y; o.n = cross(Y, X); o.cs = TransformWorldToHClip(o.wp); o.uv = i.uv; o.s = i.r.w; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(t.a - .45); float3 n = normalize(i.n); n = n.y < 0 ? -n : n; Light L = GetMainLight(TransformWorldToShadowCoord(i.wp)); float3 c = t.rgb * _Tint.rgb * lerp(.80, 1.08, i.s); float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 o = c * (_SkSky.rgb * 1.25 + L.color * L.shadowAttenuation * (.35 + .55 * saturate(abs(dot(n, L.direction))) + pow(saturate(dot(-v, L.direction)), 3) * .5)); o += c * LampLight(i.wp, n, .9); return half4(Air(o, i.wp), 1);
            }
            ENDHLSL
        }
    }
}
