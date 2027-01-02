#ifndef XLUC_CANH_INCLUDED
#define XLUC_CANH_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "XLucChung.hlsl"
#include "XLucPBR.hlsl"
#include "XLucDem.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_ChiTiet);
SAMPLER(sampler_ChiTiet);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _Nham;
    half _Kim;
    half _Gio;
    half _Sang;
    half _Gach;
    half _Gi;
    half _Xuoc;
    half _CuaSo;
CBUFFER_END

struct Vao
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    float2 gio : TEXCOORD1;      // x: cao so với gốc cây, y: pha
    float4 mau : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Ra
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    half3 normalWS : TEXCOORD2;
    half4 mau : TEXCOORD3;
    half3 sh : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

float3 ViTri(Vao i)
{
    float3 w = TransformObjectToWorld(i.positionOS.xyz);
#if defined(_LA) || defined(_CO)
    float h = max(i.gio.x, 0.0), t = _Time.y;
    float a = (sin(t * 1.35 + i.gio.y) + 0.45 * sin(t * 3.7 + i.gio.y * 2.3)) * h * h * _Gio;
    w.x += a;
    w.z += a * 0.35;
#endif
    return w;
}

half4 MauNen(float2 uv)
{
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * half4(_BaseColor.rgb, 1);
#if defined(_ALPHATEST_ON)
    // giữ tán lá khỏi mỏng đi khi ở xa: bù độ phủ theo mip
    float2 dx = ddx(uv), dy = ddy(uv);
    float2 sz; _BaseMap.GetDimensions(sz.x, sz.y);
    float mip = max(0.0, 0.5 * log2(max(dot(dx * sz, dx * sz), dot(dy * sz, dy * sz))));
    clip(c.a * (1.0 + mip * 0.25) - _Cutoff);
#endif
    return c;
}

