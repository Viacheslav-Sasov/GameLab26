Shader "GameLab26/PhoneTray"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }

            float Scuffs(float2 p)
            {
                float2 cell = floor(p);
                float random = frac(sin(dot(cell, float2(45.23, 71.19))) * 13841.2);
                float2 q = frac(p) - 0.5;
                float width = max(fwidth(p.y), 0.05);
                float distanceToScratch = abs(q.y + (random - 0.5) * (0.55 + q.x));
                return step(0.73, random) * saturate(1 - distanceToScratch / width) * saturate(0.09 / width)
                    * saturate(1 - abs(q.x) * 2.2);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half rim = pow(1 - saturate(abs(dot(n, view))), 3);
                float2 uv = abs(n.y) > 0.7 ? i.world.xz : float2(i.world.x + i.world.z, i.world.y);
                half wear = Scuffs(uv * float2(32, 390)) + Scuffs(float2(uv.x, uv.y + uv.x * 0.23) * float2(55, 240));
                half glint = pow(saturate(dot(reflect(-view, n), normalize(half3(0.4, 0.8, 0.3)))), 22);
                return half4(half3(0.52, 0.63, 0.68) + rim * 0.25 + glint + wear * 0.42,
                    saturate(0.105 + rim * 0.42 + glint * 0.4 + wear * 0.42));
            }
            ENDHLSL
        }
    }
}
