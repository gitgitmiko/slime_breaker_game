Shader "SlimeBreaker/Aura"
{
    // Curtain of light beams on an open cylinder (U round it, V from the ground up): beams wander slowly and fade upward.
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 0.55, 0.12, 1)
        _NoiseMap ("Noise", 2D) = "gray" {}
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
                half4 _BaseColor;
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
                // Whole tile counts keep the seam invisible; V is ignored, so every beam is a straight shaft.
                half a = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(i.uv.x * 3 + t * 0.05, t * 0.06)).r;
                half b = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(i.uv.x * 7 - t * 0.08, 0.5 - t * 0.05)).r;
                half beams = saturate(((a + b) * 0.5 - 0.5) * 3.5 + 0.45);
                half up = 1 - i.uv.y;
                half foot = saturate((up - 0.86) * 7);
                half light = saturate(up * up * (0.12 + beams) + foot * 0.55) * smoothstep(0, 0.02, i.uv.y);
                return half4(_BaseColor.rgb * light * 1.25, light * 0.5) * _BaseColor.a;
            }
            ENDHLSL
        }
    }
}
