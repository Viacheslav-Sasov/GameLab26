Shader "GameLab26/Classroom"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half shade : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half highlight : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half3 normal = normalize(TransformObjectToWorldNormal(input.normalOS));
                half3 viewDir = normalize(_WorldSpaceCameraPos.xyz - positionWS);
                half3 keyDir = normalize(half3(-0.32h, 0.82h, -0.47h));
                half key = saturate(abs(dot(normal, keyDir)));
                half fill = saturate(abs(dot(normal, normalize(half3(0.32h, 0.52h, 0.62h)))));
                half3 halfDir = normalize(keyDir + viewDir);
                half spec = pow(saturate(abs(dot(normal, halfDir))), 36.0h);
                half rim = pow(1.0h - saturate(abs(dot(normal, viewDir))), 3.0h);
                output.shade = 0.68h + 0.24h * key + 0.08h * fill;
                output.highlight = spec * 0.10h + rim * 0.055h;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 lit = albedo.rgb * input.shade;
                lit += half3(0.010h, 0.010h, 0.011h);
                lit += input.highlight * half3(1.0h, 0.98h, 0.95h);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
}
