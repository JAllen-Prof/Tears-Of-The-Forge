Shader "Forge/Gradient Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.1, 0.1, 0.3, 1)
        _Horizon ("Horizon", Color) = (0.3, 0.6, 0.6, 1)
        _Bottom ("Bottom", Color) = (0.1, 0.05, 0.2, 1)
        _Falloff ("Falloff", Range(0.2, 3)) = 0.7
        // Set by DayNightCycle. Without it there are no sun, moon or stars.
        _SunColor ("Sun", Color) = (0, 0, 0, 1)
        _MoonColor ("Moon", Color) = (0, 0, 0, 1)
        _SunDirection ("Sun Direction", Vector) = (0, 1, 0, 0)
        _Stars ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Top, _Horizon, _Bottom, _SunColor, _MoonColor;
            float4 _SunDirection;
            half _Falloff, _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            // A faceted star in some of the cells of a grid around the viewer.
            half stars (float3 dir)
            {
                const float cells = 26;
                float3 cell = floor(dir * cells);
                float3 random = frac(sin(float3(dot(cell, float3(127.1, 311.7, 74.7)), dot(cell, float3(269.5, 183.3, 246.1)),
                    dot(cell, float3(113.5, 271.9, 124.6)))) * 43758.5453);
                float3 away = abs(dir - normalize(cell + 0.3 + random * 0.4)) * cells;
                half size = 0.06 + 0.09 * random.y;
                return step(0.72, random.x) * smoothstep(size, size * 0.4, away.x + away.y + away.z);
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                half4 end = dir.y > 0 ? _Top : _Bottom;
                half4 color = lerp(_Horizon, end, pow(saturate(abs(dir.y)), _Falloff));
                float sun = dot(dir, _SunDirection.xyz);
                color.rgb += _SunColor.rgb * (smoothstep(0.9975, 0.998, sun) + 0.35 * pow(saturate(sun), 60));
                color.rgb += _MoonColor.rgb * (smoothstep(0.9985, 0.9988, -sun) + 0.12 * pow(saturate(-sun), 90));
                if (_Stars > 0) color.rgb += _Stars * stars(dir);
                return color;
            }
            ENDHLSL
        }
    }
}
