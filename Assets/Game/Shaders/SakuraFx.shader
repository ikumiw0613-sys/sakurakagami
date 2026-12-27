Shader "Sakura/Fx"
{   // 1本で 炎(0) 光の筋(1) 滝(2) 霧(3) 光芒(4) しぶき(5) 剣閃(6) 色つきの粒(7) 光のまたたき(8) を描く
    Properties { _Mode("種類", Float) = 0 [HDR]_Color("色", Color) = (.2,.9,1,1) [HDR]_Core("芯の色", Color) = (1,1,1,1) _Speed("速さ", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Dst", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Sakura.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color, _Core; float _Mode, _Speed, _Dst; CBUFFER_END
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 uv2 : TEXCOORD1; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float3 wp : TEXCOORD1; float4 sp : TEXCOORD2; };
            V vert(A i)
            {
                V o; float3 w;
                if (_Mode < .5 || (_Mode > 2.5 && _Mode < 3.5)) { float3 c = TransformObjectToWorld(float3(0, 0, 0)) ; float3 lp = TransformObjectToWorld(i.uv2); float3 f = lp - _WorldSpaceCameraPos; f.y = 0; f = normalize(f); float3 r = normalize(cross(float3(0, 1, 0), f)); float big = length(TransformObjectToWorldDir(float3(0, 1, 0), false)); w = lp + r * i.p.x * big + float3(0, i.p.y * big, 0); if (_Mode < .5) w += float3(sin(_Time.y * 1.3 + i.c.r * 20) * .05, sin(_Time.y * 1.7 + i.c.r * 40) * .05 + .05, 0); else w.xz += sin(_Time.y * .06 + i.c.r * 30) * float2(4, 1.5); }
                else w = TransformObjectToWorld(i.p.xyz);
                o.wp = w; o.cs = TransformWorldToHClip(w); if (_Mode > 5.5 && _Mode < 6.5) { float4 q = TransformWorldToHClip(w + normalize(_WorldSpaceCameraPos - w) * 1.1); o.cs.z = q.z / q.w * o.cs.w; }   // 剣閃は、斬った相手の体に隠れないよう少し手前にあるものとして描く
                o.uv = i.uv; o.c = i.c; o.sp = ComputeScreenPos(o.cs); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 u = i.uv; float t = _Time.y * _Speed; float3 col = 0; float a = 0;
                if (_Mode < .5)
                {   // 狐火: 揺らめく炎の形をしきい値で切った、絵のような炎
                    float s = i.c.r * 10; float x = (u.x - .5) * 2, y = u.y; float n = Noise(float2(u.x * .32 + s, y * .26 - t * .42)).r - .5, n2 = Noise(float2(u.x * .7 + s * 2, y * .6 - t * .8)).r - .5; x += (n * 1.5 + n2 * .6) * y * y * 1.5 + sin(t * 2.1 + s) * .12 * y;
                    float w = .62 * sqrt(saturate(y * 4.2)) * pow(saturate(1 - y), .85) * 1.25 + n2 * .12; float e = w - abs(x); float tong = w * .62 - abs(x + .34 * (1 - y) * sin(s * 3)) - y * .15; e = max(e, tong);
                    float body = smoothstep(0, .05, e), mid = smoothstep(.10, .17, e - y * .10), core = smoothstep(.22, .32, e - y * .22); col = _Color.rgb * (body * .40 + mid * .55) + _Core.rgb * core * .75; float g = exp(-dot(float2((u.x - .5) * 2.4, (u.y - .28) * 2.2), float2((u.x - .5) * 2.4, (u.y - .28) * 2.2)) * 3.0) * smoothstep(0, .2, u.x) * smoothstep(1, .8, u.x) * smoothstep(1, .7, u.y); col += _Color.rgb * g * .30; a = body;
                    col *= 1 - .0 * a;
                }
                else if (_Mode < 1.5) { float v = abs(u.y - .5) * 2; float n = Noise(float2(u.x * .11 - t * .05, .3)).r; float w = .10 + .16 * n; col = _Core.rgb * smoothstep(w, w * .3, v) * (.4 + n) + _Color.rgb * exp(-v * v * 7) * (.25 + .5 * n) * (1 - v); col *= smoothstep(0, .03, u.x) * smoothstep(1, .97, u.x) * (.7 + .3 * sin(u.x * 40 - t * 3)); }
                else if (_Mode < 2.5) { float n = Noise(float2(u.x * .9, u.y * .30 - t * .34)).a, n1 = Noise(float2(u.x * 2.3 + .4, u.y * .5 - t * .52)).r; float q = n * .6 + n1 * .5; a = saturate(i.c.a * 1.5) * saturate(.42 + smoothstep(.30, .62, q) * .55 + u.y * .15); col = lerp(_Color.rgb, _Core.rgb, smoothstep(.42, .60, q) * .85 + smoothstep(.82, 1, u.y) * .5) * (_SkSky.rgb * 1.4 + GetMainLight().color * .45); col = Air(col, i.wp) * a; a = 1 - a; return half4(col, 1 - a); }
                else if (_Mode < 3.5)
                {
                    float2 c = (u - .5) * 2; float n = Noise(u * .45 + i.c.r * 7 + t * float2(.012, .003)).r * .65 + Noise(u * 1.2 + i.c.r * 3 - t * .01).r * .35; a = saturate(1 - dot(c, c)); a = a * a * smoothstep(.30, .80, n) * _Color.a * i.c.a; float2 suv = i.sp.xy / i.sp.w; float sd = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams); a *= saturate((sd - i.sp.w) * .28) * saturate((i.sp.w - 5) * .10) * saturate(i.wp.y * 1.2 + .1); col = (FogColor(normalize(i.wp - _WorldSpaceCameraPos)) * 1.1 + LampLight(i.wp, float3(0, 1, 0), 1) * .10) * a; return half4(col, a);
                }
                else if (_Mode < 4.5) { float x = abs(u.x - .5) * 2; float n = Noise(float2(u.x * .35 + i.c.r * 5, t * .012)).r; a = (1 - x) * (1 - x) * smoothstep(0, .25, u.y) * smoothstep(1, .55, u.y) * smoothstep(.25, .8, n); float2 suv = i.sp.xy / i.sp.w; float sd = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams); a *= saturate((sd - i.sp.w) * .15) * saturate((i.sp.w - 3) * .12); col = _Color.rgb * a * _Color.a; }
                else if (_Mode > 7.5) { float2 c = abs(u - .5) * 2; float r = length(c); float star = exp(-c.y * 34) * exp(-c.x * 4) + exp(-c.x * 34) * exp(-c.y * 6) * .7; col = _Color.rgb * i.c.rgb * (exp(-r * r * 9) * .55 + star) * saturate(1.4 - r * 1.4) * i.c.a; }
                else if (_Mode > 6.5) { float2 c = (u - .5) * 2; float r = saturate(1 - length(c)); col = _Color.rgb * i.c.rgb * r * r * i.c.a; }
                else if (_Mode > 5.5)
                {   // 剣閃: u.x=古さ u.y=鍔もと0〜切っ先1。切っ先の細い光と、流れる筋
                    float n = Noise(float2(u.y * .9, u.x * .12)).r, edge = smoothstep(.80, .97, u.y) * smoothstep(1, .985, u.y), body = pow(saturate(u.y), 2.2) * smoothstep(1, .96, u.y); float k = 1 - u.x, streak = smoothstep(.36, .66, n), cover = saturate(body * (.25 + streak * .75) * k + edge) * i.c.a; return half4(_Color.rgb * lerp(.75, 1.25, streak) * cover + _Core.rgb * (edge * k + pow(saturate(u.y), 7) * k * k * .7) * i.c.a, cover * .8);
                }
                else { float2 c = (u - .5) * 2; a = smoothstep(1, .55, length(c)) * i.c.a; col = _Color.rgb * a; }
                return half4(col * 1, 1);
            }
            ENDHLSL
        }
    }
}
