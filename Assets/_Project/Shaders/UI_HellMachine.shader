// Relic machine body (uGUI Image, pixel-art sprite T_RelicMachine). Premultiplied so glow can spill past the sprite.
// _FxTex (point, same size as the sprite): R = emissive pixels (veins, runes, eyes, soul slot), G = magma pixels.
// _GlowTex (bilinear, half res): R = soft halo around the emissive pixels, G = soft halo around the magma.
// Emissive pixels throb on a heartbeat + a ripple running up the cabinet; magma pixels are replaced by procedural
// pixel lava (HellLava.cginc). Globals _RelicMachineHeat (spin) and _RelicMachineFlash (landing) push both.
Shader "Survivors/UI/HellMachine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _FxTex ("Fx Mask (R emissive, G magma)", 2D) = "black" {}
        _GlowTex ("Glow (R emissive halo, G magma halo)", 2D) = "black" {}
        _VeinGlow ("Vein Glow", Color) = (1, 0.12, 0.04, 1)
        _MagmaGlow ("Magma Glow", Color) = (1, 0.38, 0.06, 1)
        _GlowStrength ("Glow Strength", Range(0, 3)) = 1
        _EmissiveBoost ("Emissive Boost", Range(0, 3)) = 1.3
        _LavaSpeed ("Lava Speed", Float) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _FxTex;
            sampler2D _GlowTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _VeinGlow, _MagmaGlow;
            float _GlowStrength, _EmissiveBoost, _LavaSpeed;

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
                float4 baseCol = tex2D(_MainTex, uv);
                float4 fx = tex2D(_FxTex, uv);
                float4 halo = tex2D(_GlowTex, uv);
                float2 px = floor(uv * _MainTex_TexelSize.zw);
                float t = _SurvivorsUiTime;
                float heat = _RelicMachineHeat;
                float flash = _RelicMachineFlash;

                // Heartbeat + a ripple that runs up the veins (faster while spinning).
                float beat = hl_heartbeat(t * (1.0 + heat * 1.4));
                float ripple = 0.5 + 0.5 * sin(px.y * 0.21 + px.x * 0.04 - t * (2.4 + heat * 7.0));
                float flicker = hl_noise(float2(px.x * 0.15, t * 6.0 + px.y * 0.1));
                float pulse = saturate(0.2 + beat * 0.55 + ripple * 0.3 + flicker * 0.15 + heat * 0.45 + flash);

                float3 col = baseCol.rgb;
                float e = fx.r;
                float3 lit = col * (0.55 + pulse * _EmissiveBoost) + float3(0.4, 0.06, 0.0) * pulse * pulse;
                col = lerp(col, lit, e);

                // Magma: procedural pixel lava, hotter near the edge of the flow (halo < 1 there).
                if (fx.g > 0.01)
                {
                    float edge = saturate(1.0 - halo.g) * 0.3;
                    float3 lava = hl_lavaColor(px, t * _LavaSpeed * (1.0 + heat * 1.5), edge + heat * 0.12 + flash * 0.3 - 0.05);
                    col = lerp(col, lava, fx.g);
                }

                // Landing flash: the whole cabinet glows red-hot for a moment.
                col += flash * float3(0.5, 0.07, 0.02) * (0.35 + e);

                float a = baseCol.a * i.color.a;
                float3 rgb = col * i.color.rgb * a;

                float magmaFlick = 0.75 + 0.25 * sin(t * 3.1 + px.x * 0.07) * hl_noise(float2(px.x * 0.05, t));
                float3 glow = halo.r * _VeinGlow.rgb * (0.2 + pulse * 0.8)
                            + halo.g * _MagmaGlow.rgb * magmaFlick;
                glow *= _GlowStrength * (1.0 + heat * 0.8 + flash * 2.5);
                rgb += glow * (1.0 - baseCol.a * 0.65) * i.color.a;

                float4 o = float4(rgb, a);
                #ifdef UNITY_UI_CLIP_RECT
                o *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
