// Frontline/Toon - 3D dunya spec'i (9 Aralik 2026) bolum 4.
// El yazimi URP HLSL. Tek paylasilan malzeme: palet dokusu (64x1, Point),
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
        // Yuruyus (UV1.x parca kimligi, UV1.y mentese yuksekligi; bkz. units.py).
        // x = adim sikligi (rad / dunya birimi), y = bacak/kol genligi (rad),
        // z = kanat hizi (rad/s), w = kanat genligi (rad). UV1'i olmayan
        // modellerde (kule, agac...) parca kimligi 0'dir: hicbir sey oynamaz.
        _Walk ("Yuruyus: adim sikligi, bacak genligi, kanat hizi, kanat genligi", Vector) = (11.5, 0.7, 20, 0.6)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "FrontlineFog.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _OutlineColor;
            float4 _BandEdges;
            float4 _BandLevels;
            float4 _Walk;
        CBUFFER_END

        // Prosedurel yuruyus (kemik YOK). Faz, birligin ZEMINDE KAT ETTIGI
        // MESAFEDEN gelir (burun yonune izdusum): durunca bacaklar durur,
        // Zaman Bozulmasi'nda birlik yavaslayinca adim da gozle yavaslar.
        // Uzayda Unity cercevesi: burun -Y, yukari -Z, mentese z = -UV1.y.
        // Dallanmasiz: parca kimligi step maskeleriyle ayrilir.
        float3 WalkAnimate(float3 p, float2 uv1)
        {
            float id = uv1.x;
            float legA = step(0.5, id) * step(id, 1.5);
            float legB = step(1.5, id) * step(id, 2.5);
            float wing = step(2.5, id) * step(id, 3.5);
            float arm  = step(3.5, id) * step(id, 4.5);
            float flag = step(4.5, id) * step(id, 5.5);   // 5 = bayrak
            float tent = step(5.5, id) * step(id, 6.5);  // 6 = duman / cadir (ruzgar)
            float bugA = step(6.5, id) * step(id, 7.5);  // 7-8 = bocek bacagi (ucayak)
            float bugB = step(7.5, id);
            float zh = -uv1.y;

            float2 fwd = -normalize(float2(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11) + float2(1e-5, 0));
            float2 origin = float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13);
            float sg = sin(dot(origin, fwd) * _Walk.x);
            float side = step(0.0, p.x) * 2.0 - 1.0;

            // Bacak / kol: X ekseni etrafinda (mentese y = 0, z = zh).
            float a = ((legA - legB) * sg - arm * sg * side * 0.7) * _Walk.y;
            float ca = cos(a), sa = sin(a);
            float dy = p.y, dz = p.z - zh;
            float3 q = p;
            q.y = dy * ca - dz * sa;
            q.z = dy * sa + dz * ca + zh;

            // Kanat: Y ekseni etrafinda cirpma; iki kanat ayni anda yukari.
            float flap = sin(_Time.y * _Walk.z + origin.x * 3.1 + origin.y * 1.7);
            float w = wing * flap * _Walk.w * side;
            float cw = cos(w), sw = sin(w);
            float dx = p.x, dzw = p.z - zh;
            float3 r = q;
            r.x = lerp(q.x, dx * cw + dzw * sw, wing);
            r.z = lerp(q.z, -dx * sw + dzw * cw + zh, wing);
            // Bayrak: dalgalanma; cadir: yukseklikle artan hafif ruzgar salinimi.
            float h = saturate(-(p.z) - uv1.y);
            r.y += flag * sin(_Time.y * 5.0 + (p.x + p.y) * 6.0 + origin.x) * 0.03;
            // Bocek bacagi: kok sabit, ayak one-arkaya suruklenir ve one giderken kalkar.
            float cg = cos(dot(origin, fwd) * _Walk.x);
            float bug = bugA - bugB;
            float reach = saturate(1.0 + p.z / max(uv1.y, 0.05));
            r.y -= bug * sg * reach * 0.075;
            r.z -= (bugA + bugB) * saturate(bug * cg) * reach * 0.07;
            r.x += tent * sin(_Time.y * 1.6 + p.y * 3.0 + origin.x * 0.7) * 0.04 * h;
            return r;
        }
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
                float2 uv1        : TEXCOORD1;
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
                VertexPositionInputs p = GetVertexPositionInputs(WalkAnimate(input.positionOS.xyz, input.uv1));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = FL_FogFactor(p.positionCS.z);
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

                color = FL_MixFog(color, input.fogFactor);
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
                float2 uv1        : TEXCOORD1;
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
                float3 positionWS = TransformObjectToWorld(WalkAnimate(input.positionOS.xyz, input.uv1));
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
                float2 uv1        : TEXCOORD1;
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
                o.positionCS = TransformObjectToHClip(WalkAnimate(input.positionOS.xyz, input.uv1));
                return o;
            }

            float DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
