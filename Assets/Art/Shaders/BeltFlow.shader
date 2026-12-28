// Bands of light that run toward the exit of a belt while it is being placed. Each has a bright front and a fading tail.
Shader "Forge/Belt Flow"
{
    Properties
    {
        // Per item, see PlacementPreview: x is the length of the belt in metres, y the speed in metres per second.
        _Flow ("Length, Speed", Vector) = (2, 2, 0, 0)
        [HDR] _Color ("Colour", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        // After the see-through preview, so the bands lie on top of it.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Flow;
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // One band per metre, so the bands of a row of belts run on without a break.
                float along = input.uv.y * _Flow.x - _Time.y * _Flow.y;
                half band = frac(along);
                half front = 1 - smoothstep(0.94, 1.0, band);
                half side = smoothstep(0.0, 0.06, input.uv.x) * smoothstep(0.0, 0.06, 1 - input.uv.x);
                return half4(_Color.rgb, band * band * front * side);
            }
            ENDHLSL
        }
    }
}
