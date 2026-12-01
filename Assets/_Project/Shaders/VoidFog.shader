// Drifting fog layer for the void around the platform. Unlit, transparent, two scrolling noise
// samples, soft fade where the layer meets solid geometry (needs the URP depth texture).
// Works with orthographic and perspective cameras. Sits below the platform top, so the opaque
// platform hides it: the play area stays clear.
Shader "Survivors/VoidFog"
{
    Properties
    {
        _NoiseTex ("Noise (tileable, R)", 2D) = "white" {}
        _Color ("Color", Color) = (0.3, 0.3, 0.32, 1)
        _Coverage ("Coverage (noise cut-off)", Range(0, 1)) = 0.35
        _Density ("Density (alpha ramp)", Range(0, 8)) = 2
        _MaxAlpha ("Max Alpha", Range(0, 1)) = 0.85
        _Scale ("Noise Scale (repeats per metre)", Float) = 0.025
        _ScrollA ("Scroll A (uv/s)", Vector) = (0.004, 0.002, 0, 0)
        _ScrollB ("Scroll B (uv/s)", Vector) = (-0.003, 0.005, 0, 0)
        _SoftDepth ("Soft Depth (m)", Float) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "VoidFog"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _Color;
                half _Coverage;
                half _Density;
                half _MaxAlpha;
                float _Scale;
                float4 _ScrollA;
                float4 _ScrollB;
                float _SoftDepth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            // Eye depth of the opaque scene behind this pixel (ortho + perspective).
            float SceneEyeDepth(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        raw = 1.0 - raw;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz * _Scale;
                float t = _Time.y;
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p + _ScrollA.xy * t).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p * 2.37 + _ScrollB.xy * t).r;
                half n = n1 * 0.65h + n2 * 0.35h;
                half a = saturate((n - _Coverage) * _Density);

                float2 suv = i.screenPos.xy / i.screenPos.w;
                float fragEye = -TransformWorldToView(i.positionWS).z;
                float soft = saturate((SceneEyeDepth(suv) - fragEye) / max(_SoftDepth, 0.001));

                return half4(_Color.rgb, a * soft * _MaxAlpha);
            }
            ENDHLSL
        }
    }
}
