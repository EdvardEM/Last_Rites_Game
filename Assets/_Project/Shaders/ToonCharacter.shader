// Anime / toon character shader, inspired by Wuthering Waves-style character rendering:
// - Cel diffuse: one hard light/shadow step on half-Lambert x cast shadow, with a hue-shifted
//   (not grey) shadow tint per material, and a saturated "terminator" line on the light/shadow edge.
// - Character lighting is partly independent of the scene light (_LightInfluence), so the
//   character keeps its own brightness and reads against the dark cathedral.
// - Hard stylized specular blob (Blinn-Phong, stepped), lit side only.
// - Crisp rim light: stepped Fresnel, light-side colour vs (dim) shadow-side colour. Threshold sits
//   high because the iso camera looks down 50 deg: vertical cloth never faces it more than ~0.64.
// - Hull outline (SRPDefaultUnlit pass): front faces pushed out a fixed pixel width along the
//   fully smoothed normal baked in UV3 (ToonNormals), and pushed back in depth so only the rim
//   past the silhouette shows. Front faces (not the classic back-face hull) because the reaper's
//   robe and hood are open shells: seen from above, their near edges have no back faces.
// - No SSAO, no GI: flat anime fills. Point lights (Forward+ cluster loop) add a stepped term.
// _BaseColor multiplies everything (PlayerHitFlash tints it through a property block).
Shader "Survivors/ToonCharacter"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint (hit flash)", Color) = (1, 1, 1, 1)
        _FlatColor ("Flat Colour", Color) = (0.5, 0.5, 0.5, 1)
        _TexDetail ("Texture Detail (0 = flat colour)", Range(0, 1)) = 0.3

        [Header(Cel Shading)]
        _ShadowColor ("Shadow Tint", Color) = (0.45, 0.3, 0.4, 1)
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.5
        _ShadowSoftness ("Shadow Edge Softness", Range(0.001, 0.3)) = 0.02
        _ReceiveShadows ("Receive Cast Shadows", Range(0, 1)) = 1
        [HDR] _TerminatorColor ("Terminator Line (a = strength)", Color) = (0.9, 0.1, 0.1, 0.5)
        _TerminatorWidth ("Terminator Width", Range(0.001, 0.3)) = 0.07
        _LightInfluence ("Scene Light Colour Influence", Range(0, 1)) = 0.5
        _Brightness ("Brightness", Range(0.5, 2)) = 1.1
        _AddLightStrength ("Point Light Strength", Range(0, 2)) = 1

        [Header(Specular)]
        [HDR] _HighlightColor ("Highlight (a = strength)", Color) = (1, 1, 1, 0)
        _HighlightSize ("Highlight Size", Range(0, 0.5)) = 0.05
        _HighlightSoftness ("Highlight Softness", Range(0.001, 0.1)) = 0.01

        [Header(Rim Light)]
        [HDR] _RimColor ("Rim Colour (light side)", Color) = (1.1, 0.95, 0.9, 1)
        [HDR] _RimShadowColor ("Rim Colour (shadow side)", Color) = (0.25, 0.02, 0.03, 1)
        _RimThreshold ("Rim Threshold", Range(0, 1)) = 0.78
        _RimSoftness ("Rim Softness", Range(0.001, 0.2)) = 0.02

        [Header(Outline)]
        _OutlineColor ("Outline Colour", Color) = (0.05, 0.01, 0.02, 1)
        _OutlineWidth ("Outline Width (px at 1080p)", Range(0, 6)) = 1.6
        _OutlineDepthOffset ("Outline Depth Push (m)", Range(0, 0.5)) = 0.1

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)

        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Unlit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

        // Same layout in every pass (SRP Batcher). _BaseMap_ST / _BaseColor / _Cutoff are the names the
        // stock URP shadow, depth and depth-normals passes expect.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _FlatColor, _ShadowColor, _TerminatorColor, _HighlightColor;
            half4 _RimColor, _RimShadowColor, _OutlineColor, _EmissionColor;
            half _TexDetail, _ShadowThreshold, _ShadowSoftness, _ReceiveShadows, _TerminatorWidth;
            half _LightInfluence, _Brightness, _AddLightStrength, _HighlightSize, _HighlightSoftness;
            half _RimThreshold, _RimSoftness, _OutlineWidth, _OutlineDepthOffset, _Cutoff, _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half CelStep(half x)
            {
                return smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, x);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 N = normalize(i.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 albedo = lerp(_FlatColor.rgb, tex, _TexDetail);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                half3 lightTint = lerp(half3(1, 1, 1), mainLight.color, _LightInfluence) * _Brightness;

                // Cel diffuse: lit / tinted shadow, one step. Cast shadows fade out near the terminator,
                // where the shadow map grazes the surface and self-shadowing turns into zig-zag acne.
                half NdotL = dot(N, mainLight.direction);
                half castShadow = lerp(1.0h, mainLight.shadowAttenuation, _ReceiveShadows * smoothstep(0.05h, 0.3h, NdotL));
                half lightAmount = (NdotL * 0.5h + 0.5h) * castShadow;
                half cel = CelStep(lightAmount);
                half3 col = lerp(albedo * _ShadowColor.rgb, albedo, cel) * lightTint;

                // Saturated line along the light / shadow edge.
                half edge = 1.0h - smoothstep(0.0h, _TerminatorWidth, abs(lightAmount - _ShadowThreshold));
                col += edge * _TerminatorColor.rgb * _TerminatorColor.a * (albedo + 0.15h);

                // Hard specular blob, lit side only.
                half NdotH = saturate(dot(N, normalize(mainLight.direction + V)));
                half spec = smoothstep(1.0h - _HighlightSize - _HighlightSoftness, 1.0h - _HighlightSize + _HighlightSoftness, NdotH) * cel;
                col += spec * _HighlightColor.rgb * _HighlightColor.a * lightTint;

                // Point lights (elite glow, fireballs, marks): stepped, smooth distance falloff.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half nl = CelStep(dot(N, light.direction) * 0.5 + 0.5);
                    col += albedo * light.color * (light.distanceAttenuation * light.shadowAttenuation * nl * _AddLightStrength);
                LIGHT_LOOP_END
                #endif

                // Rim: stepped Fresnel. Light-side edges get the bright colour, shadow-side edges the dark accent.
                half rim = smoothstep(_RimThreshold - _RimSoftness, _RimThreshold + _RimSoftness, 1.0h - saturate(dot(N, V)));
                float2 nVS = TransformWorldToViewDir(N).xy;
                float2 lVS = TransformWorldToViewDir(mainLight.direction).xy;
                half side = dot(nVS, lVS) * rsqrt(dot(nVS, nVS) * dot(lVS, lVS) + 1e-5);
                half3 rimCol = lerp(_RimShadowColor.rgb, _RimColor.rgb * lightTint, smoothstep(-0.15h, 0.15h, side));
                col += rim * rimCol;

                col = col * _BaseColor.rgb + _EmissionColor.rgb;
                col = MixFog(col, i.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                // ToonNormals bake. Needed: a mesh without UV3 reads a constant here, not zero.
                float3 smoothNormalOS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings OutlineVert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 n = dot(v.smoothNormalOS, v.smoothNormalOS) > 0.01 ? v.smoothNormalOS : v.normalOS;
                // Push the hull away from the camera (view space looks down -z), so the mesh hides it
                // everywhere except past its own silhouette.
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(v.positionOS.xyz));
                positionVS.z -= _OutlineDepthOffset;
                float4 positionCS = TransformWViewToHClip(positionVS);
                float3 normalWS = TransformObjectToWorldNormal(n);
                // Normal direction on screen (aspect-corrected), then push the hull out by a width
                // given in pixels of a 1080 px tall screen (scales with resolution).
                float aspect = abs(UNITY_MATRIX_P[1][1] / UNITY_MATRIX_P[0][0]);
                float2 dir = TransformWorldToHClipDir(normalWS).xy;
                dir.x *= aspect;
                float len = length(dir);
                dir = len > 1e-5 ? dir / len : float2(0, 0);
                float2 offset = dir * (_OutlineWidth * 2.0 / 1080.0);
                offset.x /= aspect;
                positionCS.xy += offset * positionCS.w;

                o.positionCS = positionCS;
                o.fogFactor = ComputeFogFactor(positionCS.z);
                return o;
            }

            half4 OutlineFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                if (_OutlineWidth <= 0.0h)
                    discard;
                return half4(MixFog(_OutlineColor.rgb, i.fogFactor), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
