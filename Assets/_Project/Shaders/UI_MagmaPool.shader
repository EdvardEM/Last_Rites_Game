// Magma pool the relic machine stands in (uGUI Image, no sprite). Procedural pixel art on an art-pixel grid
// (_PixelSize screen px each, rect size in _RectSize): churning lava under a wavy surface with a bright crust,
// sides + bottom dissolve with a Bayer dither, heat glow + rising embers + popping bubbles above the surface.
// Premultiplied. Globals: _RelicMachineHeat / _RelicMachineFlash (HellLava.cginc).
Shader "Survivors/UI/MagmaPool"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _RectSize ("Rect Size (px)", Vector) = (1280, 200, 0, 0)
        _PixelSize ("Pixel Size (px)", Float) = 3
        _Surface ("Surface Height (0..1)", Range(0, 1)) = 0.62
        _SideDrop ("Surface drop at the sides (art px)", Float) = 16
        _HeatGlow ("Heat Glow", Color) = (1, 0.3, 0.05, 1)
        _GlowHeight ("Glow Height (art px)", Float) = 9
        _EmberColor ("Ember Color", Color) = (1, 0.45, 0.1, 1)
        _Embers ("Embers", Range(0, 2)) = 1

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

            fixed4 _Color;
            float4 _ClipRect;
            float4 _RectSize;
            float _PixelSize, _Surface, _SideDrop, _GlowHeight, _Embers;
            float4 _HeatGlow, _EmberColor;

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
                float2 grid = max(_RectSize.xy / max(_PixelSize, 1.0), 1.0);
                float2 px = floor(i.uv * grid);
                float2 cell = (px + 0.5) / grid;
                float t = _SurvivorsUiTime;
                float heat = _RelicMachineHeat;
                float flash = _RelicMachineFlash;

                // Surface (art px from the bottom): waves + slow swell, lower toward the sides (a puddle, not a box).
                float side = abs(cell.x * 2.0 - 1.0);
                float wave = sin(px.x * 0.11 + t * 1.7) * 1.1 + sin(px.x * 0.043 - t * 0.9) * 1.6
                           + (hl_noise(float2(px.x * 0.08, t * 0.7)) - 0.5) * 3.0 * (1.0 + heat);
                float surface = _Surface * grid.y + wave - side * side * _SideDrop;
                float depth = surface - px.y; // > 0 inside the lava

                float3 rgb = 0;
                float a = 0;

                // Puddle: lower half of an ellipse under the surface line, 2 px dithered rim (pixel-art edge).
                float2 pe = float2(cell.x * 2.0 - 1.0, (_Surface - cell.y) / max(_Surface - 0.03, 0.01));
                float ell = length(pe);
                float rimPx = (1.0 - ell) * _Surface * grid.y;   // art px inside the rim
                float dither = hl_bayer(px);
                bool inPuddle = rimPx > dither * 2.0;
                float fade = 1.0 - smoothstep(0.6, 1.0, side);

                if (depth >= 0.0 && inPuddle)
                {
                    float crust = saturate(1.0 - depth / 3.0) * 0.35;   // hot rim right under the surface
                    float deep = smoothstep(8.0, 40.0, depth) * 0.2;    // deeper = darker
                    float edgeCool = saturate(1.0 - rimPx / 6.0) * 0.25; // cooler, crusted rim
                    rgb = hl_lavaColor(px, t * (1.0 + heat * 1.5), crust - deep - edgeCool + heat * 0.12 + flash * 0.3);
                    a = 1.0;
                }
                else if (depth < 0.0)
                {
                    // Popping bubbles: a 3 px dome that swells on the surface and bursts.
                    float bx = floor(px.x / 23.0);
                    float bh = hl_hash(float2(bx, 51.0));
                    float life = frac(t * lerp(0.25, 0.6, bh) + bh * 7.0);
                    float centre = bx * 23.0 + 4.0 + floor(bh * 15.0);
                    float rad = life * 3.5;
                    bool bub = life < 0.85 && bh > 0.4 && length(float2(px.x - centre, -depth)) <= rad && side < 0.85;
                    if (bub)
                    {
                        rgb = hl_tones[life > 0.6 ? 4 : 3];
                        a = 1.0;
                    }
                }

                // Heat glow over the surface + embers drifting up.
                // Glow only around the puddle (distance past its rim), never filling the rect below it.
                float above = max(-depth, 0.0);
                float outside = max(ell - 1.0, 0.0) * _Surface * grid.y;  // art px past the rim
                float glowDist = depth < 0.0 ? max(above, outside) : outside;
                float2 rectEdge = min(cell, 1.0 - cell);
                float rectFade = smoothstep(0.0, 0.15, rectEdge.x) * smoothstep(0.0, 0.2, rectEdge.y);
                float glow = exp(-glowDist / max(_GlowHeight, 0.1)) * rectFade * (0.55 + heat * 0.5 + flash);
                rgb += _HeatGlow.rgb * glow * (1.0 - a * 0.7);
                float e = hl_embers(px, t, 1.0 + heat * 1.5) * saturate(1.0 - above / (grid.y * 0.6)) * (depth < 0.0 ? 1.0 : 0.0);
                rgb += lerp(_EmberColor.rgb, float3(1.0, 0.85, 0.45), step(0.8, e)) * e * _Embers * fade * rectFade;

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
