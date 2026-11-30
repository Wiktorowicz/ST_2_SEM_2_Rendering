
Shader "Custom/ParticleShader"
{
    Properties
    {
        _EmissionStrength ("Emission Strength", Range(0, 5)) = 2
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
            Name "ParticlePass"

            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _EmissionStrength;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(ParticleProperties)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ParticleData)
            UNITY_INSTANCING_BUFFER_END(ParticleProperties)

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

                float4 particleData =
                    UNITY_ACCESS_INSTANCED_PROP(
                        ParticleProperties, _ParticleData
                    );

                float3 particleColor = particleData.rgb;
                float normalizedAge = saturate(particleData.a);

                float2 centeredUV = input.uv * 2.0 - 1.0;

                float distanceFromCenter = length(centeredUV);

                float alpha =
                    1.0 - smoothstep(0.2, 1.0, distanceFromCenter);

                float fadeIn =
                    smoothstep(0.0, 0.1, normalizedAge);

                float fadeOut =
                    1.0 - smoothstep(0.65, 1.0, normalizedAge);

                float glow =
                    exp(-distanceFromCenter * 4.0);

                float finalAlpha =
                    alpha * fadeIn * fadeOut;

                float3 finalColor =
                    particleColor * glow * _EmissionStrength;

                return half4(finalColor, finalAlpha);
            }

            ENDHLSL
        }
    }
}
