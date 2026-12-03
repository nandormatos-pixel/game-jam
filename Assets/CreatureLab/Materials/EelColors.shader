Shader "Abyss Creature Lab/Eel Colors"
{
    Properties
    {
        [HideInInspector] _CreaturePixelated ("Creature pixelation", Float) = 0
        [HideInInspector] _CreatureOpacity ("Creature opacity", Float) = 1
        [HideInInspector] _CreaturePixels ("Creature pixels", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
        TEXTURE2D(_CreaturePixels);
        SAMPLER(sampler_CreaturePixels);
        float _CreaturePixelated;
        float _CreatureOpacity;
        float4x4 _CreatureRasterMatrix;

        half4 Premultiply(half4 color) { return half4(color.rgb*color.a,color.a); }
        ENDHLSL

        Pass
        {
            Name "Creature"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_CreaturePixelated > .5)
                    return SAMPLE_TEXTURE2D(_CreaturePixels,sampler_CreaturePixels,input.uv) * _CreatureOpacity;
                return Premultiply(input.color) * _CreatureOpacity;
            }
            ENDHLSL
        }

        Pass
        {
            Name "CreatureRaster"
            Tags { "LightMode" = "AbyssRasterOnly" }
            ZTest Always
            HLSLPROGRAM
            #pragma vertex RasterVert
            #pragma fragment RasterFrag
            Varyings RasterVert(Attributes input)
            {
                Varyings output;
                output.positionCS = mul(_CreatureRasterMatrix,input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 RasterFrag(Varyings input) : SV_Target { return Premultiply(input.color); }
            ENDHLSL
        }
    }
}
