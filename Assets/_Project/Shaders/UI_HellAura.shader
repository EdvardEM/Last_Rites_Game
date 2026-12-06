// Additive hellfire light for the relic machine (uGUI Image, no sprite). Two parts, mixed per material:
// _Halo = soft glow around _Center with flickering flame tongues, throbbing on a heartbeat (aura behind the machine,
//         and the select glow behind the middle reel slot: tint = Image colour, strength = Image alpha);
// _Embers = rising pixel embers on the art-pixel grid (_PixelSize), fading with height.
// Globals: _RelicMachineHeat / _RelicMachineFlash (HellLava.cginc).
Shader "Survivors/UI/HellAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Halo Color", Color) = (0.9, 0.08, 0.03, 1)
        _Halo ("Halo", Range(0, 3)) = 1
        _Center ("Center (uv)", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius (rect heights)", Float) = 0.4
        _Flames ("Flame Tongues", Range(0, 2)) = 1
        _Core ("Hot Core", Range(0, 2)) = 0
        _Floor ("Floor Glow (rises from the bottom edge)", Range(0, 2)) = 0
        _FloorHeight ("Floor Glow Height (0..1)", Range(0.05, 1)) = 0.45
        _EdgeFade ("Edge Fade (0 = none, for full-screen rects)", Range(0, 0.5)) = 0.12
        _Embers ("Embers", Range(0, 3)) = 0
        _EmberColor ("Ember Color", Color) = (1, 0.35, 0.08, 1)
        _EmberHeight ("Ember Fade Height (0..1)", Range(0.05, 1)) = 0.8
        _RectSize ("Rect Size (px)", Vector) = (1000, 1000, 0, 0)
        _PixelSize ("Pixel Size (px)", Float) = 3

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
        Blend One One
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

            fixed4 _Color, _EmberColor;
            float4 _ClipRect;
            float4 _Center, _RectSize;
            float _Halo, _Radius, _Flames, _Core, _Embers, _EmberHeight, _PixelSize, _Floor, _FloorHeight, _EdgeFade;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _SurvivorsUiTime;
                float heat = _RelicMachineHeat;
                float flash = _RelicMachineFlash;
                float aspect = _RectSize.x / max(_RectSize.y, 1.0);
                float3 rgb = 0;

                if (_Halo > 0.0)
                {
                    float2 d = (uv - _Center.xy) * float2(aspect, 1.0);
                    float r = length(d);
                    // Noise on the direction (not atan2: that seams on the -x axis).
                    float2 dir = d / max(r, 1e-4);
                    float tongues = hl_noise(dir * 2.2 + float2(10.0, t * (1.3 + heat * 2.0))) * 0.6
                                  + hl_noise(dir * 5.0 + float2(t * 2.1 + 5.0, 3.0)) * 0.4;
                    float rr = r / max(_Radius * (0.8 + tongues * 0.45 * _Flames), 1e-3);
                    float beat = hl_heartbeat(t * (1.0 + heat * 1.4));
                    float g = exp(-rr * rr * 2.2) * (0.6 + 0.4 * beat) + _Core * exp(-rr * rr * 12.0);
                    // Fade to 0 at the rect edges so the quad never shows.
                    if (_EdgeFade > 0.0)
                    {
                        float2 edge = min(uv, 1.0 - uv);
                        g *= smoothstep(0.0, _EdgeFade, edge.x) * smoothstep(0.0, _EdgeFade, edge.y);
                    }
                    // Magma light rising from the bottom edge, wavering.
                    float floorWave = 1.0 + 0.15 * sin(uv.x * 9.0 + t * 1.3) * hl_noise(float2(uv.x * 4.0, t * 0.8));
                    float fl = _Floor * pow(saturate(1.0 - uv.y / (_FloorHeight * floorWave)), 1.6) * (0.85 + 0.15 * beat);
                    rgb += _Color.rgb * (g * _Halo + fl) * (1.0 + heat * 0.35 + flash * 0.6);
                }

                if (_Embers > 0.0)
                {
                    float2 grid = max(_RectSize.xy / max(_PixelSize, 1.0), 1.0);
                    float2 px = floor(uv * grid);
                    float e = hl_embers(px, t, 1.0 + heat * 2.0) + hl_embers(px + float2(4.0, 131.0), t * 0.8, 0.7 + heat) * 0.6;
                    e *= saturate(1.0 - uv.y / _EmberHeight);
                    float side = abs(uv.x * 2.0 - 1.0);
                    e *= 1.0 - smoothstep(0.75, 1.0, side);
                    rgb += lerp(_EmberColor.rgb, float3(1.0, 0.85, 0.45), step(0.8, e)) * e * _Embers * (1.0 + heat);
                }

                rgb *= i.color.rgb * i.color.a;
                float4 o = float4(rgb, 0.0);
                #ifdef UNITY_UI_CLIP_RECT
                o *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
