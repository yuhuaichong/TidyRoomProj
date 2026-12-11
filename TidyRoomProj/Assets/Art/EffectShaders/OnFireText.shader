Shader "Tidy Room/On Fire Text" {
	Properties {
		_FaceColor ("Face Tint", Vector) = (1,1,1,1)
		_FaceDilate ("Face Dilate", Range(-1, 1)) = 0
		_OutlineColor ("Outline Color", Vector) = (0.35,0.04,0,1)
		_OutlineWidth ("Outline Thickness", Range(0, 1)) = 0.2
		_OutlineSoftness ("Outline Softness", Range(0, 1)) = 0
		_FireBottom ("Fire Bottom", Vector) = (1,0.95,0.55,1)
		_FireMiddle ("Fire Middle", Vector) = (1,0.62,0.1,1)
		_FireTop ("Fire Top", Vector) = (0.92,0.18,0.04,1)
		_FireBounds ("Fire Bounds (local min Y, max Y)", Vector) = (-0.3,0.3,0,0)
		_GlowLayer ("Glow Layer (0 face, 1 glow)", Float) = 0
		_GlowColor ("Glow Color", Vector) = (1,0.4,0.05,1)
		_GlowTipColor ("Glow Tip Color", Vector) = (1,0.85,0.3,1)
		_GlowWidth ("Glow Width", Range(0, 1)) = 0.7
		_GlowPower ("Glow Power", Range(0.2, 4)) = 1.5
		_GlowStrength ("Glow Strength", Range(0, 2)) = 1
		_Flicker ("Glow Flicker", Range(0, 1)) = 0.4
		_ShimmerScale ("Face Shimmer Scale", Float) = 7.2
		_ShimmerSpeed ("Face Shimmer Speed", Float) = 1.5
		_GlowOffset ("Glow Offset (TMP padding)", Range(-1, 1)) = 0
		_GlowOuter ("Glow Outer (TMP padding)", Range(0, 1)) = 1
		_GlowInner ("Glow Inner (TMP padding)", Range(0, 1)) = 0
		_WeightNormal ("Weight Normal", Float) = 0
		_WeightBold ("Weight Bold", Float) = 0.5
		_ShaderFlags ("Flags", Float) = 0
		_ScaleRatioA ("Scale RatioA", Float) = 1
		_ScaleRatioB ("Scale RatioB", Float) = 1
		_ScaleRatioC ("Scale RatioC", Float) = 1
		_MainTex ("Font Atlas", 2D) = "white" {}
		_TextureWidth ("Texture Width", Float) = 512
		_TextureHeight ("Texture Height", Float) = 512
		_GradientScale ("Gradient Scale", Float) = 5
		_ScaleX ("Scale X", Float) = 1
		_ScaleY ("Scale Y", Float) = 1
		_PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0.875
		_Sharpness ("Sharpness", Range(-1, 1)) = 0
		_VertexOffsetX ("Vertex OffsetX", Float) = 0
		_VertexOffsetY ("Vertex OffsetY", Float) = 0
		_ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
		_MaskSoftnessX ("Mask SoftnessX", Float) = 0
		_MaskSoftnessY ("Mask SoftnessY", Float) = 0
		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_CullMode ("Cull Mode", Float) = 0
		_ColorMask ("Color Mask", Float) = 15
	}

SubShader {
Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Cull [_CullMode] ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
ColorMask [_ColorMask]
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float4 uv:TEXCOORD0;};
struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 sdf:TEXCOORD1;float2 local:TEXCOORD3;};
float _FaceDilate;
float _OutlineWidth;
float _OutlineSoftness;
float _WeightNormal;
float _WeightBold;
float _ScaleRatioA;
float _VertexOffsetX;
float _VertexOffsetY;
float4 _ClipRect;
float _MaskSoftnessX;
float _MaskSoftnessY;
float _UIMaskSoftnessX;
float _UIMaskSoftnessY;
float _GradientScale;
float _ScaleX;
float _ScaleY;
float _PerspectiveFilter;
float _Sharpness;
float4 _FaceColor;
float4 _OutlineColor;
float4 _FireBottom;
float4 _FireMiddle;
float4 _FireTop;
float4 _FireBounds;
float _GlowLayer;
float4 _GlowColor;
float4 _GlowTipColor;
float _GlowWidth;
float _GlowPower;
float _GlowStrength;
float _Flicker;
float _ShimmerScale;
float _ShimmerSpeed;
sampler2D _MainTex;
v2f vert(appdata v) {
v2f o=(v2f)0;
float4x4 objectMatrix=transpose(unity_ObjectToWorld),inverseMatrix=transpose(unity_WorldToObject),projectionMatrix=transpose(UNITY_MATRIX_P),vpMatrix=transpose(UNITY_MATRIX_VP);
float4 vs_TEXCOORD2;
float4 u_xlat0;
float4 u_xlat1;
float4 u_xlat2;
float4 u_xlat3;
float u_xlat8;
float2 u_xlat9;
float u_xlat12;
bool u_xlatb12;
float u_xlat13;

    u_xlat0.xy = v.vertex.xy + float2(_VertexOffsetX, _VertexOffsetY);
    u_xlat1 = u_xlat0.yyyy * objectMatrix[1];
    u_xlat1 = objectMatrix[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = objectMatrix[2] * v.vertex.zzzz + u_xlat1;
    u_xlat2 = u_xlat1 + objectMatrix[3];
    u_xlat1.xyz = objectMatrix[3].xyz * v.vertex.www + u_xlat1.xyz;
    u_xlat1.xyz = (-u_xlat1.xyz) + _WorldSpaceCameraPos.xyz;
    u_xlat3 = u_xlat2.yyyy * vpMatrix[1];
    u_xlat3 = vpMatrix[0] * u_xlat2.xxxx + u_xlat3;
    u_xlat3 = vpMatrix[2] * u_xlat2.zzzz + u_xlat3;
    u_xlat2 = vpMatrix[3] * u_xlat2.wwww + u_xlat3;
    o.vertex = u_xlat2;
    o.color = v.color;
    o.local.xy = u_xlat0.xy;
    o.uv.xy = v.uv.xy;
    u_xlat8 = dot(u_xlat1.xyz, u_xlat1.xyz);
    u_xlat8 = rsqrt(u_xlat8);
    u_xlat1.xyz = ((float3)(u_xlat8)) * u_xlat1.xyz;
    u_xlat2.x = dot(v.normal.xyz, inverseMatrix[0].xyz);
    u_xlat2.y = dot(v.normal.xyz, inverseMatrix[1].xyz);
    u_xlat2.z = dot(v.normal.xyz, inverseMatrix[2].xyz);
    u_xlat8 = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat8 = rsqrt(u_xlat8);
    u_xlat2.xyz = ((float3)(u_xlat8)) * u_xlat2.xyz;
    u_xlat8 = dot(u_xlat2.xyz, u_xlat1.xyz);
    u_xlat1.xy = _ScreenParams.yy * projectionMatrix[1].xy;
    u_xlat1.xy = projectionMatrix[0].xy * _ScreenParams.xx + u_xlat1.xy;
    u_xlat1.xy = abs(u_xlat1.xy) * float2(_ScaleX, _ScaleY);
    u_xlat1.xy = u_xlat2.ww / u_xlat1.xy;
    u_xlat12 = dot(u_xlat1.xy, u_xlat1.xy);
    u_xlat12 = rsqrt(u_xlat12);
    u_xlat9.x = abs(v.uv.w) * _GradientScale;
    u_xlat13 = _Sharpness + 1.0;
    u_xlat9.x = u_xlat13 * u_xlat9.x;
    u_xlat13 = u_xlat12 * u_xlat9.x;
    u_xlat2.x = (-_PerspectiveFilter) + 1.0;
    u_xlat2.x = abs(u_xlat13) * u_xlat2.x;
    u_xlat12 = u_xlat12 * u_xlat9.x + (-u_xlat2.x);
    u_xlat8 = abs(u_xlat8) * u_xlat12 + u_xlat2.x;
    u_xlatb12 = projectionMatrix[3].w==0.0;
    u_xlat8 = (u_xlatb12) ? u_xlat8 : u_xlat13;
    u_xlat9.xy = float2(_OutlineSoftness, _OutlineWidth) * ((float2)(_ScaleRatioA));
    u_xlat12 = u_xlat9.x * u_xlat8 + 1.0;
    u_xlat2.x = u_xlat8 / u_xlat12;
    u_xlat8 = u_xlat9.y * u_xlat2.x;
    u_xlatb12 = 0.0>=v.uv.w;
    u_xlat12 = u_xlatb12 ? 1.0 : float(0.0);
    u_xlat9.x = (-_WeightNormal) + _WeightBold;
    u_xlat12 = u_xlat12 * u_xlat9.x + _WeightNormal;
    u_xlat12 = u_xlat12 * 0.25 + _FaceDilate;
    u_xlat12 = u_xlat12 * _ScaleRatioA;
    u_xlat12 = (-u_xlat12) * 0.5 + 0.5;
    u_xlat2.w = u_xlat12 * u_xlat2.x + -0.5;
    u_xlat2.y = (-u_xlat8) * 0.5 + u_xlat2.w;
    u_xlat2.z = u_xlat8 * 0.5 + u_xlat2.w;
    o.sdf = u_xlat2;
    u_xlat2 = max(_ClipRect, float4(-2e+10, -2e+10, -2e+10, -2e+10));
    u_xlat2 = min(u_xlat2, float4(2e+10, 2e+10, 2e+10, 2e+10));
    u_xlat0.xy = u_xlat0.xy * float2(2.0, 2.0) + (-u_xlat2.xy);
    u_xlat0.xy = (-u_xlat2.zw) + u_xlat0.xy;
    u_xlat9.xy = max(float2(_MaskSoftnessX, _MaskSoftnessY), float2(_UIMaskSoftnessX, _UIMaskSoftnessY));
    u_xlat1.xy = u_xlat9.xy * float2(0.25, 0.25) + u_xlat1.xy;
    u_xlat0.zw = float2(0.25, 0.25) / u_xlat1.xy;
    vs_TEXCOORD2 = u_xlat0;
    return o;

}
float4 frag(v2f i):SV_Target {
float4 result=0;
float4 u_xlat0;
float u_xlat16_0;
float4 u_xlat16_1;
float4 u_xlat2;
float4 u_xlat16_2;
float4 u_xlat3;
float4 u_xlat16_3;
float4 u_xlat4;
float4 u_xlat5;
float4 u_xlat6;
float u_xlat16_6;
float u_xlat16_7;
float3 u_xlat8;
bool u_xlatb8;
float2 u_xlat11;
float3 u_xlat12;
float u_xlat16;
bool u_xlatb16;
float2 u_xlat18;
float2 u_xlat19;
float u_xlat24;

    u_xlat16_0 = tex2D(_MainTex, i.uv.xy).w;
    u_xlatb8 = _GlowLayer<0.5;
    if(u_xlatb8){
        u_xlat16_1.xy = ((float2)(u_xlat16_0)) * i.sdf.xx + (-i.sdf.zy);
        u_xlat16_1.xy = clamp(u_xlat16_1.xy, 0.0, 1.0);
        u_xlat8.x = (-_FireBounds.x) + _FireBounds.y;
        u_xlat8.x = max(u_xlat8.x, 0.00100000005);
        u_xlat16 = i.local.y + (-_FireBounds.x);
        u_xlat8.x = u_xlat16 / u_xlat8.x;
        u_xlat8.x = clamp(u_xlat8.x, 0.0, 1.0);
        u_xlatb16 = u_xlat8.x<0.5;
        u_xlat24 = u_xlat8.x + u_xlat8.x;
        u_xlat2.xyz = (-_FireBottom.xyz) + _FireMiddle.xyz;
        u_xlat2.xyz = ((float3)(u_xlat24)) * u_xlat2.xyz + _FireBottom.xyz;
        u_xlat8.x = u_xlat8.x * 2.0 + -1.0;
        u_xlat3.xyz = (-_FireMiddle.xyz) + _FireTop.xyz;
        u_xlat3.xyz = u_xlat8.xxx * u_xlat3.xyz + _FireMiddle.xyz;
        u_xlat8.xyz = (bool(u_xlatb16)) ? u_xlat2.xyz : u_xlat3.xyz;
        u_xlat2.y = (-_Time.y) * _ShimmerSpeed;
        u_xlat2.x = 0.0;
        u_xlat2.xy = i.local.xy * ((float2)(_ShimmerScale)) + u_xlat2.xy;
        u_xlat18.xy = floor(u_xlat2.xy);
        u_xlat2.xy = frac(u_xlat2.xy);
        u_xlat3.xy = u_xlat2.xy * u_xlat2.xy;
        u_xlat2.xy = (-u_xlat2.xy) * float2(2.0, 2.0) + float2(3.0, 3.0);
        u_xlat2.xy = u_xlat2.xy * u_xlat3.xy;
        u_xlat3.xy = u_xlat18.xy * float2(123.339996, 456.209991);
        u_xlat3.xy = frac(u_xlat3.xy);
        u_xlat19.xy = u_xlat3.xy + float2(45.3199997, 45.3199997);
        u_xlat19.x = dot(u_xlat3.xy, u_xlat19.xy);
        u_xlat3.xy = u_xlat19.xx + u_xlat3.xy;
        u_xlat3.x = u_xlat3.y * u_xlat3.x;
        u_xlat4 = u_xlat18.xyxy + float4(1.0, 0.0, 0.0, 1.0);
        u_xlat4 = u_xlat4 * float4(123.339996, 456.209991, 123.339996, 456.209991);
        u_xlat4 = frac(u_xlat4);
        u_xlat5 = u_xlat4 + float4(45.3199997, 45.3199997, 45.3199997, 45.3199997);
        u_xlat11.x = dot(u_xlat4.xy, u_xlat5.xy);
        u_xlat11.xy = u_xlat11.xx + u_xlat4.xy;
        u_xlat3.y = u_xlat11.y * u_xlat11.x;
        u_xlat3.xy = frac(u_xlat3.xy);
        u_xlat11.x = (-u_xlat3.x) + u_xlat3.y;
        u_xlat3.x = u_xlat2.x * u_xlat11.x + u_xlat3.x;
        u_xlat11.x = dot(u_xlat4.zw, u_xlat5.zw);
        u_xlat11.xy = u_xlat11.xx + u_xlat4.zw;
        u_xlat11.x = u_xlat11.y * u_xlat11.x;
        u_xlat11.x = frac(u_xlat11.x);
        u_xlat18.xy = u_xlat18.xy + float2(1.0, 1.0);
        u_xlat18.xy = u_xlat18.xy * float2(123.339996, 456.209991);
        u_xlat18.xy = frac(u_xlat18.xy);
        u_xlat19.xy = u_xlat18.xy + float2(45.3199997, 45.3199997);
        u_xlat19.x = dot(u_xlat18.xy, u_xlat19.xy);
        u_xlat18.xy = u_xlat18.xy + u_xlat19.xx;
        u_xlat18.x = u_xlat18.y * u_xlat18.x;
        u_xlat18.x = frac(u_xlat18.x);
        u_xlat18.x = (-u_xlat11.x) + u_xlat18.x;
        u_xlat2.x = u_xlat2.x * u_xlat18.x + u_xlat11.x;
        u_xlat2.x = (-u_xlat3.x) + u_xlat2.x;
        u_xlat2.x = u_xlat2.y * u_xlat2.x + u_xlat3.x;
        u_xlat2.x = u_xlat2.x * 0.200000003 + 0.899999976;
        u_xlat2.xyz = u_xlat2.xxx * _FaceColor.xyz;
        u_xlat16_3.xyz = _OutlineColor.xyz;
        u_xlat16_3.w = 1.0;
        u_xlat16_2.xyz = u_xlat8.xyz * u_xlat2.xyz + (-u_xlat16_3.xyz);
        u_xlat16_2.w = 0.0;
        u_xlat16_2 = u_xlat16_1.xxxx * u_xlat16_2 + u_xlat16_3;
        u_xlat16_1 = u_xlat16_1.yyyy * u_xlat16_2;
    } else {
        u_xlat16_6 = (-u_xlat16_0) * i.sdf.x + i.sdf.y;
        u_xlat0.x = i.sdf.x * _GlowWidth;
        u_xlat0.x = u_xlat0.x * 0.5;
        u_xlat0.x = max(u_xlat0.x, 0.00100000005);
        u_xlat0.x = u_xlat16_6 / u_xlat0.x;
        u_xlat0.x = (-u_xlat0.x) + 1.0;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat0.x = log2(u_xlat0.x);
        u_xlat0.x = u_xlat0.x * _GlowPower;
        u_xlat0.x = exp2(u_xlat0.x);
        u_xlat8.xy = _Time.yy * float2(9.0, 23.0);
        u_xlat2.xz = floor(u_xlat8.xy);
        u_xlat2.y = float(3.0);
        u_xlat2.w = float(9.0);
        u_xlat8.xy = frac(u_xlat8.xy);
        u_xlat4.xy = u_xlat8.xy * u_xlat8.xy;
        u_xlat8.xy = (-u_xlat8.xy) * float2(2.0, 2.0) + float2(3.0, 3.0);
        u_xlat8.xy = u_xlat8.xy * u_xlat4.xy;
        u_xlat3 = u_xlat2 * float4(123.339996, 456.209991, 123.339996, 456.209991);
        u_xlat3 = frac(u_xlat3);
        u_xlat4 = u_xlat3 + float4(45.3199997, 45.3199997, 45.3199997, 45.3199997);
        u_xlat24 = dot(u_xlat3.xy, u_xlat4.xy);
        u_xlat4.xy = ((float2)(u_xlat24)) + u_xlat3.xy;
        u_xlat24 = u_xlat4.y * u_xlat4.x;
        u_xlat24 = frac(u_xlat24);
        u_xlat5 = u_xlat2.xyxy + float4(1.0, 0.0, 0.0, 1.0);
        u_xlat5 = u_xlat5 * float4(123.339996, 456.209991, 123.339996, 456.209991);
        u_xlat5 = frac(u_xlat5);
        u_xlat6 = u_xlat5 + float4(45.3199997, 45.3199997, 45.3199997, 45.3199997);
        u_xlat4.x = dot(u_xlat5.xy, u_xlat6.xy);
        u_xlat4.xy = u_xlat4.xx + u_xlat5.xy;
        u_xlat4.x = u_xlat4.y * u_xlat4.x;
        u_xlat4.x = frac(u_xlat4.x);
        u_xlat4.x = (-u_xlat24) + u_xlat4.x;
        u_xlat24 = u_xlat8.x * u_xlat4.x + u_xlat24;
        u_xlat4.x = dot(u_xlat5.zw, u_xlat6.zw);
        u_xlat4.xy = u_xlat4.xx + u_xlat5.zw;
        u_xlat4.x = u_xlat4.y * u_xlat4.x;
        u_xlat5 = u_xlat2 + float4(1.0, 1.0, 1.0, 1.0);
        u_xlat5 = u_xlat5 * float4(123.339996, 456.209991, 123.339996, 456.209991);
        u_xlat5 = frac(u_xlat5);
        u_xlat6 = u_xlat5 + float4(45.3199997, 45.3199997, 45.3199997, 45.3199997);
        u_xlat12.x = dot(u_xlat5.xy, u_xlat6.xy);
        u_xlat5.xy = u_xlat12.xx + u_xlat5.xy;
        u_xlat4.y = u_xlat5.y * u_xlat5.x;
        u_xlat4.xy = frac(u_xlat4.xy);
        u_xlat12.x = (-u_xlat4.x) + u_xlat4.y;
        u_xlat8.x = u_xlat8.x * u_xlat12.x + u_xlat4.x;
        u_xlat8.x = (-u_xlat24) + u_xlat8.x;
        u_xlat8.x = u_xlat8.x * 0.784000039 + u_xlat24;
        u_xlat24 = dot(u_xlat3.zw, u_xlat4.zw);
        u_xlat4.xy = ((float2)(u_xlat24)) + u_xlat3.zw;
        u_xlat24 = u_xlat4.y * u_xlat4.x;
        u_xlat24 = frac(u_xlat24);
        u_xlat2 = u_xlat2.zwzw + float4(1.0, 0.0, 0.0, 1.0);
        u_xlat2 = u_xlat2 * float4(123.339996, 456.209991, 123.339996, 456.209991);
        u_xlat2 = frac(u_xlat2);
        u_xlat3 = u_xlat2 + float4(45.3199997, 45.3199997, 45.3199997, 45.3199997);
        u_xlat4.x = dot(u_xlat2.xy, u_xlat3.xy);
        u_xlat4.xy = u_xlat2.xy + u_xlat4.xx;
        u_xlat4.x = u_xlat4.y * u_xlat4.x;
        u_xlat4.x = frac(u_xlat4.x);
        u_xlat4.x = (-u_xlat24) + u_xlat4.x;
        u_xlat24 = u_xlat8.y * u_xlat4.x + u_xlat24;
        u_xlat4.x = dot(u_xlat2.zw, u_xlat3.zw);
        u_xlat4.xy = u_xlat2.zw + u_xlat4.xx;
        u_xlat4.x = u_xlat4.y * u_xlat4.x;
        u_xlat12.x = dot(u_xlat5.zw, u_xlat6.zw);
        u_xlat12.xy = u_xlat12.xx + u_xlat5.zw;
        u_xlat4.y = u_xlat12.y * u_xlat12.x;
        u_xlat4.xy = frac(u_xlat4.xy);
        u_xlat12.x = (-u_xlat4.x) + u_xlat4.y;
        u_xlat16 = u_xlat8.y * u_xlat12.x + u_xlat4.x;
        u_xlat16 = (-u_xlat24) + u_xlat16;
        u_xlat16 = u_xlat16 * 0.0280002058 + u_xlat24;
        u_xlat16 = u_xlat16 * 0.400000006;
        u_xlat8.x = u_xlat8.x * 0.600000024 + u_xlat16;
        u_xlat8.x = (-_Flicker) * u_xlat8.x + 1.0;
        u_xlat8.x = u_xlat8.x * _GlowStrength;
        u_xlat8.x = u_xlat8.x * _GlowColor.w;
        u_xlat0.w = u_xlat8.x * u_xlat0.x;
        u_xlat4.x = u_xlat0.w * 1.20000005;
        u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
        u_xlat12.xyz = (-_GlowColor.xyz) + _GlowTipColor.xyz;
        u_xlat4.xyz = u_xlat4.xxx * u_xlat12.xyz + _GlowColor.xyz;
        u_xlat0.xyz = u_xlat0.www * u_xlat4.xyz;
        u_xlat16_1 = u_xlat0;
        u_xlat16_1 = clamp(u_xlat16_1, 0.0, 1.0);
    }
    u_xlat16_7 = i.color.w * _FaceColor.w;
    result = u_xlat16_1 * ((float4)(u_xlat16_7));
    return result;

}
ENDCG
}
}
}
