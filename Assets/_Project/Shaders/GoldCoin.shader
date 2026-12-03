// Coin pickup: polished gold with deep shading. Faceted mesh (CoinGenerator) spinning upright, so
// faces catch and lose the light as it turns. Three-tone gold ramp from the main light (dark burnt
// gold in shadow, warm mid, pale highlight), a fake environment reflection (bright above, dark
// below) for the metal look, a tight HDR specular glint for Bloom, and a thin rim. Opaque, no
// per-object data. Source colours lean lemon (hue ~0.17): the post grade (hue shift + red split toning)
// turns them into gold on screen; a true gold source reads orange-copper in game (tested side by side).
Shader "Survivors/GoldCoin"
{
    Properties
    {
        _GoldDark ("Gold Shadow", Color) = (0.22, 0.24, 0.03, 1)
        _GoldMid ("Gold", Color) = (0.8, 0.86, 0.16, 1)
        _GoldLight ("Gold Highlight", Color) = (0.96, 1.0, 0.6, 1)
        [HDR] _SpecColor ("Glint", Color) = (1.5, 1.45, 0.95, 1)
        _Gloss ("Glint Tightness", Range(8, 256)) = 70
        _Reflect ("Reflection Contrast", Range(0, 1)) = 0.65
        _Rim ("Rim", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "GoldCoin"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GoldDark, _GoldMid, _GoldLight, _SpecColor;
                half _Gloss, _Reflect, _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                Light light = GetMainLight();
                float3 l = light.direction;

                // Three-tone ramp: deep shadow -> gold -> pale highlight.
                float ndl = dot(n, l) * 0.5 + 0.5;
                half3 col = lerp(_GoldDark.rgb, _GoldMid.rgb, smoothstep(0.15, 0.55, ndl));
                col = lerp(col, _GoldLight.rgb, smoothstep(0.7, 0.95, ndl));

                // Metal: reflect a bright "sky" and a dark "floor".
                float3 r = reflect(-v, n);
                float env = smoothstep(-0.25, 0.6, r.y);
                col *= lerp(1.0 - _Reflect, 1.0 + _Reflect * 0.6, env);

                float spec = pow(saturate(dot(n, normalize(l + v))), _Gloss);
                float rim = pow(1.0 - saturate(dot(n, v)), 4.0) * _Rim;
                // Kept in the midtones: the grade split-tones highlights red, so a bright coin reads copper.
                half3 lit = col * (0.32 + 0.42 * light.color) + _SpecColor.rgb * spec * light.color + _GoldLight.rgb * rim * 0.6;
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
                half4 _GoldDark, _GoldMid, _GoldLight, _SpecColor;
                half _Gloss, _Reflect, _Rim;
            CBUFFER_END
            float4 vertDepth(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half fragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
