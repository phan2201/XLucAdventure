#ifndef XLUC_PBR_INCLUDED
#define XLUC_PBR_INCLUDED
// Gạch, gỉ, xước tính thẳng trong shader, không cần thêm ảnh. Cần XLucChung.hlsl (XLucNhieu, XLucBam).
// _Gach, _Gi, _Xuoc: 0..1, chỉnh theo từng vật liệu.

float XLucTang(float2 p) { return XLucNhieu(p) * 0.55 + XLucNhieu(p * 2.3 + 7.1) * 0.3 + XLucNhieu(p * 5.1 + 3.7) * 0.15; }

// toạ độ mặt tường: x chạy ngang theo tường, y là chiều cao
float2 XLucToaTuong(float3 P, float3 N) { return float2(abs(N.x) > abs(N.z) ? P.z : P.x, P.y); }

// x: lõm mạch vữa 0..1, y: màu riêng từng viên
float2 XLucVienGach(float2 u)
{
    u /= float2(0.22, 0.075);
    u.x += 0.5 * frac(floor(u.y) * 0.5) * 2.0;
    float2 o = floor(u), f = frac(u);
    float2 m = smoothstep(0.0, float2(0.06, 0.16), f) * smoothstep(0.0, float2(0.06, 0.16), 1.0 - f);
    return float2(1.0 - m.x * m.y, XLucBam(o));
}

void XLucGach(float3 P, float xa, half k, inout half3 mau, inout float3 N, inout half nham)
{
    half gan = k * saturate(1.0 - xa / 45.0) * (1.0 - smoothstep(0.35, 0.6, abs(N.y)));
    if (gan < 0.01) return;
    float2 u = XLucToaTuong(P, N);
    float2 g = XLucVienGach(u);
    const float e = 0.006;
    float2 dg = float2(XLucVienGach(u + float2(e, 0)).x - g.x, XLucVienGach(u + float2(0, e)).x - g.x);
    float3 T = abs(N.x) > abs(N.z) ? float3(0, 0, 1) : float3(1, 0, 0);
    // vữa tróc lộ gạch từng mảng
    half troc = smoothstep(0.54, 0.62, XLucTang(u * 0.55));
    half3 gach = half3(0.42, 0.16, 0.095) * (0.72 + 0.5 * g.y);
    mau = lerp(mau, lerp(gach, half3(0.44, 0.41, 0.37), g.x), troc * gan);
    N = normalize(N + (T * dg.x + float3(0, 1, 0) * dg.y) * 1.1 * troc * gan);
    nham = lerp(nham, 0.92, troc * gan);
}

void XLucGi(float3 P, half k, inout half3 mau, inout half nham, inout half kim)
{
    if (k < 0.01) return;
    float2 u = float2(P.x + P.z, P.y);
    half n = XLucTang(u * 1.9), chay = XLucNhieu(float2(u.x * 9.0, u.y * 0.7));      // vệt chảy dọc xuống
    half g = smoothstep(0.62, 0.78, n * 0.72 + chay * 0.42) * k;
    mau = lerp(mau, lerp(half3(0.23, 0.085, 0.03), half3(0.42, 0.19, 0.07), XLucNhieu(u * 14.0)), g);
    nham = lerp(nham, 0.95, g); kim *= 1.0 - g;
}

// toạ độ theo vật (positionOS) để vết xước dính theo xe lúc chạy
void XLucXuoc(float3 Q, half k, inout half3 mau, inout half nham)
{
    if (k < 0.01) return;
    half x = 0;
    [unroll] for (int i = 0; i < 3; i++)
    {
        float a = 0.5 + i * 1.07, s, c; sincos(a, s, c);
        float2 u = float2(Q.z * c - Q.y * s, Q.z * s + Q.y * c) * float2(2.2, 34.0) + i * 17.3 + Q.x * 0.6;
        float2 o = floor(u), f = frac(u); float h = XLucBam(o);
        x = max(x, step(0.93, h) * smoothstep(0.5, 0.42, abs(f.y - 0.5) * (1.0 + 7.0 * frac(h * 91.7))) * smoothstep(0.0, 0.25, f.x) * smoothstep(1.0, 0.6, f.x));
    }
    half bui = smoothstep(0.45, 0.75, XLucTang(Q.zy * 3.1)) * saturate(0.75 - Q.y) * 0.8;     // bùn khô ở phần thấp
    mau = lerp(mau, half3(0.60, 0.59, 0.57), x * k * 0.75);
    mau = lerp(mau, half3(0.27, 0.19, 0.125), bui * k);
    nham = lerp(nham, 0.9, saturate(bui + x * 0.4) * k);
}
#endif
