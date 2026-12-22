// Frontline/Water - opak, kontursuz su (spec bolum 3). Derinlik rengi
// vertex color'dan gelir; hafif parilti dunya konumundan hesaplanir
// (kose kopugu/dalga bandi). Saydamlik yok: overdraw maliyeti yok.
Shader "Frontline/Water"
{
    Properties
    {
        _Glint ("Parilti siddeti", Range(0, 0.3)) = 0.10
        _GlintSpeed ("Parilti hizi", Range(0, 3)) = 0.6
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FrontlineFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Glint;
                float _GlintSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color      : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.color = input.color;
                o.fogFactor = FL_FogFactor(p.positionCS.z);
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _GlintSpeed;
                float w = sin(input.positionWS.x * 2.3 + t) + sin(input.positionWS.y * 1.9 - t * 1.3)
                        + sin((input.positionWS.x + input.positionWS.y) * 3.1 + t * 0.7);
                // Iki kademeli parilti: toon hissi, yumusak gradyan yok.
                float glint = step(1.6, w);
                float3 color = input.color.rgb * (1.0 + glint * _Glint);
                // Akintiyla kayan ince, kirik kopuk cizgileri (tepeden bakista su okunur).
                float2 q = input.positionWS.xy;
                float line1 = sin(q.y * 5.2 + sin(q.x * 1.3 + t) * 1.2 + t * 0.5);
                float gate = sin(q.x * 1.9 - t * 1.6 + sin(q.y * 2.1) * 2.0);
                color = lerp(color, float3(0.88, 0.96, 0.97), step(0.955, line1) * step(0.35, gate) * 0.65);
                color = FL_MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
