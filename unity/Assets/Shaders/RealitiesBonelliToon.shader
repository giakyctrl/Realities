Shader "Realities/BonelliToon"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.92, 0.89, 0.82, 1)
        _MidColor ("Midtone Color", Color) = (0.62, 0.59, 0.62, 1)
        _ShadowColor ("Shadow Color", Color) = (0.16, 0.16, 0.22, 1)
        _OutlineColor ("Ink Outline Color", Color) = (0.04, 0.04, 0.06, 1)
        _OutlineWidth ("Ink Outline Width", Range(0, 0.05)) = 0.004
        _HatchStrength ("Crosshatch Strength", Range(0, 1)) = 0.18
        _HatchScale ("Crosshatch Scale", Range(1, 30)) = 9.0
        _RimColor ("Rim Color", Color) = (0.95, 0.88, 0.72, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.5
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "BonelliForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _ShadowColor;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _HatchStrength;
                float _HatchScale;
                float4 _RimColor;
                float _RimPower;
                float4 _EmissionColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionHCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.shadowCoord = GetShadowCoord(posInputs);
                return o;
            }

            half ComputeCrosshatch(float2 screenPos, float intensity)
            {
                float2 p = screenPos * _HatchScale;
                float lineA = step(0.86, frac(p.x * 0.7 + p.y * 0.7));
                float lineB = step(0.89, frac(p.x * 0.7 - p.y * 0.7));
                float hatch = saturate(lineA * 0.55 + lineB * step(0.48, intensity));
                return hatch * _HatchStrength * intensity;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Evaluate main light + additional point/spot lights (hideout pendant lamp).
                Light mainLight = GetMainLight(i.shadowCoord);
                float mainNdotL = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                float lightEnergy = mainNdotL * dot(mainLight.color, float3(0.299, 0.587, 0.114));
                half3 lightTint = mainLight.color * mainNdotL;

                #ifdef _ADDITIONAL_LIGHTS
                uint additionalCount = GetAdditionalLightsCount();
                for (uint idx = 0u; idx < additionalCount; idx++)
                {
                    Light addLight = GetAdditionalLight(idx, i.positionWS);
                    float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    float ndl = saturate(dot(normalWS, addLight.direction)) * atten;
                    lightEnergy += ndl * dot(addLight.color, float3(0.299, 0.587, 0.114));
                    lightTint += addLight.color * ndl;
                }
                #endif

                float band = saturate(lightEnergy * 0.85 + 0.18);
                float midStep = smoothstep(0.24, 0.35, band);
                float litStep = smoothstep(0.54, 0.66, band);

                half3 toonTone = lerp(_ShadowColor.rgb, _MidColor.rgb, midStep);
                toonTone = lerp(toonTone, half3(1.0, 0.97, 0.92), litStep);

                // Subtle Italian comic ink crosshatching in deeper shadow bands.
                float shadowAmount = 1.0 - smoothstep(0.18, 0.48, band);
                float2 hatchCoords = i.positionWS.xy + i.positionWS.zy * 0.65;
                half hatch = ComputeCrosshatch(hatchCoords, shadowAmount);
                toonTone *= (1.0 - hatch);

                // Chiaroscuro rim accent.
                float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimGlow = _RimColor.rgb * smoothstep(0.45, 0.72, rim) * 0.22;

                half3 tintMix = lerp(half3(1.0, 1.0, 1.0), saturate(lightTint + 0.35), 0.38);
                half3 finalColor = albedo * toonTone * tintMix + rimGlow + _EmissionColor.rgb;
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "BonelliOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _ShadowColor;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _HatchStrength;
                float _HatchScale;
                float4 _RimColor;
                float _RimPower;
                float4 _EmissionColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                if (_OutlineWidth <= 0.00001)
                {
                    o.positionHCS = float4(0, 0, 0, 0);
                    return o;
                }

                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(v.normalOS));
                float3 expandedWS = posWS + normalWS * _OutlineWidth;
                o.positionHCS = TransformWorldToHClip(expandedWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return (half4)_OutlineColor;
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
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionHCS = posCS;
                return o;
            }

            half4 ShadowPassFragment(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
