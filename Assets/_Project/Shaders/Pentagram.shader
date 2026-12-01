// Unholy Pentagram floor sigil (AuraProjectile). Flat quad, UV 0..1 = circle of radius 1.
// Procedural: double outer ring with a band of flickering rune ticks, five-point star inside, soft
// smouldering fill, plus a shockwave ring + flash driven by _Pulse (1 at each damage tick -> 0).
// Additive HDR crimson so Bloom catches it; the colour grade keeps reds. _Alpha fades in / out.
Shader "Survivors/Pentagram"
{
    Properties
    {
        [HDR] _LineColor ("Line Colour", Color) = (2.6, 0.12, 0.08, 1)
        [HDR] _FillColor ("Fill Colour", Color) = (0.5, 0.02, 0.02, 1)
        _LineWidth ("Line Width", Range(0.002, 0.05)) = 0.014
        _Glow ("Line Glow", Range(0, 1)) = 0.35
        _Pulse ("Tick Pulse", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Pentagram"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LineColor, _FillColor;
                half _LineWidth, _Glow, _Pulse, _Alpha;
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

            float SegmentDistance(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                return length(pa - ba * h);
            }

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            // Sharp core + soft glow around a distance.
            float Line(float d, float width)
            {
                float aa = fwidth(d) * 1.2;
                float core = 1.0 - smoothstep(width - aa, width + aa, d);
                float glow = exp(-d / (width * 6.0)) * _Glow;
                return core + glow;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);
                if (r > 1.08)
                    return 0;
                float ang = atan2(p.y, p.x);
                float t = _Time.y;
                float w = _LineWidth * (1.0 + _Pulse * 0.6);

                // Rings.
                float lines = Line(abs(r - 0.95), w) + Line(abs(r - 0.83), w * 0.8);

                // Rune band between the rings: 40 cells, about half carry a tick glyph that flickers.
                float cells = 40.0;
                float cell = floor((ang / 6.2831853 + 0.5) * cells);
                float local = frac((ang / 6.2831853 + 0.5) * cells) - 0.5;
                float on = step(0.45, Hash(cell));
                float flicker = 0.6 + 0.4 * sin(t * 3.0 + cell * 1.7);
                float band = (1.0 - smoothstep(0.02, 0.05, abs(r - 0.89))) ;
                float glyph = (1.0 - smoothstep(0.12, 0.2, abs(local))) * band * on * flicker;
                float dash = (1.0 - smoothstep(0.004, 0.01, abs(r - 0.89 - (Hash(cell + 7.0) - 0.5) * 0.04))) * on
                             * (1.0 - smoothstep(0.25, 0.35, abs(local)));
                lines += glyph * 0.9 + dash * 0.8;

                // Five-point star: points on r 0.83, each joined to the point two steps on.
                float star = 1e5;
                [unroll] for (int k = 0; k < 5; k++)
                {
                    float a0 = 1.5707963 + k * 1.2566371;
                    float a1 = 1.5707963 + (k + 2) * 1.2566371;
                    float2 v0 = float2(cos(a0), sin(a0)) * 0.83;
                    float2 v1 = float2(cos(a1), sin(a1)) * 0.83;
                    star = min(star, SegmentDistance(p, v0, v1));
                }
                lines += Line(star, w);

                // Smouldering fill, darker at the centre, brighter near the rim.
                float fill = smoothstep(0.0, 0.95, r) * (1.0 - smoothstep(0.93, 0.97, r));
                fill *= 0.55 + 0.45 * sin(ang * 3.0 + t * 1.3 + r * 9.0) * 0.5 + 0.25;

                // Tick shockwave: ring sweeping out from the centre + overall flash.
                float waveR = 1.0 - _Pulse;
                float wave = exp(-abs(r - waveR) * 28.0) * _Pulse * step(r, 0.97);

                half3 col = _LineColor.rgb * saturate(lines) * (1.0 + _Pulse * 1.2)
                          + _FillColor.rgb * fill * (0.6 + _Pulse * 1.5)
                          + _LineColor.rgb * wave * 0.8;
                half a = saturate(saturate(lines) + fill * 0.5 + wave) * _Alpha;
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
