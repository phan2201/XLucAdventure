Shader "XLuc/Khoi"
{
    // Khói lốp: cụm khói cuộn có vân, mềm chỗ chạm mặt đường, ăn màu nắng ban ngày và màu đèn ban đêm
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+15" "RenderType" = "Transparent" }
        Pass
        {
            Name "Khoi"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../XLucChung.hlsl"
            #include "../XLucDem.hlsl"
            struct Vao { float4 p : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };      // uv.z: số riêng từng cụm, uv.w: tuổi 0..1
            struct Ra { float4 p : SV_POSITION; float4 c : TEXCOORD0; float4 uv : TEXCOORD1; float3 w : TEXCOORD2; half3 sang : TEXCOORD3; };
            Ra Vert(Vao i)
            {
                Ra o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.c = i.c; o.uv = i.uv;
                Light L = GetMainLight();
                o.sang = SampleSH(half3(0, 1, 0)) * 0.95 + L.color * 0.30 + XLucDenKhoi(o.w);
                // đêm: đèn hậu xe mình nhuộm đỏ khói ở gần, xa hơn thì ửng đèn phố
                float gan = distance(o.w, _XLucPhaP.xyz);
                o.sang += _XLucDem * (half3(0.16, 0.13, 0.17) + half3(1.0, 0.26, 0.14) * (0.9 / (1.0 + gan * gan * 0.12)));
                return o;
            }
            float Van(float2 p) { return XLucNhieu(p) * 0.5 + XLucNhieu(p * 2.1 + 3.7) * 0.27 + XLucNhieu(p * 4.3 + 9.1) * 0.15 + XLucNhieu(p * 8.9 + 1.3) * 0.08; }
            half4 Frag(Ra i) : SV_Target
            {
                float2 q = i.uv.xy * 2.0 - 1.0;
                float2 n = q * 1.35 + i.uv.z * 53.0 + float2(0, -_Time.y * 0.12);
                float v = Van(n + Van(n * 1.3 + 5.0) * 1.1);
                float day = smoothstep(1.0, 0.25, length(q) + (v - 0.5) * 1.15);
                float mat = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p)), _ZBufferParams), ta = LinearEyeDepth(i.p.z, _ZBufferParams);
                float mem = saturate((mat - ta) * 1.6) * saturate((ta - 0.45) * 0.9);
                // chỗ dày thì sẫm hơn, phía trên hứng sáng nhiều hơn
                half3 c = i.c.rgb * i.sang * (0.74 + 0.36 * v + 0.16 * q.y);
                return half4(XLucSuongMu(c, i.w), i.c.a * day * mem);
            }
            ENDHLSL
        }
    }
    FallBack Off
}