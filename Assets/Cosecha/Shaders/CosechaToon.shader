// Cosecha/Toon · shader stylized de todo el juego (sólidos, follaje con alfa y viento, vidrio simple).
Shader "Cosecha/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        _VertexColorStrength ("Vertex color", Range(0,1)) = 1
        _HueVar ("Variación por objeto", Range(0,0.3)) = 0
        _NoiseStrength ("Ruido triplanar", Range(0,0.4)) = 0.06
        _NoiseScale ("Escala del ruido", Float) = 2.5
        _GradBottom ("Degradé: base", Color) = (1,1,1,1)
        _GradTop ("Degradé: copa", Color) = (1,1,1,1)
        _GradHeight ("Degradé: altura (0 = sin)", Float) = 0
        _GradOffset ("Degradé: desde", Float) = 0

        [Header(Luz)]
        _RampCenter ("Terminador", Range(0,1)) = 0.48
        _RampSoft ("Suavidad", Range(0.001,0.5)) = 0.12
        _ShadowTint ("Tinte de sombra", Color) = (0.62,0.66,0.92,1)
        _RimColor ("Borde de luz", Color) = (1,0.86,0.62,1)
        _RimPower ("Borde: potencia", Range(0.5,8)) = 3.5
        _RimStrength ("Borde: fuerza", Range(0,2)) = 0.35
        _Specular ("Brillo", Range(0,2)) = 0
        _Smoothness ("Brillo: dureza", Range(0,1)) = 0.6
        _Translucency ("Traslucidez", Range(0,2)) = 0
        _TransColor ("Color a contraluz", Color) = (0.75,0.95,0.35,1)
        _FlipBack ("Dar vuelta la normal atrás", Range(0,1)) = 1
        [HDR] _EmissionColor ("Emisión", Color) = (0,0,0,0)

        [Header(Follaje)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Recorte por alfa", Float) = 0
        _Cutoff ("Umbral alfa", Range(0,1)) = 0.5
        [Toggle(_WIND)] _Wind ("Viento", Float) = 0
        _WindAmount ("Viento: cantidad", Range(0,1)) = 0.15
        _WindFlutter ("Viento: temblor", Range(0,0.2)) = 0.02
        _WindHeight ("Viento: altura de referencia", Float) = 1
        _PlayerPush ("Empuje del jugador", Range(0,1)) = 0
        _SpherizeNormals ("Normales esféricas", Range(0,1)) = 0
        _SphereCenter ("Centro esférico (objeto)", Vector) = (0,1,0,0)

        [Header(Render)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Alpha ("Opacidad (solo transparente)", Range(0,1)) = 1
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "UniversalMaterialType"="Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _VertexColorStrength;
            half _HueVar;
            half _NoiseStrength;
            float _NoiseScale;
            half4 _GradBottom;
            half4 _GradTop;
            float _GradHeight;
            float _GradOffset;
            half _RampCenter;
            half _RampSoft;
            half4 _ShadowTint;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _Specular;
            half _Smoothness;
            half _Translucency;
            half4 _TransColor;
            half _FlipBack;
            half4 _EmissionColor;
            half _Cutoff;
            half _WindAmount;
            half _WindFlutter;
            float _WindHeight;
            float _WindMaskMode;
            half _PlayerPush;
            half _SpherizeNormals;
            float4 _SphereCenter;
            half _Alpha;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _WIND
            #pragma shader_feature_local _TRANSPARENT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "CosechaToonCore.hlsl"
            #include "CosechaToonVertex.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half4  color      : TEXCOORD3;
                half   fog        : TEXCOORD4;
                float3 objPos     : TEXCOORD5;
                float3 positionOS : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = CosechaDisplace(v.positionOS.xyz, posWS, v.uv, v.color, true);
                float3 nOS = v.normalOS;
                if (_SpherizeNormals > 0.001)
                    nOS = normalize(lerp(nOS, normalize(v.positionOS.xyz - _SphereCenter.xyz), _SpherizeNormals));
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(nOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.objPos = TransformObjectToWorld(float3(0,0,0));
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half3 HueShift(half3 c, half amount)
            {
                // rotación de tono barata alrededor del eje gris
                const half3 k = half3(0.57735h, 0.57735h, 0.57735h);
                half ca = cos(amount), sa = sin(amount);
                return c * ca + cross(k, c) * sa + k * dot(k, c) * (1.0h - ca);
            }

            float TriNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = CosechaHash3(i).x, n100 = CosechaHash3(i + float3(1,0,0)).x;
                float n010 = CosechaHash3(i + float3(0,1,0)).x, n110 = CosechaHash3(i + float3(1,1,0)).x;
                float n001 = CosechaHash3(i + float3(0,0,1)).x, n101 = CosechaHash3(i + float3(1,0,1)).x;
                float n011 = CosechaHash3(i + float3(0,1,1)).x, n111 = CosechaHash3(i + float3(1,1,1)).x;
                return lerp(lerp(lerp(n000,n100,f.x), lerp(n010,n110,f.x), f.y), lerp(lerp(n001,n101,f.x), lerp(n011,n111,f.x), f.y), f.z);
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half alpha = tex.a * _BaseColor.a;
            #if defined(_ALPHATEST_ON)
                clip(alpha - _Cutoff);
            #endif
                half3 vcs = i.color.rgb; // el FBX trae el vertex color en sRGB: pasarlo a lineal
                half3 vcl = vcs * (vcs * (vcs * 0.305306011h + 0.682171111h) + 0.012522878h);
                half3 vc = lerp(half3(1,1,1), vcl, _VertexColorStrength);
                half3 albedo = tex.rgb * _BaseColor.rgb * vc;

                if (_GradHeight > 0.0001)
                {
                    half k = saturate((i.positionOS.y - _GradOffset) / _GradHeight);
                    albedo *= lerp(_GradBottom.rgb, _GradTop.rgb, k * k * (3.0h - 2.0h * k));
                }
                if (_HueVar > 0.0001h)
                {
                    float3 h = CosechaHash3(floor(i.objPos * 7.0) + 0.5);
                    albedo = HueShift(albedo, (h.x - 0.5h) * _HueVar * 2.0h);
                    albedo *= 1.0h + (h.y - 0.5h) * _HueVar;
                }
                if (_NoiseStrength > 0.0001h)
                {
                    float n = TriNoise(i.positionWS * _NoiseScale) * 0.65 + TriNoise(i.positionWS * _NoiseScale * 3.1) * 0.35;
                    albedo *= 1.0h + (half(n) - 0.5h) * _NoiseStrength * 2.0h;
                }

                half3 N = normalize(i.normalWS);
                N = (front || _FlipBack < 0.5h) ? N : -N;   // el pasto usa la normal del suelo en las dos caras
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                ToonSurface s;
                s.albedo = albedo;
                s.normalWS = N;
                s.occlusion = 1.0h;
                s.alpha = alpha;
                s.translucency = _Translucency;
                s.specular = _Specular;
                s.smoothness = _Smoothness;

                ToonParams p;
                p.rampCenter = _RampCenter;
                p.rampSoft = _RampSoft;
                p.shadowTint = _ShadowTint.rgb;
                p.rimColor = _RimColor.rgb;
                p.rimPower = _RimPower;
                p.rimStrength = _RimStrength;
                p.transColor = _TransColor.rgb;

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                half3 col = CosechaToonShade(s, p, i.positionWS, V, suv, shadowCoord);
                col += _EmissionColor.rgb;
                col = MixFog(col, i.fog);
            #if defined(_TRANSPARENT)
                return half4(col, _Alpha * alpha);
            #else
                return half4(col, 1);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _WIND
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "CosechaToonCore.hlsl"
            #include "CosechaToonVertex.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V vertShadow(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = CosechaDisplace(v.positionOS.xyz, posWS, v.uv, v.color, false);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 L = normalize(_LightPosition - posWS);
            #else
                float3 L = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, L));
                o.positionCS = ApplyShadowClamping(cs);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 fragShadow(V i) : SV_Target
            {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
            #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertD
            #pragma fragment fragD
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _WIND
            #pragma multi_compile_instancing
            #include "CosechaToonCore.hlsl"
            #include "CosechaToonVertex.hlsl"

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V vertD(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = CosechaDisplace(v.positionOS.xyz, posWS, v.uv, v.color, false);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half fragD(V i) : SV_Target
            {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
            #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _WIND
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "CosechaToonCore.hlsl"
            #include "CosechaToonVertex.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            V vertDN(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                posWS = CosechaDisplace(v.positionOS.xyz, posWS, v.uv, v.color, false);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 fragDN(V i, bool front : SV_IsFrontFace) : SV_Target
            {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
            #endif
                half3 n = normalize(i.normalWS);
                n = front ? n : -n;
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
