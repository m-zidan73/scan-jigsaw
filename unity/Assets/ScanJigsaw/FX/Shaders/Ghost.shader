// See-through "ghost" of a piece at its slot: a faint grey fill with a brighter fresnel edge.
// Pass 1 writes depth only, so one ghost never shows its own back faces through itself.
// _Highlight: 0 = off, 1 = the held piece is near (soft slow pulse), 2 = very close (bright fast pulse).
Shader "ScanJigsaw/Ghost"
{
    Properties
    {
        _Color ("Color", Color) = (0.82, 0.8, 0.78, 1)
        _FillAlpha ("Fill Alpha", Range(0, 1)) = 0.12
        _EdgeAlpha ("Edge Alpha", Range(0, 1)) = 0.35
        [HDR] _HighlightColor ("Highlight Color", Color) = (2.2, 1.5, 0.5, 1)
        _Highlight ("Highlight", Range(0, 2)) = 0
        _Visible ("Visible", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _FillAlpha;
            half _EdgeAlpha;
            half4 _HighlightColor;
            half _Highlight;
            half _Visible;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "GhostDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "GhostColor"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct V2F
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            V2F Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                V2F o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(V2F i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half fresnel = pow(1 - saturate(abs(dot(n, v))), 2.5);
                half alpha = lerp(_FillAlpha, _EdgeAlpha, fresnel) * _Visible;
                half3 color = _Color.rgb;

                if (_Highlight > 0.5)
                {
                    bool intense = _Highlight > 1.5;
                    half speed = intense ? 3.0 : 1.2;
                    half pulse = 0.5 + 0.5 * sin(_Time.y * speed * 6.2831853);
                    half strength = intense ? lerp(0.75, 1.0, pulse) : lerp(0.25, 0.5, pulse);
                    color = lerp(color, _HighlightColor.rgb, strength);
                    alpha = max(alpha, (intense ? 0.55 : 0.3) + fresnel * 0.4);
                }
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
