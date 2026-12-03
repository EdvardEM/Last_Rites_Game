// Blood Chalice orb, core: a dense ball of blood that rolls across the floor (BloodOrbRoller turns
// the mesh, so object-space patterns roll with it). Glossy wet surface lit by the main light,
// sloshing dark / bright blood swirls inside (domain-warped 3D noise, two depth layers for a deep
// liquid look), and pulsing HDR rune veins so Bloom makes it read as magic.
// Opaque, no per-object data (SRP Batcher friendly).
Shader "Survivors/BloodOrb"
{
    Properties
    {
        _DeepColor ("Deep Blood", Color) = (0.08, 0.0, 0.01, 1)
        _BloodColor ("Blood", Color) = (0.28, 0.005, 0.02, 1)
        _BrightColor ("Bright Blood", Color) = (0.6, 0.03, 0.05, 1)
        [HDR] _RimColor ("Rim Glow", Color) = (1.2, 0.04, 0.06, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        [HDR] _VeinColor ("Rune Vein Glow", Color) = (3.5, 0.25, 0.2, 1)
        _VeinWidth ("Vein Width", Range(0.005, 0.2)) = 0.05
        _NoiseScale ("Swirl Scale", Float) = 2.6
        _SwirlSpeed ("Swirl Speed", Float) = 1.4
        _Depth ("Inner Depth", Range(0, 1)) = 0.35
        _Gloss ("Gloss Power", Range(8, 256)) = 90
        _SpecStrength ("Specular", Range(0, 4)) = 1.6
        _PulseSpeed ("Pulse Speed", Float) = 5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "BloodOrb"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _BloodColor, _BrightColor, _RimColor, _VeinColor;
                half _RimPower, _VeinWidth, _NoiseScale, _SwirlSpeed, _Depth, _Gloss, _SpecStrength, _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 viewOS : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.positionOS = v.positionOS.xyz;
                o.viewOS = TransformWorldToObjectDir(o.viewWS, false);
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

            float3 RotY(float3 p, float a)
            {
                float s = sin(a), c = cos(a);
                return float3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z);
            }

            // Sloshing liquid: noise warped by noise, the whole field slowly turning inside the ball.
            float Slosh(float3 p, float t)
            {
                p = RotY(p, t * 0.6);
                float3 warp = float3(Noise3(p * 1.3 + float3(0, t, 0)),
                                     Noise3(p * 1.3 + float3(5.2, -t * 0.8, 1.7)),
                                     Noise3(p * 1.3 + float3(-3.1, 2.4, t * 0.7))) - 0.5;
                p += warp * 1.6;
                return Noise3(p) * 0.65 + Noise3(p * 2.1 + 3.3) * 0.35;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float t = _Time.y * _SwirlSpeed;
                float facing = saturate(dot(n, v));

                // Two layers: the surface swirl and a deeper one seen through it (parallax along the view).
                float3 p = i.positionOS * _NoiseScale;
                float3 vo = normalize(i.viewOS);
                float surface = Slosh(p, t);
                float deep = Slosh(p - vo * _Depth * _NoiseScale, t * 0.7 + 11.0);

                half3 col = lerp(_DeepColor.rgb, _BloodColor.rgb, smoothstep(0.25, 0.75, deep));
                col = lerp(col, _BrightColor.rgb, smoothstep(0.55, 0.85, surface) * 0.75);
                col *= lerp(0.55, 1.0, facing); // darker toward the edge before the rim glow

                // Rune veins: thin ridges where the swirl crosses its middle value, heartbeat pulse.
                float ridge = 1.0 - smoothstep(0.0, _VeinWidth, abs(surface - 0.5));
                float beat = sin(_Time.y * _PulseSpeed);
                float pulse = 0.55 + 0.45 * beat * beat * beat * beat;
                half3 veins = _VeinColor.rgb * ridge * pulse * smoothstep(0.35, 0.8, deep + 0.2);

                // Wet surface: main light diffuse (wrapped), tight specular, glowing fresnel rim.
                Light light = GetMainLight();
                float3 l = light.direction;
                float diffuse = saturate(dot(n, l) * 0.5 + 0.5);
                float3 h = normalize(l + v);
                float spec = pow(saturate(dot(n, h)), _Gloss) * _SpecStrength;
                float rim = pow(1.0 - facing, _RimPower);

                half3 lit = col * (0.35 + 0.75 * diffuse * light.color)
                          + spec * light.color
                          + _RimColor.rgb * rim
                          + veins;
                return half4(lit, 1);
            }
            ENDHLSL
        }

        // Depth for the URP depth texture (void fog compares against it).
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _BloodColor, _BrightColor, _RimColor, _VeinColor;
                half _RimPower, _VeinWidth, _NoiseScale, _SwirlSpeed, _Depth, _Gloss, _SpecStrength, _PulseSpeed;
            CBUFFER_END

            float4 vertDepth(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half fragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
