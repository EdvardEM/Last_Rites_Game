// Level-up upgrade column: glowing rarity-coloured fluid in a glass lancet window (uGUI Image).
// Shape = sprite alpha (T_UI_UpgradeColumnMask). Same family as Survivors/UI/BloodBar: domain-warped
// swirl, sloshing surface with a glinting meniscus, rising bubbles, round-tube shading, wet glass
// streaks; plus twinkling glitter. Colours come from the rarity (set per card by UpgradeColumn).
// Time = global _SurvivorsUiTime (unscaled; the level-up screen runs at timeScale 0).
// _Fill = fluid level 0..1 (fill-up anim on open), _Hover = selected card glow 0..1.
Shader "Survivors/UI/RarityFluid"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shape Mask (alpha)", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _NoiseTex ("Noise (tileable, R)", 2D) = "gray" {}
        _Fill ("Fill", Range(0, 1)) = 0.86
        _Hover ("Hover", Range(0, 1)) = 0
        _Aspect ("Rect Aspect (w / h)", Float) = 0.5
        _FluidDark ("Fluid Dark", Color) = (0.03, 0.02, 0.08, 1)
        _FluidMid ("Fluid Mid", Color) = (0.35, 0.18, 0.6, 1)
        _FluidLight ("Fluid Light", Color) = (0.85, 0.7, 1, 1)
        _GlassColor ("Empty Glass", Color) = (0.03, 0.03, 0.035, 1)
        _SwirlSpeed ("Swirl Speed", Float) = 1
        _WaveAmp ("Surface Wave", Float) = 0.012
        _Glitter ("Glitter", Range(0, 3)) = 1
        _Gloss ("Glass Gloss", Range(0, 2)) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }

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
        Blend SrcAlpha OneMinusSrcAlpha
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

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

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

            sampler2D _MainTex;
            sampler2D _NoiseTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _Fill, _Hover, _Aspect, _SwirlSpeed, _WaveAmp, _Glitter, _Gloss;
            float _SurvivorsUiTime;
            fixed4 _FluidDark, _FluidMid, _FluidLight, _GlassColor;

            float2 hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            // Rising bubbles: one per cell (some cells empty), thin bright rim + spec dot.
            float bubbles(float2 p, float scale, float speed, float t, float seed)
            {
                float2 g = p * scale;
                g.y -= t * speed;
                float2 id = floor(g);
                float2 h = hash22(id + seed);
                float2 f = frac(g) - 0.5;
                f.x += sin(t * 2.0 + h.y * 6.28) * 0.12;          // wobble while rising
                float2 c = (h - 0.5) * 0.5;
                float r = lerp(0.1, 0.22, h.x);
                float d = length(f - c);
                float on = step(0.55, h.y);
                float rim = smoothstep(r, r - 0.05, d) * smoothstep(r - 0.12, r - 0.03, d);
                float spec = smoothstep(r * 0.35, 0.0, length(f - c - float2(-r, r) * 0.4));
                return (rim * 0.7 + spec) * on;
            }

            // Twinkling glitter: tiny points with a short cross flare, each on its own beat.
            float glitter(float2 p, float scale, float t, float seed)
            {
                float2 g = p * scale + float2(0.0, -t * 0.15);
                float2 id = floor(g);
                float2 h = hash22(id + seed);
                float2 f = frac(g) - 0.5 - (h - 0.5) * 0.6;
                float tw = pow(saturate(sin(t * lerp(1.5, 4.0, h.x) + h.y * 40.0)), 24.0);
                float dotv = smoothstep(0.09, 0.0, length(f));
                float cross = (smoothstep(0.03, 0.0, abs(f.x)) * smoothstep(0.35, 0.0, abs(f.y))
                             + smoothstep(0.03, 0.0, abs(f.y)) * smoothstep(0.35, 0.0, abs(f.x))) * 0.6;
                return (dotv + cross) * tw * step(0.45, h.x);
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
                float2 uv = i.uv;
                float shape = tex2D(_MainTex, uv).a;
                float t = _SurvivorsUiTime * _SwirlSpeed;
                float aspect = max(_Aspect, 0.01);
                float2 p = float2(uv.x * aspect, uv.y);   // isotropic: 1 unit = column height
                float hover = _Hover;

                // Sloshing surface.
                float wave = sin(uv.x * 9.0 + t * 2.6) * 0.6 + sin(uv.x * 23.0 - t * 3.7) * 0.3 + sin(t * 1.3) * 0.3;
                float front = _Fill + wave * _WaveAmp * (1.0 + hover);
                float aa = max(fwidth(uv.y) * 1.5, 1e-4);
                float inFluid = smoothstep(front + aa, front - aa, uv.y) * step(0.001, _Fill);

                // Swirling currents drifting upward.
                float n1 = tex2D(_NoiseTex, p * 0.9 + float2(t * 0.012, -t * 0.03)).r;
                float n2 = tex2D(_NoiseTex, p * 2.1 + float2(-t * 0.02, -t * 0.07) + (n1 - 0.5) * 1.1).r;
                float swirl = saturate(n2 * 0.7 + n1 * 0.4 - 0.05);

                // Round tube across x.
                float xc = uv.x * 2.0 - 1.0;
                float tube = sqrt(saturate(1.0 - xc * xc));

                float3 fluid = lerp(_FluidDark.rgb, _FluidMid.rgb, smoothstep(0.05, 0.85, swirl));
                float veins = pow(saturate((swirl - 0.58) * 2.4), 2.0);
                fluid = lerp(fluid, _FluidLight.rgb, veins * 0.4);
                fluid *= lerp(0.18, 1.2, pow(tube, 0.8));            // dark sides
                fluid *= lerp(0.7, 1.08, saturate(uv.y / max(front, 0.05))); // deeper = darker
                // Inner glow rising from the bottom, stronger when selected.
                fluid += _FluidMid.rgb * smoothstep(0.55, 0.0, uv.y) * tube * (0.15 + 0.35 * hover);

                // Meniscus glint + bubbles + glitter (all light colour).
                float rim = exp(-abs(uv.y - front) * 140.0) * inFluid * tube;
                float bub = bubbles(p, 9.0, 0.9, t, 3.0) + bubbles(p, 16.0, 1.3, t, 11.0) * 0.6;
                float gl = glitter(p, 34.0, t, 5.0) + glitter(p, 58.0, t * 1.3, 17.0) * 0.7;
                float glitterAmt = _Glitter * (1.0 + hover * 0.8);
                fluid += _FluidLight.rgb * (rim * 0.8 + bub * 0.35 * tube);
                fluid += lerp(_FluidLight.rgb, 1.0, 0.5) * gl * glitterAmt * tube;
                fluid *= 1.0 + hover * 0.35;

                // Empty glass above the surface, faint tint of the fluid.
                float3 glass = _GlassColor.rgb * lerp(0.5, 1.5, tube) * lerp(0.8, 1.2, n1);
                glass += _FluidMid.rgb * 0.06 * (1.0 + hover);

                float3 col = lerp(glass, fluid, inFluid);

                // Wet glass: vertical highlight streaks, broad sheen, rim light.
                float streakX = 0.24 + sin(uv.y * 7.0 + 0.6) * 0.008;
                float streak = smoothstep(0.035, 0.0, abs(uv.x - streakX));
                float streak2 = smoothstep(0.012, 0.0, abs(uv.x - 0.31)) * 0.5;
                float sheen = smoothstep(0.16, 0.0, abs(uv.x - 0.28)) * 0.3;
                float lower = smoothstep(0.02, 0.0, abs(uv.x - 0.8)) * 0.35;
                float gloss = (streak + streak2) * lerp(0.1, 0.32, inFluid) + sheen * lerp(0.03, 0.09, inFluid) + lower * 0.1 * inFluid;
                col += gloss * _Gloss * float3(1.0, 0.97, 0.95);
                col += pow(1.0 - tube, 5.0) * 0.08 * (1.0 + hover);

                fixed4 c = fixed4(col, shape) * i.color;

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