Ra VertChinh(Vao i)
{
    Ra o = (Ra)0;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_TRANSFER_INSTANCE_ID(i, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS = ViTri(i);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
    o.mau = i.mau;
    o.sh = SampleSHVertex(o.normalWS);
    return o;
}

half4 FragChinh(Ra i, bool mat : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
#if defined(_NHUA)
    half4 nen = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 5.0) * half4(_BaseColor.rgb, 1);   // chỉ lấy màu chung, hạt tính bên dưới
#else
    half4 nen = MauNen(i.uv);
#endif
    half3 mau = nen.rgb * i.mau.rgb;
    half3 N = normalize(i.normalWS + half3(0, 1e-3, 0));
    half nham = _Nham, kim = _Kim, che = 1;
    float3 P = i.positionWS;
    float xa = distance(P, _WorldSpaceCameraPos);

#if defined(_LA) || defined(_CO)
    N = normalize(half3(N.x * 0.35, abs(N.y) + 0.75, N.z * 0.35));   // lá: pháp tuyến hướng lên cho mềm
#else
    if (!mat) N = -N;
#endif

#if defined(_NHUA)
    // mặt nhựa: hạt đá, vệt bánh xe, chỗ vá, vết nứt, cát mép đường; trời mưa thì ướt bóng và có vũng
    // trộn hai lần lấy mẫu xoay lệch nhau để không thấy vân lặp
    float2 xoay = float2(P.x * 0.829 - P.z * 0.559, P.x * 0.559 + P.z * 0.829);
    half tron = smoothstep(0.35, 0.65, XLucNhieu(P.xz * 0.75 + 3.0));
    half3 ct = lerp(SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, P.xz * 0.53).rgb, SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, xoay * 0.47 + 0.31).rgb, tron);
    half3 ct2 = SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, xoay * 0.061 + 0.37).rgb;
    half hat = dot(ct, 0.333);
    mau *= lerp(1.0, hat / 0.30, 0.45 * saturate(1.0 - xa / 60.0)) * lerp(0.82, 1.18, XLucNhieu(P.xz * 0.13)) * lerp(1.0, dot(ct2, 0.333) / 0.30, 0.35);
    half uot = _XLucTroiTiet.x, chinh = i.mau.a;      // chinh = 1 trên đường chính, 0 ở đường nhánh
    float lech = (i.uv.x - 1.0) * 5.26, doc = i.uv.y * 5.26, mep = abs(lech);
    half nl = XLucNhieu(P.xz * 0.9);
    // hai vệt bánh mỗi làn mòn sẫm và nhẵn hơn, giữa làn bạc màu
    half vet = (exp(-pow((mep - 1.25) / 0.36, 2.0)) + exp(-pow((mep - 3.0) / 0.40, 2.0))) * chinh;
    mau *= 1.0 - 0.17 * vet * (0.55 + 0.45 * XLucNhieu(float2(lech * 1.3, doc * 0.11)));
    mau *= 1.0 + 0.07 * chinh * exp(-pow((mep - 2.1) / 0.45, 2.0));
    // chỗ vá: mảng nhựa mới sẫm màu, có đường ron
    float2 oVa = float2(lech / 2.3 + 20.0, doc / 6.5), cVa = floor(oVa), pVa = frac(oVa);
    half coVa = step(0.90, XLucBam(cVa + 3.7)) * chinh;
    float2 lVa = float2(0.10 + 0.22 * XLucBam(cVa + 9.1), 0.16 + 0.25 * XLucBam(cVa + 5.3));
    float2 trongVa = min(pVa - lVa, 1.0 - lVa - pVa) * float2(2.3, 6.5) + (nl - 0.5) * 0.06;
    half va = coVa * smoothstep(0.0, 0.04, min(trongVa.x, trongVa.y));
    half ron = coVa * smoothstep(0.07, 0.0, abs(min(trongVa.x, trongVa.y)));
    mau *= (1.0 - 0.26 * va) * (1.0 - 0.45 * ron);
    mau *= lerp(1.14, 1.0, uot);
    // vết nứt chân chim, chỉ tính ở gần
    half nut = 0;
    if (xa < 42.0)
    {
        float2 q = P.xz * 1.55 + (float2(XLucNhieu(P.xz * 2.1), XLucNhieu(P.zx * 2.3 + 5.0)) - 0.5) * 0.7;
        half vung = smoothstep(0.60, 0.74, XLucNhieu(P.xz * 0.21 + 31.0)) * smoothstep(42.0, 20.0, xa) * (1.0 - va);
        if (vung > 0.01) nut = XLucNut(q) * vung;
    }
    mau *= 1.0 - 0.62 * nut;
    // cát bụi dạt vào mép đường và tim đường
    half bui = chinh * saturate(smoothstep(3.7, 5.3, mep + (nl - 0.5) * 1.5 + (XLucNhieu(P.xz * 3.1) - 0.5) * 0.5) * 0.85 + 0.10 * exp(-mep * mep * 9.0));
    mau = lerp(mau, half3(0.50, 0.385, 0.26) * (0.62 + 1.15 * hat), bui * (1.0 - 0.45 * uot));
    // khô: vài vết ẩm sẫm màu; mưa: cả mặt đường ướt, chỗ trũng đọng nước soi trời
    half trung = XLucNhieu(P.xz * 0.19 + 7.0) * 0.62 + nl * 0.22 + vet * 0.20;
    half vetAm = smoothstep(0.70, 0.90, trung) * (1.0 - uot);
    half am = smoothstep(0.66, 0.78, trung + (uot - 1.0) * 0.5) * uot;
    mau *= lerp(1.0, 0.78, vetAm) * lerp(1.0, 0.50, uot) * lerp(1.0, 0.72, am);
    nham = lerp(lerp(lerp(0.90, 0.80, vet), 0.72, vetAm), lerp(0.36, 0.05, am), uot);
    // độ nhám lấy từ chính ảnh mặt đường, xoay lệch khỏi trục đường để không thành vân kẻ
    float2 uh = xoay * 0.83 + 0.31;
    half g0 = SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, uh).g;
    half2 gh = half2(SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, uh + float2(0.004, 0)).g, SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, uh + float2(0, 0.004)).g) - g0;
    N = normalize(N + half3(gh.x, 0, gh.y) * 1.6 * saturate(1.0 - xa / 22.0) * (1.0 - am) * (1.0 - 0.6 * uot));
    if (_XLucTroiTiet.w > 0.02 && xa < 26.0) N = normalize(N + XLucGonMua(P.xz, _Time.y) * _XLucTroiTiet.w * (0.10 + 0.55 * am) * saturate(1.0 - xa / 26.0));
#elif defined(_DAT)
    // ảnh đất cát có cỏ dại, trộn hai lần xoay lệch để không lặp; xa thì chỉ còn màu chung
    float2 xoay = float2(P.x * 0.829 - P.z * 0.559, P.x * 0.559 + P.z * 0.829);
    half tron = smoothstep(0.42, 0.58, XLucNhieu(P.xz * 0.33 + 3.0));
    half3 ct = lerp(SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, P.xz * 0.27).rgb, SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, xoay * 0.23 + 0.2).rgb, tron);
    half3 ct2 = SAMPLE_TEXTURE2D(_ChiTiet, sampler_ChiTiet, xoay * 0.043 + 0.2).rgb;
    half3 tb = half3(0.49, 0.38, 0.237);
    mau *= lerp(1.0, ct / tb, 0.9 * saturate(1.0 - xa / 140.0)) * lerp(1.0, ct2 / tb, 0.45);
    N = normalize(N + half3(ct.r - ct2.r, 0, ct.g - ct2.g) * 0.5 * saturate(1.0 - xa / 50.0));
    mau = mau / (1.0 + 1.1 * dot(mau, 0.333)) * 1.1;   // cát trắng bớt chói
    nham = lerp(0.95, 0.72, _XLucTroiTiet.x);
    mau *= lerp(1.0, 0.62, _XLucTroiTiet.x);
