// Jagged tongues of fire that stretch and sway. The vertex colours come from tag_flame in Tools/Blender/forge_style.py:
// how far up the flame, a random number, and the height of the flame / 40 m.
Shader "Forge/Flame"
{
    Properties
    {
        [HDR] _Hot ("Bottom", Color) = (2.8, 1.35, 0.3, 1)
        [HDR] _Color ("Middle", Color) = (2.2, 0.36, 0.03, 1)
        [HDR] _Tip ("Tip", Color) = (1.3, 0.09, 0.01, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ForgeFire.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Hot, _Color, _Tip;
        CBUFFER_END

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            float4 flame : COLOR;
        };

        struct Varyings
        {
            float4 position : SV_POSITION;
            half2 flame : TEXCOORD0;
            half3 normal : TEXCOORD1;
            half2 heatFog : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            float3 p = TransformObjectToWorld(input.position);
            float up = input.flame.r, seed = input.flame.g, tall = input.flame.b * 40, time = _Time.y;
            half heat = ForgeHeat(p);
            float stretch = 0.16 * sin(time * (2.3 + seed) + seed * 50) + 0.10 * sin(time * (6.1 + seed * 2) + seed * 90) + 0.35 * _ForgeBreath;
            p.y += up * tall * (stretch * heat - (1 - heat));
            float bend = up * up * tall * heat;
            p.x += bend * (0.11 * sin(time * 1.9 + seed * 40 - up * 3) + 0.05 * sin(time * 5.3 + seed * 70 - up * 5));
            p.z += bend * 0.06 * sin(time * 2.7 + seed * 23 - up * 3);
            output.position = TransformWorldToHClip(p);
            output.flame = half2(up, seed);
            output.normal = TransformObjectToWorldNormal(input.normal);
            output.heatFog = half2(heat, ComputeFogFactor(output.position.z));
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.heatFog.x - 0.02);
                // Every side has its own brightness, so the flames stay as faceted as the rest of the world.
                half side = 0.82 + 0.3 * dot(normalize(input.normal), half3(0.5, 0.4, -0.75));
                half up = saturate(input.flame.x + 0.12 * sin(_Time.y * 4 + input.flame.y * 60));
                half3 color = lerp(_Hot.rgb, _Color.rgb, smoothstep(0.02, 0.45, up));
                color = lerp(color, _Tip.rgb, smoothstep(0.5, 1, up)) * side * (1 + 0.3 * _ForgeBreath) * input.heatFog.x;
                return half4(MixFog(color, input.heatFog.y), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.heatFog.x - 0.02);
                return half4(normalize(input.normal), 0);
            }
            ENDHLSL
        }
    }
}
