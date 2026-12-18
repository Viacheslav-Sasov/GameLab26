Shader "GameLab26/Classroom"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [Enum(Mesh,0,Wallpaper,1,Floor,2,Desk,3,SideDesk,4,Ceiling,5)] _Mapping ("Texture projection", Float) = 0
        _Fill ("Additional fill", Range(0,1)) = 0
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
            #pragma multi_compile _ LIGHTMAP_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _Mapping;
                half _Fill;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half shade : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half highlight : TEXCOORD2;
                half horizontal : TEXCOORD4;
                #ifdef LIGHTMAP_ON
                    float2 lightmapUV : TEXCOORD3;
                #endif
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half3 normal = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.horizontal = abs(normal.y);
                half3 viewDir = normalize(_WorldSpaceCameraPos.xyz - positionWS);
                half3 keyDir = normalize(half3(-0.32h, 0.82h, -0.47h));
                half key = saturate(abs(dot(normal, keyDir)));
                half fill = saturate(abs(dot(normal, normalize(half3(0.32h, 0.52h, 0.62h)))));
                half3 halfDir = normalize(keyDir + viewDir);
                half spec = pow(saturate(abs(dot(normal, halfDir))), 36.0h);
                half rim = pow(1.0h - saturate(abs(dot(normal, viewDir))), 3.0h);
                output.shade = 0.68h + 0.24h * key + 0.08h * fill;
                output.highlight = spec * 0.10h + rim * 0.055h;
                float2 uv = input.uv;
                if (_Mapping == 1)
                    uv = float2(abs(normal.x) > abs(normal.z) ? positionWS.z : positionWS.x, positionWS.y);
                if (_Mapping == 2)
                    uv = positionWS.zx;
                if (_Mapping >= 3)
                {
                    float2 top = _Mapping == 4 ? positionWS.zx : positionWS.xz;
                    float2 side = float2(abs(normal.x) > abs(normal.z) ? positionWS.z : positionWS.x, positionWS.y);
                    uv = abs(normal.y) > 0.7h ? top : side;
                }
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                return output;
            }

            half3 OakFloor(float2 uv)
            {
                // Offset the joints and sample a single strip of grain per board.
                float2 grid = uv * float2(1.45, 11.0);
                float2 board = grid;
                board.x += frac(floor(board.y) * 0.618034);
                float2 cell = floor(board);
                float2 local = frac(board);
                float seed = frac(sin(dot(cell, float2(12.9898, 78.233))) * 4375.5453);
                float2 grainUV = float2(local.x * 0.82 + seed * 0.16, (local.y - 0.5) * 0.048 + 0.12 + floor(seed * 8) * 0.1);
                float2 scale = float2(0.82, 0.048);
                half3 wood = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, grainUV, ddx(grid) * scale, ddy(grid) * scale).rgb;
                float2 edge = min(local, 1 - local);
                float2 pixel = max(fwidth(grid), 0.0001);
                float2 joint = saturate(1 - edge / pixel) * saturate(float2(0.0016, 0.012) / pixel);
                return wood * (0.94 + 0.12 * seed) * (1 - 0.31 * max(joint.x, joint.y));
            }

            half3 AcousticPanel(float2 uv)
            {
                half3 pores = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 1.45).rgb;
                half tone = saturate(0.77h + 4.5h * (dot(pores, half3(0.3h, 0.6h, 0.1h)) - 0.14h));
                float2 edge = abs(frac(uv + 0.5) - 0.5);
                float2 pixel = max(fwidth(uv), 0.0001);
                float2 rail = saturate((0.017 - edge) / pixel + 0.5);
                float2 seam = saturate((0.024 - edge) / pixel + 0.5);
                half3 panel = lerp(tone.xxx, half3(0.17, 0.18, 0.19), max(seam.x, seam.y));
                return lerp(panel, half3(0.57, 0.59, 0.61), max(rail.x, rail.y));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 surface;
                if (_Mapping == 5)
                    surface = lerp(half3(0.73, 0.74, 0.75), AcousticPanel(input.uv), step(0.7h, input.horizontal));
                else if (_Mapping == 2)
                    surface = OakFloor(input.uv);
                else
                    surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 albedo = surface * _BaseColor.rgb;
                #ifdef LIGHTMAP_ON
                    // The classroom uses non-directional lightmaps. Keep a little fill on thin surfaces.
                    half3 irradiance = SampleLightmap(input.lightmapUV, half3(0, 1, 0));
                    half3 lit = albedo.rgb * (0.22h + 1.45h * irradiance);
                #else
                    half3 lit = albedo.rgb * input.shade;
                #endif
                lit += albedo.rgb * _Fill + half3(0.010h, 0.010h, 0.011h);
                lit += input.highlight * half3(1.0h, 0.98h, 0.95h);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/Meta"
    }
}
