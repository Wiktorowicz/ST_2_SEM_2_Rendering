
Shader "Custom/VolumetricFogShader"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.12, 0.48, 0.58, 1)
        _FogDensity ("Fog Density", Range(0, 0.2)) = 0.025
        _FogHeight ("Fog Height", Float) = 1.0
        _HeightFalloff ("Height Falloff", Range(0, 2)) = 0.3

        _NoiseScale ("Noise Scale", Range(0.1, 5)) = 0.8
        _DetailScale ("Detail Scale", Range(0.5, 10)) = 2.5
        _NoiseSpeed ("Noise Speed", Range(0, 2)) = 0.15
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.85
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
                float _DetailScale;
                float _NoiseSpeed;
                float _NoiseStrength;
            CBUFFER_END

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));

                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));

                float x00 = lerp(n000, n100, f.x);
                float x10 = lerp(n010, n110, f.x);
                float x01 = lerp(n001, n101, f.x);
                float x11 = lerp(n011, n111, f.x);

                float y0 = lerp(x00, x10, f.y);
                float y1 = lerp(x01, x11, f.y);

                return lerp(y0, y1, f.z);
            }

            float FBM(float3 p)
            {
                float value = 0.0;
                float amplitude = 0.5;

                for (int i = 0; i < 4; i++)
                {
                    value += Noise3D(p) * amplitude;

                    p *= 2.0;
                    amplitude *= 0.5;
                }

                return value;
            }

            float CloudNoise(float3 p)
            {
                float3 warp;

                warp.x = FBM(p + float3(12.3, 4.5, 8.1));
                warp.y = FBM(p + float3(3.7, 15.2, 2.8));
                warp.z = FBM(p + float3(8.4, 2.1, 17.6));

                float3 warpedPosition = p + (warp - 0.5) * 3.0;

                float largeClouds = FBM(warpedPosition);

                float details = FBM(
                    warpedPosition * _DetailScale
                );

                return lerp(
                    largeClouds,
                    details,
                    0.35
                );
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;

                half4 sceneColor = SAMPLE_TEXTURE2D_X(
                    _BlitTexture,
                    sampler_LinearClamp,
                    uv
                );

                float rawDepth = SampleSceneDepth(uv);

                #if UNITY_REVERSED_Z
                    if (rawDepth <= 0.00001)
                        return sceneColor;
                #else
                    if (rawDepth >= 0.99999)
                        return sceneColor;
                #endif

                float3 worldPosition = ComputeWorldSpacePosition(
                    uv,
                    rawDepth,
                    UNITY_MATRIX_I_VP
                );

                float distanceToCamera = distance(
                    worldPosition,
                    _WorldSpaceCameraPos
                );

                float heightDifference = max(
                    worldPosition.y - _FogHeight,
                    0.0
                );

                float heightFactor = exp(
                    -heightDifference * _HeightFalloff
                );

                float3 noisePosition =
                    worldPosition * _NoiseScale;

                noisePosition.x += _Time.y * _NoiseSpeed;
                noisePosition.z += _Time.y * _NoiseSpeed * 0.7;

                float cloudValue = CloudNoise(noisePosition);

                float cloudPattern = smoothstep(
                    0.25,
                    0.72,
                    cloudValue
                );

                float noiseFactor = lerp(
                    1.0,
                    lerp(0.25, 1.9, cloudPattern),
                    _NoiseStrength
                );

                float fogAmount = 1.0 - exp(
                    -distanceToCamera *
                    _FogDensity *
                    heightFactor *
                    noiseFactor
                );

                fogAmount = saturate(fogAmount);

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
