#ifndef XLUC_VATDUONG_INCLUDED
#define XLUC_VATDUONG_INCLUDED
// Phần dùng chung cho ổ gà và bãi cát: ánh sáng, bóng đổ nhận từ cảnh
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "XLucChung.hlsl"
#include "XLucDem.hlsl"

Light XLucNang(float3 P)
{
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    float4 sc = ComputeScreenPos(TransformWorldToHClip(P));
#else
    float4 sc = TransformWorldToShadowCoord(P);
#endif
    return GetMainLight(sc, P, half4(1, 1, 1, 1));
}

half3 XLucChieu(half3 mau, half nham, half3 N, float3 P, half che, half nangThem)
{
    half3 V = GetWorldSpaceNormalizeViewDir(P);
    Light L = XLucNang(P);
    BRDFData b;
    half a = 1;
    InitializeBRDFData(mau, 0, half3(0, 0, 0), 1.0 - nham, a, b);
    half3 c = GlobalIllumination(b, SampleSH(N), che, P, N, V) + XLucChieuDem(b, N, P, V) * che;
    return c + lerp(DirectBRDF(b, N, L.direction, V), b.diffuse, _XLucTroiTiet.z) * L.color * (L.distanceAttenuation * L.shadowAttenuation * nangThem) * saturate(dot(N, L.direction));
}
#endif