// Cosecha/Suelo · el terreno de la chacra (línea chacra, vuelta 2, 25/12/26).
// Misma luz que Cosecha/Toon (CosechaToonCore.hlsl), pero el color se arma por píxel con lo que trae cada vértice:
//  · color      el pasto y las sierras, con sus manchas (GroundShape.GroundColor)
//  · uv1        xy = la grilla de plantas del corral más cercano (x = a lo ancho, y = surco), z = cuánto es tierra de
//               corral, w = cuánto es camino
//  · uv2        x = metros al eje del camino, y = cuánto se marcan las huellas (1 en el camino principal)
// y una textura de detalle que se repite (cosecha-assets/blender/suelo_detalle.py): R pasto, G terrones, B camino,
// A manchas grandes para romper los bordes. Con eso los surcos, la tierra húmeda al pie de cada planta, las huellas del
// camino y el borde del pasto salen nítidos sin depender de cuántos vértices tiene la malla.
// Tiene pasadas de profundidad (DepthOnly y DepthNormals): el renderer pinta «profundidad primero».
Shader "Cosecha/Suelo"
{
    Properties
    {
        _DetailMap ("Detalle (R pasto, G tierra, B camino, A manchas)", 2D) = "gray" {}
        _DetailScale ("Detalle: repeticiones por metro", Float) = 0.33
        _DetailStrength ("Detalle: fuerza", Range(0,2)) = 1

        [Header(Tierra de los corrales)]
        _DirtDry ("Pasillo (seca, pisada)", Color) = (0.60,0.42,0.26,1)
        _DirtRidge ("Camellón (removida)", Color) = (0.42,0.27,0.16,1)
        _DirtWet ("Al pie de la planta (húmeda)", Color) = (0.25,0.15,0.09,1)
        _WetRadius ("Radio de la tierra húmeda (en plantas)", Range(0.1,0.5)) = 0.34

        [Header(Camino)]
        _PathColor ("Tierra del camino", Color) = (0.70,0.55,0.36,1)
        _RutColor ("Huella", Color) = (0.50,0.37,0.24,1)
        _RutOffset ("Huella: metros al eje", Float) = 0.62
        _RutWidth ("Huella: ancho", Float) = 0.17
        _CenterGrass ("Pasto en el lomo del medio", Range(0,1)) = 0.6

        [Header(Luz)]
        _RampCenter ("Terminador", Range(0,1)) = 0.48
        _RampSoft ("Suavidad", Range(0.001,0.5)) = 0.12
        _ShadowTint ("Tinte de sombra", Color) = (0.62,0.66,0.92,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "UniversalMaterialType"="Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _DetailMap_ST;
            float _DetailScale;
            half _DetailStrength;
            half4 _DirtDry;
            half4 _DirtRidge;
            half4 _DirtWet;
            half _WetRadius;
            half4 _PathColor;
            half4 _RutColor;
            float _RutOffset;
            float _RutWidth;
            half _CenterGrass;
            half _RampCenter;
            half _RampSoft;
            half4 _ShadowTint;
        CBUFFER_END

        TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "CosechaToonCore.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 grilla     : TEXCOORD1;
                float2 camino     : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  color      : TEXCOORD2;
                float4 grilla     : TEXCOORD3;
                float2 camino     : TEXCOORD4;
                half   fog        : TEXCOORD5;
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.grilla = v.grilla;
                o.camino = v.camino;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionWS.xz * _DetailScale;
                half4 det = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv);
                half grande = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv * 0.173 + float2(0.37, 0.11)).a;
                half3 d = (det.rgb - 0.5h) * _DetailStrength;
                half quiebre = (det.a - 0.5h) * 0.6h + (grande - 0.5h) * 0.4h;   // -0,5..0,5: corre los bordes

                // el pasto: el color del vértice con pinceladas
                half3 vcs = i.color.rgb;
                half3 pasto = vcs * (vcs * (vcs * 0.305306011h + 0.682171111h) + 0.012522878h);   // de sRGB a lineal
                half3 col = pasto * (1.0h + d.r * 0.5h) * (0.94h + grande * 0.12h);

                // el camino: borde irregular (el pasto le gana por los costados), huellas y lomo del medio con pasto ralo
                half mCam = smoothstep(0.40h, 0.56h, i.grilla.w + quiebre * 0.55h);
                if (mCam > 0.001h)
                {
                    half3 cam = _PathColor.rgb * (1.0h + d.b * 0.28h) * (0.88h + grande * 0.24h);
                    float lado = abs(i.camino.x);
                    half huella = (1.0h - smoothstep(_RutWidth * 0.55, _RutWidth * 1.35, abs(lado - _RutOffset) + quiebre * 0.08)) * i.camino.y;
                    cam = lerp(cam, _RutColor.rgb * (1.0h + d.b * 0.2h), huella * 0.9h);
                    half lomo = (1.0h - smoothstep(0.10, _RutOffset - _RutWidth, lado)) * i.camino.y;
                    half ralo = lomo * smoothstep(0.46h, 0.62h, det.r + quiebre * 0.5h) * _CenterGrass;
                    cam = lerp(cam, pasto * (1.0h + d.r * 0.5h), ralo);
                    col = lerp(col, cam, mCam);
                }

                // la tierra del corral: pasillo claro, camellón removido y, al pie de cada planta, tierra húmeda
                half mTierra = smoothstep(0.38h, 0.58h, i.grilla.z + quiebre * 0.45h);
                if (mTierra > 0.001h)
                {
                    float surco = i.grilla.y, ancho = i.grilla.x;
                    half lomo = 0.5h + 0.5h * cos(surco * 6.2831853);
                    lomo = lomo * lomo * (3.0h - 2.0h * lomo);
                    half3 tierra = lerp(_DirtDry.rgb, _DirtRidge.rgb, saturate(lomo + quiebre * 0.35h));
                    // rayas del rastrillo a lo largo del camellón
                    half raya = 0.5h + 0.5h * sin(surco * 6.2831853 * 6.0 + det.a * 5.0);
                    tierra *= 1.0h - 0.10h * raya * lomo;
                    float2 f = float2(ancho, surco) - round(float2(ancho, surco));
                    half pie = 1.0h - smoothstep(_WetRadius * 0.45, _WetRadius, length(f) + d.g * 0.22);
                    tierra = lerp(tierra, _DirtWet.rgb, pie * 0.9h);
                    tierra *= 1.0h + d.g * 0.85h;
                    col = lerp(col, tierra, mTierra);
                }

                ToonSurface s;
                s.albedo = col;
                s.normalWS = normalize(i.normalWS);
                s.occlusion = 1.0h;
                s.alpha = 1.0h;
                s.translucency = 0.0h;
                s.specular = 0.0h;
                s.smoothness = 0.5h;

                ToonParams p;
                p.rampCenter = _RampCenter;
                p.rampSoft = _RampSoft;
                p.shadowTint = _ShadowTint.rgb;
                p.rimColor = half3(0, 0, 0);
                p.rimPower = 3.5h;
                p.rimStrength = 0.0h;
                p.transColor = half3(0, 0, 0);

                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                half3 lit = CosechaToonShade(s, p, i.positionWS, V, suv, shadowCoord);
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };

            V vertShadow(A v)
            {
                V o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 L = normalize(_LightPosition - posWS);
            #else
                float3 L = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, L));
                o.positionCS = ApplyShadowClamping(cs);
                return o;
            }

            half4 fragShadow(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertD
            #pragma fragment fragD

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };

            V vertD(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }
            half fragD(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };

            V vertDN(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 fragDN(V i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                float2 rem = saturate(oct * 0.5 + 0.5);
                return half4(PackFloat2To888(rem), 0.0);
            #else
                return half4(n, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
