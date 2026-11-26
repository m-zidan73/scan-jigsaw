// Lit shader for puzzle pieces (scan surface and the plain "card" walls).
// - _BaseMap x _BaseColor x vertex colour, lit by the main light with shadows plus ambient.
// - _Glow / _GlowColor: emissive rim used for hover, hints and the snap flash (set per renderer).
// - Two-sided: pieces are bare scan surface, so the back is drawn too, as very dark brown
//   card with a fine grain and flat, dim lighting, so it never reads as the scan's front.
// - Front: wrapped diffuse (shadowed sides stay readable), a soft sky fill and a light rim
//   that lifts the silhouette off the table.
// - Ripple: a light band that spreads from _RippleOrigin over placed pieces (_Placed = 1).
//   Time comes from the global _RippleNow (set by RippleDriver), never from _Time, so previews
//   and tests can freeze it.
Shader "ScanJigsaw/Piece"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [HDR] _GlowColor ("Glow Color", Color) = (1.6, 1.1, 0.45, 1)
        _Glow ("Glow", Range(0, 4)) = 0
        _Placed ("Placed", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _GlowColor;
            half _Glow;
            half _Placed;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // Set by RippleDriver.
        float3 _RippleOrigin;
        float _RippleStartTime;
        float _RippleNow;
        float _RippleSpeed;
        float _RippleWidth;
        float _RippleStrength;

        // 0..1 strength of the ripple band at this world position.
        float RippleBand(float3 positionWS)
        {
            float age = _RippleNow - _RippleStartTime;
            if (age < 0 || age > 1.5 || _RippleSpeed <= 0) return 0;
            float radius = age * _RippleSpeed;
            float d = abs(distance(positionWS, _RippleOrigin) - radius);
            float band = saturate(1 - d / max(_RippleWidth, 1e-4));
            float fade = 1 - age / 1.5;
            return band * band * fade * _RippleStrength;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Diffuse light from every light other than the main one (for example the fill light
            // that follows the loose pieces' fronts). Forward+ keeps directional extras in a separate list.
            half3 AdditionalDiffuse(float3 positionWS, float3 n, float4 positionCS)
            {
                half3 sum = 0;
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                half4 shadowMask = half4(1, 1, 1, 1);
            #if defined(USE_CLUSTER_LIGHT_LOOP) && USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                {
                    Light l = GetAdditionalLight(li, positionWS, shadowMask);
                    sum += l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                }
            #endif
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, positionWS, shadowMask);
                    sum += l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                LIGHT_LOOP_END
                return sum;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                if (_Placed > 0.5)
                    positionWS += normalWS * (0.004 * RippleBand(positionWS));
                o.positionWS = positionWS;
                o.normalWS = normalWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.color;
                float3 n = normalize(i.normalWS) * (frontFace ? 1 : -1);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = pow(1 - saturate(dot(n, viewDir)), 2);
                half3 lit;
                if (frontFace)
                {
                    half wrap = saturate(dot(n, light.direction) * 0.7 + 0.3);
                    half sky = 0.5 + 0.5 * n.y;
                    lit = albedo.rgb * (light.color * wrap * lerp(0.35, 1, light.shadowAttenuation)
                                        + SampleSH(n) * (0.8 + 0.4 * sky))
                          + albedo.rgb * rim * 0.25
                          + albedo.rgb * AdditionalDiffuse(i.positionWS, n, i.positionCS);
                }
                else
                {
                    // Card back: no scan texture, a faint grain so it reads as material, flat dim light.
                    float grain = frac(sin(dot(floor(i.positionWS * 400), float3(12.9898, 78.233, 37.719))) * 43758.5453);
                    half3 card = half3(0.2, 0.15, 0.12) * (0.9 + 0.1 * grain);
                    lit = card * (0.35 + 0.2 * saturate(dot(n, light.direction)) * light.shadowAttenuation);
                }
                half3 emission = _GlowColor.rgb * _Glow * (0.35 + rim);
                if (_Placed > 0.5)
                    emission += _GlowColor.rgb * RippleBand(i.positionWS) * 2.5;

                half3 color = MixFog(lit + emission, i.fog);
                return half4(color, 1);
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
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
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct V2F { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            V2F Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                V2F o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 Frag(V2F i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
