// Footprints of Fresh Trail: unlit, laid on the floor, hidden by whatever stands before them.
Shader "Game/Footprint"
{
    Properties
    {
        _Color ("Color", Color) = (0.6, 0.9, 0.85, 0.7)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Footprint"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest LEqual
            ZWrite Off
            Offset -1, -1
            Cull Off
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
