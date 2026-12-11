// Texto de los carteles (TextMesh): como GUI/Text Shader pero con prueba de profundidad y una sola cara,
// para que no se vea a través de árboles ni espejado desde atrás.
Shader "Cosecha/Texto"
{
    Properties
    {
        _MainTex ("Textura de la fuente", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Lighting Off Cull Back ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _Color;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.col = i.col * _Color; o.uv = TRANSFORM_TEX(i.uv, _MainTex); return o; }
            half4 frag(V i) : SV_Target { half4 c = i.col; c.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a; return c; }
            ENDHLSL
        }
    }
}
