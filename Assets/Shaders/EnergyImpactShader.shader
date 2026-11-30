
Shader "Custom/EnergyImpactShader"
{
    Properties
    {
        _ImpactColor ("Impact Color", Color) = (0.2, 0.85, 1, 1)
        _EmissionStrength ("Emission Strength", Range(0, 10)) = 3
        _SpotSize ("Spot Size", Range(0.05, 0.5)) = 0.18
        _Softness ("Softness", Range(0.01, 0.3)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ImpactColor;
                float _EmissionStrength;
                float _SpotSize;
                float _Softness;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(ImpactProperties)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ImpactData)
            UNITY_INSTANCING_BUFFER_END(ImpactProperties)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionHCS =
                    TransformObjectToHClip(input.positionOS);

                output.uv = input.uv;

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float4 data =
                    UNITY_ACCESS_INSTANCED_PROP(
                        ImpactProperties, _ImpactData
                    );

                float age = saturate(data.x);

                float2 p = input.uv - 0.5;

                // Delikatnie nieregularny kształt plamki.
                float distortion =
                    sin(p.x * 35.0 + p.y * 18.0) * 0.008 +
                    sin(p.y * 42.0 - p.x * 13.0) * 0.006;

                float distanceFromCenter =
                    length(p) + distortion;

                // Jasny środek i miękkie krawędzie.
                float spot = 1.0 - smoothstep(
                    _SpotSize,
                    _SpotSize + _Softness,
                    distanceFromCenter
                );

                // Krótki, mocny błysk na początku.
                float flash =
                    exp(-age * 9.0);

                // Poświata utrzymuje się nieco dłużej.
                float glow =
                    exp(-age * 2.5);

                float intensity =
                    spot * (flash * 0.8 + glow * 0.35);

                float3 color =
                    _ImpactColor.rgb *
                    intensity *
                    _EmissionStrength;

                return half4(
                    color,
                    intensity * _ImpactColor.a
                );
            }

            ENDHLSL
        }
    }
}
