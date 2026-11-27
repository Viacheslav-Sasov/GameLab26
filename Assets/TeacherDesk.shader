Shader "GameLab26/Teacher Desk"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BootSpinner ("Boot spinner", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _BootSpinner;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half shade : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 screenPoint : TEXCOORD2;
            };

            float4 _TeacherDeskPowerGlow;
            float _TeacherDeskBootElapsed;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.screenPoint = input.positionOS.xy * float2(0.956 / 0.504, 1.0);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.shade = 0.68h + 0.32h * saturate(dot(normal, half3(-0.31h, 0.86h, -0.4h)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_BootSpinner > 0.5)
                {
                    half intensity = 0.0h;
                    float edge = max(fwidth(input.screenPoint.y), fwidth(input.screenPoint.x));
                    [unroll]
                    for (int i = 0; i < 11; i++)
                    {
                        float angle = -_TeacherDeskBootElapsed * 5.8 + i * (TWO_PI / 12.0);
                        float2 center = float2(cos(angle), sin(angle)) * 0.072;
                        float distanceToDot = length(input.screenPoint - center);
                        half dotMask = 1.0h - smoothstep(0.009 - edge, 0.009 + edge, distanceToDot);
                        intensity = max(intensity, dotMask * lerp(0.09h, 0.88h, i / 10.0h));
                    }
                    return half4(intensity, intensity, intensity, 1.0h);
                }
                half glow = saturate(1.0h - distance(input.positionWS, _TeacherDeskPowerGlow.xyz) * 6.7h);
                half3 spill = half3(1.0h, 0.035h, 0.018h) * glow * glow * _TeacherDeskPowerGlow.w;
                return half4(_BaseColor.rgb * input.shade + spill, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
