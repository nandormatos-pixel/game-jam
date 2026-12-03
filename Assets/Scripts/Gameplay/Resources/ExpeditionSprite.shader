Shader "ODS14/Expedition Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _Salvage ("Recovered debris", Float) = 0
        [HideInInspector] _Backdrop ("Backdrop", Float) = 0
        [HideInInspector] _FrameRect ("Frame UV rectangle", Vector) = (0, 0, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "../MarineArt/UnderwaterLight.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Backdrop;
            float _Salvage;
            float4 _FrameRect;
            float4 _MainTex_TexelSize;
            CBUFFER_END

            float _ODSAmbient;
            float _ODSTurbidity;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                float3 position = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                output.positionCS = TransformObjectToHClip(position);
                output.positionWS = TransformObjectToWorld(position).xy;
                output.uv = input.uv;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 SampleFrame(float2 uv, float2 inset)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
                    clamp(uv, _FrameRect.xy + inset, _FrameRect.zw - inset));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (_Salvage > .5)
                {
                    float2 grid = float2(96, 32);
                    float2 snapped = (floor(input.uv * grid) + .5) / grid;
                    sample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, snapped);
                    sample.rgb = lerp(sample.rgb, dot(sample.rgb, float3(.21,.72,.07)).xxx, .27);
                }
                if (_Backdrop > .5)
                {
                    float2 delta = max((_FrameRect.zw - _FrameRect.xy) * float2(.0019, .0031),
                        _MainTex_TexelSize.xy * 1.10);
                    float2 inset = delta * .38;
                    half4 surround = SampleFrame(input.uv + float2(delta.x, 0), inset) +
                                     SampleFrame(input.uv - float2(delta.x, 0), inset) +
                                     SampleFrame(input.uv + float2(0, delta.y), inset) +
                                     SampleFrame(input.uv - float2(0, delta.y), inset);
                    sample = sample * .52 + surround * .12;
                }

                float beam = Headlamp(input.positionWS);
                float ambient = _Backdrop > .5 ? _ODSAmbient :
                    lerp(.94, .48, _ODSDepth * .5);
                if (_Salvage > .5) ambient = max(.84, ambient);
                float gain = lerp(.24, .82, _ODSDepth * .5) * beam;
                float3 lit = DepthPalette(sample.rgb * input.color.rgb) * (ambient + gain * float3(.73, .92, 1.0));
                if (_Backdrop > .5) lit = lerp(lit, float3(.072,.083,.051), .21 * _ODSTurbidity);
                lit += beam * float3(.014, .025, .029);
                return half4(lit, sample.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
