// Health bar skull eyes (user 2026-12-06: "a skull with red magma eyes"). uGUI Image stretched over the health bar
// frame (HealthBar/SkullEyes, no sprite): uv = frame texture uv, so _EyeL / _EyeR are the socket ellipses in frame
// texture pixels (centre xy, radii zw; GothicUiGenerator.EyeL/EyeR/EyeRx/EyeRy/EyeTilt). Inside each socket: flowing
// red magma (HellLava.cginc lava field) hottest in the middle, crusted dark at the rim; outside: a soft red glow
// that spills onto the bone. Animates on _Time (stops with the game while paused). Premultiplied.
Shader "Survivors/UI/MagmaEyes"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _TexSize ("Frame Texture Size (px)", Vector) = (1024, 192, 0, 0)
        _EyeL ("Left Eye (centre px, radii px)", Vector) = (76, 98, 15, 10.5)
        _EyeR ("Right Eye (centre px, radii px)", Vector) = (116, 98, 15, 10.5)
        _Tilt ("Tilt (degrees, inner corners down)", Float) = 16
        _Glow ("Glow Color", Color) = (0.9, 0.08, 0.02, 1)
        _GlowSize ("Glow Size (px)", Float) = 7
        _GlowStrength ("Glow Strength", Range(0, 2)) = 0.6
        _Speed ("Flow Speed", Float) = 1
        _Brightness ("Brightness", Range(0.3, 1.5)) = 1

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

            fixed4 _Color, _Glow;
            float4 _ClipRect;
            float4 _TexSize, _EyeL, _EyeR;
            float _Tilt, _GlowSize, _GlowStrength, _Speed, _Brightness;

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

            // Normalised ellipse distance: 1 on the rim.
            float Ellipse(float2 p, float4 eye, float deg)
            {
                float a = radians(deg);
                float cs = cos(a), sn = sin(a);
                float2 d = p - eye.xy;
                float2 q = float2(cs * d.x + sn * d.y, -sn * d.x + cs * d.y);
                return length(q / eye.zw);
            }

            float3 MagmaRamp(float h)
            {
                float3 c = lerp(float3(0.12, 0.01, 0.01), float3(0.6, 0.04, 0.02), saturate(h * 2.5));
                c = lerp(c, float3(0.95, 0.2, 0.03), saturate(h * 2.5 - 0.8));
                c = lerp(c, float3(1.0, 0.55, 0.12), saturate(h * 2.5 - 1.5));
                return lerp(c, float3(1.0, 0.88, 0.5), saturate(h * 2.5 - 2.1));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * _TexSize.xy;
                float eL = Ellipse(p, _EyeL, -_Tilt);
                float eR = Ellipse(p, _EyeR, _Tilt);
                float e = min(eL, eR);
                float ry = eL < eR ? _EyeL.w : _EyeR.w;
                float t = _Time.y * _Speed;
                float pulse = 0.85 + 0.15 * sin(t * 2.6) * sin(t * 1.3 + 1.0);

                // Magma: churning lava field rising slowly, hottest in the middle, crusted at the rim.
                float lava = hl_lava(p * 1.4 + float2(t * 2.0, -t * 6.0), t * 0.7);
                float core = saturate(1.0 - e);
                float heat = (0.18 + lava * 0.6 + core * 0.55) * pulse;
                heat *= lerp(0.35, 1.0, smoothstep(1.0, 0.7, e));
                float3 magma = MagmaRamp(saturate(heat)) * _Brightness;

                float px = max(fwidth(e), 1e-4);
                float inside = 1.0 - smoothstep(1.0 - px * 1.5, 1.0, e);
                float glow = exp(-max(e - 1.0, 0.0) * ry / max(_GlowSize, 0.1)) * _GlowStrength * pulse;

                float3 rgb = magma * inside + _Glow.rgb * glow * (1.0 - inside);
                float4 o = float4(rgb * i.color.rgb, inside) * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                o *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
