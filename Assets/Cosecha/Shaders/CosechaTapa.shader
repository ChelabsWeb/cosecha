// Cosecha/Tapa · no se ve: solo escribe profundidad antes que el mar. Cierra la boca del bote para que el agua (que se dibuja
// después, a la altura de la línea de flotación) no aparezca adentro.
Shader "Cosecha/Tapa"
{
    SubShader
    {
        Tags { "Queue"="Transparent-150" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ColorMask 0 ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
