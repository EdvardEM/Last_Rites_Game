// Foggy black + purple trail (Cursed Grimoire books). For a TrailRenderer in Stretch texture mode:
// uv.x 0 at the head .. 1 at the tail, uv.y across. Density = soft across the width x fade toward the
// tail x 3D noise sampled in WORLD space (the fog stays put and churns while the book moves on, so
// the wake breaks up into wisps). Colour runs from violet at the head to near-black in the tail and
// in the thick parts of the fog. Premultiplied alpha blend: black fog really darkens what is behind.
Shader "Survivors/FogTrail"
{
    Properties
    {
        _HeadColor ("Head Colour (violet)", Color) = (0.5, 0.14, 0.8, 1)
        _TailColor ("Tail Colour (black)", Color) = (0.02, 0.0, 0.035, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.95
        _NoiseScale ("Fog Scale (per metre)", Float) = 2.2
        _Churn ("Churn Speed", Float) = 0.9
        _Breakup ("Breakup", Range(0, 1)) = 0.7
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FogTrail"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HeadColor, _TailColor;
                half _Opacity, _NoiseScale, _Churn, _Breakup;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float Hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash3(i + float3(0, 0, 0)), Hash3(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float across = abs(i.uv.y * 2.0 - 1.0);
                float along = saturate(i.uv.x);
                float t = _Time.y * _Churn;

                float3 q = i.positionWS * _NoiseScale + float3(0, t, t * 0.6);
                float n = Noise3(q) * 0.55 + Noise3(q * 2.1 + 4.7) * 0.3 + Noise3(q * 4.3 - 2.1) * 0.15;

                // Fog edge eats into the strip more and more toward the tail.
                float edge = 1.0 - smoothstep(0.15 + 0.45 * (1.0 - along) * n, 1.0, across + (n - 0.5) * 0.35);
                float fade = 1.0 - smoothstep(0.35, 1.0, along); // stays dense through the black middle
                float wisps = lerp(1.0, smoothstep(0.3, 0.7, n + 0.25 * (1.0 - along)), _Breakup);
                float a = saturate(edge * fade * wisps * _Opacity * i.color.a);

                // Violet only at the head and in thin wisps; the body of the fog is black.
                half3 col = lerp(_HeadColor.rgb, _TailColor.rgb, saturate(along * 3.0 - 0.15 + (n - 0.5) * 1.6)) * i.color.rgb;
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
