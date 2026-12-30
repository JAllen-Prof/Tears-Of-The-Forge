// The snowy land outside the windows. Its colours are in the vertices of the mesh. Only the sun or moon and the sky light it,
// without shadows or textures, because it covers little of the screen and is always far away.
Shader "Forge/Snowscape"
{
    Properties
    {
        _Sun ("Sun", Range(0, 2)) = 0.75
        _Sky ("Sky", Range(0, 3)) = 1.3
    }
    SubShader
    {
        // After the walls, so only what shows through a window is drawn.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+400" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Sun, _Sky;
            CBUFFER_END
            // Set by DayNightCycle: where the light goes, and its colour.
            float4 _ForgeSunDirection;
            half4 _ForgeSunColor;

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 color : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                half3 normal = TransformObjectToWorldNormal(input.normal);
                half sun = saturate(dot(normal, -_ForgeSunDirection.xyz) * 0.85 + 0.15);
                half3 sky = lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, saturate(normal.y));
                output.color = input.color.rgb * (_ForgeSunColor.rgb * (sun * _Sun) + sky * _Sky);
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(input.color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
