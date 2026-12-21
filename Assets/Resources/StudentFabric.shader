Shader "GameLab26/StudentFabric"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 view : TEXCOORD1;
                half3 tint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.normal = TransformObjectToWorldNormal(normal);
                o.view = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(position));
                o.tint = SRGBToLinear(color.rgb);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = normalize(i.view);
                half overhead = saturate(dot(n, normalize(half3(0.45, 0.88, -0.24))));
                half rim = pow(1 - saturate(dot(view, n)), 3);
                half3 light = half3(0.49, 0.48, 0.48) + 0.17 * n.y + overhead * half3(0.52, 0.49, 0.43);
                return half4(i.tint * light + (0.024 + i.tint * 0.12) * rim, 1);
            }
            ENDHLSL
        }
    }
}
