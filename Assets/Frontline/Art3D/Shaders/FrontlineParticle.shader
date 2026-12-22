// Frontline/Particle - butun patlama ve hava parcaciklari icin tek, dokusuz shader.
// Bicim _Shape ile secilir; saydamlik yerine COZULME kullanilir (duman kenardan
// yenir), boylece toon gorunum korunur. Dallanma yok, doku ornekleme yok: ucuz.
//   0 duman lobu   1 sok halkasi   2 kivilcim   3 kirik parca   4 yumusak isik/sis
Shader "Frontline/Particle"
{
    Properties
    {
        _Shape ("Bicim", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape;
                float _ZTest;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : TEXCOORD0; float3 uv : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = float3(i.uv * 2.0 - 1.0, 0.0);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy;
                float r = length(p);
                float a = atan2(p.y, p.x);
                float aa = fwidth(r) + 0.004;
                float life = i.color.a;                       // 1 -> 0 cozulme
                // 0: loblu duman; omru azaldikca ortadan ve kenardan yenir
                float lobe = 0.88 + 0.035 * sin(a * 5.0 + 0.6) + 0.045 * sin(a * 3.0 - 1.1);
                // Omrun son ucte birinde ORTADAN disari dogru delinir (duman simidi gibi dagilir).
                float gone = saturate((0.62 - life) / 0.62);
                // Delik parcanin bir yanindan buyur: hilal kalir, duzgun simit olmaz.
                float bite = length(p - float2(0.30, 0.22)) - gone * 1.35;
                float hole = smoothstep(-aa, aa, bite);
                float puff = smoothstep(aa, -aa, r - lobe) * hole;
                // Golge ES MERKEZLI: parca dondugunde isik yonu bozulmaz.
                float shade = lerp(1.10, 0.84, step(lobe - 0.20, r));
                shade = lerp(shade, 1.0, step(0.42, r) * step(r, lobe - 0.20));
                // 1: halka; omurle incelir
                float w = 0.02 + 0.09 * life * life;
                float ring = smoothstep(aa, -aa, abs(r - (0.98 - w)) - w) * saturate(life * 1.2) * 0.85;
                // 2: iki ucu sivri kivilcim
                float spark = smoothstep(0.10, 0.0, abs(p.x) - 0.55 * (1.0 - abs(p.y)) ) * step(0.02, life);
                // 3: koseli kirik parca
                float chip = smoothstep(aa, -aa, max(max(abs(p.x) * 1.05, abs(p.y)), abs(p.x + p.y) * 0.72) - 0.72) * step(0.05, life);
                // 4: yumusak
                float soft = saturate(1.0 - r); soft = soft * soft * (3.0 - 2.0 * soft) * life;

                float s0 = step(_Shape, 0.5);
                float s1 = step(0.5, _Shape) * step(_Shape, 1.5);
                float s2 = step(1.5, _Shape) * step(_Shape, 2.5);
                float s3 = step(2.5, _Shape) * step(_Shape, 3.5);
                float s4 = step(3.5, _Shape);
                float alpha = puff * s0 + ring * s1 + spark * s2 + chip * s3 + soft * s4;
                float3 rgb = i.color.rgb * lerp(1.0, shade, s0);
                return float4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
