// Boss HP bar (user 2026-12-06): hellish magma outline + molten magma fluid as the fill, kept dim (not intrusive).
// One uGUI Image, no sprite, procedural on an art-pixel grid (_PixelSize screen px each; rect size in _RectSize):
// - margin (_Margin art px) round the bar for thorns, pointed ends + a faint heat haze,
// - frame (_Border art px): jagged basalt crust with slow glowing magma seams, a few thorns, dim hot inner lip,
// - trough: near-black cooled rock; fill (_Fill 0..1) = magma fluid flowing sideways (domain-warped lava currents,
//   lit surface line on top, darker depth below, rising bubbles), wavy glowing front;
//   damage trail (_Lag) = dull cooling crust; _Hit = short brighten on damage.
// Time = _T (unscaled seconds, set by BossHealthBar on its own material copy). Premultiplied.
Shader "Survivors/UI/BossMagmaBar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _RectSize ("Rect Size (px)", Vector) = (760, 56, 0, 0)
        _PixelSize ("Pixel Size (px)", Float) = 2
        _Margin ("Margin (art px)", Float) = 4
        _Border ("Border (art px)", Float) = 4
        _Fill ("Fill", Range(0, 1)) = 1
        _Lag ("Damage Trail", Range(0, 1)) = 1
        _Hit ("Hit Flash", Range(0, 1)) = 0
        _T ("Time (unscaled)", Float) = 0
        _Brightness ("Brightness", Range(0.3, 1.5)) = 0.85
        _FlowSpeed ("Flow Speed", Float) = 1
        _FrameGlow ("Frame Seam Glow", Range(0, 2)) = 0.8
        _Haze ("Outer Heat Haze", Range(0, 1)) = 0.35
        _LagColor ("Damage Trail Color", Color) = (0.3, 0.04, 0.025, 1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "HellLava.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color, _LagColor;
            float4 _ClipRect;
            float4 _RectSize;
            float _PixelSize, _Margin, _Border, _Fill, _Lag, _Hit, _T, _Brightness, _FlowSpeed, _FrameGlow, _Haze;

            // Dimmer lava ramp than the relic machine: deep reds, orange only on the hottest currents.
            static const float3 bar_tones[6] =
            {
                float3(0.07, 0.012, 0.01),
                float3(0.2, 0.025, 0.015),
                float3(0.42, 0.05, 0.02),
                float3(0.66, 0.13, 0.03),
                float3(0.85, 0.32, 0.07),
                float3(0.95, 0.56, 0.2),
            };

            float3 BarTone(float h, float2 px)
            {
                int level = (int)clamp(floor(saturate(h) * 5.0 + hl_bayer(px)), 0.0, 5.0);
                return bar_tones[level];
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 grid = max(floor(_RectSize.xy / max(_PixelSize, 1.0)), 1.0);
                float2 px = floor(i.uv * grid);
                float t = _T;
                float m = _Margin;
                float b = _Border;

                // Jagged outer edge: each column / row loses 0-1 px of the box, a few thorns poke out.
                float jagX = floor(hl_noise(float2(px.x * 0.35, 3.0)) * 1.8);
                float jagY = floor(hl_noise(float2(px.y * 0.6, 9.0)) * 1.6);
                float thornCell = floor(px.x / 13.0);
                float th = hl_hash(float2(thornCell, 4.0));
                float thornX = thornCell * 13.0 + 3.0 + floor(th * 7.0);
                float thorn = max(0.0, (th > 0.45 ? 3.0 : 0.0) - abs(px.x - thornX) * 1.5); // triangle height

                float left = m + jagY, right = grid.x - 1.0 - m - jagY;
                float bottom = m + jagX - (hl_hash(float2(thornCell, 8.0)) > 0.5 ? thorn : 0.0);
                float top = grid.y - 1.0 - m - jagX + (th > 0.5 ? thorn : 0.0);
                // Pointed ends: the crust tapers to a spike past each end of the box.
                float mid = grid.y * 0.5 - 0.5;
                float halfH = (grid.y - 2.0 * m) * 0.5;
                float tipL = px.x - (left - 5.0), tipR = (right + 5.0) - px.x;
                bool horn = (tipL >= 0.0 && px.x < left && abs(px.y - mid) <= tipL / 5.0 * halfH)
                         || (tipR >= 0.0 && px.x > right && abs(px.y - mid) <= tipR / 5.0 * halfH);

                bool inOuter = (px.x >= left && px.x <= right && px.y >= bottom && px.y <= top) || horn;
                float innerL = m + b, innerR = grid.x - 1.0 - m - b;
                float innerB = m + b, innerT = grid.y - 1.0 - m - b;
                bool inInner = px.x >= innerL && px.x <= innerR && px.y >= innerB && px.y <= innerT;

                float3 rgb = 0;
                float a = 0;

                if (inInner)
                {
                    float u = (px.x - innerL + 0.5) / max(innerR - innerL + 1.0, 1.0);   // 0..1 along the bar
                    float v = (px.y - innerB + 0.5) / max(innerT - innerB + 1.0, 1.0);   // 0 bottom .. 1 top
                    float frontWave = (sin(px.y * 1.3 + t * 3.0) * 0.5 + sin(t * 1.7 + px.y * 0.4) * 0.5) / max(innerR - innerL, 1.0);
                    float fillEdge = _Fill + frontWave * step(0.001, _Fill) * step(_Fill, 0.999);

                    if (u <= fillEdge && _Fill > 0.0)
                    {
                        // Molten fluid flowing toward the front, swirling.
                        // Long currents stretched along the bar, sliding toward the front, slowly sloshing.
                        float2 q = float2(px.x * 0.45 - t * 6.0 * _FlowSpeed, px.y * 1.8 + sin(px.x * 0.06 + t * 1.2) * 2.5);
                        float h = hl_lava(q, t * 0.8 * _FlowSpeed);
                        h = lerp(h, hl_noise(float2(px.x * 0.12 - t * 1.5 * _FlowSpeed, px.y * 0.5 + t * 0.4)), 0.35);
                        float molten = 0.2 + h * 0.62;
                        molten += (v - 0.5) * 0.16;                                  // lit surface, darker depth
                        molten += step(innerT - 0.5, px.y) * 0.12;                   // top surface line
                        float bubble = hl_embers(float2(px.x, px.y - innerB), t * 0.6, 0.35) * 0.5;
                        molten += bubble;
                        float front = saturate(1.0 - (fillEdge - u) * (innerR - innerL) / 2.5); // glowing front 2-3 px
                        molten += front * 0.2;
                        molten += _Hit * 0.25;
                        rgb = BarTone(molten, px);
                        a = 1.0;
                    }
                    else if (u <= _Lag)
                    {
                        // Damage trail: cooling crust, dithered against the trough.
                        float n = hl_noise(px * 0.4 + t * 0.3);
                        rgb = _LagColor.rgb * (0.7 + 0.5 * n);
                        a = 1.0;
                    }
                    else
                    {
                        // Empty trough: near-black cooled rock, faint ember speckle.
                        float n = hl_noise(px * 0.5);
                        rgb = lerp(float3(0.02, 0.006, 0.006), float3(0.05, 0.012, 0.01), step(0.6, n));
                        rgb += float3(0.25, 0.04, 0.01) * step(0.985, hl_hash(px + floor(t * 2.0))) * 0.5;
                        a = 1.0;
                    }
                    // Inner shadow under the frame lip.
                    rgb *= lerp(0.55, 1.0, saturate(min(px.y - innerB, innerT - px.y) / 2.0 + 0.3));
                }
                else if (inOuter)
                {
                    // Magma outline: molten rock under drifting black crust plates, dark 1 px rims on both sides
                    // (outer silhouette + a seam against the trough) so frame and fill read apart.
                    float seam = hl_lava(px * float2(1.3, 2.0) + float2(t * 2.0, 0.0), t * 0.6);
                    float n = hl_noise(px * float2(0.45, 0.7));
                    float3 rock = lerp(float3(0.035, 0.022, 0.022), float3(0.09, 0.05, 0.045), floor(n * 3.0 + hl_bayer(px)) / 3.0);
                    float heatPulse = 0.85 + 0.15 * sin(t * 2.2 + px.x * 0.05);
                    float3 magma = BarTone((0.05 + seam * 0.75) * _FrameGlow * heatPulse, px);
                    rgb = seam > 0.28 ? magma : rock;
                    float dEdge = min(min(px.x - left, right - px.x), min(px.y - bottom, top - px.y));
                    bool rim = !horn && dEdge < 1.0;
                    bool lip = px.x >= innerL - 1.0 && px.x <= innerR + 1.0 && px.y >= innerB - 1.0 && px.y <= innerT + 1.0;
                    if (rim || lip)
                        rgb = float3(0.03, 0.012, 0.012);
                    a = 1.0;
                }
                else
                {
                    // Faint heat haze round the frame.
                    float dx = max(max(left - px.x, px.x - right), 0.0);
                    float dy = max(max(bottom - px.y, px.y - top), 0.0);
                    float d = length(float2(dx, dy));
                    float haze = exp(-d / 2.5) * _Haze * (0.8 + 0.2 * sin(t * 1.5 + px.x * 0.03));
                    rgb = float3(0.5, 0.07, 0.02) * haze;
                }

                rgb *= _Brightness;
                float4 o = float4(rgb * i.color.rgb * i.color.a, a * i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                o *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
