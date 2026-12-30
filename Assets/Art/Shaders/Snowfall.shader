// Snow that falls outside the windows. Snowfall makes one mesh with all flakes, and this moves them: the processor does nothing.
Shader "Forge/Snowfall"
{
    Properties
    {
        _Speed ("Speed (m/s)", Float) = 5
        _Height ("Height (m)", Float) = 84
        _Sway ("Sway (m)", Float) = 2.2
        _Size ("Size (m)", Float) = 0.95
        _Brightness ("Brightness", Range(0, 3)) = 1.9
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+401" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Speed, _Height, _Sway, _Size;
                half _Brightness;
            CBUFFER_END
            half4 _ForgeSunColor;

            struct Attributes
            {
                // The lowest point of the flake's way down.
                float3 position : POSITION;
                // Which corner of the flake this is.
                float2 corner : TEXCOORD0;
                // Where it starts, how fast it falls and how big it is.
                float3 random : TEXCOORD1;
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
                float3 random = input.random;
                float3 p = input.position;
                float fallen = frac(random.x + _Time.y * _Speed * (0.7 + 0.6 * random.y) / _Height);
                p.y += (1 - fallen) * _Height;
                float phase = random.x * 40 + _Time.y * (0.5 + random.y * 0.6);
                p.xz += float2(sin(phase), cos(phase * 0.8)) * _Sway;
                float3 view = TransformWorldToView(TransformObjectToWorld(p));
                float angle = phase * 1.7;
                float2 corner = float2(input.corner.x * cos(angle) - input.corner.y * sin(angle), input.corner.x * sin(angle) + input.corner.y * cos(angle));
                view.xy += corner * (_Size * (0.6 + 0.8 * random.z));
                output.position = TransformWViewToHClip(view);
                output.color = (_ForgeSunColor.rgb * 0.35 + unity_AmbientSky.rgb + 0.04) * _Brightness;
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
