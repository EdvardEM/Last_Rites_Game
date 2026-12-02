// XP soul (XpGem visual): the soul a slain enemy leaves behind. Teardrop "ghost flame" mesh from
// SoulWispGenerator (uv.y = 0 at the bottom of the bulb, 1 at the tip).
// See-through blue body, bright fresnel rim, glowing core in the bulb, tip sways and breaks up into
// rising wisps (3D value noise in object space scrolling upward). HDR so Bloom catches the rim + core.
// Premultiplied alpha: body tints what is behind it, rim + core add light. No per-object data:
// every gem spins at its own angle (XpGem), so the object-space noise already differs per soul.
// Colour: azure, not deep blue. The post grade split-tones highlights red, which pushes deep blue to
// violet; PostVolume hue-vs-sat keeps a 0.45-0.76 hue band (blue..violet) saturated for the souls.
Shader "Survivors/SoulWisp"
{
    Properties
    {
        [HDR] _BodyColor ("Body Colour (A = body opacity)", Color) = (0, 0.25, 0.55, 0.1)
        [HDR] _RimColor ("Rim Colour (A = rim opacity)", Color) = (0, 1.15, 2.1, 0.75)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        [HDR] _CoreColor ("Core Colour", Color) = (0.25, 1.1, 2.0, 1)
        _CorePower ("Core Tightness", Range(1, 16)) = 7
        _NoiseScale ("Wisp Noise Scale", Float) = 14
        _FlowSpeed ("Wisp Rise Speed", Float) = 0.9
        _Breakup ("Tip Breakup", Range(0, 1)) = 0.6
        _TipFade ("Tip Fade Length", Range(0.05, 1)) = 0.25
        _SwayAmount ("Tip Sway (m)", Float) = 0.035
        _SwaySpeed ("Tip Sway Speed", Float) = 3.2
        _Pulse ("Pulse Amount", Range(0, 1)) = 0.2
        _PulseSpeed ("Pulse Speed", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SoulWisp"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BodyColor, _RimColor, _CoreColor;
                half _RimPower, _CorePower, _NoiseScale, _FlowSpeed, _Breakup, _TipFade;
                half _SwayAmount, _SwaySpeed, _Pulse, _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                // Tip sways like a candle flame; the bulb stays put.
                float w = v.uv.y * v.uv.y;
                float t = _Time.y * _SwaySpeed;
                p.x += sin(t + v.uv.y * 3.0) * _SwayAmount * w;
                p.z += cos(t * 0.73 + v.uv.y * 2.3) * _SwayAmount * 0.6 * w;

                float3 positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.positionOS = p;
                o.uv = v.uv;
                return o;
            }

            float Hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash3(i + float3(0, 0, 0)), Hash3(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float facing = saturate(abs(dot(n, v)));
                float rim = pow(1.0 - facing, _RimPower);

                // Rising wisps: two octaves scrolling up, stronger toward the tip.
                float3 q = i.positionOS * _NoiseScale + float3(0, -_Time.y * _FlowSpeed * _NoiseScale * 0.25, 0);
                float wisp = Noise3(q) * 0.65 + Noise3(q * 2.13 + 7.1) * 0.35;
                float breakup = _Breakup * smoothstep(0.25, 1.0, i.uv.y);
                float keep = lerp(1.0, smoothstep(0.3, 0.7, wisp + 0.45 - i.uv.y * 0.35), breakup);
                float tip = 1.0 - smoothstep(1.0 - _TipFade, 1.0, i.uv.y);
                float shape = keep * tip;

                // Core: brightest where the bulb faces the camera, gently breathing.
                float pulse = 1.0 + _Pulse * sin(_Time.y * _PulseSpeed + i.positionOS.y * 4.0);
                float bulb = 1.0 - smoothstep(0.2, 0.62, i.uv.y);
                float core = pow(facing, _CorePower) * bulb * pulse;

                float alpha = saturate(_BodyColor.a + rim * _RimColor.a + core * 0.35) * shape;
                half3 color = (_BodyColor.rgb * _BodyColor.a + _RimColor.rgb * rim + _CoreColor.rgb * core) * shape;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
