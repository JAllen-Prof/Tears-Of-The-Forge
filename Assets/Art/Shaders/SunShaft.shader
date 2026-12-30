// Sheets of light that reach from the windows into the hall. SunShafts makes the mesh, and DayNightCycle sets the sun.
Shader "Forge/Sun Shaft"
{
    Properties
    {
        _Strength ("Strength", Range(0, 0.2)) = 0.03
        _Length ("Length (m)", Float) = 170
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Strength;
                float _Length;
            CBUFFER_END
            // Where the light goes, and its colour with the brightness of the shafts.
            float4 _ForgeSunDirection;
            half4 _ForgeSunColor;

            struct Attributes
            {
                float3 position : POSITION;
                float3 inward : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half strength : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                half facing = saturate(dot(_ForgeSunDirection.xyz, input.inward) * 2.5);
                // A window the sun can't see gets sheets without a size, which cost nothing.
                float reach = facing > 0.01 ? _Length : 0;
                float3 p = TransformObjectToWorld(input.position) + _ForgeSunDirection.xyz * input.uv.y * reach;
                output.position = TransformWorldToHClip(p);
                output.uv = input.uv;
                output.strength = facing * _Strength;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half side = smoothstep(0, 0.18, input.uv.x) * smoothstep(0, 0.18, 1 - input.uv.x);
                half away = 1 - input.uv.y;
                // Sheets that pass right by the camera would show as lines.
                half near = saturate((LinearEyeDepth(input.position.z, _ZBufferParams) - 4) / 20);
                return half4(_ForgeSunColor.rgb * (side * away * away * near * input.strength), 0);
            }
            ENDHLSL
        }
    }
}
