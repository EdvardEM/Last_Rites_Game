// Bloater blast pressure dome (user 2026-12-06): a see-through half-sphere that expands outward. Drawn as a
// particle in Mesh render mode (BloaterExplosionGenerator): particle colour (vertex COLOR) drives tint + fade.
// Fresnel look: the silhouette (where the surface turns away from the camera) is bright, the face toward the
// camera is only a faint haze, so it reads as a bubble of pressure, not a solid shell. A thin brighter band at
// the base where it meets the floor. Alpha blended (calm when many overlap), no depth write, front faces only.
Shader "Survivors/ShockDome"
{
    Properties
    {
        _Color ("Tint", Color) = (0.95, 0.94, 0.92, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.9
        _Fill ("Face Haze", Range(0, 1)) = 0.07
        _BaseBand ("Floor Band", Range(0, 1)) = 0.35
        _Ripple ("Ripple", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Sphere" }

        Pass
        {
            Name "ShockDome"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _RimPower, _RimStrength, _Fill, _BaseBand, _Ripple;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float height : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.height = saturate(v.positionOS.y); // mesh is a unit dome: 0 at the floor, 1 at the top
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS)); // works for ortho too
                half facing = saturate(dot(n, viewDir));
                half rim = pow(1.0h - facing, _RimPower);
                // Faint pressure ripples running down the surface.
                half ripple = 1.0h + _Ripple * (sin(i.height * 26.0h - i.color.a * 9.0h) * 0.5h);
                half band = _BaseBand * (1.0h - smoothstep(0.0h, 0.12h, i.height));
                half a = saturate((rim * _RimStrength * ripple + _Fill + band) * i.color.a * _Color.a);
                return half4(_Color.rgb * i.color.rgb, a);
            }
            ENDHLSL
        }
    }
}
