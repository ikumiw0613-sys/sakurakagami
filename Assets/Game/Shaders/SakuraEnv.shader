Shader "Sakura/Environment"
{
    Properties
    {
        _Tint("色", Color) = (1,1,1,1) [NoScaleOffset]_MainTex("模様", 2D) = "white" {}
        _Chip("塗装のはがれ", Range(0,1)) = 0  _Grain("木目", Range(0,1)) = 0  _Stone("石の斑", Range(0,1)) = 0  _Moss("苔", Range(0,1)) = 0  _Wet("濡れ", Range(0,1)) = 0  _Tiles("瓦", Range(0,1)) = 0
        _Emit("発光", Range(0,8)) = 0  _Rim("縁の光", Range(0,2)) = .35  _Spec("つや", Range(0,2)) = .1  _Gloss("つやの鋭さ", Range(4,240)) = 60  _Soft("影の柔らかさ", Range(0,.6)) = .08  _Shade("影の色", Color) = (.62,.62,.95,1)  _Fog("霧", Range(0,1)) = 1 _Scale("模様の細かさ", Range(.02,3)) = 1 _Turn("闇で青く灯る", Range(0,1)) = 0 _Vein("闇で光る紅", Range(0,2)) = 0 _Fur("毛並みの筆致", Range(0,1)) = 0 _GoldMask("金模様の分離", Range(0,1)) = 0 _Sway("風揺れ", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Sakura.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial) float4 _Tint, _Shade; float _Chip, _Grain, _Stone, _Moss, _Wet, _Tiles, _Emit, _Rim, _Spec, _Gloss, _Soft, _Fog, _Cull, _Scale, _Turn, _Vein, _Fur, _GoldMask, _Sway; CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma shader_feature_local_fragment _VEIL
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float2 uv : TEXCOORD2; float3 op : TEXCOORD3; float3 on : TEXCOORD4; };
            V vert(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.wp = TransformObjectToWorld(i.p.xyz); if (_Sway > 0) o.wp += WindOffset(o.wp, _Sway) * (i.uv.y * i.uv.y); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.op = i.p.xyz; o.on = i.n; return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
            #ifdef _VEIL
                Veil(i.wp, i.cs.xy, float2(.13, .26), .22);   // 幹と妖狐だけ。床や壁では使わない
            #endif
                float3 n = normalize(i.n) * (face ? 1 : -1); float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float3 c = Lin(i.c.rgb) * _Tint.rgb * tex.rgb; float ao = i.c.a, spec = _Spec, gloss = _Gloss, nlJitter = 0; float3 on = normalize(i.on);
                float4 a = TriNoise(i.op, on, .23 * _Scale), b = TriNoise(i.op.zyx, on.zyx, .9 * _Scale); float dist = distance(i.wp, _WorldSpaceCameraPos), nearK = saturate(1 - dist / 70);
                if (_Tiles > 0)
                {   // 瓦: 丸瓦の筋と、段の影
                    float u = i.uv.x * 3.2, v = i.uv.y * 2.6; float r = abs(frac(u) - .5) * 2, st = frac(v); float k = saturate(1.6 - fwidth(u) * 1.6); float3 t = normalize(cross(n, float3(0, 1, 0)) + 1e-4);
                    n = normalize(n + t * ((frac(u) - .5) * 1.7 * k)); c *= lerp(1, lerp(1.22, .55, smoothstep(.5, .95, r)) * lerp(.72, 1.08, smoothstep(0, .22, st)), k * _Tiles); c *= .86 + .3 * Noise(floor(float2(u, v)) * .137).g; spec *= 1 - r * .5;
                }
                if (_Grain > 0) { float g = Noise(float2(i.op.y * .12 + a.r * .05, (i.op.x + i.op.z) * .55)).a; c *= lerp(1, .80 + .36 * smoothstep(.25, .75, g), _Grain); }
                if (_Chip > 0)
                {   // 朱塗りのはがれ: 下地の黒ずんだ木が見え、縁は明るい
                    float m = a.r * .55 + b.g * .45 + (1 - ao) * .22 + saturate(1 - i.wp.y * .25) * .05; float e = .735 - _Chip * .12; float q = smoothstep(e, e + .012, m), rim = smoothstep(e - .03, e, m) - q; c = lerp(c, float3(.055, .035, .05) + b.g * .05, q); c += c * rim * .55; c *= .84 + .32 * a.g; spec *= 1 - q;
                }
                if (_Stone > 0) { float cr = smoothstep(.05, .0, a.b) * smoothstep(.50, .75, a.r) * .6; c *= lerp(1, (.74 + .5 * smoothstep(.2, .8, b.r)) * (1 - cr * .5) * (.9 + .2 * step(.62, b.g)), _Stone * lerp(.6, 1, nearK)); }
                if (_Moss > 0) { float m = saturate(n.y * .9 + (a.r - .5) * 1.8 + (b.g - .5) * .7 - .52); m = smoothstep(.10, .22, m) * _Moss; c = lerp(c, lerp(float3(.045, .11, .035), float3(.17, .30, .06), b.r * b.g * 2), m); spec *= 1 - m; }
                if (_Fur > 0)
                {   // 毛並み: 異方性ノイズで陰影境界を筆致のように崩し、SDF胴体・脚にふさふさ感を出す
                    float4 f1 = TriNoise(i.op, on, .85 * _Scale), f2 = TriNoise(i.op.zyx, on.zyx, 2.1 * _Scale);
                    float tuft = (f1.a - .5) * .68 + (f2.g - .5) * .32;
                    nlJitter = tuft * .34 * _Fur;
                    c *= 1 + tuft * .09 * _Fur * lerp(.45, 1, nearK);
                    n = normalize(n + float3(f2.r - .5, f1.a - .5, f2.g - .5) * (.18 * _Fur * nearK));
                }
                float wet = _Wet * saturate(1 - abs(i.wp.y) * 3) * smoothstep(.3, .6, a.r + (n.y - .8)); c *= 1 - wet * .38; spec += wet * .22; gloss = lerp(gloss, 95, wet); if (_Wet > 0) n = normalize(n + float3(b.r - .5, 0, b.g - .5) * .25 * n.y);
                float gm = _GoldMask > 0 ? saturate(tex.a) * _GoldMask : 0;
                if (gm > 0) { gloss = lerp(gloss, 165, gm); spec = lerp(spec, 2.2, gm); }
                Toon s; s.albedo = c; s.n = n; s.p = i.wp; s.ao = ao; s.rim = _Rim; s.spec = spec; s.gloss = gloss; s.soft = _Soft; s.nlJitter = nlJitter; s.shade = _Shade.rgb; float3 o = ToonLight(s, 0); 
                if (gm > 0)
                {   // 面の金模様: 漆下地と分離し、頭の動きに合わせて鋭い金ハイライト＋わずかな金リムを返す
                    float3 Vg = normalize(_WorldSpaceCameraPos - i.wp), Lg = _MainLightPosition.xyz;
                    float fg = pow(saturate(1 - dot(n, Vg)), 2.6);
                    float glint = pow(saturate(dot(n, normalize(Lg + Vg))), 140);
                    float glint2 = pow(saturate(dot(n, normalize(normalize(float3(-.36, .33, -.87)) + Vg))), 90);
                    o += float3(1.20, .86, .32) * gm * ao * (fg * .52 * (.4 + .6 * saturate(dot(n, Lg) * .5 + .5)) + glint * 1.15 + glint2 * .45);
                }
                if (wet > 0) { float3 R = reflect(normalize(i.wp - _WorldSpaceCameraPos), n); float f = pow(1 - saturate(R.y), 4); o += lerp(_SkSky.rgb * .5, FogColor(R), .7) * f * wet * .55 + LampLight(i.wp, R, .1) * wet * .12; }
                c = lerp(c, c.bgr * float3(.6, .9, 1.25), _Turn * _SkDark); o = lerp(o, o.bgr, _Turn * _SkDark); if (_Vein > 0) o += float3(2.6, .10, .22) * (saturate((c.r - max(c.g, c.b)) * 2.2) * _Vein * _SkDark * (.75 + .25 * sin(_Time.y * 3 - i.wp.y * 2)));
                o += c * _Emit * (.94 + .06 * sin(_Time.y * 6 + i.wp.x)); return half4(lerp(o, Air(o, i.wp), _Fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            float3 _LightDirection; struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vs(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); float3 wp = TransformObjectToWorld(i.p.xyz); if (_Sway > 0) wp += WindOffset(wp, _Sway) * (i.uv.y * i.uv.y); float4 c = TransformWorldToHClip(ApplyShadowBias(wp, TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(c); }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; float4 vs(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); float3 wp = TransformObjectToWorld(i.p.xyz); if (_Sway > 0) wp += WindOffset(wp, _Sway) * (i.uv.y * i.uv.y); return TransformObjectToHClip(wp); }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
