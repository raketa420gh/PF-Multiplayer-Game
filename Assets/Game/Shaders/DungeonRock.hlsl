#ifndef GAME_DUNGEON_ROCK_INCLUDED
#define GAME_DUNGEON_ROCK_INCLUDED

struct RockLayer
{
    half3 albedo;
    half3 normal;
};

/// A tint of middle grey (0.5 in the inspector, 0.218 linear) leaves the scan as it is.
half3 RockTint(half3 albedo, half3 tint, half saturation)
{
    return lerp(Luminance(albedo).xxx, albedo, saturation) * tint * 4.59;
}

/// Triplanar in world space (whiteout normals over the baked one); planes with no visible weight are not sampled.
RockLayer SampleRockLayer(TEXTURE2D_PARAM(map, samplerMap), TEXTURE2D(normalMap), float3 p, float3 dx, float3 dy, half3 n, half3 w)
{
    RockLayer layer = (RockLayer)0;

    UNITY_BRANCH
    if (w.x > 0.0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, samplerMap, p.zy, dx.zy, dy.zy), _DetailNormal);
        layer.albedo += w.x * SAMPLE_TEXTURE2D_GRAD(map, samplerMap, p.zy, dx.zy, dy.zy).rgb;
        layer.normal += w.x * half3(t.z * n.x, t.y + n.y, t.x + n.z);
    }

    UNITY_BRANCH
    if (w.y > 0.0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, samplerMap, p.xz, dx.xz, dy.xz), _DetailNormal);
        layer.albedo += w.y * SAMPLE_TEXTURE2D_GRAD(map, samplerMap, p.xz, dx.xz, dy.xz).rgb;
        layer.normal += w.y * half3(t.x + n.x, t.z * n.y, t.y + n.z);
    }

    UNITY_BRANCH
    if (w.z > 0.0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, samplerMap, p.xy, dx.xy, dy.xy), _DetailNormal);
        layer.albedo += w.z * SAMPLE_TEXTURE2D_GRAD(map, samplerMap, p.xy, dx.xy, dy.xy).rgb;
        layer.normal += w.z * half3(t.x + n.x, t.y + n.y, t.z * n.z);
    }

    return layer;
}

/// Two rock scans blended by the baked tone, their own relief and a slow world pattern; dust or moss settles on whatever looks up
/// after the turn. Scans lie in world space: scale never stretches them and overlapping stones share one surface.
void DungeonRockSurface(float2 uv, float3 positionWS, half3x3 tangentToWorld, out SurfaceData surface)
{
    half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BumpMap, uv);
    half3 n = normalize(TransformTangentToWorld(SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale), tangentToWorld));
    half3 w = saturate(pow(abs(n), 5.0) - 0.02);
    w /= dot(w, 1.0);
    float3 dx = ddx(positionWS);
    float3 dy = ddy(positionWS);

    half macro = Luminance(SAMPLE_TEXTURE2D(_RockB, sampler_RockA, positionWS.xz * 0.13 + positionWS.y * float2(0.09, -0.11)).rgb);
    half macroTone = saturate(macro * 2.0);

    RockLayer a = SampleRockLayer(TEXTURE2D_ARGS(_RockA, sampler_RockA), _RockANormal, positionWS / _TileA, dx / _TileA, dy / _TileA, n, w);
    RockLayer b = SampleRockLayer(TEXTURE2D_ARGS(_RockB, sampler_RockA), _RockBNormal, positionWS / _TileB + 0.37, dx / _TileB, dy / _TileB, n, w);
    a.albedo = RockTint(a.albedo, _TintA.rgb, _SaturationA);
    b.albedo = RockTint(b.albedo, _TintB.rgb, _SaturationB);

    half heightA = Luminance(a.albedo);
    half heightB = Luminance(b.albedo);
    half blend = saturate(0.5 + _BlendSharpness * ((mask.b - 0.5) * 0.6 + (macroTone - 0.5) * 0.5 + (heightB - heightA) + _BlendBias));
    half3 albedo = lerp(a.albedo, b.albedo, blend);
    half3 normal = normalize(lerp(a.normal, b.normal, blend));
    half height = lerp(heightA, heightB, blend);

    half edge = saturate(mask.g * 2.2 - 1.2);
    half crevice = saturate(1.0 - mask.g * 2.2);
    albedo *= 1.0 + _EdgeWear * edge * (0.4 + height * 2.0);
    albedo *= lerp(0.86, 1.14, mask.b) * lerp(0.8, 1.15, macroTone) * lerp(0.85, 1.08, mask.a);
    albedo *= 1.0 - _Crevice * crevice;

    // Deposit: only looks up, so one projection is enough.
    float2 depositUv = positionWS.xz / _TileDeposit;
    half3 deposit = RockTint(SAMPLE_TEXTURE2D_GRAD(_DepositMap, sampler_RockA, depositUv, dx.xz / _TileDeposit, dy.xz / _TileDeposit).rgb, _TintDeposit.rgb, _SaturationDeposit);
    half3 depositTS = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_DepositNormal, sampler_RockA, depositUv, dx.xz / _TileDeposit, dy.xz / _TileDeposit), _DetailNormal);
    half settle = normal.y * 0.8 + n.y * 0.5 + crevice * 0.45 - edge * 0.5 + (macroTone - 0.5) * 0.9 - height * 0.8;
    settle = saturate((settle - lerp(1.4, 0.0, _Deposit)) * 3.0) * saturate(n.y * 3.0 + 0.4);
    albedo = lerp(albedo, deposit, settle);
    normal = normalize(lerp(normal, half3(depositTS.x + n.x, depositTS.z * n.y, depositTS.y + n.z), settle * 0.85));

    // Lime runs down upright faces: a scan stretched along the fall of the water.
    UNITY_BRANCH
    if (_Streaks > 0.0)
    {
        half run = Luminance(SAMPLE_TEXTURE2D(_RockB, sampler_RockA, float2((positionWS.x + positionWS.z) * 0.9, positionWS.y * 0.035)).rgb);
        half lime = saturate((run * 2.0 + macroTone * 0.8 - 1.25) * 3.0) * saturate(1.0 - abs(n.y) * 1.6) * saturate(height * 3.0) * _Streaks;
        albedo = lerp(albedo, half3(0.42, 0.40, 0.36), lime);
    }

    half wet = _Wetness * saturate(0.45 + macroTone * 0.7 + crevice * 0.4) * (1.0 - settle * 0.6);

    surface = (SurfaceData)0;
    surface.albedo = saturate(albedo * _BaseColor.rgb) * lerp(1.0, 0.55, wet);
    surface.metallic = _Metallic * (1.0 - blend) * (1.0 - settle);
    surface.smoothness = lerp(_Smoothness * (0.5 + height) * (1.0 - settle * 0.7), 0.78, wet * (1.0 - 0.4 * height));
    surface.occlusion = lerp(1.0, mask.r, _OcclusionStrength);
    surface.normalTS = TransformWorldToTangentDir(normal, tangentToWorld, true);
    surface.alpha = 1.0;
}

#endif
