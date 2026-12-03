// Cursed Grimoire: the eye set into the book cover. Sphere mesh; the eye looks along object +Y
// (GrimoireEye turns the transform for darting glances). Everything is procedural from the
// object-space direction: bloodshot yellowed sclera, glowing blood-red iris with radial streaks and a
// dark limbal ring, vertical slit pupil that slowly dilates, wet highlight from the main light.
// Opaque; the iris is HDR so Bloom gives it a menacing glow. No per-object data (SRP Batcher).
Shader "Survivors/GrimoireEye"
{
    Properties
    {
        _ScleraColor ("Sclera", Color) = (0.66, 0.56, 0.3, 1)
        _VeinColor ("Veins", Color) = (0.45, 0.02, 0.04, 1)
        [HDR] _IrisColor ("Iris Glow", Color) = (2.2, 0.12, 0.06, 1)
        _IrisDark ("Iris Rim", Color) = (0.18, 0.0, 0.02, 1)
        _IrisAngle ("Iris Size (radians)", Range(0.2, 1.0)) = 0.68
        _SlitWidth ("Pupil Slit Width", Range(0.02, 0.5)) = 0.16
        _Dilate ("Pupil Dilate Amount", Range(0, 1)) = 0.35
        _DilateSpeed ("Pupil Dilate Speed", Float) = 1.3
        _Gloss ("Gloss", Range(8, 256)) = 80
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "GrimoireEye"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ScleraColor, _VeinColor, _IrisColor, _IrisDark;
                half _IrisAngle, _SlitWidth, _Dilate, _DilateSpeed, _Gloss;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float3 dirOS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.dirOS = v.positionOS.xyz;
                return o;
            }

            float Hash2(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float Noise2(float2 x)
            {
                float2 i = floor(x);
                float2 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x),
                            lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dirOS);
                float theta = acos(clamp(d.y, -1.0, 1.0));   // angle from the look axis
                float phi = atan2(d.z, d.x);
                float rr = theta / _IrisAngle;               // 0 centre .. 1 iris edge

                // Sclera: yellowed, bloodshot toward the back.
                float veinN = Noise2(float2(phi * 4.0, theta * 9.0)) * 0.6 + Noise2(float2(phi * 9.0, theta * 20.0)) * 0.4;
                float veins = smoothstep(0.62, 0.7, veinN) * smoothstep(0.9, 2.2, theta / _IrisAngle);
                half3 sclera = lerp(_ScleraColor.rgb, _VeinColor.rgb, veins * 0.85);
                sclera *= lerp(1.0, 0.55, smoothstep(1.2, 2.6, rr)); // darker toward the socket

                // Iris: glowing streaks, dark limbal ring.
                float streak = Noise2(float2(phi * 7.0, rr * 2.0)) * 0.5 + 0.5 * Noise2(float2(phi * 15.0, rr * 4.0 + 3.0));
                half3 iris = _IrisColor.rgb * (0.55 + 0.6 * streak) * (1.0 - 0.6 * smoothstep(0.55, 1.0, rr));
                iris = lerp(iris, _IrisDark.rgb, smoothstep(0.82, 1.0, rr));

                // Vertical slit pupil (along object Z), dilating slowly.
                float dil = 1.0 + _Dilate * sin(_Time.y * _DilateSpeed);
                float2 pp = float2(d.x, d.z) / max(sin(_IrisAngle), 1e-3);
                float slitHalf = _SlitWidth * dil * saturate(1.0 - pp.y * pp.y / 0.72);
                float pupil = (1.0 - smoothstep(slitHalf * 0.8, slitHalf, abs(pp.x))) * step(0.0, d.y) * step(abs(pp.y), 0.85);
                iris = lerp(iris, half3(0.01, 0.0, 0.0), pupil);

                float irisMask = 1.0 - smoothstep(0.97, 1.03, rr);
                half3 albedo = lerp(sclera, iris, irisMask);

                // Wet lighting.
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                Light light = GetMainLight();
                float diffuse = saturate(dot(n, light.direction) * 0.5 + 0.5);
                float spec = pow(saturate(dot(n, normalize(light.direction + v))), _Gloss);
                half3 lit = albedo * (0.3 + 0.8 * diffuse * light.color) * (1.0 - irisMask * 0.6)
                          + iris * irisMask * 0.6 * (1.0 - pupil) // glow does not need light
                          + spec * light.color * 0.9;
                return half4(lit, 1);
            }
            ENDHLSL
        }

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
                half4 _ScleraColor, _VeinColor, _IrisColor, _IrisDark;
                half _IrisAngle, _SlitWidth, _Dilate, _DilateSpeed, _Gloss;
            CBUFFER_END
            float4 vertDepth(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half fragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
