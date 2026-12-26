#ifndef SLIMEBREAKER_CHEAP_LIT_INCLUDED
#define SLIMEBREAKER_CHEAP_LIT_INCLUDED

// Low graphics: diffuse sun with its shadow, sky light and vertex lights. No specular, reflection probe or normal map.
half4 SB_CheapLit(InputData d, half3 albedo, half occlusion, half3 emission)
{
    Light sun = GetMainLight(d.shadowCoord, d.positionWS, d.shadowMask);
    half3 light = d.bakedGI * occlusion + d.vertexLighting
        + sun.color * (sun.shadowAttenuation * saturate(dot(d.normalWS, sun.direction)));
    return half4(albedo * light + emission, 1);
}

#endif
