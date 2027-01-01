#ifndef SNOW_TRACK_INCLUDED
#define SNOW_TRACK_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Same layout in every pass keeps the shader SRP Batcher compatible.
CBUFFER_START(UnityPerMaterial)
    half4 _SnowColor;
    half4 _RaceColor;
    half4 _ShadeColor;
    half4 _SunTint;
    half4 _IceColor;
    float _DetailSize;
    float _GroomAcross;
    float _GroomAlong;
    float _MaskSize;
    float _DriftSize;
    half _DetailStrength;
    half _PowderAmount;
    half _RaceWidth;
    half _EdgeSoftness;
    half _EdgeWobble;
    half _BankStrength;
    half _DriftStrength;
    half _SunStrength;
    float _WindSize;
    float _WindAngle;
    float _WindBend;
    half _WindAmount;
    half _WindPatchSoftness;
    half _WindStrength;
    half _WindCrust;
    float _MacroSize;
    half _MacroStrength;
    half _SkyStrength;
    half _Groomed;
    half _GroomStrength;
    half _RaceGrain;
    half _RaceSheen;
    half _IceAmount;
    half _IceSteep;
    half _IceGloss;
    half _Wrap;
    half _Sparkle;
    half _SparkleStrength;
    float _SparkleDistance;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// ---------------------------------------------------------------- Forward
#if defined(SNOW_FORWARD)

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

// Set by SnowCorridor.cs: where deep snow starts next to the gates (R left, G right, in U).
// Params: x scale and y offset from V to lookup, z = 1 while a corridor is active.
TEXTURE2D(_SnowCorridorEdges);
float4 _SnowCorridorParams;

TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
TEXTURE2D(_GroomMap);  SAMPLER(sampler_GroomMap);
TEXTURE2D(_WindMap);   SAMPLER(sampler_WindMap);
TEXTURE2D(_MaskMap);   SAMPLER(sampler_MaskMap);

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float2 uv         : TEXCOORD1;
    half3 normalWS    : TEXCOORD2;
    half4 tangentWS   : TEXCOORD3; // w: bitangent sign
    float2 corridor   : TEXCOORD4; // race snow: middle and half width, in U
    half2 windDir     : TEXCOORD5; // where the wind blows, on world XZ
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings SnowVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
    output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz),
                             input.tangentOS.w * GetOddNegativeScale());
    output.uv = input.uv;

    float windAngle = radians(_WindAngle);
    output.windDir = half2(cos(windAngle), sin(windAngle));

    output.corridor = float2(0.5, _RaceWidth * 0.5);
    if (_SnowCorridorParams.z > 0.5)
    {
        float lookup = input.uv.y * _SnowCorridorParams.x + _SnowCorridorParams.y;
        float2 edges = SAMPLE_TEXTURE2D_LOD(_SnowCorridorEdges, sampler_LinearClamp, float2(lookup, 0.5), 0).rg;
        output.corridor = float2(edges.x + edges.y, edges.y - edges.x) * 0.5;
    }
    return output;
}

half4 SnowFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half3 baseNormal = normalize(input.normalWS);
    half3 tangent = normalize(input.tangentWS.xyz);
    half3 bitangent = cross(baseNormal, tangent) * input.tangentWS.w;
    float3 toCamera = GetCameraPositionWS() - input.positionWS;
    float cameraDistance = length(toCamera);
    half3 viewDir = half3(toCamera / max(cameraDistance, 0.001));

    // Coordinates stay in full precision: half would visibly swim on a run this long.
    float2 detailUV = input.positionWS.xz / _DetailSize;
    float2 groomUV = input.uv * float2(_GroomAcross, _GroomAlong);
    half4 detail = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, detailUV);
#if defined(_GROOMED)
    half3 groom = SAMPLE_TEXTURE2D(_GroomMap, sampler_GroomMap, groomUV).rgb;
#else
    half3 groom = half3(0.5, 0.5, 0.5);
