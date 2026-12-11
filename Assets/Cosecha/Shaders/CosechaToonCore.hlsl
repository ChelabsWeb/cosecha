// Cosecha · núcleo del shader toon suave (URP 17, Forward).
// Iluminación: rampa suave sobre N·L con sombra, relleno del cielo (SH), borde de luz y traslucidez opcional.
#ifndef COSECHA_TOON_CORE
#define COSECHA_TOON_CORE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Viento global (lo setea CosechaWind.cs)
float4 _CosechaWind;      // xy = dirección, z = fuerza, w = tiempo
float4 _CosechaPlayer;    // xyz = posición del jugador, w = radio de empuje

float3 CosechaHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// Desplazamiento de viento en espacio mundo. mask = cuánto se mueve el vértice (0 en la base).
float3 CosechaWindOffset(float3 posWS, float mask, float amount, float flutter)
{
    float t = _CosechaWind.w;
    float2 dir = _CosechaWind.xy;
    float strength = _CosechaWind.z * amount;
    float phase = dot(posWS.xz, float2(0.13, 0.11));
    float sway = sin(t * 1.3 + phase) * 0.6 + sin(t * 2.7 + phase * 1.7) * 0.25 + 0.35;
    float3 off = float3(dir.x, 0, dir.y) * sway * strength;
    float f = sin(t * 9.0 + dot(posWS, float3(3.1, 2.3, 2.9))) * flutter * _CosechaWind.z;
    off += float3(f, f * 0.5, -f) * 0.35;
    return off * mask;
}

struct ToonSurface
{
    half3 albedo;
    half3 normalWS;
    half  occlusion;
    half  alpha;
    half  translucency;
    half  specular;
    half  smoothness;
};

struct ToonParams
{
    half  rampCenter;   // dónde cae el terminador (0..1 en half-lambert)
    half  rampSoft;     // ancho de la transición
    half3 shadowTint;   // color de la sombra (multiplica el albedo)
    half3 rimColor;
    half  rimPower;
    half  rimStrength;
    half3 transColor;
};

half3 CosechaToonShade(ToonSurface s, ToonParams p, float3 posWS, half3 viewWS, float2 screenUV, float4 shadowCoord)
{
    Light mainLight = GetMainLight(shadowCoord, posWS, half4(1,1,1,1));

    half aoIndirect = 1.0h, aoDirect = 1.0h;
#if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
    aoIndirect = aoFactor.indirectAmbientOcclusion;
    aoDirect = aoFactor.directAmbientOcclusion;
#endif
    half occ = s.occlusion * aoIndirect;

    half3 N = s.normalWS;
    half3 L = mainLight.direction;
    half ndl = dot(N, L) * 0.5h + 0.5h;
    half atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
    half lit = smoothstep(p.rampCenter - p.rampSoft, p.rampCenter + p.rampSoft, ndl) * atten * aoDirect;

    // Ambiente del cielo (armónicos esféricos de la escena) teñido hacia el color de sombra
    half3 sh = SampleSH(N);
    half3 ambient = sh * lerp(p.shadowTint, half3(1,1,1), 0.35h);

    half3 direct = mainLight.color * lit;
    half3 col = s.albedo * (ambient * occ + direct);

    // Brillo especular suave (cogollos con escarcha, vidrio, metal)
    if (s.specular > 0.001h)
    {
        half3 H = SafeNormalize(L + viewWS);
        half nh = saturate(dot(N, H));
        half spec = pow(nh, exp2(s.smoothness * 10.0h + 1.0h));
        spec = smoothstep(0.45h, 0.6h, spec) * s.specular;
        col += mainLight.color * spec * lit;
    }

    // Borde de luz: más fuerte del lado iluminado, más suave a la sombra
    half fres = pow(1.0h - saturate(dot(N, viewWS)), p.rimPower);
    half rimMask = lerp(0.35h, 1.0h, lit);
    col += p.rimColor * fres * p.rimStrength * rimMask * occ;

    // Traslucidez (hojas a contraluz)
    if (s.translucency > 0.001h)
    {
        half back = saturate(dot(viewWS, -L));
        back = pow(back, 4.0h) * (1.0h - saturate(dot(N, L)) * 0.5h);
        col += p.transColor * mainLight.color * back * s.translucency * mainLight.shadowAttenuation;
    }

    // Luces adicionales (farol, fuego): lambert envuelto
#if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    for (uint i = 0u; i < count; ++i)
    {
        Light l = GetAdditionalLight(i, posWS, half4(1,1,1,1));
        half w = saturate(dot(N, l.direction) * 0.5h + 0.5h);
        col += s.albedo * l.color * (w * w) * l.distanceAttenuation * l.shadowAttenuation;
    }
#endif
    return col;
}

#endif
