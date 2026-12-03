// Blood Chalice orb, outer shell: sheets of blood sloshing and spinning around the core.
// BloodOrbRoller spins this mesh around its own Y axis (tilted toward the roll axis); the shader
// adds a differential swirl (faster at the equator, twisting toward the poles) so the streaks shear
// like liquid, wobbles the surface with noise, and lights the sheet edges with an HDR glow.
// Premultiplied transparent, no per-object data.
Shader "Survivors/BloodOrbShell"
{
    Properties
    {
        _SheetColor ("Sheet Colour", Color) = (0.32, 0.01, 0.02, 1)
        [HDR] _EdgeColor ("Sheet Edge Glow", Color) = (1.8, 0.08, 0.08, 1)
        [HDR] _RimColor ("Rim Glow", Color) = (0.8, 0.03, 0.05, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _Coverage ("Coverage", Range(0, 1)) = 0.4
        _Opacity ("Opacity", Range(0, 1)) = 0.65
        _StreakScale ("Streak Scale (xz, y)", Vector) = (1.6, 7, 0, 0)
        _SwirlSpeed ("Swirl Speed (rad/s)", Float) = 5
        _Twist ("Twist", Float) = 2.5
        _Wobble ("Surface Wobble (object units)", Float) = 0.06
        _WobbleSpeed ("Wobble Speed", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BloodOrbShell"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SheetColor, _EdgeColor, _RimColor;
                float4 _StreakScale;
                half _RimPower, _Coverage, _Opacity, _SwirlSpeed, _Twist, _Wobble, _WobbleSpeed;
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

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                float t = _Time.y * _WobbleSpeed;
                float bulge = Noise3(p * 2.5 + float3(t, -t * 0.7, t * 0.4)) - 0.5;
                p += v.normalOS * bulge * _Wobble * 2.0;

                float3 positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                o.positionOS = p;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float facing = saturate(dot(n, v));
                float rim = pow(1.0 - facing, _RimPower);

                // Differential swirl: equator spins fastest, bands twist toward the poles.
                float3 p = normalize(i.positionOS);
                float lat = p.y;
                float angle = _Time.y * _SwirlSpeed * (1.0 - 0.5 * lat * lat) + lat * _Twist;
                float3 q = RotY(p, angle);
                float3 s = float3(q.x * _StreakScale.x, q.y * _StreakScale.y, q.z * _StreakScale.x);
                float streak = Noise3(s) * 0.7 + Noise3(s * 2.3 + 4.1) * 0.3;

                float edge0 = 1.0 - _Coverage;
                float sheet = smoothstep(edge0, edge0 + 0.12, streak);
                float lip = sheet * (1.0 - smoothstep(edge0 + 0.04, edge0 + 0.22, streak)); // bright sheet edge

                float alpha = saturate(sheet * _Opacity * (0.55 + 0.45 * facing) + rim * 0.5 * sheet);
                half3 color = _SheetColor.rgb * sheet * _Opacity * (0.45 + 0.55 * facing)
                            + _EdgeColor.rgb * lip
                            + _RimColor.rgb * rim * (0.25 + 0.75 * sheet);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
