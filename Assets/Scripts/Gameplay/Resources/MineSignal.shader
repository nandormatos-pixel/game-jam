Shader "ODS14/Mine Signal"
{
    Properties
    {
        _Armed ("Armed", Float) = 0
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

            CBUFFER_START(UnityPerMaterial)
            float _Armed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 fromCenter = input.uv - .5;
                float radius = length(fromCenter);
                float pulse = .5 + .5 * sin(_Time.y * lerp(3.8, 29.0, _Armed));
                float core = 1.0 - smoothstep(.014, .029, radius);
                float halo = 1.0 - smoothstep(.026, .085, radius);
                float angle = atan2(fromCenter.y, fromCenter.x + .0001);
                float dashes = smoothstep(-.25, .3, cos(angle * 20.0));
                float ring = (1.0 - smoothstep(.004, .020, abs(radius - .4545))) * dashes;
                float strength = (core + halo * .32) * lerp(.21 + pulse * .16, .58 + pulse * .68, _Armed);
                strength += ring * _Armed * (.35 + .52 * pulse);
                return half4(half3(1.0, .22, .065) * strength, 0);
            }
            ENDHLSL
        }
    }
}
