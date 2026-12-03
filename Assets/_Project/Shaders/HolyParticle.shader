// Golden holy light for trails and particles (Reliquary Crossbow bolt trail + drifting motes).
// Additive, colour = vertex colour (trail gradient / particle colour) x HDR tint.
// _Shape 0 = strip: soft across the width (uv.y), for TrailRenderer (Stretch texture mode, uv.x 0 at
// the head). _Shape 1 = sprite: soft dot with a small cross sparkle, for particles.
Shader "Survivors/HolyParticle"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (0.95, 0.75, 0.3, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1
        [Enum(Strip, 0, Sprite, 1)] _Shape ("Shape", Float) = 0
        _CoreWidth ("Strip Core Width", Range(0.05, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Name "HolyParticle"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _Shape, _CoreWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a;
                if (_Shape < 0.5)
                {
                    // Strip: bright thin core, soft falloff to the edges, fades toward the tail (uv.x 1).
                    float across = abs(i.uv.y * 2.0 - 1.0);
                    float core = 1.0 - smoothstep(0.0, _CoreWidth, across);
                    float soft = 1.0 - smoothstep(0.0, 1.0, across);
                    a = (core * 0.7 + soft * soft * 0.5) * (1.0 - i.uv.x);
                }
                else
                {
                    float2 p = i.uv * 2.0 - 1.0;
                    float r2 = dot(p, p);
                    float crs = exp(-abs(p.x) * 18.0) * saturate(1.0 - abs(p.y))
                                + exp(-abs(p.y) * 18.0) * saturate(1.0 - abs(p.x));
                    a = exp(-r2 * 9.0) + crs * 0.45 * saturate(1.0 - sqrt(r2));
                }
                half3 col = _Color.rgb * i.color.rgb * (a * i.color.a * _Intensity);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
