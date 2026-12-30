// Molten metal: one solid glow, with broad and soft waves of heat that drift along. Without waves it is the light of a lantern.
Shader "Forge/Molten"
{
    Properties
    {
        [HDR] _Color ("Glow", Color) = (2, 0.29, 0.027, 1)
        [HDR] _Hot ("Hottest", Color) = (2.6, 1.1, 0.25, 1)
        _Waves ("Waves of Heat", Range(0, 1)) = 0.07
        _Length ("Wave Length (m)", Float) = 14
        _Speed ("Speed (m/s)", Float) = 0.7
        _Flicker ("Flicker", Range(0, 1)) = 0.1
        [Toggle] _Falls ("Falls Down", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ForgeFire.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color, _Hot;
            half _Waves, _Flicker, _Falls;
            float _Length, _Speed;
        CBUFFER_END

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
        };

        struct Varyings
        {
            float4 position : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normal : TEXCOORD1;
            half fog : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.world = TransformObjectToWorld(input.position);
            output.normal = TransformObjectToWorldNormal(input.normal);
            // A stream swells and thins while it falls.
            float swell = sin(output.world.y * 0.55 + _Time.y * 5) * 0.18 + sin(output.world.y * 1.3 + _Time.y * 9) * 0.08;
            output.world += output.normal * swell * _Falls * step(abs(output.normal.y), 0.5);
            output.position = TransformWorldToHClip(output.world);
            output.fog = ComputeFogFactor(output.position.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.world;
                float time = _Time.y;
                // How far along the stream this is, in metres.
                float along;
                if (_Falls > 0.5) along = p.y;
                // Around the hall in one direction.
                else if (abs(p.x) > abs(p.z)) along = -p.z * sign(p.x);
                else along = p.x * sign(p.z);
                float wave = (along + time * _Speed) * 6.2831 / _Length;
                // Two waves of different lengths, so it never looks like a pattern.
                half warm = 0.5 + 0.25 * sin(wave) + 0.25 * sin(wave * 0.37 + p.x * 0.11 + p.z * 0.07 + time * 0.4);
                half pulse = 1 - _Flicker * (0.5 + 0.5 * sin(time * 2.1 + p.x * 0.09 + p.z * 0.13) * sin(time * 3.7 + p.z * 0.05));
                half3 color = lerp(_Color.rgb, _Hot.rgb, warm * _Waves) * pulse;
                color = lerp(half3(0.022, 0.02, 0.026), color, ForgeHeat(p));
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings input) : SV_Target { return input.position.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target { return half4(normalize(input.normal), 0); }
            ENDHLSL
        }
    }
}
