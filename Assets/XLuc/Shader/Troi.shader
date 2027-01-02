Shader "XLuc/Troi"
{
    Properties
    {
        [NoScaleOffset] _XLucTroi("Ảnh trời", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Troi"
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "XLucChung.hlsl"
            struct Vao { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Ra { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Ra Vert(Vao i)
            {
                Ra o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(i.p.xyz);
                o.d = i.p.xyz;
                return o;
            }
            half4 Frag(Ra i) : SV_Target
            {
                float3 n = normalize(i.d);
                float3 c = XLucTroi(n, 0.0);
                float s = saturate(dot(n, XLucHuongTroi())), ro = (1.0 - _XLucDem) * (1.0 - _XLucTroiTiet.z) * (1.0 - 0.75 * _XLucTroiTiet.y);
                c += float3(1.0, 0.62, 0.3) * pow(s, 1400.0) * 9.0 * ro;      // đĩa mặt trời, đủ sáng để loá
                c += float3(1.0, 0.60, 0.3) * pow(s, 240.0) * 1.2 * ro;
                c += float3(1.0, 0.55, 0.28) * pow(s, 14.0) * 0.18 * ro;
                return half4(c * 1.08, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
