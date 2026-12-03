// Reliquary Crossbow bolt: a blessed cross-shaped glint at the arrowhead. Quad mesh billboarded in
// the vertex shader (always faces the camera, size follows the object's scale). Procedural 4-point
// star (long vertical + horizontal rays like a cross, short diagonals) around a soft core, with a
// slow breathing pulse. Additive, gold, dim enough for Bloom to soften it.
Shader "Survivors/HolyGlint"
{
    Properties
    {
        [HDR] _Color ("Glint Colour", Color) = (1.0, 0.75, 0.32, 1)
        _Intensity ("Intensity", Range(0, 4)) = 0.8
        _Size ("Size (m at scale 1)", Float) = 0.6
        _RayThin ("Ray Thinness", Range(4, 80)) = 28
        _Diagonal ("Diagonal Rays", Range(0, 1)) = 0.35
        _Pulse ("Pulse Amount", Range(0, 1)) = 0.25
        _PulseSpeed ("Pulse Speed", Float) = 9
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "HolyGlint"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _Size, _RayThin, _Diagonal, _Pulse, _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float scale = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                float3 centerVS = TransformWorldToView(centerWS);
                // Unity quad: positions -0.5..0.5 in x and y.
                centerVS.xy += v.positionOS.xy * _Size * scale;
                o.positionCS = TransformWViewToHClip(centerVS);
                o.uv = v.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float core = exp(-r * r * 30.0);
                float halo = exp(-r * r * 6.0) * 0.25;

                // Cross: the vertical ray a bit longer than the horizontal one.
                float vRay = exp(-abs(p.x) * _RayThin) * saturate(1.0 - abs(p.y));
                float hor = exp(-abs(p.y) * _RayThin) * saturate(1.0 - abs(p.x) * 1.35);
                float2 d = float2(p.x + p.y, p.x - p.y) * 0.7071;
                float diag = (exp(-abs(d.x) * _RayThin * 1.5) * saturate(1.0 - abs(d.y) * 2.2)
                            + exp(-abs(d.y) * _RayThin * 1.5) * saturate(1.0 - abs(d.x) * 2.2)) * _Diagonal;

                float pulse = 1.0 + _Pulse * sin(_Time.y * _PulseSpeed);
                float star = (core + halo + (vRay + hor) * 0.8 + diag * 0.6) * pulse;
                star *= saturate(1.0 - r * 0.9); // nothing at the quad edge
                return half4(_Color.rgb * star * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
