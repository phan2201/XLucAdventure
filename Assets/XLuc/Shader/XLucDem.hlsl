#ifndef XLUC_DEM_INCLUDED
#define XLUC_DEM_INCLUDED
// Đèn ban đêm: đèn đường, đèn lồng, biển hiệu, đèn xe. DemPho.cs gom các ngọn gần nhất rồi đưa qua đây mỗi khung.
#define XLUC_NHIEU_DEN 40
float4 _XLucDenP[XLUC_NHIEU_DEN];      // xyz: chỗ đặt, w: 1 / tầm chiếu bình phương
float4 _XLucDenM[XLUC_NHIEU_DEN];      // rgb: màu, w: 1 là đèn rọi xuống, 0 là toả đều
float4 _XLucPhaP, _XLucPhaH;           // đèn pha xe mình: chỗ đặt và độ mạnh, hướng rọi
float _XLucSoDen;

// Độ sáng tới điểm P từ ngọn đèn i, trả về hướng tới đèn
float3 XLucMotDen(int i, float3 P, out float3 L)
{
    float3 v = _XLucDenP[i].xyz - P;
    float d2 = dot(v, v), k = d2 * _XLucDenP[i].w;
    L = v * rsqrt(max(d2, 1e-4));
    if (k >= 1.0) return 0;
    k = 1.0 - k * k;
    return _XLucDenM[i].rgb * (k * k / (1.0 + d2 * 0.05) * lerp(1.0, saturate(L.y * 1.5 - 0.15), _XLucDenM[i].w));
}

float3 XLucDenPha(float3 P, out float3 L)
{
    float3 v = _XLucPhaP.xyz - P;
    float d = max(length(v), 0.1);
    L = v / d;
    float c = dot(-L, _XLucPhaH.xyz);
    return float3(1.0, 0.84, 0.62) * (_XLucPhaP.w * (smoothstep(0.80, 0.985, c) * 0.85 + smoothstep(0.97, 0.998, c) * 0.9) * saturate(1.0 - d / 75.0) * 14.0 / (10.0 + d * d * 0.05));
}

// Ánh sáng không cần mặt phẳng (khói, hạt)
float3 XLucDenKhoi(float3 P)
{
    float3 c = 0, L;
    if (_XLucDem < 0.01) return c;
    [loop] for (int i = 0; i < (int)_XLucSoDen; i++) c += XLucMotDen(i, P, L);
    return (c + XLucDenPha(P, L) * 0.5) * 0.30;
}

#ifdef UNIVERSAL_BRDF_INCLUDED
half3 XLucChieuDem(BRDFData b, half3 N, float3 P, half3 V)
{
    float3 c = 0, L;
    if (_XLucDem < 0.01) return c;
    [loop] for (int i = 0; i < (int)_XLucSoDen; i++)
    {
        float3 s = XLucMotDen(i, P, L);
        if (s.r + s.g + s.b < 0.002) continue;
        c += min(DirectBRDF(b, N, L, V), 9.0) * s * saturate(dot(N, L));
    }
    float3 p = XLucDenPha(P, L);
    c += min(DirectBRDF(b, N, L, V), 6.0) * p * saturate(dot(N, L) * 1.4 + 0.10);
    return c;
}
#endif
#endif