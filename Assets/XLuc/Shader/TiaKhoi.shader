Shader "Hidden/XLuc/TiaKhoi"
{
    // Ánh sáng khối thật: đi dọc tia nhìn, lấy bóng đổ của nắng ở từng bước. Gắn bằng TiaKhoi.cs, trước HauKy.
    Properties { _DoDam("Độ đậm", Range(0, 2)) = 0.7  _Xa("Xa nhất (m)", Float) = 90 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "XLucTiaKhoi"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _XLucTroiTiet;      // z: mây che thì hết tia
            float _DoDam, _Xa;
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                half4 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
                float z = SampleSceneDepth(uv);
                float3 P = ComputeWorldSpacePosition(uv, z, UNITY_MATRIX_I_VP), C = GetCameraPositionWS(), v = P - C;
                float xa = length(v); v /= max(xa, 1e-3); xa = min(xa, _Xa);
                Light L = GetMainLight();
                float cs = dot(v, L.direction), g = 0.72;
                float pha = (1.0 - g * g) / (12.566 * pow(max(1.0 + g * g - 2.0 * g * cs, 1e-3), 1.5)) + 0.02;
                float nhieu = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                const int N = 20; float tong = 0, buoc = xa / N;
                [loop] for (int k = 0; k < N; k++)
                {
                    float t = (k + nhieu) * buoc; float3 q = C + v * t;
                    float day = exp(-max(q.y - C.y + 1.5, 0.0) * 0.09);           // hơi sương dày sát đất
                    tong += MainLightRealtimeShadow(TransformWorldToShadowCoord(q)) * day * exp(-t * 0.012);
                }
                c.rgb += L.color * (tong * buoc * pha * 0.022 * _DoDam * (1.0 - 0.9 * _XLucTroiTiet.z));
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
