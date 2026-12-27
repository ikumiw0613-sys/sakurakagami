Shader "Sakura/Crest"
{   // 五弁の桜紋(0)、足もとに一瞬だけ見える敷板(1)
    Properties { _Mode("種類", Float) = 0 [HDR]_Color("色", Color) = (1.5,1.15,1.05,1) _Show("濃さ", Range(0,1)) = 1 _Petals("残っている花弁(5ビット)", Float) = 31 _Loose("ほどけ具合", Range(0,1)) = 0 _Back("後ろの暗い円", Range(0,1)) = 0 _Lost("欠けた花弁の跡", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Sakura.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Mode, _Show, _Petals, _Loose, _Back, _Lost; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.cs = TransformObjectToHClip(p.xyz); o.uv = uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 u = i.uv; float light = 0, cover = 0;
                if (_Mode < .5)
                {
                    float px = max(fwidth(u.x), fwidth(u.y)); float soft = max(.02, px);
                    [unroll] for (int k = 0; k < 5; k++)
                    {   // 花弁は中心から外へ伸びる楕円。先が割れている
                        float a = k * 1.2566371 + _Loose * (k * .7 + .6); float2 d = float2(sin(a), cos(a)), q = float2(dot(u, d), dot(u, float2(d.y, -d.x))); q.x -= _Loose * (.5 + .12 * k); q /= 1 - .35 * _Loose;
                        float e = 1 - length(float2((q.x - .52) / .40, q.y / (.13 + .16 * smoothstep(.1, .62, q.x)))); e = min(e, (abs(q.y) * 1.25 + .84 - q.x) * 3); e *= .30;
                        float on = step(.5, frac(floor(_Petals / exp2(k)) * .5)); float body = smoothstep(-soft, soft, e), line_ = body * (1 - smoothstep(.028, .028 + soft * 2, e)); light += on * (body * .72 + line_ * .55) + (1 - on) * line_ * _Lost; cover = max(cover, max(on * body, (1 - on) * line_ * _Lost));
                    }
                    float r = length(u); light = lerp(light, 1.35, (1 - smoothstep(.10, .13, r)) * (1 - _Loose) * step(.5, _Petals)); float disc = _Back * (1 - smoothstep(.90, 1.0, r)); float halo = exp(-r * r * 2.6) * .16 * (1 - _Loose) * _Back; light += halo; cover = max(cover * .9, disc * .72);
                    return half4(_Color.rgb * light * _Show, cover * _Show * _Color.a);
                }
                // 敷板: _Loose 0〜1 で足の下から左右へ伸び、輪郭だけが残って消える
                float2 a = abs(u); float reach = saturate(_Loose * 3.2), out_ = smoothstep(reach, reach - .12, a.x) * step(a.x, .985); float rim = max(smoothstep(.72, .86, a.y) * smoothstep(1, .90, a.y), smoothstep(.975, .988, a.x) * step(a.y, .9) * step(.98, reach)); float run = exp(-abs(a.x - reach) * 16) * (1 - smoothstep(.30, .55, _Loose)) * step(a.y, .9);
                float fill = (1 - smoothstep(.0, 1.0, a.y)) * .10; float fade = 1 - smoothstep(.35, 1, _Loose); light = (rim * .95 + fill) * out_ * fade + run * .9; return half4(_Color.rgb * light * _Show, light * .35 * _Show);
            }
            ENDHLSL
        }
    }
}
