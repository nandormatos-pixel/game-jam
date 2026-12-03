#ifndef ODS14_UNDERWATER_LIGHT_INCLUDED
#define ODS14_UNDERWATER_LIGHT_INCLUDED

float _ODSDepth;
float4 _ODSHeadlampOrigin;
float4 _ODSHeadlampDirection;

float Headlamp(float2 position)
{
    float2 delta = position - _ODSHeadlampOrigin.xy;
    float2 direction = _ODSHeadlampDirection.xy;
    float forward = dot(delta, direction);
    float across = abs(dot(delta, float2(-direction.y, direction.x)));
    float outer = .18 + max(0, forward) * .36;
    float cone = 1.0 - smoothstep(outer * .23, outer, across);
    float falloff = 1.0 - smoothstep(1.2, 10.8, forward);
    return _ODSHeadlampOrigin.z * smoothstep(-.14, .23, forward) * cone * falloff;
}

float3 DepthPalette(float3 color)
{
    float luminance = dot(color, float3(.2126, .7152, .0722));
    float level = sqrt(saturate(luminance));
    float surface = 1.0 - saturate(_ODSDepth);
    float abyss = saturate(_ODSDepth - 1.0);
    float3 low = lerp(lerp(float3(.017, .030, .054), float3(.007, .036, .045), surface),
                      float3(.015, .009, .042), abyss);
    float3 middle = lerp(lerp(float3(.18, .31, .40), float3(.12, .36, .35), surface),
                         float3(.18, .18, .36), abyss);
    float3 high = lerp(lerp(float3(.74, .85, .92), float3(.76, .94, .83), surface),
                       float3(.70, .77, .97), abyss);
    float3 mapped = level < .5 ? lerp(low, middle, level * 2.0) : lerp(middle, high, level * 2.0 - 1.0);
    float saturation = max(color.r, max(color.g, color.b)) - min(color.r, min(color.g, color.b));
    float preserveAccents = .40 + saturate(saturation * 1.7) * .36;
    return lerp(mapped * smoothstep(.0, .07, level), color, preserveAccents);
}

#endif
