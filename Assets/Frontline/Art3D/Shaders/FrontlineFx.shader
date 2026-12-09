// Frontline/Fx - yari saydam, isiksiz efekt yuzeyi (menzil halkasi, yavaslatma
// kubbesi, radar dalgasi). Renk ve saydamlik _Color'dan gelir; MapCamera sis
// kapaliyken de dogru calisir (MixFog sis yoksa rengi degistirmez).
// Toon shader'i opak oldugu icin kubbe birlikleri ortuyordu.
Shader "Frontline/Fx"
{
    Properties
    {
        _Color ("Renk (rgb) ve saydamlik (a)", Color) = (1, 1, 1, 0.3)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FrontlineFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.fogFactor = FL_FogFactor(p.positionCS.z);
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 rgb = FL_MixFog(_Color.rgb, input.fogFactor);
                return float4(rgb, _Color.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
