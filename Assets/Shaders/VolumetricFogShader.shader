
Shader "Custom/VolumetricFogShader"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.12, 0.48, 0.58, 1)
        _FogDensity ("Fog Density", Range(0, 0.2)) = 0.035
        _FogHeight ("Fog Height", Float) = 1.5
        _HeightFalloff ("Height Falloff", Range(0, 2)) = 0.25
        _NoiseScale ("Noise Scale", Range(0.1, 5)) = 1
        _NoiseSpeed ("Noise Speed", Range(0, 2)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Name "VolumetricFog"

            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float _FogDensity;
                float _FogHeight;
                float _HeightFalloff;
                float _NoiseScale;
                float _NoiseSpeed;
            CBUFFER_END

            float Noise(float3 p)
            {
                float n = sin(p.x * 1.7 + p.z * 2.1);
                n += sin(p.z * 1.3 - p.y * 1.8);
                n += sin(p.x * 0.8 + p.y * 2.4);

                return n / 6.0 + 0.5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;

                // Pobranie obrazu sceny.
                half4 sceneColor = SAMPLE_TEXTURE2D_X(
                    _BlitTexture,
                    sampler_LinearClamp,
                    uv
                );

                // Pobranie głębi.
                float rawDepth = SampleSceneDepth(uv);

                // Pomijanie nieba.
                #if UNITY_REVERSED_Z
                    if (rawDepth <= 0.00001)
                        return sceneColor;
                #else
                    if (rawDepth >= 0.99999)
                        return sceneColor;
                #endif

                // Odtworzenie pozycji w przestrzeni świata.
                float3 worldPosition = ComputeWorldSpacePosition(
                    uv,
                    rawDepth,
                    UNITY_MATRIX_I_VP
                );

                // Odległość od kamery.
                float distanceToCamera = distance(
                    worldPosition,
                    _WorldSpaceCameraPos
                );

                // Gęstość mgły zależna od wysokości.
                float heightDifference = max(
                    worldPosition.y - _FogHeight,
                    0.0
                );

                float heightFactor = exp(
                    -heightDifference * _HeightFalloff
                );

                // Animowany szum proceduralny.
                float3 noisePosition = worldPosition * _NoiseScale;

                noisePosition.xz += _Time.y * _NoiseSpeed;

                float noiseValue = Noise(noisePosition);

                float noiseFactor = lerp(
                    0.8,
                    1.2,
                    noiseValue
                );

                // Obliczenie intensywności mgły.
                float fogAmount = 1.0 - exp(
                    -distanceToCamera *
                    _FogDensity *
                    heightFactor *
                    noiseFactor
                );

                fogAmount = saturate(fogAmount);

                // Połączenie sceny z mgłą.
                float3 finalColor = lerp(
                    sceneColor.rgb,
                    _FogColor.rgb,
                    fogAmount
                );

                return half4(finalColor, sceneColor.a);
            }

            ENDHLSL
        }
    }
}
