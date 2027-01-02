Shader "XLuc/Canh"
{
    Properties
    {
        [MainTexture] _BaseMap("Ảnh", 2D) = "white" {}
        [MainColor] _BaseColor("Màu", Color) = (1, 1, 1, 1)
        _ChiTiet("Ảnh chi tiết mặt đất", 2D) = "gray" {}
        _Cutoff("Ngưỡng cắt", Range(0, 1)) = 0.45
        _Nham("Độ nhám", Range(0, 1)) = 0.9
        _Kim("Kim loại", Range(0, 1)) = 0
        _Gio("Lay theo gió", Float) = 0
        _Sang("Tự sáng", Range(0, 2)) = 0
        _Gach("Gạch lộ sau lớp vữa", Range(0, 1)) = 0
        _Gi("Gỉ sét", Range(0, 1)) = 0
        _Xuoc("Xước và bùn", Range(0, 1)) = 0
        _CuaSo("Đêm có nhà sáng đèn", Range(0, 1)) = 0
        [Toggle(_ALPHATEST_ON)] _Cat("Cắt theo alpha", Float) = 0
        [KeywordEnum(Thuong, Nhua, Dat, La, Co)] _Loai("Loại bề mặt", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [HideInInspector] _SrcBlend("Src", Float) = 1
        [HideInInspector] _DstBlend("Dst", Float) = 0
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
        [HideInInspector] _Lech("Lệch sâu", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma shader_feature_local _ALPHATEST_ON
        #pragma shader_feature_local _ _NHUA _DAT _LA _CO
        #pragma multi_compile_instancing
        ENDHLSL

        Pass
        {
            Name "Canh"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            Offset [_Lech], [_Lech]
            HLSLPROGRAM
            #pragma vertex VertChinh
            #pragma fragment FragChinh
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Canh.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex VertBong
            #pragma fragment FragBong
            #include "Canh.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertSau
            #pragma fragment FragSau
            #include "Canh.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertSau
            #pragma fragment FragSauPhap
            #include "Canh.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
