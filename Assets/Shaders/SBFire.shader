Shader "SlimeBreaker/Fire"
{
    // Ring of living fire: noise scrolls through a polar mesh and is cut into flame tongues.
    // _Wall 1 = standing curtain (V = height), 0 = flat band on the ground (V = inner to outer edge).
    Properties
    {
        _NoiseMap ("Noise", 2D) = "gray" {}
        _Tiles ("Noise tiles around the ring", Float) = 5
        _Wall ("Wall", Range(0, 1)) = 1
        _Fade ("Burnt away", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseMap_ST;
                float _Tiles;
                float _Wall;
                float _Fade;
            CBUFFER_END

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                // Whole tile counts keep the seam of the ring invisible.
                half a = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * _Tiles + t * 0.10, uv.y * 0.45 - t * 0.9)).r;
                half b = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * _Tiles * 2 - t * 0.17, uv.y * 0.8 - t * 1.6)).r;
                half noise = saturate(((a + b) * 0.5 - 0.5) * 2.2 + 0.5);
                half wall = noise * 0.95 + 0.55 - uv.y * 1.45;
                half band = noise * 0.8 + smoothstep(0.0, 0.7, uv.y) * smoothstep(1.0, 0.82, uv.y) * 0.9 - 0.75;
                half heat = saturate((lerp(band, wall, _Wall) - _Fade * 1.3) * 2.6);
                half3 colour = lerp(half3(0.95, 0.10, 0.01), half3(1.0, 0.42, 0.05), smoothstep(0.05, 0.5, heat));
                colour = lerp(colour, half3(1.0, 0.74, 0.26), smoothstep(0.7, 1.15, heat));
                half alpha = smoothstep(0.0, 0.18, heat);
                return half4(colour * alpha * 1.05, alpha * 0.85);
            }
            ENDHLSL
        }
    }
}
