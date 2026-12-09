// Frontline/Terrain - tek prosedurel arazi mesh'i (spec bolum 3).
// Renk vertex color'dan gelir (TerrainView paletten uretir); ayni 4 bantli
// toon isik. Kesif izi AYRI sprite degil: ReconOverlay'in dokusu burada
// dunya XY'den ornekleniyor (ekstra draw call yok, cukur koridorda
// z-fighting yok). Arazi golge ATMAZ: kuzey duvari vadiyi karartmasin.
Shader "Frontline/Terrain"
{
    Properties
    {
        [NoScaleOffset] _ReconTex ("Kesif izi dokusu (RGBA)", 2D) = "black" {}
        // x,y = izgara sol-alt kose (dunya), z,w = 1/genislik, 1/yukseklik.
        _ReconRect ("Kesif izi dikdortgeni", Vector) = (0, 0, 0, 0)
        _BandEdges ("Bant esikleri (b2, b3, b4)", Vector) = (0.30, 0.62, 0.93, 0)
        _BandLevels ("Bant parlakliklari", Vector) = (0.50, 0.74, 1.00, 1.22)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            // z = 0'daki sprite'lar (ortu, kule, birlik) ile ayni derinlikte
            // titrememesi icin arazi hafifce geriye itilir.
            Offset 1, 1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FrontlineFog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_ReconTex);
            SAMPLER(sampler_ReconTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ReconRect;
                float4 _BandEdges;
                float4 _BandLevels;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.fogFactor = FL_FogFactor(p.positionCS.z);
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
                float3 n = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                float lit = saturate(dot(n, light.direction)) * light.shadowAttenuation;
                float3 color = input.color.rgb * light.color * Bands(lit);

                // Kesif izi: isiksiz, normal alfa karisimi (sprite ile ayni sonuc).
                // Dallanmasiz: izgara disinda / iz yokken alfa 0.
                float2 ruv = (input.positionWS.xy - _ReconRect.xy) * _ReconRect.zw;
                float2 inRect = step(0.0, ruv) * step(ruv, 1.0);
                float inside = inRect.x * inRect.y * step(0.000001, _ReconRect.z);
                float4 r = SAMPLE_TEXTURE2D_LOD(_ReconTex, sampler_ReconTex, ruv, 0);
                color = lerp(color, r.rgb, r.a * inside);

                color = FL_MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            float DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
