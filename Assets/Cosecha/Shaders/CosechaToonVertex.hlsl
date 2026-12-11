// Cosecha · desplazamiento de vértices compartido por todos los pases (viento + empuje del jugador)
#ifndef COSECHA_TOON_VERTEX
#define COSECHA_TOON_VERTEX

float CosechaWindMask(float3 posOS, float2 uv, half4 color)
{
    float m = _WindMaskMode < 0.5 ? saturate(posOS.y / max(_WindHeight, 0.01))
            : (_WindMaskMode < 1.5 ? saturate(uv.y) : color.a);
    return m * m;
}

float3 CosechaDisplace(float3 posOS, float3 posWS, float2 uv, half4 color, bool withPlayer)
{
#if defined(_WIND)
    float mask = CosechaWindMask(posOS, uv, color);
    posWS += CosechaWindOffset(posWS, mask, _WindAmount, _WindFlutter);
    if (withPlayer && _PlayerPush > 0.001)
    {
        float3 d = posWS - _CosechaPlayer.xyz;
        float dist = length(d.xz);
        float push = saturate(1.0 - dist / max(_CosechaPlayer.w, 0.01)) * _PlayerPush * mask;
        posWS.xz += normalize(d.xz + 1e-4) * push * 0.45;
        posWS.y -= push * 0.15;
    }
#endif
    return posWS;
}
#endif
