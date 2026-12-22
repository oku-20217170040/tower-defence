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
        [NoScaleOffset] _PathTex ("Patika uzaklik maskesi", 2D) = "black" {}
        _PathRect ("Patika maskesi dikdortgeni", Vector) = (0, 0, 0, 0)
        _PathDirt ("Patika topragi", Color) = (0.80, 0.65, 0.44, 1)
        _PathEdge ("Patika kenari", Color) = (0.56, 0.42, 0.27, 1)
        _PathRut ("Teker izi", Color) = (0.68, 0.53, 0.35, 1)
        _PathGrass ("Orta ot seridi", Color) = (0.62, 0.70, 0.37, 1)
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
            TEXTURE2D(_PathTex);
            SAMPLER(sampler_PathTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ReconRect;
                float4 _PathRect;
                float4 _PathDirt;
                float4 _PathEdge;
                float4 _PathRut;
                float4 _PathGrass;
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
                // Patika: d = kenara uzaklik (hucre, ici pozitif), hafif dalgali kenar.
                float2 w = input.positionWS.xy;
                float2 puv = (w - _PathRect.xy) * _PathRect.zw;
                float2 pin = step(0.0, puv) * step(puv, 1.0);
                float d = (SAMPLE_TEXTURE2D_LOD(_PathTex, sampler_PathTex, puv, 0).r - 0.5) * 4.0;
                float wob = sin(w.x * 5.1 + sin(w.y * 3.3) * 1.7) * sin(w.y * 4.3 + sin(w.x * 2.7) * 1.9);
                d += wob * 0.06;
                float onPath = step(0.0, d) * pin.x * pin.y * step(0.000001, _PathRect.z);
                float3 road = lerp(_PathEdge.rgb, _PathDirt.rgb, step(0.09, d));
                road = lerp(road, _PathRut.rgb, step(0.40, d) * step(d, 0.56));
                // Orta ot seridi yalnizca tek serit yolda (d ~ 1) ve kesik kesik.
                float tuft = step(0.86, d + wob * 0.05) * step(d, 1.12) * step(-0.15, sin(w.y * 2.1 + w.x * 1.3) + wob);
                road = lerp(road, _PathGrass.rgb, tuft);
                float3 ground = lerp(input.color.rgb, road, onPath);
                float3 color = ground * light.color * Bands(lit);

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
