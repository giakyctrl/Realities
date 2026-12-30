Shader "Realities/AnalogHorror"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.72, 0.70, 0.66, 1)
        _MidColor ("Midtone Color", Color) = (0.58, 0.62, 0.72, 1)
        _ShadowColor ("Shadow Color", Color) = (0.18, 0.21, 0.30, 1)
        _OutlineColor ("Ink Outline Color", Color) = (0.02, 0.02, 0.03, 1)
        _OutlineWidth ("Ink Outline Width", Range(0, 0.05)) = 0.0025
        _HatchStrength ("Crosshatch Strength", Range(0, 1)) = 0.14
        _HatchScale ("Crosshatch Scale", Range(1, 30)) = 10.5
        _DitherStrength ("Bayer Dither Strength", Range(0, 1)) = 0.05
        _ColorSteps ("Retro Color Steps", Range(0, 64)) = 0.0
        _VertexSnap ("PS1 Vertex Snap Grid", Range(0, 320)) = 0.0
        _RimColor ("Rim Color", Color) = (0.36, 0.78, 0.88, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.6
        _SpecColor ("Specular Color", Color) = (0.68, 0.78, 0.86, 1)
        _SpecSmoothness ("Specular Smoothness", Range(0.05, 1)) = 0.20
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _UseEmissionMap ("Use Emission Map", Float) = 0.0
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
            Name "AnalogForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _EmissionMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _ShadowColor;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _HatchStrength;
                float _HatchScale;
                float _DitherStrength;
                float _ColorSteps;
                float _VertexSnap;
                float4 _RimColor;
                float _RimPower;
                float4 _SpecColor;
                float _SpecSmoothness;
                float4 _EmissionColor;
                float _UseEmissionMap;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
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

            float4 ApplyPs1Snap(float4 posCS)
            {
                if (_VertexSnap > 1.0 && posCS.w > 0.0001)
                {
                    float2 ndc = posCS.xy / posCS.w;
                    ndc = floor(ndc * _VertexSnap + 0.5) / _VertexSnap;
                    posCS.xy = ndc * posCS.w;
                }
                return posCS;
            }

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionHCS = ApplyPs1Snap(posInputs.positionCS);
                o.positionWS = posInputs.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.shadowCoord = GetShadowCoord(posInputs);
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half ComputeBayer4x4(float2 screenPos)
            {
                float2 p = fmod(floor(screenPos), 4.0);
                float x = p.x;
                float y = p.y;
                float b0 = fmod(x + y, 2.0) * 2.0 + fmod(y, 2.0);
                float x2 = floor(x * 0.5);
                float y2 = floor(y * 0.5);
                float b1 = fmod(x2 + y2, 2.0) * 2.0 + fmod(y2, 2.0);
                float val = (b0 * 4.0 + b1) / 16.0;
                return (half)(val - 0.5);
            }

            half ComputeCrosshatchAA(float2 coords, float shadowStrength)
            {
                float2 p = coords * _HatchScale;
                float dA = abs(frac(p.x * 0.72 + p.y * 0.68) - 0.5);
                float fwA = max(fwidth(p.x * 0.72 + p.y * 0.68), 0.015);
                float lineA = 1.0 - smoothstep(0.08 - fwA, 0.13 + fwA, dA);

                float dB = abs(frac(p.x * 0.68 - p.y * 0.72) - 0.5);
                float fwB = max(fwidth(p.x * 0.68 - p.y * 0.72), 0.015);
                float lineB = 1.0 - smoothstep(0.07 - fwB, 0.12 + fwB, dB);

                float crossMask = smoothstep(0.38, 0.76, shadowStrength);
                float hatch = saturate(lineA * 0.58 + lineB * 0.42 * crossMask);
                return hatch * _HatchStrength * shadowStrength;
            }

            half ComputeAnalogGrit(float2 worldXZ)
            {
                float g = sin(worldXZ.x * 47.3 + worldXZ.y * 23.7) * sin(worldXZ.x * 19.1 - worldXZ.y * 59.9);
                return g * 0.032;
            }

            void AccumulateAdditionalLight(
                Light addLight,
                float3 normalWS,
                float3 viewDirWS,
                float specPower,
                inout float lightEnergy,
                inout half3 lightTint,
                inout float specAccum
            )
            {
                float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                float ndl = saturate(dot(normalWS, addLight.direction)) * atten;
                float lum = dot(addLight.color, float3(0.299, 0.587, 0.114));
                lightEnergy += ndl * lum;
                lightTint += addLight.color * ndl;
                float3 halfAdd = normalize(addLight.direction + viewDirWS);
                specAccum += pow(saturate(dot(normalWS, halfAdd)), specPower) * ndl * lum * 0.55;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(i.positionWS));

                Light mainLight = GetMainLight(i.shadowCoord);
                float mainNdotL = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                float lightEnergy = mainNdotL * dot(mainLight.color, float3(0.299, 0.587, 0.114));
                half3 lightTint = mainLight.color * mainNdotL;

                float specPower = lerp(10.0, 80.0, _SpecSmoothness);
                float3 halfMain = normalize(mainLight.direction + viewDirWS);
                float specAccum = pow(saturate(dot(normalWS, halfMain)), specPower) * mainNdotL * 0.35;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionHCS);

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    AccumulateAdditionalLight(addLight, normalWS, viewDirWS, specPower, lightEnergy, lightTint, specAccum);
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    AccumulateAdditionalLight(addLight, normalWS, viewDirWS, specPower, lightEnergy, lightTint, specAccum);
                LIGHT_LOOP_END
                #endif

                half bayer = ComputeBayer4x4(i.positionHCS.xy);
                float ditherBias = bayer * _DitherStrength * 0.24;

                // 3-band crisp atmospheric woodcut ramp
                float band = saturate(lightEnergy * 0.72 + 0.20 + ditherBias);
                float midStep = smoothstep(0.16, 0.34, band);
                float litStep = smoothstep(0.54, 0.74, band);

                half3 toonTone = lerp(_ShadowColor.rgb, _MidColor.rgb, midStep);
                toonTone = lerp(toonTone, half3(1.18, 1.20, 1.24), litStep);

                // Cosmic Vorton hemisphere bounce so shadowed stone/bricks stay readable
                float hemi = normalWS.y * 0.5 + 0.5;
                half3 hemiFill = lerp(half3(0.20, 0.24, 0.34), half3(0.32, 0.38, 0.52), hemi) * (1.0 - litStep * 0.48);

                // Subtle woodcut crosshatching strictly in deep shadows
                float shadowAmount = 1.0 - smoothstep(0.12, 0.42, band);
                float2 hatchCoords = i.positionWS.xy + i.positionWS.zy * 0.68;
                half hatch = ComputeCrosshatchAA(hatchCoords, shadowAmount);
                toonTone *= (1.0 - hatch);

                float crispSpec = smoothstep(0.22, 0.42, specAccum) * _SpecSmoothness;
                half3 specHighlight = _SpecColor.rgb * crispSpec * 0.58;

                half grit = ComputeAnalogGrit(i.positionWS.xz + i.positionWS.yy * 0.5) * 0.55;

                float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimGlow = _RimColor.rgb * smoothstep(0.42, 0.74, rim) * 0.34;

                // Preserve light hue (cyan/violet/amber Toy Pad bounce) without darkening unlit areas
                half3 coloredLight = lightTint / max(lightEnergy, 0.001);
                half3 tintMix = lerp(half3(1.0, 1.0, 1.0), saturate(coloredLight * 1.15), saturate(lightEnergy * 0.45) * 0.50);

                half3 litColor = albedo * (toonTone * tintMix + hemiFill + grit) + specHighlight + rimGlow;

                if (_ColorSteps >= 8.0)
                {
                    litColor = max(half3(0.0, 0.0, 0.0), litColor + bayer * (_DitherStrength / _ColorSteps));
                    litColor = floor(litColor * _ColorSteps + 0.5) / _ColorSteps;
                }

                half3 emissionTerm = _EmissionColor.rgb;
                if (_UseEmissionMap > 0.5)
                {
                    emissionTerm *= SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb;
                }
                half3 finalColor = litColor + emissionTerm;
                finalColor = MixFog(finalColor, i.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "AnalogOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _EmissionMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _ShadowColor;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _HatchStrength;
                float _HatchScale;
                float _DitherStrength;
                float _ColorSteps;
                float _VertexSnap;
                float4 _RimColor;
                float _RimPower;
                float4 _SpecColor;
                float _SpecSmoothness;
                float4 _EmissionColor;
                float _UseEmissionMap;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float fogFactor : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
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
                float4 posCS = TransformWorldToHClip(expandedWS);
                if (_VertexSnap > 1.0 && posCS.w > 0.0001)
                {
                    float2 ndc = posCS.xy / posCS.w;
                    ndc = floor(ndc * _VertexSnap + 0.5) / _VertexSnap;
                    posCS.xy = ndc * posCS.w;
                }
                o.positionHCS = posCS;
                o.fogFactor = ComputeFogFactor(posCS.z);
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _EmissionMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _ShadowColor;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _HatchStrength;
                float _HatchScale;
                float _DitherStrength;
                float _ColorSteps;
                float _VertexSnap;
                float4 _RimColor;
                float _RimPower;
                float4 _SpecColor;
                float _SpecSmoothness;
                float4 _EmissionColor;
                float _UseEmissionMap;
            CBUFFER_END

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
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
