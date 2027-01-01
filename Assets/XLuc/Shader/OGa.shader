Shader "XLuc/OGa"
{
    // Ổ gà lõm thật: dò tia xuống lòng hố trong shader, có vách nhựa vỡ, đá dăm, nước đọng và bóng tự đổ
    Properties
    {
        [NoScaleOffset] _XLucTroi("Ảnh trời", 2D) = "white" {}
        [NoScaleOffset] _ChiTiet("Ảnh hạt đá", 2D) = "gray" {}
        _Sau("Độ sâu (m)", Range(0.05, 0.5)) = 0.24
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" }
        Pass
        {
            Name "OGa"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -3, -3
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "VatDuong.hlsl"
            TEXTURE2D(_ChiTiet);
            SAMPLER(sampler_ChiTiet);
            CBUFFER_START(UnityPerMaterial)
                float _Sau;
            CBUFFER_END
            struct Vao { float4 p : POSITION; };
            struct Ra { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 v : TEXCOORD1; float hat : TEXCOORD2; };

            Ra Vert(Vao i)
            {
                Ra o;
                o.v = i.p.xyz;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                float3 g = TransformObjectToWorld(float3(0, 0, 0));
                o.hat = frac(g.x * 0.713 + g.z * 0.391) * 40.0;
                return o;
            }

            // khoảng cách kiểu elip tới tâm hố, 1 là mép
            float Mep(float2 p, float h)
            {
                return length(p / float2(0.66, 0.98)) + (XLucNhieu(p * 2.6 + h) - 0.5) * 0.52 + (XLucNhieu(p * 8.5 + h) - 0.5) * 0.15;
            }
            float Lom(float2 p, float h)
            {
                float d = saturate((1.0 - Mep(p, h)) / 0.30);
                return d * d * (3.0 - 2.0 * d) * (0.80 + 0.20 * XLucNhieu(p * 11.0 + h)) * _Sau;
            }

            half4 Frag(Ra i) : SV_Target
            {
                float3 mat = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 tia = normalize(i.v - mat);
                float h = i.hat;
                float2 p = i.v.xz;
                float r0 = Mep(p, h);
                float bac = _Sau / 22.0, y = 0;
                // mỗi bước hạ một nấc sâu; nhìn xiên quá thì chặn lại để tia không chạy khỏi hố
                float2 ngang = tia.xz / max(-tia.y, 0.045) * bac;
                float s = Lom(p, h);
                [loop] for (int k = 0; k < 22 && y < s; k++) { p += ngang; y += bac; s = Lom(p, h); }
                [unroll] for (int j = 1; j <= 4; j++) { float b = exp2(-j) * (y < s ? 1.0 : -1.0); p += ngang * b; y += bac * b; s = Lom(p, h); }

                float r = Mep(p, h), e = 0.02;
                float3 N = normalize(float3(Lom(p + float2(e, 0), h) - Lom(p - float2(e, 0), h), 2.0 * e, Lom(p + float2(0, e), h) - Lom(p - float2(0, e), h)));
                float3 Nw = TransformObjectToWorldNormal(N);
                half hat = dot(SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, p * 1.7 + h).rgb, 0.333), nho = XLucNhieu(p * 23.0 + h);
                half trong = smoothstep(1.03, 0.97, r), u = saturate(s / _Sau);

                // lớp nhựa sẫm trên mặt, dưới là cấp phối đá sáng màu, đáy đất nâu
                half3 mau = lerp(half3(0.055, 0.050, 0.047), half3(0.40, 0.32, 0.235) * (0.55 + 0.9 * nho), smoothstep(0.16, 0.30, u));
                mau = lerp(mau, half3(0.215, 0.150, 0.100) * (0.7 + 0.6 * nho), smoothstep(0.62, 0.90, u));
                // vành đá dăm văng quanh miệng hố
                half vanh = smoothstep(1.85, 1.05, r0 + (nho - 0.5) * 0.9);
                mau = lerp(half3(0.46, 0.385, 0.30) * (0.35 + 0.85 * nho + 0.5 * hat), mau, trong);
                mau *= lerp(1.0, 0.62, _XLucTroiTiet.x);

                // bóng vách đổ xuống lòng hố theo hướng nắng
                float3 nang = TransformWorldToObjectDir(_MainLightPosition.xyz);
                half bong = 1;
                if (trong > 0.01)
                {
                    float2 q = p, buoc = nang.xz / max(nang.y, 0.08) * (_Sau / 9.0);
                    float cao = s;
                    [loop] for (int m = 0; m < 9; m++) { q += buoc; cao -= _Sau / 9.0; bong = min(bong, 1.0 - saturate((cao - Lom(q, h)) / 0.018)); }
                }
                float3 P = TransformObjectToWorld(float3(p.x, -s, p.y));
                half che = lerp(1.0, 0.36, u * trong);
                half3 c = XLucChieu(mau, 0.92, Nw, i.w, che, bong);

                // nước đọng ở đáy: hố nào trũng hoặc trời mưa thì có, soi màu trời nên nhìn từ xa đã thấy
                half muc = max(step(0.55, frac(h * 7.13)) * 0.55, _XLucTroiTiet.x * 0.85);
                half nuoc = smoothstep(0.0, 0.05, u - (1.0 - muc * 0.62)) * trong * step(0.05, muc);
                if (nuoc > 0.001)
                {
                    float3 Nn = normalize(float3(0, 1, 0) + XLucGonMua(i.w.xz * 1.6, _Time.y) * _XLucTroiTiet.w * 0.25 + float3(XLucNhieu(i.w.xz * 7.0 + _Time.y * 0.7) - 0.5, 0, XLucNhieu(i.w.zx * 7.0 - _Time.y * 0.6) - 0.5) * 0.025);
                    float3 V = normalize(_WorldSpaceCameraPos - i.w);
                    half f = 0.04 + 0.96 * pow(1.0 - saturate(dot(V, Nn)), 5.0);
                    float3 R = reflect(-V, Nn);
                    R.y = abs(R.y);
                    c = lerp(c, lerp(half3(0.045, 0.034, 0.022), XLucTroi(R, 0.02), saturate(f + 0.12)), nuoc);
                }
                c = XLucSuongMu(c, i.w);
                return half4(c, max(trong, vanh * (0.45 + 0.55 * step(0.52, nho)) * 0.85));
            }
            ENDHLSL
        }
    }
    FallBack Off
}