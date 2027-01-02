#ifndef XLUC_CHUNG_INCLUDED
#define XLUC_CHUNG_INCLUDED

// Dùng chung cho trời, nước và cảnh vật: ảnh trời, sương sớm, nhiễu.
TEXTURE2D(_XLucTroi);
SAMPLER(sampler_XLucTroi);
float4 _XLucHuongTroi;   // hướng nhìn tới mặt trời
float4 _XLucTroiTiet;    // x: mặt đường ướt, y: sương dày, z: mây xám, w: mưa đang rơi (tất cả 0..1)
float _XLucChop;         // chớp loé
float _XLucDem;          // 1 là ban đêm

#define XLUC_CHAN_TROI 0.2165   // dòng chân trời trong ảnh trời
#define XLUC_GOC_NANG  -0.2     // góc đặt tâm ảnh trời

static const float3 XLUC_SUONG = float3(0.620, 0.366, 0.337);
static const float3 XLUC_SUONG_NANG = float3(1.05, 0.56, 0.29);

float3 XLucHuongTroi()
{
    // chưa chạy game (đang dựng cảnh) thì dùng hướng mặc định
    return dot(_XLucHuongTroi.xyz, _XLucHuongTroi.xyz) > 0.1 ? normalize(_XLucHuongTroi.xyz) : normalize(float3(-0.3051, 0.082, 0.9523));
}

// Màu sương theo hướng nhìn, đổi theo thời tiết
float3 XLucMauSuong(float3 n)
{
    float s = saturate(dot(n, XLucHuongTroi())), sg = _XLucTroiTiet.y, may = _XLucTroiTiet.z;
    float3 f = lerp(XLUC_SUONG, XLUC_SUONG_NANG, pow(s, 6.0) * 0.7);
    f = lerp(f, lerp(float3(0.66, 0.53, 0.47), float3(0.98, 0.70, 0.48), pow(s, 4.0)), sg);
    f = lerp(f, float3(0.225, 0.250, 0.285), may);
    return lerp(f, float3(0.085, 0.056, 0.082), _XLucDem) + _XLucChop * 0.45;
}

float3 XLucTroi(float3 d, float them)
{
    float a = atan2(d.x, d.z) - XLUC_GOC_NANG;
    a -= 6.2831853 * floor(a / 6.2831853 + 0.5);
    // ảnh trời lặp soi gương không khớp trọn một vòng: gần sau lưng mặt trời thì hoà hai mép cho khỏi hở đường nối
    float2 u = 0.5 + float2(a, a - 6.2831853 * sign(a)) / 2.3;
    u = u - 2.0 * floor(u * 0.5);
    u = 1.0 - abs(u - 1.0);
    float noi = 0.5 * smoothstep(2.3, 3.1415927, abs(a));
    float e = asin(clamp(d.y, -1.0, 1.0));
    float v = min(XLUC_CHAN_TROI + them + max(e, -0.02) / 1.02, 0.985);
    float3 c = SAMPLE_TEXTURE2D_LOD(_XLucTroi, sampler_XLucTroi, float2(u.x, v), 0).rgb;
    if (noi > 0.0) c = lerp(c, SAMPLE_TEXTURE2D_LOD(_XLucTroi, sampler_XLucTroi, float2(u.y, v), 0).rgb, noi);
    c = lerp(c, float3(0.107, 0.188, 0.393), smoothstep(0.75, 1.4, e) * 0.6);
    float sang = dot(c, float3(0.3, 0.5, 0.2));
    c = lerp(c, lerp(0.15, 0.36, saturate(sang * 0.9)) * float3(0.91, 0.98, 1.10) + _XLucChop * 0.8, _XLucTroiTiet.z);
    // đêm: mây ửng tím nâu vì đèn phố hắt lên
    c = lerp(c, lerp(float3(0.150, 0.092, 0.118), float3(0.030, 0.024, 0.050), smoothstep(-0.05, 0.75, e)) * (0.45 + 1.1 * saturate(sang)), _XLucDem);
    return lerp(c, XLucMauSuong(d), max(_XLucTroiTiet.y * exp(-max(e, 0.0) * 4.5), _XLucTroiTiet.z * 0.8 * exp(-max(e, 0.0) * 14.0)));
}

float XLucBam(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float XLucNhieu(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(XLucBam(i), XLucBam(i + float2(1, 0)), f.x),
                lerp(XLucBam(i + float2(0, 1)), XLucBam(i + float2(1, 1)), f.x), f.y);
}

// Vết nứt: đường ranh giữa các mảnh
float XLucNut(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float a = 9.0, b = 9.0;
    [unroll] for (int y = -1; y <= 1; y++)
        [unroll] for (int x = -1; x <= 1; x++)
        {
            float2 o = float2(x, y), h = float2(XLucBam(i + o), XLucBam(i + o + 17.3));
            float2 r = o + h - f;
            float d = dot(r, r);
            if (d < a) { b = a; a = d; } else if (d < b) b = d;
        }
    return smoothstep(0.055, 0.008, sqrt(b) - sqrt(a));
}

// Gợn tròn do hạt mưa, trả về độ lệch pháp tuyến
float3 XLucGonMua(float2 p, float t)
{
    float2 g = 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float2 q = p * (k ? 5.9 : 3.7) + k * 13.7, i = floor(q), f = frac(q) - 0.5;
        float h = XLucBam(i + 2.1), n = floor(t * 1.5 + h), u = frac(t * 1.5 + h);
        float2 r = f - (float2(XLucBam(i + n * 0.37), XLucBam(i + n * 0.71 + 4.0)) - 0.5) * 0.45;
        float d = length(r), x = (d - u * 0.34) * 24.0;
        g += r / max(d, 1e-3) * sin(clamp(x, -3.1416, 3.1416)) * (1.0 - u) * step(d, 0.48);
    }
    return float3(g.x, 0, g.y);
}

// Sương sớm: dày ở chỗ thấp, ửng cam về phía mặt trời
float3 XLucSuongMu(float3 c, float3 posWS)
{
    float3 v = posWS - _WorldSpaceCameraPos;
    float d = length(v);
    float3 n = v / max(d, 1e-3);
    float3 f = XLucMauSuong(n);
    float day = max(_XLucTroiTiet.y, _XLucTroiTiet.z * 0.28);
    float k = 1.0 - exp(-max(d - lerp(30.0, 12.0, day), 0.0) * lerp(0.00125, 0.0125, day));
    float thap = (1.0 - exp(-max(d - 12.0, 0.0) * 0.0065)) * exp(-max(posWS.y, 0.0) * 0.45) * 0.30;
    return lerp(c, f, saturate(k + thap * (1.0 - k)));
}
#endif
