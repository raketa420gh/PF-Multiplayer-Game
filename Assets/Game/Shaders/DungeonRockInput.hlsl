#ifndef GAME_DUNGEON_ROCK_INPUT_INCLUDED
#define GAME_DUNGEON_ROCK_INPUT_INCLUDED
// Stands in for LitInput.hlsl: the stock Lit passes include it by this guard.
#define UNIVERSAL_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/SurfaceType.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half4 _TintA;
half4 _TintB;
half4 _TintDeposit;
half _SaturationA;
half _SaturationB;
half _SaturationDeposit;
half _TileA;
half _TileB;
half _TileDeposit;
half _BlendBias;
half _BlendSharpness;
half _EdgeWear;
half _Crevice;
half _Deposit;
half _DetailNormal;
half _OcclusionStrength;
half _Smoothness;
half _Wetness;
half _Metallic;
half _Streaks;
half _BumpScale;
half _Cutoff;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END

TEXTURE2D(_MaskMap);
TEXTURE2D(_RockA);
TEXTURE2D(_RockANormal);
TEXTURE2D(_RockB);
TEXTURE2D(_RockBNormal);
TEXTURE2D(_DepositMap);
TEXTURE2D(_DepositNormal);
SAMPLER(sampler_RockA);

// The stock fragment is not used, but it is in the included file and has to compile.
void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData surface)
{
    surface = (SurfaceData)0;
}

#endif
