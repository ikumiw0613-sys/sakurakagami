Shader "Sakura/Water"
{
    Properties { [NoScaleOffset]_Normal("波の法線", 2D) = "bump" {} _Deep("深い色", Color) = (.02,.05,.14,1) _Shallow("浅い色", Color) = (.35,.55,.85,1) _Absorb("濁り", Range(0,8)) = 2.2 _Wave("波の強さ", Range(0,1)) = .16 _Refl("映り込み", Range(0,1)) = .9 _Flow("流れ (x, z)", Vector) = (0,0,0,0) _Foam("白波", Range(0,2)) = 0 _Own("映り込みの代わりに空の色を使う", Range(0,1)) = 0 _OwnSky("その空の色", Color) = (.5,.65,.8,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZWrite On Cull Off Stencil { Ref 32 WriteMask 32 Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Sakura.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_Normal); SAMPLER(sampler_Normal); TEXTURE2D(_SkReflection); SAMPLER(sampler_SkReflection); float4 _SkRipple[16]; float _SkStill; float4 _SkCalm[2], _SkCalmP[2];
            CBUFFER_START(UnityPerMaterial) float4 _Deep, _Shallow; float _Absorb, _Wave, _Refl, _Foam; float4 _Flow; float _Own; float4 _OwnSky; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float4 sp : TEXCOORD1; };
            V vert(float4 p : POSITION) { V o; o.wp = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.wp); o.sp = ComputeScreenPos(o.cs); return o; }
            // 水庭の、よく映る水。線分のまわり(xy→zw、半径・ぼかし・強さ)だけ波を静める。何も入れなければ 0
            float Calm(float2 p)
            {
                float c = 0; [unroll] for (int k = 0; k < 2; k++) { float2 a = _SkCalm[k].xy, b = _SkCalm[k].zw - a, q = p - a; float l = length(q - b * saturate(dot(q, b) / max(dot(b, b), .001))); float e = saturate((_SkCalmP[k].x + _SkCalmP[k].y - l) / max(_SkCalmP[k].y, .01)); c = max(c, e * e * (3 - 2 * e) * _SkCalmP[k].z); }
                return c;
            }
            float2 N2(float2 uv) { return SAMPLE_TEXTURE2D(_Normal, sampler_Normal, uv).xy * 2 - 1; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.wp.xz; float t = _Time.y; float3 v = _WorldSpaceCameraPos - i.wp; float d = length(v); v /= d; float2 uv = i.sp.xy / i.sp.w;
                float2 w = p - _Flow.xy * t; float2 n = N2(w * .055 + t * float2(.010, .006)) * .6 + N2(w * .17 - t * float2(.014, .019)) * .5 + N2(w * .61 + t * float2(.03, -.021)) * .28 * saturate(1 - d / 26); n *= _Wave * lerp(1, .35, saturate(d / 60)) * lerp(1, .55, _SkDark); float ring = 0, calm = Calm(p); n *= 1 - .62 * calm;
                [unroll] for (int k = 0; k < 16; k++)
                {   // 足元や花びらの波紋
                    float4 r = _SkRipple[k]; float a = t - r.z; float2 q = p - r.xy; float l = length(q) + 1e-4; float R = a * .95; float e = exp(-a * 1.5) * r.w * step(0, a) * step(a, 4) * exp(-pow(abs(l - R) * 5.5, 2)) ; float s = sin((l - R) * 26); n += q / l * s * e * .55; ring += saturate(s) * e;
                }
                n *= 1 - .93 * _SkStill;   // 物語の見せ場で、水が鏡のように静まる
                float3 N = normalize(float3(n.x, 1, n.y)); float raw = SampleSceneDepth(uv); float sd = LinearEyeDepth(raw, _ZBufferParams), wd = i.sp.w; float thick = max(sd - wd, 0);
                float2 off = n * .09 / (1 + d * .06) * saturate(thick * 6); float2 ruv = uv + off; float sd2 = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams); if (sd2 < wd) { ruv = uv; sd2 = sd; } float th = max(sd2 - wd, 0);
                float3 under = SampleSceneColor(ruv); float dep = th * saturate(v.y + .05); under *= exp(-dep * _Absorb * (1 - _Shallow.rgb)); under = lerp(under, _Deep.rgb, 1 - exp(-dep * _Absorb * .55));
                float2 rfl = float2(uv.x, 1 - uv.y) + float2(n.x, -abs(n.y) * 1.8) * .16 / (1 + d * .025); float3 R = SAMPLE_TEXTURE2D(_SkReflection, sampler_SkReflection, rfl).rgb; if (_Own > 0) R = lerp(R, lerp(_OwnSky.rgb * .62, _OwnSky.rgb, saturate(reflect(-v, normalize(float3(n.x, 1, n.y))).y * 1.6)), _Own);   // 映す面と高さの違う水は、空の色だけを映す
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp)); float sh = lerp(L.shadowAttenuation, 1, GetMainLightShadowFade(i.wp));
                float nv = saturate(dot(N, v)); float fr = .08 + .92 * pow(1 - nv, 2.6); fr = saturate(fr * 1.12) * _Refl; under *= lerp(.66, 1, sh); under *= lerp(1, float3(.10, .05, .07), _SkDark); fr = lerp(fr, .30 + .70 * fr, _SkDark); fr = lerp(fr, .72 + .28 * fr, _SkStill); fr = lerp(fr, .46 + .54 * fr, calm); under *= 1 - .72 * calm; float3 c = lerp(under, R * lerp(float3(.86, .93, 1.06), float3(1.02, .92, .95), _SkDark) * lerp(.86, 1, max(sh, _SkDark)), fr);   // 水面本体にも柔らかい影を落とし、闇では黒い鏡を保つ
                float3 N3 = normalize(float3(n.x * 2.2, 1, n.y * 2.2)); float g = pow(saturate(dot(N3, normalize(L.direction + v))), 260); c += L.color * smoothstep(.45, .8, g) * .55 * sh;
                float edgeCore = 1 - smoothstep(.0, .042, th), edgeSoft = 1 - smoothstep(.0, .13, th); float edgeN = smoothstep(.24, .64, Noise(p * .55 + t * .018).g + .18); c += lerp(_SkSky.rgb, L.color, .65) * (edgeCore * .42 + edgeSoft * edgeN * .36) * (.45 + .55 * sh);
                if (_Foam > 0)
                {   // 岩に当たって立つ白波と、流れに引き伸ばされた筋。瀬(x,z,半径,強さ は _Flow.zw を中心)では広く泡立つ
                    float a = Noise(w * float2(.16, .55)).g, b = Noise(w * float2(.43, 1.1) + .37).r; float near = 1 - smoothstep(.02, .30, th); float2 q = (p - _Flow.zw) / float2(3.2, 5.5); float rapid = exp(-dot(q, q)); float k = smoothstep(.62 - near * .30 - rapid * .16, .80 - near * .22, a * .55 + b * .5) * saturate(near * 1.2 + rapid * .75 + .06);
                    c = lerp(c, (_SkSky.rgb * .9 + L.color * (.25 + .55 * L.shadowAttenuation)) * .92, saturate(k * _Foam) * saturate(1.25 - d / 70));
                } c += _SkSky.rgb * ring * .9; c += LampLight(i.wp, N, .4) * .035;
                return half4(Air(c, i.wp), 1);
            }
            ENDHLSL
        }
    }
}
