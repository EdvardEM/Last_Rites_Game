// Unholy Pentagram floor sigil (AuraProjectile). Flat quad, UV 0..1 = circle of radius 1.
// Purple fog (user 2026-12-03): the double ring, rune band and five-point star are drawn as wisps
// of drifting violet fog (domain-warped 2D noise breaks the strokes up, varies their width and
// keeps them crawling), over a faint dark shadow fog that dims the floor inside the circle.
// Transparent, premultiplied, low HDR on purpose: the old crimson additive sigil flashed on every
// tick and hid the map. _Pulse (1 at each damage tick -> 0) only swells the strokes a little and
// pushes the fog outward; the visible burst is the FogBurst particles. _Alpha fades in / out.
// Violet hue (~0.72) sits inside the post grade's kept blue..violet band.
Shader "Survivors/Pentagram"
{
    Properties
    {
        _FogColor ("Fog Colour", Color) = (0.3, 0.06, 0.52, 1)
        [HDR] _EdgeColor ("Fog Glow (stroke core)", Color) = (0.6, 0.2, 1.0, 1)
        _DarkColor ("Shadow Fog", Color) = (0.06, 0.0, 0.1, 1)
        _StrokeWidth ("Stroke Width", Range(0.01, 0.12)) = 0.05
        _StrokeAlpha ("Stroke Opacity", Range(0, 1)) = 0.7
        _ShadowAlpha ("Shadow Fog Opacity", Range(0, 1)) = 0.4
        _NoiseScale ("Fog Scale", Float) = 4.5
        _Drift ("Fog Drift Speed", Float) = 0.35
        _Breakup ("Stroke Breakup", Range(0, 1)) = 0.8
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
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor, _EdgeColor, _DarkColor;
                half _StrokeWidth, _StrokeAlpha, _ShadowAlpha, _NoiseScale, _Drift, _Breakup, _Pulse, _Alpha;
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

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            float Hash2(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float Noise2(float2 x)
            {
                float2 i = floor(x);
                float2 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x),
                            lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 x)
            {
                float v = 0.0, a = 0.5;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    v += Noise2(x) * a;
                    x = x * 2.03 + float2(1.7, 9.2);
                    a *= 0.5;
                }
                return v;
            }

            float SegmentDistance(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                return length(pa - ba * h);
            }

            // Soft fog stroke around a distance: gaussian core, width varied by the fog.
            float Stroke(float d, float width)
            {
                float x = d / max(width, 1e-4);
                return exp(-x * x);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);
                if (r > 1.0)
                    return 0;
                float ang = atan2(p.y, p.x);
                float t = _Time.y * _Drift;

                // Drifting fog field. The tick pulse pushes it outward from the centre.
                float2 q = p * _NoiseScale - p / max(r, 1e-3) * _Pulse * 0.6;
                float2 warp = float2(Fbm(q * 0.6 + float2(t * 0.7, -t * 0.4)),
                                     Fbm(q * 0.6 + float2(5.2 - t * 0.5, 1.3 + t * 0.6))) - 0.5;
                float fog = Fbm(q + warp * 2.2 + float2(-t * 0.3, t * 0.25));
                float fog2 = Fbm(q * 1.7 - warp * 1.4 + float2(t * 0.45, 3.0));

                float w = _StrokeWidth * (0.65 + 0.8 * fog) * (1.0 + _Pulse * 0.3);

                // Rings.
                float strokes = Stroke(abs(r - 0.93), w) + Stroke(abs(r - 0.8), w * 0.75) * 0.8;

                // Faint rune band between the rings: 32 cells, about half carry a flickering mark.
                float cells = 32.0;
                float u = (ang / 6.2831853 + 0.5) * cells;
                float cell = floor(u);
                float local = frac(u) - 0.5;
                float on = step(0.5, Hash(cell));
                float flicker = 0.5 + 0.5 * sin(_Time.y * 2.0 + cell * 1.9);
                float rune = Stroke(abs(local) * 0.18, w * 0.5) * Stroke(abs(r - 0.865), 0.035) * on * flicker;
                strokes += rune * 0.6;

                // Five-point star, points on r 0.8.
                float star = 1e5;
                [unroll] for (int k = 0; k < 5; k++)
                {
                    float a0 = 1.5707963 + k * 1.2566371;
                    float a1 = 1.5707963 + (k + 2) * 1.2566371;
                    star = min(star, SegmentDistance(p, float2(cos(a0), sin(a0)) * 0.8, float2(cos(a1), sin(a1)) * 0.8));
                }
                strokes += Stroke(star, w);

                // Break the strokes into wisps; the second layer thins them further in places.
                float keep = lerp(1.0, smoothstep(0.3, 0.68, fog * 0.75 + fog2 * 0.45), _Breakup);
                float stroke = saturate(strokes) * keep;
                float core = pow(stroke, 3.0);

                // Shadow fog inside the circle: dims the floor, thicker toward the rim, never opaque.
                float shadow = smoothstep(0.35, 0.75, fog) * (0.45 + 0.55 * smoothstep(0.2, 0.95, r));
                shadow *= 1.0 - smoothstep(0.93, 1.0, r);

                float la = stroke * _StrokeAlpha;
                float sa = shadow * _ShadowAlpha;
                half3 strokeCol = lerp(_FogColor.rgb, _EdgeColor.rgb, core) * (1.0 + _Pulse * 0.25);
                half3 col = strokeCol * la + _DarkColor.rgb * sa * (1.0 - la);
                half a = la + sa * (1.0 - la);
                return half4(col, a) * _Alpha;
            }
            ENDHLSL
        }
    }
}
