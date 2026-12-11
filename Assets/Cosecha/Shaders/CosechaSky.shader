// Cosecha/Sky · cielo procedural de hora dorada con nubes pintadas.
Shader "Cosecha/Sky"
{
    Properties
    {
        _TopColor ("Cenit", Color) = (0.22,0.47,0.86,1)
        _HorizonColor ("Horizonte", Color) = (1.0,0.82,0.6,1)
        _GroundColor ("Debajo del horizonte", Color) = (0.86,0.74,0.58,1)
        _HorizonPower ("Caída del degradé", Range(0.1,2)) = 0.55
        _SunGlow ("Halo del sol", Color) = (1,0.72,0.38,1)
        _SunSize ("Tamaño del sol", Range(50,3000)) = 900
        _SunIntensity ("Intensidad del disco", Range(0,10)) = 3
        _CloudLit ("Nubes: luz", Color) = (1,0.96,0.9,1)
        _CloudShade ("Nubes: sombra", Color) = (0.93,0.7,0.62,1)
        _CloudCover ("Nubes: cobertura", Range(0,1)) = 0.46
        _CloudSoft ("Nubes: suavidad", Range(0.01,0.6)) = 0.34
        _CloudScale ("Nubes: escala", Float) = 1.25
        _CloudSpeed ("Nubes: velocidad", Float) = 0.006
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _HorizonColor, _GroundColor, _SunGlow, _CloudLit, _CloudShade;
                half _HorizonPower, _SunSize, _SunIntensity, _CloudCover, _CloudSoft;
                float _CloudScale, _CloudSpeed;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ns(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hs(i), hs(i + float2(1,0)), f.x), lerp(hs(i + float2(0,1)), hs(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0.0;
                [unroll] for (int i = 0; i < 5; i++) { s += a * ns(p); p = p * 2.03 + float2(17.0, 9.0); a *= 0.5; }
                return s;
            }

            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(i.dir);
                float3 sun = normalize(_MainLightPosition.xyz);
                float h = max(v.y, 0.0);
                float3 c = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(h, _HorizonPower));
                float s = max(dot(v, sun), 0.0);
                c += _SunGlow.rgb * (pow(s, 5.0) * 0.42 + pow(s, 60.0) * 0.35);
                c += float3(1.0, 0.92, 0.78) * smoothstep(0.5, 1.0, pow(s, _SunSize)) * _SunIntensity;

                float2 q = v.xz / (v.y + 0.14) * _CloudScale + float2(_Time.y * _CloudSpeed, 0.0);
                float n = fbm(q);
                float cl = smoothstep(_CloudCover, _CloudCover + _CloudSoft, n) * smoothstep(0.015, 0.22, v.y);
                float lit = fbm(q + sun.xz * 0.25);
                float3 cc = lerp(_CloudShade.rgb, _CloudLit.rgb, smoothstep(0.35, 0.75, lit)) + _SunGlow.rgb * pow(s, 4.0) * 0.5;
                // borde de las nubes más luminoso cuando están cerca del sol
                cc += _SunGlow.rgb * (1.0 - smoothstep(0.0, 0.25, cl)) * pow(s, 8.0) * 0.6;
                c = lerp(c, cc, cl * 0.9);

                if (v.y < 0.0) c = lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-v.y * 4.0));
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
