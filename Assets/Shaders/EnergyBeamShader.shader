
Shader "Custom/EnergyBeamShader"
{
    Properties
    {
        _BeamColor ("Beam Color", Color) = (0.02, 0.8, 1, 1)
        _BeamIntensity ("Beam Intensity", Range(0, 5)) = 2.0
        _BeamOpacity ("Beam Opacity", Range(0, 0.2)) = 0.045

        _CoreStrength ("Core Strength", Range(0, 3)) = 1.2
        _EdgeSoftness ("Edge Softness", Range(0.5, 8)) = 3.5

        _NoiseScale ("Noise Scale", Range(0.1, 10)) = 2.0
        _NoiseSpeed ("Noise Speed", Range(0, 3)) = 0.3
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.25

        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 1.0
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
            Name "EnergyBeam"

            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;

                float _BeamIntensity;
                float _BeamOpacity;
                float _CoreStrength;
                float _EdgeSoftness;

                float _NoiseScale;
                float _NoiseSpeed;
                float _NoiseStrength;

                float _PulseSpeed;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(input.positionOS.xyz);

                output.uv = input.uv;

                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);

                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));

                return lerp(
                    lerp(a, b, f.x),
                    lerp(c, d, f.x),
                    f.y
                );
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radial = saturate(input.uv.x);
                float alongBeam = input.uv.y;

                float radialFalloff = exp(
                    -radial * radial * _EdgeSoftness
                );

                float core = exp(-radial * radial * 35.0);

                float startFade = smoothstep(
                    0.0, 0.08, alongBeam
                );

                float endFade = 1.0 - smoothstep(
                    0.82, 1.0, alongBeam
                );

                float2 noiseUV = float2(
                    radial * _NoiseScale,
                    alongBeam * _NoiseScale * 2.0
                );

                noiseUV.y -= _Time.y * _NoiseSpeed;

                float noise = Noise2D(noiseUV);

                float noiseFactor = lerp(
                    1.0,
                    lerp(0.7, 1.3, noise),
                    _NoiseStrength
                );

                float pulse = 0.9 +
                    0.1 * sin(_Time.y * _PulseSpeed);

                float density =
                    radialFalloff +
                    core * _CoreStrength;

                float alpha =
                    density *
                    startFade *
                    endFade *
                    noiseFactor *
                    pulse *
                    _BeamOpacity;

                float3 color =
                    _BeamColor.rgb *
                    _BeamIntensity *
                    noiseFactor *
                    pulse;

                return half4(color, saturate(alpha));
            }

            ENDHLSL
        }
    }
}
