// Candle Wisp ghost-face fire (particles). Texture = 2x2 flipbook of ghost faces made of flame
// (CandleWispGenerator): RGB painted colour, A = shape. Alpha blended so the dark eye / mouth hollows
// really read dark; only the bright flame parts get an HDR boost (by texture luminance) so Bloom
// makes the fire glow while the faces stay dark. Colour x particle colour.
Shader "Survivors/SoulFlameParticle"
{
    Properties
    {
        _MainTex ("Flipbook (RGB colour, A shape)", 2D) = "white" {}
        _Glow ("Flame Glow", Range(0, 4)) = 1.4
        _GlowFrom ("Glow From Luminance", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Name "SoulFlame"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Glow, _GlowFrom;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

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
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half lum = dot(tex.rgb, half3(0.3, 0.55, 0.15));
                half boost = 1.0 + _Glow * smoothstep(_GlowFrom, 1.0, lum);
                return half4(tex.rgb * i.color.rgb * boost, tex.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
