// Glowing outline for the snap flash: an inverted hull (back faces pushed out along the normal),
// emissive so bloom picks it up. _Fade goes 1 -> 0 over the flash.
Shader "ScanJigsaw/Outline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (2.4, 1.7, 0.6, 1)
        _Width ("Width", Float) = 0.006
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _Width;
                half _Fade;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                positionWS += normalWS * _Width * _Fade;
                return TransformWorldToHClip(positionWS);
            }

            half4 Frag() : SV_Target
            {
                clip(_Fade - 0.01);
                return half4(_OutlineColor.rgb * _Fade, 1);
            }
            ENDHLSL
        }
    }
}
