// Frontline/Toon - 3D dunya spec'i (9 Aralik 2026) bolum 4.
// El yazimi URP HLSL. Tek paylasilan malzeme: palet dokusu (32x1, Point),
// 4 bantli isik rampasi, golge alma, sis, kontur bayragi.
//
// KONTUR: Blender'da gomulu ters govde (inverted hull). Kabugun vertex color
// ALFASI 0'dir; bu shader alfa 0'i ISIKSIZ _OutlineColor ile boyar. Kabugun
// yuzleri terstir, bu yuzden Cull Back yeterlidir: govdenin DISINDA kalan
// kisim kameraya bakar. Ek draw call yok.
//
// SRP Batcher: butun malzeme ozellikleri UnityPerMaterial icinde, MPB yok.
// Anahtar kelime: yalnizca URP'nin standart golge/sis varyantlari.
Shader "Frontline/Toon"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Palet dokusu (Point, mip yok)", 2D) = "white" {}
        _OutlineColor ("Kontur rengi (palet: outline)", Color) = (0.106, 0.114, 0.129, 1)
        // Esikler: N.L * golge bu degerleri gecince bir ust banda cikilir.
        _BandEdges ("Bant esikleri (b2, b3, b4)", Vector) = (0.30, 0.62, 0.93, 0)
        // Dort bandin parlakligi (Blender onizleme rampasiyla ayni).
        _BandLevels ("Bant parlakliklari", Vector) = (0.50, 0.74, 1.00, 1.22)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _OutlineColor;
            float4 _BandEdges;
            float4 _BandLevels;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float  outline    : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.outline = input.color.a < 0.5 ? 1.0 : 0.0;
                return o;
            }

            // Dallanmasiz: step ile dort kademe (Intel surucu derleyicisi
            // dallanmali/half kodda coktu ve gurultu uretti, bu yuzden float).
            float Bands(float lit)
            {
                return _BandLevels.x
                    + step(_BandEdges.x, lit) * (_BandLevels.y - _BandLevels.x)
                    + step(_BandEdges.y, lit) * (_BandLevels.z - _BandLevels.y)
                    + step(_BandEdges.z, lit) * (_BandLevels.w - _BandLevels.z);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 albedo = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, input.uv, 0).rgb;
                float3 n = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                float lit = saturate(dot(n, light.direction)) * light.shadowAttenuation;
                float3 shaded = albedo * light.color * Bands(lit);

                // Kontur kabugu (vertex color alfa 0): isiksiz, koyu. Dallanmasiz.
                float3 color = lerp(shaded, _OutlineColor.rgb, input.outline);

                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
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
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = positionCS;
                return o;
            }

            float4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            float DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