#elif !defined(_LA) && !defined(_CO)
    // tường, mái: vệt ố nhẹ theo toạ độ thật cho đỡ phẳng lì
    half o = XLucNhieu(float2(P.x + P.z, P.y * 0.35) * 1.7) * 0.6 + XLucNhieu(float2(P.x - P.z, P.y) * 6.0) * 0.4;
    mau *= lerp(1.0, 0.8 + 0.34 * o, _Sang > 0.01 ? 0.0 : 0.6);
    che = lerp(1.0, saturate(0.55 + P.y * 0.8), 0.5 * saturate(N.y < 0.5 ? 1.0 : 0.0));   // chân tường tối dần
    if (_Gach > 0.01) XLucGach(P, xa, _Gach, mau, N, nham);
    if (_Gi > 0.01) XLucGi(P, _Gi, mau, nham, kim);
    if (_Xuoc > 0.01) XLucXuoc(TransformWorldToObject(P), _Xuoc, mau, nham);
    half dinh = _XLucTroiTiet.x * (0.35 + 0.65 * saturate(N.y));      // dính mưa: sẫm và bóng hơn
    mau *= 1.0 - 0.28 * dinh;
    nham *= 1.0 - 0.45 * dinh;
#endif

    half3 V = GetWorldSpaceNormalizeViewDir(P);
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    float4 sc = ComputeScreenPos(TransformWorldToHClip(P));
#else
    float4 sc = TransformWorldToShadowCoord(P);
#endif
    Light L = GetMainLight(sc, P, half4(1, 1, 1, 1));
    float2 man = GetNormalizedScreenSpaceUV(i.positionCS);
#if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(man);
    L.color *= ao.directAmbientOcclusion;
    che = min(che, ao.indirectAmbientOcclusion);
#endif

    BRDFData brdf;
    half alpha = nen.a;
    InitializeBRDFData(mau, kim, half3(0, 0, 0), 1.0 - nham, alpha, brdf);
    half3 gi = SampleSHPixel(i.sh, N);
    half3 c = GlobalIllumination(brdf, gi, che, P, N, V);
    half3 nang = L.color * (L.distanceAttenuation * L.shadowAttenuation);
    half ndl = dot(N, L.direction);
    // trời mưa nắng bị mây tán đều nên không có vệt loá của mặt trời
    c += lerp(DirectBRDF(brdf, N, L.direction, V), brdf.diffuse, _XLucTroiTiet.z) * nang * saturate(ndl);
#if defined(_LA) || defined(_CO)
    // nắng xuyên lá khi nhìn ngược sáng
    half xuyen = pow(saturate(dot(-V, L.direction)), 3.0) * 0.50 + 0.12;
    c += mau * half3(0.85, 1.0, 0.42) * nang * xuyen;
#endif
    c += XLucChieuDem(brdf, N, P, V);
    c += mau * _Sang;
#if !defined(_NHUA) && !defined(_DAT) && !defined(_LA) && !defined(_CO)
    if (_CuaSo * _XLucDem > 0.01)
    {
        // ô kính xanh trong ảnh cao tầng: mỗi căn có nhà thức nhà ngủ, màu đèn khác nhau
        float2 oKinh = floor(i.uv * 4.0);
        float bam = XLucBam(oKinh * 1.37 + floor(i.mau.rg * 12.0 + 0.5) * 2.6 + 3.0);
        half kinh = smoothstep(0.30, 0.45, (nen.b - nen.r) / (nen.b + 0.01)) * step(0.45, bam);
        c += lerp(half3(1.0, 0.56, 0.22), half3(0.75, 0.88, 1.0), step(0.86, bam)) * (kinh * (0.5 + 1.1 * frac(bam * 7.3)) * _CuaSo * _XLucDem);
    }
#endif
    c = XLucSuongMu(c, P);
#if defined(_SURFACE_TYPE_TRANSPARENT)
    return half4(c, saturate(nen.a * i.mau.a * _BaseColor.a));
#else
    return half4(c, 1);
#endif
}

// ---------- bóng đổ và độ sâu ----------
float3 _LightDirection;

struct RaGon
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

RaGon VertBong(Vao i)
{
    RaGon o = (RaGon)0;
    UNITY_SETUP_INSTANCE_ID(i);
    float3 w = ViTri(i), n = TransformObjectToWorldNormal(i.normalOS);
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection)));
    o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
    return o;
}

half4 FragBong(RaGon i) : SV_Target
{
#if defined(_ALPHATEST_ON)
    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
#endif
    return 0;
}

RaGon VertSau(Vao i)
{
    RaGon o = (RaGon)0;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_TRANSFER_INSTANCE_ID(i, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = TransformWorldToHClip(ViTri(i));
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
    return o;
}

half FragSau(RaGon i) : SV_Target
{
    MauNen(i.uv);
    return i.positionCS.z;
}

half4 FragSauPhap(RaGon i, bool mat : SV_IsFrontFace) : SV_Target
{
    MauNen(i.uv);
    float3 n = normalize(i.normalWS) * (mat ? 1 : -1);
    return half4(NormalizeNormalPerPixel(n), 0);
}
#endif
