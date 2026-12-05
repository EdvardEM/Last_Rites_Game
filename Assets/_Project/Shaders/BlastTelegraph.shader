// Enemy blast warning on the floor (BlastTelegraph). Flat quad, UV 0..1 = circle of radius 1 =
// the blast radius. Faint red danger zone with a bright border (the exact damage edge) plus a red
// fill that grows from the centre to the border as _Progress goes 0 -> 1: the blast lands when the
// fill meets the border. Leading edge of the fill is a bright line; the border pulses faster as the
// fuse runs out. Premultiplied transparent; red survives the post grade, HDR edges get a little bloom.
Shader "Survivors/BlastTelegraph"
{
    Properties
    {
        _Color ("Fill Colour", Color) = (0.85, 0.05, 0.02, 1)
        [HDR] _EdgeColor ("Edge Colour", Color) = (2.2, 0.18, 0.06, 1)
        _ZoneAlpha ("Danger Zone Opacity", Range(0, 1)) = 0.14
        _FillAlpha ("Growing Fill Opacity", Range(0, 1)) = 0.38
        _RimWidth ("Border Width (radius fraction)", Range(0.005, 0.1)) = 0.035
        _FrontWidth ("Fill Edge Width (radius fraction)", Range(0.005, 0.1)) = 0.025
        _PulseRate ("Border Pulses / s (x1..x3 over the fuse)", Float) = 5
        _Progress ("Progress", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BlastTelegraph"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _EdgeColor;
                half _ZoneAlpha, _FillAlpha, _RimWidth, _FrontWidth, _PulseRate, _Progress, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // 1 inside a band of half-width w around radius c, antialiased by aa.
            half Band(float r, float c, float w, float aa)
            {
                return 1.0 - smoothstep(w - aa, w + aa, abs(r - c));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv * 2.0 - 1.0);
                float aa = max(fwidth(r), 1e-4);
                half inside = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);
                float p = saturate(_Progress);

                // Danger zone: faint, a bit stronger toward the border.
                half zone = _ZoneAlpha * lerp(0.55, 1.0, r) * inside;

                // Growing fill up to radius p, brighter toward its front.
                half grown = (1.0 - smoothstep(p - aa, p + aa, r)) * inside;
                half fill = _FillAlpha * lerp(0.45, 1.0, saturate(r / max(p, 1e-3))) * grown;
                half front = Band(r, p, _FrontWidth * 0.5, aa) * step(0.001, p) * inside;

                // Border = exact damage edge, sits just inside r = 1, pulses faster near the end.
                float rate = _PulseRate * (1.0 + 2.0 * p);
                half pulse = 0.7 + 0.3 * sin(_Time.y * rate * 6.2831853);
                half rim = Band(r, 1.0 - _RimWidth * 0.5, _RimWidth * 0.5, aa);

                half baseA = saturate(zone + fill);
                half3 col = _Color.rgb * baseA;
                half edgeA = saturate(front * 0.9 + rim * pulse);
                col = col * (1.0 - edgeA) + _EdgeColor.rgb * edgeA;
                half a = saturate(baseA + edgeA - baseA * edgeA);
                return half4(col, a) * _Alpha;
            }
            ENDHLSL
        }
    }
}
