Shader "Sakura/Sky"
{
    Properties { _Top("天頂", Color) = (.03,.10,.38,1) _Mid("中ほど", Color) = (.07,.25,.72,1) _Low("地平", Color) = (.42,.60,.98,1) _Glow("残照", Color) = (.95,.50,.62,1) _CloudLit("雲の光", Color) = (.62,.76,1,1) _CloudDark("雲の影", Color) = (.13,.27,.62,1) _Night("星と月", Range(0,1)) = 1 _Cover("晴れ間", Range(-.1,.2)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Sakura.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Top, _Mid, _Low, _Glow, _CloudLit, _CloudDark; float _Night, _Cover; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; }; V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Cloud(float2 u) { return SAMPLE_TEXTURE2D_LOD(_SkNoise, sampler_SkNoise, u * .075, 3).r * .66 + SAMPLE_TEXTURE2D_LOD(_SkNoise, sampler_SkNoise, u * .21 + .3, 3).r * .25 + SAMPLE_TEXTURE2D_LOD(_SkNoise, sampler_SkNoise, u * .62 + .7, 2).r * .09; }
            float hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), L = _MainLightPosition.xyz; float y = d.y; float3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(-.02, .28, y)); c = lerp(c, _Top.rgb, smoothstep(.22, .85, y));
                float az = dot(normalize(d.xz + 1e-4), normalize(L.xz)) * .5 + .5; c += _Glow.rgb * exp(-abs(y - .02) * 9) * pow(az, 3) * .42;
                float3 q = d * 190; float3 id = floor(q); float h = hash(id); float3 f = frac(q) - .5; float st = step(.9945, h) * smoothstep(.30, .0, length(f)) * (.55 + .45 * sin(_Time.y * (1 + h * 3) + h * 99)); c += _Night * st * smoothstep(.12, .5, y) * 1.6 * float3(.85, .92, 1);
                float m = dot(d, L); float disc = smoothstep(.99935, .99955, m); c += lerp(float3(1.1, .95, .7), float3(.85, .92, 1.1), _Night) * (disc * 2.2 * (.85 + .3 * Noise(d.xy * 14).r) + pow(saturate(m), 900) * .55 + pow(saturate(m), 40) * .20 + pow(saturate(m), 6) * .10);
                if (y > .015) { float2 u = d.xz / (y + .16) * 1.25 + _Time.y * float2(.006, .003); float a = Cloud(u), b = Cloud(u + normalize(L.xz) * .16); float k = smoothstep(.53 + _Cover, .64 + _Cover, a); float lit = smoothstep(-.02, .10, a - b); float ed = 1 - smoothstep(.50, .74, a); float3 cc = lerp(_CloudDark.rgb, _CloudLit.rgb, saturate(lit * .50 + ed * .22 + pow(saturate(m), 8) * .5)); c = lerp(c, cc, k * smoothstep(.015, .16, y) * .86); }
                float lum = dot(c, float3(.3, .5, .2)); c = lerp(c, lum * float3(1.15, .10, .16) + float3(.055, .004, .014) + float3(1.1, .16, .10) * (disc * 1.6 + pow(saturate(m), 60) * .25), _SkDark);   // 闇では赤黒く沈み、月が紅く染まる
                c = lerp(FogColor(d), c, smoothstep(-.03, .13, y)); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
