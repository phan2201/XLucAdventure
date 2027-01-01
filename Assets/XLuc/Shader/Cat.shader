Shader "XLuc/Cat"
{
    // Bãi cát tràn: độ phủ nằm trong alpha của đỉnh, mép tan dần theo hạt
    Properties
    {
        [NoScaleOffset] _ChiTiet("Ảnh hạt", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-80" "RenderType" = "Transparent" }
        Pass
        {
            Name "Cat"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Offset -2, -2
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "VatDuong.hlsl"
            TEXTURE2D(_ChiTiet);
            SAMPLER(sampler_ChiTiet);
            struct Vao { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct Ra { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float phu : TEXCOORD2; };
            Ra Vert(Vao i)
            {
                Ra o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.phu = i.c.a;
                return o;
            }
            float Gon(float2 p) { return sin(p.x * 9.0 + p.y * 15.0 + XLucNhieu(p * 1.9) * 7.0) * 0.5 + XLucNhieu(p * 7.0); }
            half4 Frag(Ra i) : SV_Target
            {
                float2 q = i.w.xz;
                half hat = dot(SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, q * 0.9).rgb, 0.333), nho = XLucNhieu(q * 31.0), to = XLucNhieu(q * 1.6);
                half a = smoothstep(0.10, 0.34, i.phu + (to - 0.5) * 0.30 + (nho - 0.5) * 0.34 * saturate(1.6 - i.phu * 1.6));
                clip(a - 0.01);
                float xa = distance(i.w, _WorldSpaceCameraPos), e = 0.03, g = Gon(q);
                half manh = 0.16 * saturate(1.0 - xa / 45.0) * saturate(i.phu * 1.4);
                half3 N = normalize(normalize(i.n) + half3(g - Gon(q + float2(e, 0)), 0, g - Gon(q + float2(0, e))) * manh);
                half uot = _XLucTroiTiet.x;
                half3 mau = half3(0.86, 0.615, 0.335) * (0.62 + 0.75 * hat + 0.28 * (nho - 0.5)) * lerp(0.88, 1.08, to) * lerp(1.0, 0.58, uot);
                half3 c = XLucChieu(mau, lerp(0.95, 0.6, uot), N, i.w, lerp(0.8, 1.0, a), 1);
                return half4(XLucSuongMu(c, i.w), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}