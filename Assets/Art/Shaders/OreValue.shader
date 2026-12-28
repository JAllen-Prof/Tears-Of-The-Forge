// The text above ore: letters filled with the design of a tier, with a dark outline. OreText.png holds both.
Shader "Forge/Ore Value"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Letters and Tiers", 2D) = "white" {}
        _Outline ("Outline", Color) = (0.03, 0.035, 0.05, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Outline;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float4 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = TransformWorldToHClip(input.position);
                output.uv = input.uv;
                output.alpha = input.alpha;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 letter = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv.xy);
                half3 fill = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv.zw, 0).rgb;
                return half4(lerp(_Outline.rgb, fill, letter.r), letter.a * input.alpha);
            }
            ENDHLSL
        }
    }
}
