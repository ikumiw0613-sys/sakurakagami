Shader "Sakura/Foliage"
{
    Properties { [NoScaleOffset]_MainTex("絵", 2D) = "white" {} _Tint("色", Color) = (1,1,1,1) _ShadeCol("影の色", Color) = (.5,.4,.8,1) _Wind("揺れ", Range(0,1)) = .2 _Trans("透け", Range(0,2)) = .6 _Lit("明るさ", Range(0,2)) = 1 _Ground("根元固定", Float) = 0 _Edge("真横の札を消す", Range(0,1)) = 1 _Bud("封のあいだ蕾になる", Float) = 0 }
    HLSLINCLUDE
    #include "Sakura.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize;
    CBUFFER_START(UnityPerMaterial) float4 _Tint, _ShadeCol; float _Wind, _Trans, _Lit, _Ground, _Edge, _Bud; CBUFFER_END
    float4 _SkPlayer, _SkBloom; float _SkSeal;      // 桜の封: _SkSeal=1 で花が閉じる。_SkBloom=花がひらいていく輪の (中心, 半径)
    struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; float3 mid : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
    // 花のひらき具合(0=蕾 1=満開)と、輪が通りすぎる瞬間の光。離れた里の桜は、いつも満開
    float2 Open(float3 w)
    {
        if (_Bud < .5 || _SkSeal < .01 || w.x > 700) return float2(1, 0); float d = _SkBloom.w - distance(w, _SkBloom.xyz); return float2(saturate(max(1 - _SkSeal, smoothstep(-1, 5, d))), step(.01, _SkBloom.w) * exp(-pow((d - 3) * .28, 2)));
    }
    float3 Pos(A i)
    {
        float3 w = TransformObjectToWorld(i.p.xyz); if (_Bud > .5) { float3 m = TransformObjectToWorld(i.mid); float2 o = Open(m); if (o.x < 1 || o.y > .01) w = m + (w - m) * (lerp(.15, 1, o.x) + o.y * .16); } float k = _Ground > .5 ? i.p.y * i.p.y * 2 : 1; w += WindOffset(w, _Wind) * k;
        if (_Ground > .5) { float2 d = w.xz - _SkPlayer.xz; float l = length(d); w.xz += d / max(l, .05) * saturate(1 - l / .75) * i.p.y * .9; } return w;      // 主人公が触れた草は倒れる
    }
    float Alpha(float2 uv) { float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a; float2 d = fwidth(uv * _MainTex_TexelSize.zw); return a * (1 + max(0, .5 * log2(max(dot(d, d), 1e-6))) * .32); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Stencil { Ref 32 WriteMask 32 Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float2 uv : TEXCOORD2; float2 open : TEXCOORD3; };
            V vert(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.wp = Pos(i); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.open = Open(o.wp); return o; }
            half4 frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float3 vd = normalize(_WorldSpaceCameraPos - i.wp); float gz = abs(dot(normalize(cross(ddx(i.wp), ddy(i.wp))), vd)); clip(Alpha(i.uv) * lerp(1, smoothstep(.12, .50, gz), _Edge) - .42); if (_Ground < .5) { float2 q = floor(i.cs.xy); clip(smoothstep(1.0, 3.0, distance(i.wp, _WorldSpaceCameraPos)) - frac(52.9829189 * frac(dot(q, float2(.06711056, .00583715)))) * .98 - .01); Veil(i.wp, i.cs.xy, float2(.20, .42), 0); }      // カメラに近い花や葉と、つぐみを隠す枝は透かす
                float3 n = normalize(i.n), c = t.rgb * Lin(i.c.rgb) * _Tint.rgb * lerp(float3(.50, .30, .42), 1, i.open.x); Light L = GetMainLight(TransformWorldToShadowCoord(i.wp)); float3 V_ = normalize(_WorldSpaceCameraPos - i.wp);
                float sh = lerp(L.shadowAttenuation, 1, GetMainLightShadowFade(i.wp)); float nl = dot(n, L.direction); float lit = smoothstep(-.25, .45, nl) * lerp(.35, 1, sh); float3 amb = lerp(_SkGround.rgb, _SkSky.rgb, n.y * .5 + .5);
                float crown = saturate((i.c.a - .36) / .64);
                float3 o = c * lerp(_ShadeCol.rgb, 1, saturate(crown * .65 + lit * .52)) * (amb * 1.15 + L.color * lit * _Lit); o += c * L.color * (pow(saturate(dot(-V_, L.direction)), 3) * _Trans * i.c.a * lerp(.4, 1, sh)); o += c * LampLight(i.wp, n, .8) * (_Ground > .5 ? .45 : .9); o += c * float3(1.5, .95, 1.1) * i.open.y;
                if (_Ground < .5 && _Bud < .5) { float farTree = smoothstep(26, 95, distance(i.wp, _WorldSpaceCameraPos)); o = lerp(o, FogColor(-V_), farTree * .28); }
                return half4(Air(o, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            float3 _LightDirection; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vs(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.cs = ApplyShadowClamping(TransformWorldToHClip(Pos(i) - _LightDirection * .05)); o.uv = i.uv; return o; }
            half4 fs(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - .4); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; }; V vs(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.cs = TransformWorldToHClip(Pos(i)); o.uv = i.uv; return o; }
            half4 fs(V i) : SV_Target { clip(Alpha(i.uv) - .42); return 0; }
            ENDHLSL
        }
    }
}
