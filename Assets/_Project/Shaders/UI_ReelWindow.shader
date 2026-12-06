// Relic machine reel window (uGUI Image, no sprite), on the art-pixel grid (_PixelSize).
// _Front = 0: the dark hell behind the icons: churning blood-black smoke, a red light shaft on the middle slot,
//             horizontal speed streaks running right -> left with the reel (_RelicReelSpeed), dark ends.
// _Front = 1: overlay in front of the icons: dark ends (icons come out of and vanish into the dark), inner shadow
//             under the teeth. Premultiplied. Globals: HellLava.cginc.
Shader "Survivors/UI/ReelWindow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Front ("Front Overlay", Range(0, 1)) = 0
        _RectSize ("Rect Size (px)", Vector) = (636, 168, 0, 0)
        _PixelSize ("Pixel Size (px)", Float) = 3
        _DeepColor ("Deep Color", Color) = (0.012, 0.0, 0.004, 1)
        _SmokeColor ("Smoke Color", Color) = (0.24, 0.015, 0.03, 1)
        _ShaftColor ("Middle Slot Light", Color) = (0.55, 0.05, 0.03, 1)
        _EndShade ("End Shade Width (0..0.5)", Range(0.02, 0.5)) = 0.2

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

            fixed4 _Color, _DeepColor, _SmokeColor, _ShaftColor;
            float4 _ClipRect;
            float4 _RectSize;
            float _Front, _PixelSize, _EndShade;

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
                float speed = _RelicReelSpeed;
                float heat = _RelicMachineHeat;
                float flash = _RelicMachineFlash;
                float dither = hl_bayer(px);
                float ends = min(cell.x, 1.0 - cell.x);                 // 0 at the ends, 0.5 in the middle
                float endShade = 1.0 - smoothstep(0.0, _EndShade, ends);
                float4 o;

                if (_Front < 0.5)
                {
                    // Smoke drifting left, faster with the reel.
                    float2 q = px * float2(0.05, 0.09) + float2(t * (0.15 + speed * 9.0), t * 0.07);
                    float n = hl_fbm(q + hl_fbm(q * 0.7 + t * 0.05) * 1.3);
                    float levels = floor(saturate(n * 1.25 - 0.25) * 4.0 + dither) / 4.0;
                    float3 rgb = lerp(_DeepColor.rgb, _SmokeColor.rgb, levels);

                    // Light shaft on the middle slot, throbbing.
                    float beat = hl_heartbeat(t * (1.0 + heat * 1.4));
                    float mid = abs(cell.x - 0.5) * _RectSize.x / max(_RectSize.y, 1.0);
                    float shaft = exp(-mid * mid * 9.0) * (0.35 + 0.35 * beat + heat * 0.5 + flash);
                    rgb += _ShaftColor.rgb * floor(shaft * 5.0 + dither) / 5.0;

                    // Speed streaks: random rows light up in dashes that rush right -> left.
                    float row = hl_hash(float2(px.y, 3.0));
                    float dash = frac((px.x + t * (300.0 + row * 200.0)) / (40.0 + row * 50.0));
                    float streak = step(0.7, row) * step(dash, 0.35) * speed;
                    rgb += float3(0.5, 0.06, 0.04) * streak * 0.6;

                    rgb *= 1.0 - endShade * 0.85;
                    o = float4(rgb * i.color.rgb, 1.0) * i.color.a;
                }
                else
                {
                    // Dark ends + inner shadow at top and bottom (under the teeth), dithered steps.
                    float tb = min(cell.y, 1.0 - cell.y);
                    float shade = max(endShade, (1.0 - smoothstep(0.0, 0.16, tb)) * 0.6);
                    float a = floor(shade * 6.0 + dither) / 6.0;
                    a = saturate(a) * 0.95;
                    o = float4(0.0, 0.0, 0.0, a) * i.color.a;
                }

                #ifdef UNITY_UI_CLIP_RECT
                o *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
