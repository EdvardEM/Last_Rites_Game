// Enemy dash warning on the floor (LineTelegraph, Hellknight charge). Same look as
// Survivors/BlastTelegraph. Flat quad; LineTelegraph maps uv -> metres with _HalfWidth / _Length /
// _EndRadius: local x across the lane, z along it, z = 0 at the dash start.
// Shape = lane (capsule from z 0 to _Length, radius _HalfWidth: player centre inside = dash hit)
// united with the end disc (radius _EndRadius at z = _Length: the fire stomp).
// _Progress 0 -> 1 over the wind-up: red fill runs along the lane and reaches the end as the dash
// starts. _Dash 0 -> 1 over the dash: lane behind the knight fades out, end disc fills from its
// centre and is full when the stomp lands. Premultiplied transparent.
Shader "Survivors/LineTelegraph"
{
    Properties
    {
        _Color ("Fill Colour", Color) = (0.85, 0.05, 0.02, 1)
        [HDR] _EdgeColor ("Edge Colour", Color) = (2.0, 0.05, 0.03, 1)
        _ZoneAlpha ("Danger Zone Opacity", Range(0, 1)) = 0.14
        _FillAlpha ("Growing Fill Opacity", Range(0, 1)) = 0.38
        _RimWidth ("Border Width (m)", Range(0.01, 0.3)) = 0.1
        _FrontWidth ("Fill Edge Width (m)", Range(0.01, 0.3)) = 0.07
        _PulseRate ("Border Pulses / s (x1..x3 over the wind-up)", Float) = 5
        _HalfWidth ("Lane Half Width (m)", Float) = 1.3
        _Length ("Lane Length (m)", Float) = 6
        _EndRadius ("End Disc Radius (m)", Float) = 2
        _Progress ("Wind-up Progress", Range(0, 1)) = 0
        _Dash ("Dash Progress", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LineTelegraph"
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
                half _ZoneAlpha, _FillAlpha, _RimWidth, _FrontWidth, _PulseRate;
                float _HalfWidth, _Length, _EndRadius, _Progress, _Dash, _Alpha;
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

            // Signed distance to a capsule along z from z0 to z1 (z1 >= z0), radius r.
            float Capsule(float2 p, float z0, float z1, float r)
            {
                float z = clamp(p.y, z0, z1);
                return length(float2(p.x, p.y - z)) - r;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Quad covers x in [-W, W], z in [-_HalfWidth, _Length + R] (LineTelegraph.Layout).
                float W = max(_HalfWidth, _EndRadius);
                float total = _HalfWidth + _Length + _EndRadius;
                float2 p = float2((i.uv.x - 0.5) * 2.0 * W, i.uv.y * total - _HalfWidth);

                float dash = saturate(_Dash);
                float passed = dash * _Length;
                // Lane = capsule from the knight's current spot to the end: the part behind it is safe again.
                float dLane = Capsule(p, passed, _Length, _HalfWidth);
                float dDisc = length(float2(p.x, p.y - _Length)) - _EndRadius;
                float dShape = min(dLane, dDisc);

                float aa = max(fwidth(dShape), 1e-4);
                half inside = 1.0 - smoothstep(-aa, aa, dShape);

                // Faint zone, a little stronger toward the border.
                half zone = _ZoneAlpha * lerp(1.0, 0.6, saturate(-dShape / max(_HalfWidth, 0.01))) * inside;

                // Wind-up fill: runs along the lane (rounded front), then the end disc fills during the dash.
                float prog = saturate(_Progress);
                float front = prog * _Length;
                float dFill = Capsule(p, min(passed, front), front, _HalfWidth);
                float dDiscFill = length(float2(p.x, p.y - _Length)) - dash * _EndRadius;
                float dGrown = min(dFill, dDiscFill);
                half grown = (1.0 - smoothstep(-aa, aa, dGrown)) * inside;
                half fill = _FillAlpha * grown;
                half frontLine = (1.0 - smoothstep(_FrontWidth * 0.5 - aa, _FrontWidth * 0.5 + aa, abs(dGrown)))
                               * inside * step(0.001, prog);

                // Border = exact damage edge, drawn just inside it, pulses faster near the end of the wind-up.
                float rate = _PulseRate * (1.0 + 2.0 * max(prog, dash));
                half pulse = 0.7 + 0.3 * sin(_Time.y * rate * 6.2831853);
                // Lane and stomp disc keep their own borders (they cross), so they read as two shapes.
                half rimLane = 1.0 - smoothstep(_RimWidth * 0.5 - aa, _RimWidth * 0.5 + aa, abs(dLane + _RimWidth * 0.5));
                half rimDisc = 1.0 - smoothstep(_RimWidth * 0.5 - aa, _RimWidth * 0.5 + aa, abs(dDisc + _RimWidth * 0.5));
                half rim = max(rimLane, rimDisc);

                half baseA = saturate(zone + fill);
                half3 col = _Color.rgb * baseA;
                half edgeA = saturate(frontLine * 0.9 + rim * pulse);
                col = col * (1.0 - edgeA) + _EdgeColor.rgb * edgeA;
                half a = saturate(baseA + edgeA - baseA * edgeA);
                return half4(col, a) * _Alpha;
            }
            ENDHLSL
        }
    }
}
