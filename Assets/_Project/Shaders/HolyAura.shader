// Reliquary Crossbow bolt: soft golden blessed aura around the arrow. Drawn on an elongated sphere
// (arrow axis = object Z, head toward +Z). Additive, no hard silhouette: brightest where the shell
// faces the camera, fading to nothing at its edge. Shimmer = 3D noise streaming back along the
// arrow, plus faint radial rays, stronger toward the head. Kept dim on purpose ("not too bright"):
// peak about 1 so Bloom (threshold 0.3) gives a gentle halo, not a white blob.
Shader "Survivors/HolyAura"
{
    Properties
    {
        [HDR] _Color ("Aura Colour", Color) = (0.95, 0.76, 0.3, 1)
        _Intensity ("Intensity", Range(0, 3)) = 0.45
        _Softness ("Edge Softness (power)", Range(0.5, 6)) = 3
        _NoiseScale ("Shimmer Scale", Float) = 5
        _Flow ("Shimmer Flow Speed", Float) = 6
        _Shimmer ("Shimmer Amount", Range(0, 1)) = 0.55
        _Rays ("Ray Count", Float) = 7
        _RayAmount ("Ray Amount", Range(0, 1)) = 0.35
        _HeadBias ("Head Brightness Bias", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "HolyAura"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _Softness, _NoiseScale, _Flow, _Shimmer, _Rays, _RayAmount, _HeadBias;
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
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.positionOS = v.positionOS.xyz;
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
                float glow = pow(facing, _Softness);

                // Mesh is a unit sphere scaled by the transform: object z in -0.5..0.5, head at +0.5.
                float along = saturate(i.positionOS.z + 0.5);
                float head = lerp(1.0, 0.35 + 0.65 * along, _HeadBias);

                float t = _Time.y;
                float3 q = i.positionOS * _NoiseScale * float3(1.6, 1.6, 0.6) + float3(0, 0, t * _Flow);
                float shimmer = Noise3(q) * 0.6 + Noise3(q * 2.2 + 5.3) * 0.4;
                float s = lerp(1.0, shimmer * 1.6, _Shimmer);

                float ang = atan2(i.positionOS.y, i.positionOS.x);
                float rays = pow(saturate(0.5 + 0.5 * cos(ang * _Rays + t * 2.0 + i.positionOS.z * 4.0)), 4.0);
                float r = 1.0 + _RayAmount * (rays - 0.3);

                half3 col = _Color.rgb * (glow * head * s * r * _Intensity);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
