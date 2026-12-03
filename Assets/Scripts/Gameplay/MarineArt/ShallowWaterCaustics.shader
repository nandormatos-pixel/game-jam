Shader "ODS14/Shallow Water Caustics"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 1)) = .25
        _RoomCenter ("Room center", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float _Intensity;
            float4 _RoomCenter;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world.xy;
                output.uv = input.uv;
                return output;
            }

            float2 Hash(float2 p)
            {
                return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453);
            }

            float WaterCells(float2 source, float t)
            {
                float2 cell = floor(source);
                float2 local = frac(source);
                float nearest = 10.0;
                float second = 10.0;
                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 seed = Hash(cell + neighbor);
                        float2 delta = neighbor + 0.5 + 0.32 * sin(t + 6.2831 * seed) - local;
                        float distance = dot(delta, delta);
                        second = min(second, max(nearest, distance));
                        nearest = min(nearest, distance);
                    }
                }
                return 1.0 - smoothstep(.004, .085, second - nearest);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 position = input.positionWS - _RoomCenter.xy;
                float2 p = position * float2(1.17, 1.55);
                p += float2(sin(p.y * .72 + t * .9), cos(p.x * .64 - t * .71)) * .30;
                float cells = WaterCells(p + float2(t * .14, -t * .11), t * 1.33);
                float flicker = .62 + .38 * sin(.83 * p.x + 1.07 * p.y + t * 1.1);
                float shafts = pow(saturate(.5 + .5 * sin(3.4 * input.uv.x + 8.0 * input.uv.y + sin(t * .4))), 5);
                float depth = lerp(.28, 1.0, smoothstep(0.0, 1.0, input.uv.y));
                float light = _Intensity * depth * (cells * flicker * .48 + shafts * .23);
                return half4(half3(.38, .92, .83) * light, 0);
            }
            ENDHLSL
        }
    }
}
