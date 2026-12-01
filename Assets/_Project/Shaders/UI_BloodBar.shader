// Gothic health bar liquid for uGUI (Image with this material, no sprite needed).
// Crimson blood in a glass tube: domain-warped swirling noise, sloshing wavy front with a glinting
// meniscus, rising bubbles, cylinder shading (dark top/bottom edges, glass highlight streak).
// _Fill = health 0..1, _Lag = recent-damage trail (drains after a delay), _Hit = flash on hit,
// _Low = heartbeat pulse at low health. Driven by HealthBar.cs. Supports RectMask2D + stencil.
Shader "Survivors/UI/BloodBar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _NoiseTex ("Noise (tileable, R)", 2D) = "gray" {}
        _Fill ("Fill", Range(0, 1)) = 1
        _Lag ("Damage Trail", Range(0, 1)) = 1
        _Hit ("Hit Flash", Range(0, 1)) = 0
        _Low ("Low Health Pulse", Range(0, 1)) = 0
        _Aspect ("Rect Aspect (w / h)", Float) = 9
        _BloodDark ("Blood Dark", Color) = (0.1, 0.0, 0.008, 1)
        _BloodMid ("Blood Mid", Color) = (0.42, 0.01, 0.028, 1)
        _BloodLight ("Blood Light", Color) = (0.85, 0.09, 0.07, 1)
        _LagColor ("Damage Trail Color", Color) = (0.42, 0.1, 0.09, 1)
        _GlassColor ("Empty Glass", Color) = (0.045, 0.02, 0.025, 1)
        _SwirlSpeed ("Swirl Speed", Float) = 1
        _WaveAmp ("Front Wave (in bar heights)", Float) = 0.12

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

            sampler2D _NoiseTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _Fill, _Lag, _Hit, _Low, _Aspect, _SwirlSpeed, _WaveAmp;
            fixed4 _BloodDark, _BloodMid, _BloodLight, _LagColor, _GlassColor;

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
                float t = _Time.y * _SwirlSpeed;
                float aspect = max(_Aspect, 0.01);
                float2 p = float2(uv.x * aspect, uv.y);   // isotropic: 1 unit = bar height

                // Sloshing front edge.
                float wave = sin(uv.y * 8.0 + t * 3.1) * 0.6 + sin(uv.y * 21.0 - t * 4.3) * 0.3 + sin(t * 1.7) * 0.25;
                float front = _Fill + wave * _WaveAmp / aspect;
                float aa = max(fwidth(uv.x) * 1.5, 1e-4);
                float inBlood = smoothstep(front + aa, front - aa, uv.x) * step(0.001, _Fill);

                // Swirling blood: domain-warped noise drifting slowly.
                float n1 = tex2D(_NoiseTex, p * 0.22 + float2(-t * 0.035, t * 0.012)).r;
                float n2 = tex2D(_NoiseTex, p * 0.5 + float2(t * 0.05, -t * 0.018) + (n1 - 0.5) * 0.9).r;
                float swirl = saturate(n2 * 0.7 + n1 * 0.4 - 0.05);

                // Glass tube: cylinder normal from the vertical position.
                float yc = uv.y * 2.0 - 1.0;
                float tube = sqrt(saturate(1.0 - yc * yc));

                float3 blood = lerp(_BloodDark.rgb, _BloodMid.rgb, smoothstep(0.05, 0.85, swirl));
                float veins = pow(saturate((swirl - 0.6) * 2.4), 2.0);
                blood = lerp(blood, _BloodLight.rgb, veins * 0.35);
                blood *= lerp(0.12, 1.2, pow(tube, 0.8)); // dark top / bottom edges (round tube)
                blood *= lerp(0.78, 1.06, uv.y);          // heavier, darker at the bottom

                // Meniscus glint at the front + rising bubbles.
                float rim = exp(-abs(uv.x - front) * aspect * 14.0) * inBlood * tube;
                float b = tex2D(_NoiseTex, p * 2.6 + float2(t * 0.02, -t * 0.22)).r;
                float bubble = smoothstep(0.8, 0.86, b) * tube;
                blood += _BloodLight.rgb * (rim * 0.55 + bubble * 0.22);

                // Hit flash + low-health heartbeat.
                float beat = pow(saturate(sin(_Time.y * 5.5)), 6.0);
                blood *= 1.0 + _Hit * 0.9 + _Low * beat * 0.6;

                // Recent-damage trail: dull clotted blood between the front and _Lag.
                float inLag = smoothstep(_Lag + aa, _Lag - aa, uv.x) * (1.0 - inBlood);
                float3 lagCol = _LagColor.rgb * lerp(0.35, 1.05, tube) * lerp(0.85, 1.1, n1);

                // Empty glass.
                float3 glass = _GlassColor.rgb * lerp(0.5, 1.4, tube) * lerp(0.8, 1.2, n1);
                glass += _BloodMid.rgb * _Low * beat * 0.12;

                float3 col = lerp(glass, lagCol, inLag);
                col = lerp(col, blood, inBlood);

                // Glass highlight streak over everything (Diablo-style shine), slightly wobbly.
                float streakY = 0.76 + sin(uv.x * aspect * 0.35 + 0.8) * 0.015;
                float streak = smoothstep(0.055, 0.0, abs(uv.y - streakY));
                float soft = smoothstep(0.2, 0.0, abs(uv.y - 0.7)) * 0.35;   // broad sheen under the streak
                col += (streak * lerp(0.14, 0.42, inBlood) + soft * lerp(0.03, 0.08, inBlood)) * float3(1.0, 0.88, 0.88);
                col += smoothstep(0.03, 0.0, abs(uv.y - 0.2)) * 0.05 * inBlood; // faint lower reflection
                col += pow(1.0 - tube, 6.0) * 0.05;       // faint rim light on the glass edge

                fixed4 c = fixed4(col, 1.0) * i.color;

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
