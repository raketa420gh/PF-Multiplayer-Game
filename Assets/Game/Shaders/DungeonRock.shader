// One rock for the whole dungeon: baked normal and mask (R AO, G curvature, B tone, A height) come from Tools/RockGen, the stone
// itself is a blend of three tiling scans in world space (DungeonRock.hlsl). For stones that stand still: the pattern stays in the world.
Shader "Game/DungeonRock"
{
    Properties
    {
        [Header(Baked shape)][Space]
        [NoScaleOffset][Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 1.0
        [NoScaleOffset] _MaskMap("Mask (R AO, G curvature, B tone, A height)", 2D) = "grey" {}
        _OcclusionStrength("Occlusion", Range(0.0, 1.0)) = 1.0
        _EdgeWear("Edge Wear", Range(0.0, 1.0)) = 0.45
        _Crevice("Crevice Dirt", Range(0.0, 1.0)) = 0.55

        [Header(Rock A)][Space]
        [NoScaleOffset] _RockA("Albedo", 2D) = "grey" {}
        [NoScaleOffset][Normal] _RockANormal("Normal", 2D) = "bump" {}
        _TintA("Tint (grey = as is)", Color) = (0.5, 0.5, 0.5, 1)
        _SaturationA("Saturation", Range(0.0, 1.0)) = 0.2
        _TileA("Tile, m", Float) = 2.0

        [Header(Rock B)][Space]
        [NoScaleOffset] _RockB("Albedo", 2D) = "grey" {}
        [NoScaleOffset][Normal] _RockBNormal("Normal", 2D) = "bump" {}
        _TintB("Tint (grey = as is)", Color) = (0.5, 0.5, 0.5, 1)
        _SaturationB("Saturation", Range(0.0, 1.0)) = 0.2
        _TileB("Tile, m", Float) = 2.0
        _BlendBias("A to B", Range(-1.0, 1.0)) = 0.0
        _BlendSharpness("Blend Sharpness", Range(1.0, 12.0)) = 4.0

        [Header(Deposit on the upper side)][Space]
        [NoScaleOffset] _DepositMap("Albedo", 2D) = "grey" {}
        [NoScaleOffset][Normal] _DepositNormal("Normal", 2D) = "bump" {}
        _TintDeposit("Tint (grey = as is)", Color) = (0.5, 0.5, 0.5, 1)
        _SaturationDeposit("Saturation", Range(0.0, 1.0)) = 0.5
        _TileDeposit("Tile, m", Float) = 1.5
        _Deposit("Amount", Range(0.0, 1.0)) = 0.5

        [Header(Surface)][Space]
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _DetailNormal("Scan Normal Scale", Range(0.0, 2.0)) = 1.0
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.3
        _Wetness("Wetness", Range(0.0, 1.0)) = 0.0
        _Metallic("Metallic of A (B is its rust)", Range(0.0, 1.0)) = 0.0
        _Streaks("Lime Streaks", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _BaseMap("Albedo", 2D) = "white" {}
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Surface("__surface", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment DungeonRockFragment

            #define _NORMALMAP 1

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "DungeonRockInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "DungeonRock.hlsl"

            void DungeonRockFragment(
                Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS);
                #endif

                half3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                SurfaceData surfaceData;
                DungeonRockSurface(input.uv, input.positionWS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS), surfaceData);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);

                #if defined(_DBUFFER)
                ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
                #endif

                InitializeBakedGIData(input, inputData);
                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                outColor = half4(MixFog(color.rgb, inputData.fogCoord), 1.0);

                #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "DungeonRockInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "DungeonRockInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #define _NORMALMAP 1
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "DungeonRockInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UniversalVertexMeta
            #pragma fragment DungeonRockMeta
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "DungeonRockInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

            // Bounce light needs only the average stone colour.
            half4 DungeonRockMeta(Varyings input) : SV_Target
            {
                MetaInput meta = (MetaInput)0;
                meta.Albedo = 0.35 * _BaseColor.rgb * (_TintA.rgb + _TintB.rgb);

                return UniversalFragmentMeta(input, meta);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
