// Scythe slash as a crescent of flowing crimson blood (same look as the health bar liquid).
// Crescent UVs: x = tip to tip (0..1), y = inner / trailing edge (0) to outer / cutting edge (1).
// Domain-warped noise flows along the arc, tube shading across the width, a hot cutting edge
// (HDR, catches Bloom), a glossy highlight streak and a ragged, dripping trailing edge.
Shader "Survivors/BloodSlash"
{
    Properties
    {
        _NoiseTex ("Noise (tileable, R)", 2D) = "gray" {}
        _BloodDark ("Blood Dark", Color) = (0.14, 0.0, 0.01, 1)
        _BloodMid ("Blood Mid", Color) = (0.62, 0.02, 0.04, 1)
        _BloodLight ("Blood Light", Color) = (0.95, 0.1, 0.07, 1)
        [HDR] _EdgeGlow ("Cutting Edge Glow", Color) = (1.6, 0.12, 0.08, 1)
        _FlowSpeed ("Flow Speed", Float) = 1.5
        _Ragged ("Trailing Edge Raggedness", Range(0, 1)) = 0.45
        _Alpha ("Alpha", Range(0, 1)) = 0.95
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BloodSlash"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _BloodDark, _BloodMid, _BloodLight, _EdgeGlow;
                float _FlowSpeed;
                half _Ragged, _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 seed : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                // Per-slash variation from the object's world origin (no property block needed).
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                o.seed = originWS.xz * 0.37;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 uv = i.uv;
                float across = uv.y;                          // 0 trailing .. 1 cutting edge
                float2 p = float2(uv.x * 3.2, across * 0.9) + i.seed;

                // Blood flowing along the arc.
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p * 0.5 + float2(-t * 0.35, t * 0.05)).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p * 1.3 + float2(-t * 0.6, 0.0) + (n1 - 0.5) * 0.9).r;
                half swirl = saturate(n2 * 0.7 + n1 * 0.4 - 0.05);

                half tube = sin(PI * saturate(across));       // round cross-section
                half tips = pow(saturate(sin(PI * uv.x)), 0.7);

                half3 blood = lerp(_BloodDark.rgb, _BloodMid.rgb, smoothstep(0.05, 0.85, swirl));
                half veins = pow(saturate((swirl - 0.58) * 2.4), 2.0);
                blood = lerp(blood, _BloodLight.rgb, veins * 0.45);
                blood *= lerp(0.5, 1.25, tube);

                // Glossy streak + hot cutting edge.
                half streak = smoothstep(0.06, 0.0, abs(across - 0.68));
                half edge = smoothstep(0.84, 0.98, across) * tips;
                half3 col = blood + streak * 0.3 * half3(1.0, 0.85, 0.85) + _EdgeGlow.rgb * edge;

                // Ragged, dripping trailing edge + soft tips.
                half rag = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(uv.x * 5.0 - t * 0.2, 0.3) + i.seed).r;
                half cut = rag * _Ragged * 0.5;               // tears only the trailing half
                half alpha = smoothstep(cut, cut + 0.18, across) * tips * _Alpha;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
