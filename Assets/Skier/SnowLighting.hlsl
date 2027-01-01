#ifndef SNOW_LIGHTING_INCLUDED
#define SNOW_LIGHTING_INCLUDED

// Flying snow lit from any direction. "light" says how much sun gets in from the right, above and the left.
// Sun in front of the camera shines through thin snow; sun behind it lights the snow evenly.
half3 LightFlyingSnow(half3 light, half density, half3 sunColor, half3 sky, half3 sunView, half3 tint)
{
    // Light bounces around inside snow, so even the middle of a thick cloud stays bright.
    light = half(0.24) + half(0.76) * light;
    half3 side = abs(sunView);
    half right = sunView.x > half(0.0) ? light.r : light.b;
    half above = sunView.y > half(0.0) ? light.g : half(1.24) - light.g;
    half through = sunView.z > half(0.0) ? half(0.85) : half(1.15) - half(0.75) * density;
    half sun = (right * side.x + above * side.y + through * side.z) / max(side.x + side.y + side.z, half(0.001));
    half3 shade = sky * (half(0.42) + half(0.52) * light.g);
    return tint * (sunColor * sun + shade);
}

// Sun direction as the camera sees it: x right, y up, z towards the camera.
half3 SunInView(float3 directionWS)
{
    return half3(mul((float3x3)UNITY_MATRIX_V, directionWS));
}
#endif