#endif
    half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, input.positionWS.xz / _MaskSize).rgb;

    half3 drift = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.positionWS.xz / _DriftSize).rga;

    // Where each kind of snow goes: race snow in the middle, deep snow on both sides.
    // Both are doubled so border settings mean the same as with a plain Race Snow Width.
    half across = half((input.uv.x - input.corridor.x) * 2.0);
    half border = _RaceWidth + abs(across) - half(input.corridor.y * 2.0) + (mask.g - half(0.5)) * _EdgeWobble + (detail.a - half(0.5)) * half(0.03);
    half deep = smoothstep(_RaceWidth - _EdgeSoftness, _RaceWidth + _EdgeSoftness, border);
    half loose = smoothstep(half(0.85), half(1.15), mask.g + _PowderAmount + (detail.a - half(0.5)) * half(0.3));
    half powder = max(deep, loose);
    half steep = smoothstep(half(0.05), half(0.16), half(1.0) - baseNormal.y);
    half ice = smoothstep(half(0.9), half(1.35), mask.r + _IceAmount + _IceSteep * steep + (groom.b - half(0.5)) * half(0.25)) * (half(1.0) - powder);
    half groomed = (half(1.0) - powder) * (half(1.0) - half(0.6) * ice);

    // Deep snow is soft powder in some places and hard, wind-carved crust in others.
    // The mask also bends the wind pattern, so its tiling does not show.
    float2 windPosition = input.positionWS.xz + (mask.rg - 0.5) * _WindBend;
    float2 windUV = float2(dot(windPosition, input.windDir), dot(windPosition, float2(-input.windDir.y, input.windDir.x))) / _WindSize;
    half3 windMap = SAMPLE_TEXTURE2D(_WindMap, sampler_WindMap, windUV).rgb;
    half windEdge = half(1.0) - _WindAmount;
    // Wind never touches race snow: it starts at the middle of the soft border and grows outwards.
    half windZone = saturate(deep * half(2.0) - half(1.0));
    half wind = windZone * smoothstep(windEdge - _WindPatchSoftness, windEdge + _WindPatchSoftness, mask.b + (drift.b - half(0.5)) * half(0.35));
    half2 windSlope = windMap.rg * half(2.0) - half(1.0);
    // The same pattern once more, many times larger: long drifts that still show in the distance.
    half3 macroMap = SAMPLE_TEXTURE2D(_WindMap, sampler_WindMap, windUV * (_WindSize / _MacroSize) + 0.37).rgb;
    half2 macroSlope = macroMap.rg * half(2.0) - half(1.0);
    windSlope = windSlope.x * input.windDir + windSlope.y * half2(-input.windDir.y, input.windDir.x);
    macroSlope = macroSlope.x * input.windDir + macroSlope.y * half2(-input.windDir.y, input.windDir.x);

    // Surface bumps: slopes are added to the smooth mesh normal.
    half2 detailSlope = (detail.rg * half(2.0) - half(1.0)) * _DetailStrength * lerp(_RaceGrain, half(1.0) - half(0.75) * wind, powder) * (half(1.0) - half(0.7) * ice);
    half2 groomSlope = (groom.rg * half(2.0) - half(1.0)) * _GroomStrength * groomed;
    detailSlope += (drift.rg * half(2.0) - half(1.0)) * (_DriftStrength * deep * (half(1.0) - half(0.7) * wind));
    detailSlope -= windSlope * (_WindStrength * wind);
    detailSlope -= macroSlope * (_MacroStrength * windZone);
    // The snow rises where race snow meets deep snow.
    half bank = half(4.0) * deep * (half(1.0) - deep) * _BankStrength * half(0.5);
    groomSlope.x -= (across > half(0.0) ? bank : -bank);
    half3 normal = normalize(baseNormal
        + half3(detailSlope.x, 0.0, detailSlope.y)
        + tangent * groomSlope.x + bitangent * groomSlope.y);

    half height = lerp(lerp(detail.a, windMap.b, wind), groom.b, groomed);
    half occlusion = lerp(half(1.0), half(0.8) + half(0.2) * height, lerp(_GroomStrength * half(0.5), half(1.0), powder) * (half(1.0) - ice)) * lerp(half(1.0), half(0.72) + half(0.35) * drift.b, deep);
    half3 albedo = lerp(lerp(_RaceColor.rgb, _SnowColor.rgb, powder), _IceColor.rgb, ice * half(0.8)) * (half(0.94) + half(0.08) * mask.b);
    // Scoured hollows show older, greyer snow; fresh powder stays white.
    albedo *= lerp(half3(1.0, 1.0, 1.0), lerp(half3(0.84, 0.89, 0.95), half3(1.0, 1.0, 1.0), windMap.b), wind * _WindCrust);

    // Light.
    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS, false);
    Light light = GetMainLight(shadowCoord, true, false);
    light.color *= _SunStrength * _SunTint.rgb;
    half shadow = lerp(light.shadowAttenuation, half(1.0), GetMainLightShadowFade(input.positionWS)) * light.distanceAttenuation;
    half wrapped = saturate((dot(normal, light.direction) + _Wrap) / (half(1.0) + _Wrap));
    half lit = wrapped * shadow;
    half3 ambient = SampleSH(normal) * (occlusion * _SkyStrength);
    half3 color = albedo * (light.color * lit * lerp(half(1.0), occlusion, half(0.5)) + ambient * lerp(_ShadeColor.rgb, half3(1.0, 1.0, 1.0), lit));

    // Broad sheen on snow, tight highlight and sky reflection on ice.
    half3 halfDir = half3(SafeNormalize(float3(light.direction) + float3(viewDir)));
    half nh = saturate(dot(normal, halfDir));
    half gloss = lerp(lerp(_RaceSheen, half(0.04) + half(0.14) * _WindCrust * wind, powder), _IceGloss, ice);
    half fresnel = Pow4(half(1.0) - saturate(dot(normal, viewDir)));
    color += light.color * (shadow * gloss * pow(max(nh, half(0.001)), lerp(lerp(half(40.0), half(10.0), powder), half(120.0), ice)));
    color += ambient * (fresnel * ice * _IceGloss * half(0.6));

