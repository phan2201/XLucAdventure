Shader "XLuc/Hat"
{
    // Hạt tròn mềm cho tia lửa (cộng sáng), bụi, cát, nước bắn
    Properties
    {
        [HideInInspector] _DstBlend("Dst", Float) = 10
        _Mem("Độ mềm", Range(0.05, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" }
        Pass
        {
            Name "Hat"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
            Offset -3, -3
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "XLucChung.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _DstBlend;
                float _Mem;
            CBUFFER_END
            struct Vao { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct Ra { float4 p : SV_POSITION; float4 c : TEXCOORD0; float2 uv : TEXCOORD1; float3 w : TEXCOORD2; };
            Ra Vert(Vao i)
            {
                Ra o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.c = i.c;
                o.uv = i.uv * 2.0 - 1.0;
                return o;
            }
            half4 Frag(Ra i) : SV_Target
            {
                half a = i.c.a * smoothstep(1.0, 1.0 - _Mem, length(i.uv)) * (_Mem > 0.6 && _DstBlend > 5.0 ? 0.65 + 0.35 * XLucNhieu(i.w.xz * 5.0 + i.w.y * 4.0) : 1.0);
                half3 c = i.c.rgb;
                if (_DstBlend > 5.0) c = XLucSuongMu(c * lerp(1.0, 0.22, _XLucDem), i.w); else c *= 6.0;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}