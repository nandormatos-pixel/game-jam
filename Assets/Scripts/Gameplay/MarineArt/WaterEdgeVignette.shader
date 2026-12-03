Shader "ODS14/Water Edge Vignette"
{
    Properties
    {
        _Darkness ("Edge darkness", Range(0, 1)) = .34
        _Softness ("Edge width", Range(.03, .25)) = .16
        _Wash ("Water tint", Range(0, .4)) = .11
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "UnderwaterLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Darkness;
            float _Softness;
            float _Wash;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(52.9829189 * frac(dot(cell, float2(.06711056, .00583715))));
            }

            float Motes(float2 position, float time, float spacing)
            {
                float2 grid = (position + float2(-time * .21, -time * .17)) / spacing;
                float2 cell = floor(grid);
                float seed = Hash(cell);
                float2 center = .20 + .60 * float2(Hash(cell + 71.0), Hash(cell + 13.0));
                float2 bob = .06 * sin(time * float2(.71, 1.1) + 6.28 * seed);
                float distanceToMote = length(frac(grid) - center - bob);
                float core = 1.0 - smoothstep(.012, .031, distanceToMote);
                float halo = 1.0 - smoothstep(.024, .11, distanceToMote);
                float pulse = .33 + .67 * pow(.5 + .5 * sin(time * (1.3 + seed) + seed * 41.0), 2.0);
                return step(.58, seed) * pulse * (core + halo * .28);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y * .85;
                float2 along = uv.yx;
                float2 phase = float2(0.0, 2.1) + step(.5, uv) * 2.8;
                float2 wave = .021 * sin(along * 17.0 + phase - time) +
                    .011 * sin(along * 32.0 - phase + time * .77);
                float2 distanceToEdge = min(uv, 1.0 - uv);
                float2 edges = 1.0 - smoothstep(0.0, _Softness + wave, distanceToEdge);
                float2 centered = abs(uv * 2.0 - 1.0);
                float vignette = smoothstep(.46, 1.23, length(centered * float2(.72, .80))) * .20;
                float perimeter = 1.0 - (1.0 - edges.x) * (1.0 - edges.y);
                float2 grainCell = floor(uv * float2(320.0, 180.0));
                float grain = Hash(grainCell);
                float lamp = Headlamp(input.positionWS);
                float opacity = saturate(_Wash + (grain - .5) * .027 + vignette + perimeter * _Darkness);
                opacity *= 1.0 - lamp * .68;

                float sky = (uv.x - .16) / (1.0 + .65 * (1.0 - uv.y)) + (1.0 - uv.y) * .30;
                float shaft = .5 + .5 * sin(sky * 39.0 + sin(time * .43) * .66);
                float shaftBands = pow(shaft, 9.0) * (.55 + .45 * sin(sky * 17.0 - time * .30));
                float rays = shaftBands * smoothstep(.12, 1.04, uv.y) * lerp(.16, .037, _ODSDepth * .5);

                float motes = Motes(input.positionWS, time, 1.55) * .65 +
                    Motes(input.positionWS + float2(7.1, 8.3), time * .66, 1.08) * .36;
                float glow = motes * (.14 + _ODSDepth * .055 + lamp * .25);
                float3 water = lerp(float3(.012, .045, .067), float3(.024, .022, .064), _ODSDepth * .5);
                float3 plankton = lerp(float3(.25, .90, .64), float3(.49, .56, .98), _ODSDepth * .5);
                float lightScatter = lamp * lerp(.025, .12, _ODSDepth * .5);
                float spot = (1.0 - smoothstep(.05, .32, length(input.positionWS - _ODSHeadlampOrigin.xy))) *
                    _ODSHeadlampOrigin.z * .28;
                float alpha = saturate(opacity + rays + glow + lightScatter + spot);
                float3 scattered = water * opacity + float3(.35, .69, .74) * rays + plankton * glow +
                    float3(.39, .57, .72) * lightScatter + float3(.68, .89, .98) * spot;
                return half4(scattered / max(alpha, .001), alpha);
            }
            ENDHLSL
        }
    }
}
