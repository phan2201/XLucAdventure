Shader "XLuc/Nuoc"
{
    Properties
    {
        [NoScaleOffset] _XLucTroi("Ảnh trời", 2D) = "white" {}
        _Song("Độ gợn", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" }
        Pass
        {
            Name "Nuoc"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "XLucChung.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Song;
            CBUFFER_END
            struct Vao { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Ra { float4 p : SV_POSITION; float3 w : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Ra Vert(Vao i)
            {
                Ra o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                return o;
            }
            float Cao(float2 p)
            {
                float t = _Time.y;
                return XLucNhieu(p * 0.35 + float2(t * 0.35, t * 0.2)) * 1.1
                     + XLucNhieu(p * 0.9 - float2(t * 0.5, -t * 0.3)) * 0.55
                     + XLucNhieu(p * 2.3 + float2(t * 0.8, t * 0.6)) * 0.22
                     + XLucNhieu(p * 6.1 - float2(t * 1.1, t * 0.9)) * 0.07;
            }
            half4 Frag(Ra i) : SV_Target
            {
                float3 V = _WorldSpaceCameraPos - i.w;
                float D = length(V);
                V /= D;
                float k = _Song / (1.0 + D * 0.012), e = 0.08 + D * 0.004;
                float a = Cao(i.w.xz), b = Cao(i.w.xz + float2(e, 0)), c = Cao(i.w.xz + float2(0, e));
                float3 N = normalize(float3((a - b) / e * 0.17 * k, 1, (a - c) / e * 0.17 * k));
                float3 r = reflect(-V, N);
                r.y = abs(r.y);
                float3 s = XLucTroi(r, 0.015);
                float f = 0.03 + 0.97 * pow(1.0 - saturate(dot(V, N)), 5.0);

                // độ sâu tới đáy: nông thì trong, mép có bọt
                float2 uv = GetNormalizedScreenSpaceUV(i.p);
                float day = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - LinearEyeDepth(i.p.z, _ZBufferParams);
                float sau = max(day, 0.0) * saturate(V.y + 0.08);
                float3 mau = lerp(float3(0.045, 0.040, 0.026), float3(0.012, 0.017, 0.014), saturate(sau * 0.5));
                float3 col = lerp(mau, s, saturate(f + 0.10));
                float g = pow(saturate(dot(r, XLucHuongTroi())), 420.0);
                col += float3(1.0, 0.60, 0.30) * g * 7.0 * (1.0 - _XLucTroiTiet.z) * (1.0 - _XLucDem);
                float bot = smoothstep(0.28, 0.0, sau) * smoothstep(0.35, 0.75, XLucNhieu(i.w.xz * 2.1 + _Time.y * 0.3));
                col = lerp(col, float3(0.62, 0.50, 0.44), bot * 0.55);
                col = XLucSuongMu(col, i.w);
                return half4(col, saturate(0.35 + sau * 2.2));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
