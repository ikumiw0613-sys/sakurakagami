// 桜の社 共通: 光・灯籠の明かり・空気遠近。全材質で同じ色の決まりを使う
#ifndef SAKURA_INCLUDED
#define SAKURA_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_SkNoise); SAMPLER(sampler_SkNoise); TEXTURE2D(_SkLamp); SAMPLER(sampler_SkLamp);
float4 _SkLampRect; float4 _SkFogA, _SkFogB, _SkShade, _SkSky, _SkGround, _SkLampColor; float4 _SkFogP, _SkFill; float4 _SkWind; float4 _SkFire[8]; float4 _SkFireColor;
TEXTURE2D(_SkLampB); float4 _SkLampOn;   // 水庭の、後から灯る灯籠。4組ぶんの明かりの分布と、灯り具合
float _SkDark;   // 第二形態の闇 0〜1
float _SkNightLights;   // 1: 夜の社(灯籠・狐火あり)、0: 昼の里(LampLight を省略)
float4 _SkContact[10], _SkContactP[10];   // xyz: 接地位置 w: 半径 / x: 強さ y: 高さ減衰 z: 柔らかさ
float4 _SkVeil;  // xyz: つぐみの胸の位置、w: 効き具合
// カメラとつぐみの間に入ったものを、つぐみの周りだけ網目に抜く。映り込みでは抜かない
void Veil(float3 wp, float2 px, float2 width, float least)
{
    if (_SkVeil.w <= 0 || _WorldSpaceCameraPos.y < 0) return; float3 a = _SkVeil.xyz - _WorldSpaceCameraPos, v = wp - _WorldSpaceCameraPos; float L = length(a), t = dot(v, a) / L, r = length(v - a / L * t);
    float keep = max(smoothstep(width.x, width.y, r / max(t, .01)), smoothstep(L - 1.1, L - .5, t)) * smoothstep(.7, 2.4, length(v)); keep = lerp(1, max(keep, least), _SkVeil.w);
    clip(keep - frac(52.9829189 * frac(dot(floor(px), float2(.06711056, .00583715)))) * .98 - .01);
}
float4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_SkNoise, sampler_SkNoise, uv); }
float3 Lin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float4 TriNoise(float3 p, float3 n, float s)
{
    float3 w = pow(abs(n), 4); w /= w.x + w.y + w.z; return Noise(p.zy * s) * w.x + Noise(p.xz * s) * w.y + Noise(p.xy * s) * w.z;
}
float3 WindOffset(float3 wp, float amt)
{
    float t = _Time.y; float g = sin(t * .7 + wp.x * .10 + wp.z * .08) * .5 + .5; float a = sin(t * 1.9 + wp.x * .7 + wp.y * .9) + .5 * sin(t * 3.7 + wp.z * 1.7 + wp.y * 1.3);
    return float3(_SkWind.x, -.12, _SkWind.z) * (amt * (.35 + g) * (.45 + .4 * a)) + float3(sin(t * 5.1 + wp.x * 4 + wp.z * 3), cos(t * 4.3 + wp.y * 5), sin(t * 4.7 + wp.z * 4)) * amt * .10;
}
// 灯籠の明かり: 事前に焼いた分布(強さ・向き・高さ)を引く
float3 LampLight(float3 p, float3 n, float wrap)
{
    if (_SkNightLights <= 0) return 0;
    float2 uv = (p.xz - _SkLampRect.xy) * _SkLampRect.zw; float4 l = SAMPLE_TEXTURE2D_LOD(_SkLamp, sampler_SkLamp, uv, 0); float h = l.a * 32 - 1 + 1.9; float dy = p.y - h;
    float3 d = normalize(float3((l.gb * 2 - 1) * 2.0, -dy * .8 + .15)).xzy; float f = .93 + .07 * sin(_Time.y * 7 + p.x * .3) * sin(_Time.y * 4.3 + p.z * .2); float3 c = _SkLampColor.rgb * (l.r * l.r * 6.5 * exp(-dy * dy * .055) * f * saturate((dot(n, d) + wrap) / (1 + wrap)));
    if (dot(_SkLampOn, 1) > 0) { float4 b = SAMPLE_TEXTURE2D_LOD(_SkLampB, sampler_SkLamp, uv, 0); float e = p.y - 1.8; c += _SkLampColor.rgb * (min(dot(b * b, _SkLampOn), 1.1) * 2.1 * exp(-e * e * .055) * f * (.62 + .38 * n.y * (e < 0 ? 1 : -1))); }
    [unroll] for (int i = 0; i < 8; i++) { float3 v = _SkFire[i].xyz - p; float q = dot(v, v); c += _SkFireColor.rgb * (_SkFire[i].w / (1 + q * 1.6) * saturate((dot(n, v) / sqrt(q + .001) + .5) * .667)); } return c;
}
float3 FogColor(float3 dir) { float s = saturate(dot(dir, _MainLightPosition.xyz) * .5 + .5); return lerp(_SkFogA.rgb, _SkFogB.rgb, s * s * s); }
float3 Air(float3 c, float3 p)
{
    float3 v = p - _WorldSpaceCameraPos; float d = length(v); float3 dir = v / d; float low = exp(-max(p.y, 0) * _SkFogP.z); float n = Noise(p.xz * .012 + _Time.y * .004).r;
    float f = 1 - exp(-max(d - _SkFogP.w, 0) * (1 + max(d - 70, 0) * .010) * _SkFogP.x * (.55 + low * _SkFogP.y * (.5 + n))); return lerp(c, FogColor(dir), saturate(f) * .96);
}
// 足元・小物の接地影(Contact AO): 地面・橋・敷物の上だけ柔らかく落とし、既存の影とは二重に暗くしない
float ContactAO(float3 wp, float ny)
{
    float up = smoothstep(.35, .80, ny);
    if (up <= 0) return 0;
    float m = 0;
    [unroll] for (int i = 0; i < 10; i++)
    {
        float r = _SkContact[i].w;
        float st = _SkContactP[i].x;
        if (r <= 0 || st <= 0) continue;
        float dy = wp.y - _SkContact[i].y;
        float vy = saturate(1 - abs(dy) / max(_SkContactP[i].y, .05));
        if (vy <= 0) continue;
        float2 d = wp.xz - _SkContact[i].xz;
        float t = saturate(1 - dot(d, d) / (r * r));
        float soft = lerp(1.2, 2.2, _SkContactP[i].z);
        m = max(m, pow(t, soft) * vy * vy * st);
    }
    return m * up;
}
struct Toon { float3 albedo, n, p; float ao, rim, spec, soft; float3 shade; };
float3 ToonLight(Toon s, float2 suv)
{
    Light L = GetMainLight(TransformWorldToShadowCoord(s.p)); float3 V = normalize(_WorldSpaceCameraPos - s.p); float nl = dot(s.n, L.direction);
    float sh = lerp(L.shadowAttenuation, 1, GetMainLightShadowFade(s.p));
    float ca = ContactAO(s.p, s.n.y);
    float cSh = min(sh, 1 - ca * .86);   // 日向では接地影を自然に落とし、既に日陰の箇所は二重に暗くしない
    float lit = smoothstep(-.06 - s.soft, .10 + s.soft, nl) * cSh; float half2 = smoothstep(.35, .75, nl) * cSh;
    float3 amb = lerp(_SkGround.rgb, _SkSky.rgb, s.n.y * .5 + .5); float3 ao = lerp(s.shade * .42, 1, s.ao) * (1 - ca * lerp(.42, .56, sh));
    float fill = smoothstep(-.15, .55, dot(s.n, float3(-.36, .33, -.87))); float3 c = s.albedo * (amb * s.shade + _SkFill.rgb * fill + L.color * (lit * .78 + half2 * .22)) * ao; c += s.albedo * LampLight(s.p, s.n, .35) * lerp(.5, 1, s.ao);
    float fr = pow(saturate(1 - dot(s.n, V)), 3.5); c += L.color * (smoothstep(.25, .75, fr) * s.rim * saturate(nl * .6 + .55) * s.ao * (.35 + .65 * cSh));
    float3 H = normalize(L.direction + V); float sp = pow(saturate(dot(s.n, H)), 60); c += L.color * (smoothstep(.25, .6, sp) * s.spec * cSh); return c;
}
#endif