#if defined(_SPARKLE)
    // Two glint layers slide against each other with the view, so crystals flash as you move.
    float2 glintUV = detailUV * 0.6;
    half glintA = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, glintUV + float2(viewDir.xz) * 0.06).b;
    half glintB = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, glintUV * 1.37 - float2(viewDir.xz) * 0.11).b;
    half glint = smoothstep(half(0.1), half(0.4), glintA * glintB);
    half glintFade = half(saturate(1.0 - cameraDistance / _SparkleDistance));
    color += light.color * (glint * glintFade * lit * _SparkleStrength * lerp(half(0.25), half(1.0) - half(0.7) * wind, powder));
#endif

    return half4(BlendDistanceFog(color, input.positionCS), 1.0);
}
#endif

// ---------------------------------------------------------------- Shadow caster
#if defined(SNOW_SHADOW)

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct Varyings
{
    float4 positionCS : SV_POSITION;
};

Varyings ShadowVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirection = normalize(_LightPosition - positionWS);
#else
    float3 lightDirection = _LightDirection;
#endif
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection)));
    return output;
}

half4 ShadowFragment(Varyings input) : SV_Target
{
    return 0;
}
#endif

// ---------------------------------------------------------------- Depth / depth normals
#if defined(SNOW_DEPTH)

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

struct Varyings
{
    float4 positionCS : SV_POSITION;
    half3 normalWS    : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings DepthVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    // Same steps as SnowVertex, so depth matches exactly.
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
    return output;
}

half DepthFragment(Varyings input) : SV_Target
{
    return input.positionCS.z;
}

half4 DepthNormalsFragment(Varyings input) : SV_Target
{
    return half4(PackNormalWSToTexture(normalize(input.normalWS)), 0.0);
}
#endif

#endif
