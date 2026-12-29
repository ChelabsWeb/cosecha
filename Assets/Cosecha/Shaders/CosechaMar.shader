// Cosecha/Mar · el agua que rodea la isla (Isla.cs, SceneBuilder.Isla.cs). Transparente en la orilla y honda lejos; refleja el
// cielo de Cosecha/Sky con el camino de luz del sol, y tiene rayas de espuma que llegan a la playa.
// uv.x = metros tierra adentro (negativo en el agua) · uv.y = hondo en metros. No lee la textura de profundidad.
Shader "Cosecha/Mar"
{
    Properties
    {
        _Orilla ("Agua baja", Color) = (0.38,0.82,0.74,1)
        _Media ("Agua media", Color) = (0.13,0.60,0.66,1)
        _Hondo ("Agua honda", Color) = (0.03,0.40,0.52,1)
        _Espuma ("Espuma", Color) = (1,0.98,0.93,1)
        _Brillo ("Destellos", Range(0,6)) = 2.4
        _TopColor ("Cielo: cenit", Color) = (0.22,0.47,0.86,1)
        _HorizonColor ("Cielo: horizonte", Color) = (1.0,0.82,0.6,1)
        _SunGlow ("Cielo: halo del sol", Color) = (1,0.72,0.38,1)
        _HorizonPower ("Cielo: caída", Range(0.1,2)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Orilla, _Media, _Hondo, _Espuma, _TopColor, _HorizonColor, _SunGlow;
                half _Brillo, _HorizonPower;
            CBUFFER_END

            float4 _CosechaBote;       // xy = dónde está el bote, zw = hacia dónde va (BoteVista.cs)
            float _CosechaEstela;      // 0..1

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; float2 uv : TEXCOORD1; half fog : TEXCOORD2; };

            V vert(A v)
            {
                V o; float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y, mece = saturate(-v.uv.x * 0.12);
                p.y += (sin(t * 0.9 + p.x * 0.11 + p.z * 0.07) + sin(t * 0.63 - p.x * 0.05 + p.z * 0.13)) * 0.05 * mece;
                p.y += sin(t * 0.55) * 0.035;                      // la marea chica que moja la arena
                o.pos = p; o.uv = v.uv; o.positionCS = TransformWorldToHClip(p); o.fog = ComputeFogFactor(o.positionCS.z);
                // el horizonte está más lejos que lo que dibuja la cámara: lo de más allá se apoya en el plano del fondo
            #if UNITY_REVERSED_Z
                o.positionCS.z = max(o.positionCS.z, 1e-6 * o.positionCS.w);
            #else
                o.positionCS.z = min(o.positionCS.z, (1 - 1e-6) * o.positionCS.w);
            #endif
                return o;
            }

            float hs(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float ns(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hs(i), hs(i + float2(1,0)), f.x), lerp(hs(i + float2(0,1)), hs(i + float2(1,1)), f.x), f.y);
            }
            float2 pend(float2 p)                                  // la pendiente de una capa de olas
            {
                const float e = 0.35; float a = ns(p);
                return float2(ns(p + float2(e, 0)) - a, ns(p + float2(0, e)) - a) / e;
            }
            half3 cielo(float3 v, float3 sun)
            {
                half3 c = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(max(v.y, 0.0), _HorizonPower));
                float s = max(dot(v, sun), 0.0);
                return c + _SunGlow.rgb * (pow(s, 5.0) * 0.42 + pow(s, 60.0) * 0.35);
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y; float3 aCam = _WorldSpaceCameraPos - i.pos; float dist = length(aCam); float3 v = aCam / dist;
                float2 w = i.pos.xz; float d = i.uv.x, hondo = max(i.uv.y, 0.0);
                float3 sun = normalize(_MainLightPosition.xyz);

                float2 o = w - _CosechaBote.xy; float alo = dot(o, _CosechaBote.zw), lat = abs(dot(o, float2(_CosechaBote.w, -_CosechaBote.z)));   // en los ejes del bote

                // olas chicas: dos capas que se cruzan; de lejos se aplanan (si no, titilan)
                float cerca = 1.0 / (1.0 + dist * 0.022);
                float2 g = pend(w * 0.42 + t * float2(0.32, 0.18)) * 0.6 + pend(w * 1.25 + t * float2(-0.45, 0.36)) * 0.4;
                float3 n = normalize(float3(-g.x * 0.30 * cerca, 1.0, -g.y * 0.30 * cerca));

                // color por hondura
                half3 agua = lerp(_Orilla.rgb, _Media.rgb, smoothstep(0.1, 1.7, hondo));
                agua = lerp(agua, _Hondo.rgb, smoothstep(1.6, 4.8, hondo));
                agua *= 0.93 + 0.14 * ns(w * 0.045 + t * 0.02);              // manchones de corriente
                half3 col = agua * (0.62 + 0.38 * saturate(dot(n, sun) * 1.6));

                // el cielo reflejado
                float fres = 0.03 + 0.72 * pow(1.0 - saturate(dot(n, v)), 4.6);
                float3 r = reflect(-v, n); r.y = abs(r.y);
                col = lerp(col, cielo(r, sun), fres);

                // el camino del sol: una franja tibia y destellos sueltos encima
                float alSol = max(dot(normalize(r * float3(1, 0.45, 1)), normalize(sun * float3(1, 0.45, 1))), 0.0);
                col += _SunGlow.rgb * pow(alSol, 26.0) * 0.30;
                float2 q = w * lerp(2.3, 0.35, saturate(dist / 170.0)) * float2(1.0, 1.35);
                float ch = ns(q + t * float2(0.9, 0.5)) * ns(q * 1.7 - t * float2(0.6, 0.8));
                col += _SunGlow.rgb * smoothstep(0.50, 0.62, ch) * pow(alSol, 9.0) * _Brillo;

                // espuma: el borde que moja la arena y las rayas que vienen llegando
                float ruido = ns(w * 0.55 + t * 0.05) * 0.65 + ns(w * 1.9 - t * 0.12) * 0.35;
                float borde = 1.0 - smoothstep(0.0, 0.10, abs(d + 0.55 + sin(t * 0.55 + ruido * 4.0) * 0.35) - 0.35 * ruido - 0.05);
                float esp = borde;
                for (int k = 0; k < 2; k++)
                {
                    float f = frac(t * 0.055 + k * 0.5 + ns(w * 0.03) * 0.35);           // 0 = lejos, 1 = en la orilla
                    float en = -lerp(13.0, 0.8, f);
                    float ancho = lerp(0.10, 0.42, f) * smoothstep(0.30, 0.62, ruido);
                    esp = max(esp, (1.0 - smoothstep(ancho, ancho + 0.14, abs(d - en + (ruido - 0.5) * 1.6))) * smoothstep(0.0, 0.25, f) * (1.0 - smoothstep(0.88, 1.0, f)) * 0.9);
                }
                // mar adentro, crestas cortas y sueltas
                float cr = ns(w * float2(0.20, 0.75) + t * float2(0.05, -0.22)) * ns(w * 0.06 - t * 0.03);
                esp = max(esp, smoothstep(0.60, 0.66, cr) * smoothstep(8.0, 16.0, -d) * saturate(1.0 - dist / 210.0) * 0.55);
                // la estela del bote: dos brazos que se abren, el remolino del motor y el bigote de la proa
                if (_CosechaEstela > 0.01)
                {
                    float atras = -alo, cos_ = lat;
                    float largo = 7.0 + 26.0 * _CosechaEstela, x = atras - 1.2;
                    float vive = smoothstep(-2.6, -1.2, x) * (1.0 - smoothstep(largo * 0.35, largo, x)) * smoothstep(0.02, 0.35, _CosechaEstela);
                    float brazo = abs(cos_ - (0.62 + max(x + 1.2, 0.0) * 0.26) + (ruido - 0.5) * (0.25 + 0.05 * max(x, 0.0)));
                    float picado = ns(w * 1.5 + t * 0.25);                       // el brazo se corta en trazos cada vez más sueltos
                    float est = (1.0 - smoothstep(0.05, 0.13 + max(x, 0.0) * 0.016, brazo)) * smoothstep(0.10 + max(x, 0.0) * 0.020, 0.30 + max(x, 0.0) * 0.022, picado);
                    est = max(est, (1.0 - smoothstep(0.25, 0.55 + max(x, 0.0) * 0.03, cos_)) * smoothstep(0.42, 0.60, ns(w * float2(2.2, 2.2) + t * 0.6)) * step(1.0, x) * exp(-max(x, 0.0) * 0.13));
                    esp = max(esp, est * vive);
                }
                col = lerp(col, _Espuma.rgb * 1.12, esp);

                float alfa = max(lerp(0.34, 0.97, smoothstep(0.0, 1.7, hondo)), max(esp, fres));
                alfa *= smoothstep(1.6, 0.4, d);                                             // tierra adentro no hay nada

                // lejos: la misma niebla que el resto y, en el horizonte, el color del cielo
                col = MixFog(col, i.fog);
                float3 alH = normalize(float3(-v.x, 0.004, -v.z));
                col = lerp(col, cielo(alH, sun), smoothstep(150.0, 900.0, dist) * 0.92);
                return half4(col, alfa);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
