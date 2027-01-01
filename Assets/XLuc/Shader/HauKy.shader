Shader "Hidden/XLuc/HauKy"
{
    // Tia nắng xuyên cây và nhoè tốc độ ở rìa khung, chạy trước bloom
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            Name "XLucHauKy"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _XLucMatTroi;   // xy: chỗ mặt trời trên màn, z: độ mạnh, w: tỉ lệ khung
            float _XLucToc;

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float nhieu = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));

                // nhoè hướng tâm, giữa khung vẫn nét; nửa dưới giữa có xe mình nên chừa ra
                float2 tam = float2(0.5, 0.54), v = uv - tam;
                float r = length(v * float2(_XLucMatTroi.w > 0 ? _XLucMatTroi.w : 1.78, 1.0));
                float xe = 1.0 - smoothstep(0.10, 0.24, abs(uv.x - 0.5)) * 1.0;
                float m = smoothstep(0.34, 1.0, r) * _XLucToc * 0.042 * (1.0 - xe * step(uv.y, 0.6));
                float3 c = 0;
                [unroll] for (int k = 0; k < 8; k++)
                    c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - v * m * ((k + nhieu) / 8.0), 0).rgb;
                c /= 8.0;

                // tia nắng: đếm phần trời lộ ra dọc đường nối tới mặt trời
                if (_XLucMatTroi.z > 0.001)
                {
                    float2 d = (_XLucMatTroi.xy - uv) * 0.72;
                    float tia = 0;
                    [unroll] for (int j = 0; j < 20; j++)
                    {
                        float2 q = saturate(uv + d * ((j + nhieu) / 20.0));
                        float sau = Linear01Depth(SampleSceneDepth(q), _ZBufferParams);
                        tia += step(0.98, sau) * (1.0 - j / 24.0);
                    }
                    float2 dl = (uv - _XLucMatTroi.xy) * float2(_XLucMatTroi.w, 1.0);
                    c += float3(1.0, 0.60, 0.32) * (tia / 20.0) * exp(-dot(dl, dl) * 3.2) * _XLucMatTroi.z * 0.34;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
