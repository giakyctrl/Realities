Shader "Realities/BonelliToon"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.72, 0.68, 0.62, 1)
        _MidColor ("Midtone Color", Color) = (0.34, 0.36, 0.42, 1)
        _ShadowColor ("Shadow Color", Color) = (0.04, 0.05, 0.08, 1)
        _OutlineColor ("Ink Outline Color", Color) = (0.02, 0.02, 0.03, 1)
        _OutlineWidth ("Ink Outline Width", Range(0, 0.05)) = 0.0025
        _HatchStrength ("Crosshatch Strength", Range(0, 1)) = 0.28
        _HatchScale ("Crosshatch Scale", Range(1, 30)) = 10.5
        _RimColor ("Rim Color", Color) = (0.36, 0.78, 0.88, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.6
        _SpecColor ("Specular Color", Color) = (0.68, 0.78, 0.86, 1)
        _SpecSmoothness ("Specular Smoothness", Range(0.05, 1)) = 0.20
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
            #pragma multi_compile_fog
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
                float4 _SpecColor;
                float _SpecSmoothness;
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
                float fogFactor : TEXCOORD4;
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
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half ComputeCrosshatchAA(float2 coords, float shadowStrength)
            {
                float2 p = coords * _HatchScale;
                float dA = abs(frac(p.x * 0.72 + p.y * 0.68) - 0.5);
                float fwA = max(fwidth(p.x * 0.72 + p.y * 0.68), 0.015);
                float lineA = 1.0 - smoothstep(0.08 - fwA, 0.12 + fwA, dA);

                float dB = abs(frac(p.x * 0.68 - p.y * 0.72) - 0.5);
                float fwB = max(fwidth(p.x * 0.68 - p.y * 0.72), 0.015);
                float lineB = 1.0 - smoothstep(0.07 - fwB, 0.11 + fwB, dB);

                float crossMask = smoothstep(0.42, 0.78, shadowStrength);
                float hatch = saturate(lineA * 0.55 + lineB * 0.45 * crossMask);
                return hatch * _HatchStrength * shadowStrength;
            }

            half ComputeInkGrain(float2 worldXZ)
            {
                float g = sin(worldXZ.x * 41.3 + worldXZ.y * 19.7) * sin(worldXZ.x * 17.1 - worldXZ.y * 53.9);
                return g * 0.025;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Evaluate main directional light + additional point/spot lights (pendant lamp, moonlight, candle).
                Light mainLight = GetMainLight(i.shadowCoord);
                float mainNdotL = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                float lightEnergy = mainNdotL * dot(mainLight.color, float3(0.299, 0.587, 0.114));
                half3 lightTint = mainLight.color * mainNdotL;

                float specPower = lerp(12.0, 96.0, _SpecSmoothness);
                float3 halfMain = normalize(mainLight.direction + viewDirWS);
                float specAccum = pow(saturate(dot(normalWS, halfMain)), specPower) * mainNdotL * 0.45;

                #ifdef _ADDITIONAL_LIGHTS
                uint additionalCount = GetAdditionalLightsCount();
                for (uint idx = 0u; idx < additionalCount; idx++)
                {
                    Light addLight = GetAdditionalLight(idx, i.positionWS);
                    float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    float ndl = saturate(dot(normalWS, addLight.direction)) * atten;
                    float lum = dot(addLight.color, float3(0.299, 0.587, 0.114));
                    lightEnergy += ndl * lum;
                    lightTint += addLight.color * ndl;

                    float3 halfAdd = normalize(addLight.direction + viewDirWS);
                    specAccum += pow(saturate(dot(normalWS, halfAdd)), specPower) * ndl * lum * 0.55;
                }
                #endif

                // 3-band Bonelli chiaroscuro cel ramp.
                float band = saturate(lightEnergy * 0.72 + 0.14);
                float midStep = smoothstep(0.22, 0.34, band);
                float litStep = smoothstep(0.54, 0.68, band);

                half3 toonTone = lerp(_ShadowColor.rgb, _MidColor.rgb, midStep);
                toonTone = lerp(toonTone, half3(1.0, 0.97, 0.92), litStep);

                // Hemispherical ambient bounce: warm bounce from lower lamp/wood, cool midnight from above.
                float hemi = normalWS.y * 0.5 + 0.5;
                half3 hemiFill = lerp(half3(0.22, 0.17, 0.14), half3(0.14, 0.17, 0.25), hemi) * (1.0 - litStep * 0.6);

                // Anti-aliased comic ink crosshatching strictly in deep shadows.
                float shadowAmount = 1.0 - smoothstep(0.15, 0.46, band);
                float2 hatchCoords = i.positionWS.xy + i.positionWS.zy * 0.68;
                half hatch = ComputeCrosshatchAA(hatchCoords, shadowAmount);
                toonTone *= (1.0 - hatch);

                // Stylized comic specular catch (varnish, brass, crystals).
                float crispSpec = smoothstep(0.22, 0.36, specAccum) * _SpecSmoothness;
                half3 specHighlight = _SpecColor.rgb * crispSpec * 0.65;

                // Chiaroscuro rim accent.
                float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimGlow = _RimColor.rgb * smoothstep(0.42, 0.70, rim) * 0.28;

                // Subtle micro-ink-grain variation to break flat plastic surfaces.
                half grain = ComputeInkGrain(i.positionWS.xz + i.positionWS.yy * 0.5);

                half3 tintMix = lerp(half3(1.0, 1.0, 1.0), saturate(lightTint + 0.36), 0.42);
                half3 finalColor = albedo * (toonTone * tintMix + hemiFill + grain) + specHighlight + rimGlow + _EmissionColor.rgb;
                finalColor = MixFog(finalColor, i.fogFactor);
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
            #pragma multi_compile_fog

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
                float4 _SpecColor;
                float _SpecSmoothness;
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
                float fogFactor : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                if (_OutlineWidth <= 0.00001)
                {
                    o.positionHCS = float4(0, 0, 0, 0);
                    o.fogFactor = 0.0;
                    return o;
                }

                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(v.normalOS));
                float3 expandedWS = posWS + normalWS * _OutlineWidth;
                o.positionHCS = TransformWorldToHClip(expandedWS);
                o.fogFactor = ComputeFogFactor(o.positionHCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = MixFog(_OutlineColor.rgb, i.fogFactor);
                return half4(c, _OutlineColor.a);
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
