// Fire, dust, haze, light shafts and living ossarite of the hub: port of the shaders of the mockup's layer (HubMockup/live.js).
// One kind per material (keyword). Clock, tremor and the last hammer strike come from HubLifeComponent as globals.
Shader "Game/HubLife"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Strength ("Strength", Float) = 1
        _Radius ("Radius", Float) = 1
        _Speed ("Speed", Float) = 0
        [KeywordEnum(Flame, Particles, Smoke, Mist, Rays, Crystal, Shaft)] _Kind ("Kind", Float) = 0
        _SrcBlend ("Source", Float) = 5
        _DstBlend ("Destination", Float) = 1
        _ZWrite ("Z Write", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }

        Pass
        {
            Name "HubLife"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _KIND_FLAME _KIND_PARTICLES _KIND_SMOKE _KIND_MIST _KIND_RAYS _KIND_CRYSTAL _KIND_SHAFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _HubTime;
            float _HubQuake;
            float _HubStrike;

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Strength;
                float _Radius;
                float _Speed;
                float _Kind;
                float _SrcBlend;
                float _DstBlend;
                float _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 a : TEXCOORD1;
                float4 b : TEXCOORD2;
                float4 c : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 color : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 view : TEXCOORD3;
            };

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                return Noise(p) * 0.55 + Noise(p * 2.1 + 3.0) * 0.3 + Noise(p * 4.3 + 7.0) * 0.15;
            }

            // HLSL leaves smoothstep with a falling edge defined, but fixes the order here for the eye.
            float Fall(float from, float to, float x)
            {
                return 1.0 - smoothstep(to, from, x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.position));
                output.uv = float4(input.uv, input.position.xy);

                #if _KIND_FLAME
                    // a = width, height, seed, brightness; the quad stands upright and faces the camera
                    float3 up = mul((float3x3)UNITY_MATRIX_V, float3(0, 1, 0));
                    view += up * (input.uv.y - 0.08) * input.a.y;
                    view.x += (input.uv.x - 0.5) * input.a.x;
                    output.color = input.a;
                #elif _KIND_SMOKE
                    float3 up = mul((float3x3)UNITY_MATRIX_V, float3(0, 1, 0));
                    view = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0))) + up * input.position.y;
                    view.x += input.position.x;
                #elif _KIND_PARTICLES
                    // a = velocity, gravity; b = life, shift, size, kind (1 = sparks of a strike, 2 = dust of a tremor); c = colour, sway
                    float age = input.b.w == 1.0 ? _HubTime - _HubStrike : fmod(_HubTime + input.b.y, input.b.x);
                    float f = saturate(age / input.b.x);
                    float3 at = input.position + input.a.xyz * age + float3(0, 0.5 * input.a.w * age * age, 0);
                    at.xz += input.c.w * float2(sin(age * 0.9 + input.b.y * 7.0), cos(age * 0.7 + input.b.y * 5.0)) * (0.3 + f * 0.7);
                    float alpha = smoothstep(0.0, 0.12, f) * Fall(1.0, 0.6, f);
                    alpha = input.b.w == 1.0 ? (age < input.b.x ? 1.0 - f : 0.0) : input.b.w == 2.0 ? alpha * _HubQuake : alpha;
                    alpha = at.y < 0.02 && input.b.w > 0.0 ? 0.0 : alpha;
                    view = TransformWorldToView(TransformObjectToWorld(at));
                    float pixel = -view.z * 2.0 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    view.xy += (input.uv - 0.5) * (alpha <= 0.0 ? 0.0 : max(1.3 * pixel, input.b.z * 0.02));
                    output.color = float4(input.c.rgb, alpha);
                #else
                    output.normal = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(input.normal));
                    output.view = -view;
                    output.color = float4(input.position, 0);
                #endif

                output.positionCS = mul(UNITY_MATRIX_P, float4(view, 1.0));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _HubTime, q = _HubQuake;
                float2 v = input.uv.xy;

                #if _KIND_FLAME
                    float s = input.color.z, n = Fbm(float2(v.x * 2.4 + s, v.y * 1.7 - t * (1.5 + 0.4 * frac(s)) + s * 3.0));
                    float2 p = float2(v.x * 2.0 - 1.0, v.y);
                    p.x += (n - 0.5) * (1.1 + q) * p.y;
                    float w = lerp(0.62, 0.02, pow(saturate(p.y), 0.85)) * smoothstep(0.0, 0.16, p.y);
                    float d = Fall(w + 0.02, w * 0.2, abs(p.x)) * Fall(1.0, 0.45, p.y + (n - 0.5) * 0.75);
                    float3 c = lerp(float3(1.5, 0.22, 0.02), float3(3.2, 1.5, 0.42), d * d);
                    c = lerp(c, float3(0.5, 0.7, 2.0), Fall(0.16, 0.0, p.y) * 0.5);
                    return half4(c * input.color.w * (1.0 - 0.45 * q) * _Strength, d);
                #elif _KIND_PARTICLES
                    return half4(input.color.rgb * _Strength, input.color.a * Fall(0.5, 0.0, min(0.5, length(v - 0.5))));
                #elif _KIND_SMOKE
                    float n = Fbm(float2(v.x * 2.5 + Fbm(v * 3.0 + t * 0.1), v.y * 3.0 - t * 0.35));
                    float a = Fall(0.5, 0.05, abs(v.x - 0.5 + (n - 0.5) * 0.5 * v.y) / (0.25 + 0.75 * v.y)) * smoothstep(0.0, 0.15, v.y) * Fall(1.0, 0.3, v.y) * smoothstep(0.3, 0.75, n);
                    return half4(_Color.rgb, a * _Strength);
                #elif _KIND_MIST
                    float2 at = input.uv.zw;
                    float angle = atan2(at.y, at.x), d = length(at);
                    float n = Fbm(float2(cos(angle + t * 0.05 + d * 0.25), sin(angle + t * 0.05 + d * 0.25)) * d * 0.55 + t * 0.06);
                    return half4(_Color.rgb * (1.0 + 1.3 * q), _Strength * smoothstep(0.25, 0.75, n) * Fall(_Radius, _Radius * 0.7, d));
                #elif _KIND_RAYS
                    // six gaps between the blades of the fan turn with its shaft
                    float angle = atan2(input.color.z, input.color.x) - _Speed * t, b = smoothstep(0.35, 0.95, 0.5 + 0.5 * cos(angle * 6.0));
                    float n = Fbm(float2(angle * 3.0, v.y * 4.0 - t * 0.25)), f = abs(dot(normalize(input.normal), normalize(input.view)));
                    return half4(float3(0.15, 0.36, 0.8) * (1.0 + 1.6 * q), _Strength * b * (0.5 + n) * pow(saturate(1.0 - v.y), 1.6) * smoothstep(0.0, 0.05, v.y) * f * smoothstep(0.0, 0.35, f));
                #elif _KIND_SHAFT
                    // daylight from a window: u runs along the beam, v across it
                    float3 at = input.color.xyz;
                    float n = 0.55 + 0.9 * Fbm(at.xy * 0.35 + float2(t * 0.05, at.z * 0.3 - t * 0.03));
                    return half4(_Color.rgb, _Strength * n * pow(saturate(1.0 - v.x), 1.3) * smoothstep(0.0, 0.12, v.y) * Fall(1.0, 0.88, v.y) * smoothstep(0.0, 0.02, v.x));
                #else
                    float3 n = normalize(input.normal);
                    float f = pow(1.0 - abs(dot(n, normalize(input.view))), 1.6), k = Fbm(float2(n.x * 3.0 + input.color.y * 5.0, n.z * 3.0 - t * 0.25));
                    float3 c = lerp(float3(0.05, 0.22, 0.62), float3(0.55, 1.35, 2.6), saturate(f + 0.55 * k));
                    return half4(c * (0.62 + 0.14 * sin(t * 1.6) + 1.6 * q) * _Strength, 1.0);
                #endif
            }
            ENDHLSL
        }
    }
}
