Shader "XLuc/Mua"
{
    // Hạt mưa: mỗi hạt là một vệt mảnh, toạ độ cuộn quanh máy quay nên chỉ cần một khối lưới
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" "RenderType" = "Transparent" }
        Pass
        {
            Name "Mua"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "XLucChung.hlsl"
            float4 _XLucGioMua;    // vận tốc hạt mưa
            float4 _XLucVanToc;    // vận tốc máy quay
            struct Vao { float4 p : POSITION; float2 uv : TEXCOORD0; float2 r : TEXCOORD1; };
            struct Ra { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float a : TEXCOORD1; };
            Ra Vert(Vao i)
            {
                Ra o;
                float3 hop = float3(24, 13, 30), v = _XLucGioMua.xyz * (0.85 + 0.3 * i.r.x);
                float3 tam = _WorldSpaceCameraPos - UNITY_MATRIX_V[2].xyz * 12.0;
                float3 p = i.p.xyz * hop + v * _Time.y - tam;
                p = tam + (frac(p / hop) - 0.5) * hop;
                float3 td = v - _XLucVanToc.xyz, huong = normalize(td);
                p += huong * length(td) * 0.017 * (i.uv.y - 0.5);
                float3 nhin = p - _WorldSpaceCameraPos;
                float xa = length(nhin);
                p += normalize(cross(huong, nhin)) * (0.0035 + xa * 0.00055) * i.uv.x;
                o.p = TransformWorldToHClip(p);
                o.uv = i.uv;
                o.a = step(i.r.y, _XLucTroiTiet.w) * smoothstep(0.8, 3.0, xa) * smoothstep(26.0, 14.0, xa);
                if (o.a <= 0) o.p = float4(2, 2, 2, 1);
                return o;
            }
            half4 Frag(Ra i) : SV_Target
            {
                half a = i.a * (1.0 - i.uv.x * i.uv.x) * smoothstep(0.0, 0.3, i.uv.y) * smoothstep(1.0, 0.7, i.uv.y);
                return half4(half3(0.50, 0.55, 0.62) + _XLucChop, a * 0.42);
            }
            ENDHLSL
        }
    }
    FallBack Off
}