// Warm dusk sky: dusky blue overhead, amber at the horizon, a warm haze below it, and a soft glow
// around the sun direction (set from the key light by SceneDressing).
Shader "ScanJigsaw/GradientSky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.23, 0.30, 0.45, 1)
        _Horizon ("Horizon", Color) = (0.93, 0.70, 0.48, 1)
        _Ground ("Below horizon", Color) = (0.42, 0.29, 0.21, 1)
        _SunColor ("Sun glow", Color) = (1.0, 0.85, 0.6, 1)
        _SunDir ("Sun direction", Vector) = (0.4, 0.5, 0.6, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground, _SunColor;
                float4 _SunDir;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                half3 sky = h >= 0 ? lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), 0.45))
                                   : lerp(_Horizon.rgb, _Ground.rgb, smoothstep(0, 0.6, -h)); // soft haze, not a black void
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                sky += _SunColor.rgb * (pow(s, 200) * 1.5 + pow(s, 12) * 0.35 + pow(s, 3) * 0.08);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
