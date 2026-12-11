Shader "Tidy Room/Timer Progress" {
	Properties {
		_MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		_TrackColor ("Track Color", Vector) = (0.2,0.25,0.3,1)
		_FillColor ("Fill Color", Vector) = (1,1,1,1)
		_FillTex ("Fill Texture", 2D) = "white" {}
		_Progress ("Progress (0-1)", Range(0, 1)) = 0.5
		[Header(Outer Edge)] _HalfWidthOuter ("Half Width Outer", Float) = 3
		_HalfHeightOuter ("Half Height Outer", Float) = 0.7
		_OuterRadius ("Outer Radius", Float) = 0.5
		[Header(Inner Edge)] _HalfWidthInner ("Half Width Inner", Float) = 3
		_HalfHeightInner ("Half Height Inner", Float) = 1
		_InnerRadius ("Inner Radius", Float) = 0.35
		_Feather ("Edge Feather", Range(0, 0.1)) = 0.02
		[HideInInspector] _RendererColor ("RendererColor", Vector) = (1,1,1,1)
		[HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
		[HideInInspector] [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
		[HideInInspector] [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
	}

SubShader {
Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
float4 _Color;
float4 _RendererColor;
float4 _TrackColor;
float4 _FillColor;
float4 _FillTex_ST;
float _Progress;
float _HalfWidthOuter;
float _HalfHeightOuter;
float _OuterRadius;
float _HalfWidthInner;
float _HalfHeightInner;
float _InnerRadius;
float _Feather;
float2 _GlobalMipBias;
sampler2D _FillTex;
v2f vert(appdata v) {
v2f o=(v2f)0;
float4x4 objectMatrix=transpose(unity_ObjectToWorld),vpMatrix=transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    u_xlat0 = v.vertex.yyyy * objectMatrix[1];
    u_xlat0 = objectMatrix[0] * v.vertex.xxxx + u_xlat0;
    u_xlat0 = objectMatrix[2] * v.vertex.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + objectMatrix[3];
    u_xlat1 = u_xlat0.yyyy * vpMatrix[1];
    u_xlat1 = vpMatrix[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = vpMatrix[2] * u_xlat0.zzzz + u_xlat1;
    o.vertex = vpMatrix[3] * u_xlat0.wwww + u_xlat1;
    u_xlat0 = v.color * _Color;
    o.color = u_xlat0 * _RendererColor;
    o.uv.xy = v.uv.xy;
    return o;

}
float4 frag(v2f i):SV_Target {
float4 result=0;
float2 u_xlat0;
float4 u_xlat1;
float4 u_xlat16_1;
bool u_xlatb1;
float2 u_xlat2;
float4 u_xlat16_2;
bool u_xlatb2;
float u_xlat3;
bool u_xlatb3;
float2 u_xlat4;
float u_xlat16_4;
bool u_xlatb4;
bool u_xlatb5;
float u_xlat6;
bool u_xlatb6;
float u_xlat7;
bool u_xlatb7;
float u_xlat8;
bool u_xlatb8;
float2 u_xlat9;
bool u_xlatb9;
float2 u_xlat10;
bool u_xlatb10;
float u_xlat11;
bool u_xlatb11;
float u_xlat12;
float u_xlat13;
bool u_xlatb13;
float u_xlat14;
bool u_xlatb14;
bool u_xlatb15;

    u_xlat0.xy = float2(float2(_OuterRadius, _OuterRadius)) + float2(_HalfWidthOuter, _HalfHeightOuter);
    u_xlat0.xy = u_xlat0.xy + u_xlat0.xy;
    u_xlat0.x = max(u_xlat0.y, u_xlat0.x);
    u_xlat0.x = u_xlat0.x * 1.10000002;
    u_xlat4.xy = i.uv.yx + float2(-0.5, -0.5);
    u_xlat1.xy = u_xlat0.xx * u_xlat4.xy;
    u_xlat9.xy = abs(u_xlat1.yx) + (-float2(_HalfWidthOuter, _HalfHeightOuter));
    u_xlat2.xy = max(u_xlat9.xy, float2(0.0, 0.0));
    u_xlat12 = dot(u_xlat2.xy, u_xlat2.xy);
    u_xlat12 = sqrt(u_xlat12);
    u_xlat9.x = max(u_xlat9.y, u_xlat9.x);
    u_xlat9.x = min(u_xlat9.x, 0.0);
    u_xlat12 = u_xlat12 + u_xlat9.x;
    u_xlat12 = u_xlat12 + (-_OuterRadius);
    u_xlat9.xy = abs(u_xlat1.yx) + (-float2(_HalfWidthInner, _HalfHeightInner));
    u_xlat2.xy = max(u_xlat9.xy, float2(0.0, 0.0));
    u_xlat2.x = dot(u_xlat2.xy, u_xlat2.xy);
    u_xlat2.x = sqrt(u_xlat2.x);
    u_xlat9.x = max(u_xlat9.y, u_xlat9.x);
    u_xlat9.x = min(u_xlat9.x, 0.0);
    u_xlat9.x = u_xlat9.x + u_xlat2.x;
    u_xlat9.x = u_xlat9.x + (-_InnerRadius);
    u_xlat13 = _Feather * -2.0;
    u_xlat12 = u_xlat12 + (-_Feather);
    u_xlat13 = float(1.0) / u_xlat13;
    u_xlat12 = u_xlat12 * u_xlat13;
    u_xlat12 = clamp(u_xlat12, 0.0, 1.0);
    u_xlat13 = u_xlat12 * -2.0 + 3.0;
    u_xlat12 = u_xlat12 * u_xlat12;
    u_xlat12 = u_xlat12 * u_xlat13;
    u_xlat13 = _Feather + _Feather;
    u_xlat9.x = u_xlat9.x + _Feather;
    u_xlat13 = float(1.0) / u_xlat13;
    u_xlat9.x = u_xlat13 * u_xlat9.x;
    u_xlat9.x = clamp(u_xlat9.x, 0.0, 1.0);
    u_xlat13 = u_xlat9.x * -2.0 + 3.0;
    u_xlat9.x = u_xlat9.x * u_xlat9.x;
    u_xlat9.x = u_xlat9.x * u_xlat13;
    u_xlat12 = u_xlat12 * u_xlat9.x;
    u_xlatb9 = u_xlat12<0.00999999978;
    if(u_xlatb9){discard;}
    u_xlat9.x = dot(float3(_HalfHeightOuter, _HalfWidthOuter, _OuterRadius), float3(4.0, 4.0, 6.28318548));
    u_xlatb13 = u_xlat1.x>=_HalfHeightOuter;
    if(u_xlatb13){
        u_xlatb13 = u_xlat1.y>=0.0;
        if(u_xlatb13){
            u_xlatb13 = _HalfWidthOuter>=u_xlat1.y;
            u_xlat2.xy = u_xlat4.xy * u_xlat0.xx + (-float2(_HalfHeightOuter, _HalfWidthOuter));
            u_xlat10.x = min(abs(u_xlat2.y), abs(u_xlat2.x));
            u_xlat14 = max(abs(u_xlat2.y), abs(u_xlat2.x));
            u_xlat14 = float(1.0) / u_xlat14;
            u_xlat10.x = u_xlat14 * u_xlat10.x;
            u_xlat14 = u_xlat10.x * u_xlat10.x;
            u_xlat3 = u_xlat14 * 0.0208350997 + -0.0851330012;
            u_xlat3 = u_xlat14 * u_xlat3 + 0.180141002;
            u_xlat3 = u_xlat14 * u_xlat3 + -0.330299497;
            u_xlat14 = u_xlat14 * u_xlat3 + 0.999866009;
            u_xlat3 = u_xlat14 * u_xlat10.x;
            u_xlatb7 = abs(u_xlat2.y)<abs(u_xlat2.x);
            u_xlat3 = u_xlat3 * -2.0 + 1.57079637;
            u_xlat3 = u_xlatb7 ? u_xlat3 : float(0.0);
            u_xlat10.x = u_xlat10.x * u_xlat14 + u_xlat3;
            u_xlatb14 = u_xlat2.y<(-u_xlat2.y);
            u_xlat14 = u_xlatb14 ? -3.14159274 : float(0.0);
            u_xlat10.x = u_xlat14 + u_xlat10.x;
            u_xlat14 = min(u_xlat2.y, u_xlat2.x);
            u_xlat2.x = max(u_xlat2.y, u_xlat2.x);
            u_xlatb6 = u_xlat14<(-u_xlat14);
            u_xlatb2 = u_xlat2.x>=(-u_xlat2.x);
            u_xlatb2 = u_xlatb2 && u_xlatb6;
            u_xlat2.x = (u_xlatb2) ? (-u_xlat10.x) : u_xlat10.x;
            u_xlat2.x = (-u_xlat2.x) + 1.57079637;
            u_xlat2.x = u_xlat2.x * _OuterRadius + _HalfWidthOuter;
            u_xlat13 = (u_xlatb13) ? u_xlat1.y : u_xlat2.x;
        } else {
            u_xlatb2 = u_xlat1.y>=(-_HalfWidthOuter);
            u_xlat6 = u_xlat4.y * u_xlat0.x + u_xlat9.x;
            u_xlat10.x = u_xlat4.x * u_xlat0.x + (-_HalfHeightOuter);
            u_xlat14 = u_xlat4.y * u_xlat0.x + _HalfWidthOuter;
            u_xlat3 = min(abs(u_xlat14), abs(u_xlat10.x));
            u_xlat7 = max(abs(u_xlat14), abs(u_xlat10.x));
            u_xlat7 = float(1.0) / u_xlat7;
            u_xlat3 = u_xlat7 * u_xlat3;
            u_xlat7 = u_xlat3 * u_xlat3;
            u_xlat11 = u_xlat7 * 0.0208350997 + -0.0851330012;
            u_xlat11 = u_xlat7 * u_xlat11 + 0.180141002;
            u_xlat11 = u_xlat7 * u_xlat11 + -0.330299497;
            u_xlat7 = u_xlat7 * u_xlat11 + 0.999866009;
            u_xlat11 = u_xlat7 * u_xlat3;
            u_xlatb15 = abs(u_xlat14)<abs(u_xlat10.x);
            u_xlat11 = u_xlat11 * -2.0 + 1.57079637;
            u_xlat11 = u_xlatb15 ? u_xlat11 : float(0.0);
            u_xlat3 = u_xlat3 * u_xlat7 + u_xlat11;
            u_xlatb7 = u_xlat14<(-u_xlat14);
            u_xlat7 = u_xlatb7 ? -3.14159274 : float(0.0);
            u_xlat3 = u_xlat7 + u_xlat3;
            u_xlat7 = min(u_xlat14, u_xlat10.x);
            u_xlat10.x = max(u_xlat14, u_xlat10.x);
            u_xlatb14 = u_xlat7<(-u_xlat7);
            u_xlatb10 = u_xlat10.x>=(-u_xlat10.x);
            u_xlatb10 = u_xlatb10 && u_xlatb14;
            u_xlat10.x = (u_xlatb10) ? (-u_xlat3) : u_xlat3;
            u_xlat14 = u_xlat9.x + (-_HalfWidthOuter);
            u_xlat14 = _OuterRadius * 1.57079637 + u_xlat14;
            u_xlat10.x = (-u_xlat10.x) * _OuterRadius + u_xlat14;
            u_xlat13 = (u_xlatb2) ? u_xlat6 : u_xlat10.x;
        }
    } else {
        u_xlatb1 = (-_HalfHeightOuter)>=u_xlat1.x;
        if(u_xlatb1){
            u_xlatb1 = u_xlat1.y>=0.0;
            if(u_xlatb1){
                u_xlatb1 = _HalfWidthOuter>=u_xlat1.y;
                u_xlat2.x = _OuterRadius * 1.57079637 + _HalfWidthOuter;
                u_xlat2.x = _HalfHeightOuter * 2.0 + u_xlat2.x;
                u_xlat6 = _OuterRadius * 1.57079637 + u_xlat2.x;
                u_xlat10.x = (-u_xlat4.y) * u_xlat0.x + _HalfWidthOuter;
                u_xlat6 = u_xlat10.x + u_xlat6;
                u_xlat10.x = u_xlat4.x * u_xlat0.x + _HalfHeightOuter;
                u_xlat14 = u_xlat4.y * u_xlat0.x + (-_HalfWidthOuter);
                u_xlat3 = min(abs(u_xlat14), abs(u_xlat10.x));
                u_xlat7 = max(abs(u_xlat14), abs(u_xlat10.x));
                u_xlat7 = float(1.0) / u_xlat7;
                u_xlat3 = u_xlat7 * u_xlat3;
                u_xlat7 = u_xlat3 * u_xlat3;
                u_xlat11 = u_xlat7 * 0.0208350997 + -0.0851330012;
                u_xlat11 = u_xlat7 * u_xlat11 + 0.180141002;
                u_xlat11 = u_xlat7 * u_xlat11 + -0.330299497;
                u_xlat7 = u_xlat7 * u_xlat11 + 0.999866009;
                u_xlat11 = u_xlat7 * u_xlat3;
                u_xlatb15 = abs(u_xlat14)<abs(u_xlat10.x);
                u_xlat11 = u_xlat11 * -2.0 + 1.57079637;
                u_xlat11 = u_xlatb15 ? u_xlat11 : float(0.0);
                u_xlat3 = u_xlat3 * u_xlat7 + u_xlat11;
                u_xlatb7 = u_xlat14<(-u_xlat14);
                u_xlat7 = u_xlatb7 ? -3.14159274 : float(0.0);
                u_xlat3 = u_xlat7 + u_xlat3;
                u_xlat7 = min(u_xlat14, u_xlat10.x);
                u_xlat10.x = max(u_xlat14, u_xlat10.x);
                u_xlatb14 = u_xlat7<(-u_xlat7);
                u_xlatb10 = u_xlat10.x>=(-u_xlat10.x);
                u_xlatb10 = u_xlatb10 && u_xlatb14;
                u_xlat10.x = (u_xlatb10) ? (-u_xlat3) : u_xlat3;
                u_xlat2.x = (-u_xlat10.x) * _OuterRadius + u_xlat2.x;
                u_xlat13 = (u_xlatb1) ? u_xlat6 : u_xlat2.x;
            } else {
                u_xlatb1 = u_xlat1.y>=(-_HalfWidthOuter);
                u_xlat2.x = _OuterRadius * 1.57079637 + _HalfWidthOuter;
                u_xlat2.x = _HalfHeightOuter * 2.0 + u_xlat2.x;
                u_xlat6 = _OuterRadius * 1.57079637 + u_xlat2.x;
                u_xlat10.x = (-u_xlat4.y) * u_xlat0.x + _HalfWidthOuter;
                u_xlat6 = u_xlat10.x + u_xlat6;
                u_xlat10.xy = u_xlat4.xy * u_xlat0.xx + float2(_HalfHeightOuter, _HalfWidthOuter);
                u_xlat8 = min(abs(u_xlat10.y), abs(u_xlat10.x));
                u_xlat3 = max(abs(u_xlat10.y), abs(u_xlat10.x));
                u_xlat3 = float(1.0) / u_xlat3;
                u_xlat8 = u_xlat8 * u_xlat3;
                u_xlat3 = u_xlat8 * u_xlat8;
                u_xlat7 = u_xlat3 * 0.0208350997 + -0.0851330012;
                u_xlat7 = u_xlat3 * u_xlat7 + 0.180141002;
                u_xlat7 = u_xlat3 * u_xlat7 + -0.330299497;
                u_xlat3 = u_xlat3 * u_xlat7 + 0.999866009;
                u_xlat7 = u_xlat8 * u_xlat3;
                u_xlatb11 = abs(u_xlat10.y)<abs(u_xlat10.x);
                u_xlat7 = u_xlat7 * -2.0 + 1.57079637;
                u_xlat7 = u_xlatb11 ? u_xlat7 : float(0.0);
                u_xlat8 = u_xlat8 * u_xlat3 + u_xlat7;
                u_xlatb3 = u_xlat10.y<(-u_xlat10.y);
                u_xlat3 = u_xlatb3 ? -3.14159274 : float(0.0);
                u_xlat8 = u_xlat8 + u_xlat3;
                u_xlat3 = min(u_xlat10.y, u_xlat10.x);
                u_xlat10.x = max(u_xlat10.y, u_xlat10.x);
                u_xlatb14 = u_xlat3<(-u_xlat3);
                u_xlatb10 = u_xlat10.x>=(-u_xlat10.x);
                u_xlatb10 = u_xlatb10 && u_xlatb14;
                u_xlat8 = (u_xlatb10) ? (-u_xlat8) : u_xlat8;
                u_xlat2.x = _HalfWidthOuter * 2.0 + u_xlat2.x;
                u_xlat8 = (-u_xlat8) * _OuterRadius + u_xlat2.x;
                u_xlat13 = (u_xlatb1) ? u_xlat6 : u_xlat8;
            }
        } else {
            u_xlatb8 = _HalfWidthOuter<u_xlat1.y;
            u_xlat1.x = _OuterRadius * 1.57079637 + _HalfWidthOuter;
            u_xlat2.x = (-u_xlat4.x) * u_xlat0.x + _HalfHeightOuter;
            u_xlat1.x = u_xlat1.x + u_xlat2.x;
            u_xlatb5 = u_xlat1.y<(-_HalfWidthOuter);
            u_xlat2.x = _OuterRadius * 4.71238899 + _HalfWidthOuter;
            u_xlat2.x = _HalfHeightOuter * 2.0 + u_xlat2.x;
            u_xlat2.x = _HalfWidthOuter * 2.0 + u_xlat2.x;
            u_xlat0.x = u_xlat4.x * u_xlat0.x + _HalfHeightOuter;
            u_xlat0.x = u_xlat0.x + u_xlat2.x;
            u_xlat0.x = u_xlatb5 ? u_xlat0.x : float(0.0);
            u_xlat13 = (u_xlatb8) ? u_xlat1.x : u_xlat0.x;
        }
    }
    u_xlat0.x = (-u_xlat13) / u_xlat9.x;
    u_xlat0.x = frac(u_xlat0.x);
    u_xlat4.x = _Progress * -100.0 + 1.0;
    u_xlat4.x = clamp(u_xlat4.x, 0.0, 1.0);
    u_xlat1.xy = ((float2)(_Progress)) + float2(-0.99000001, -0.995000005);
    u_xlat1.xy = u_xlat1.xy * float2(100.000099, 200.000198);
    u_xlat1.xy = clamp(u_xlat1.xy, 0.0, 1.0);
    u_xlat4.x = (-u_xlat4.x) + 1.0;
    u_xlat8 = (-u_xlat1.x) + 1.0;
    u_xlat4.x = u_xlat8 * u_xlat4.x;
    u_xlat4.x = u_xlat4.x * 0.00600000005;
    u_xlat4.x = max(u_xlat4.x, 9.99999975e-05);
    u_xlat8 = u_xlat4.x + _Progress;
    u_xlat4.x = (-u_xlat4.x) + _Progress;
    u_xlat1.x = (-u_xlat8) + u_xlat4.x;
    u_xlat8 = (-u_xlat8) + u_xlat0.x;
    u_xlat1.x = float(1.0) / u_xlat1.x;
    u_xlat8 = u_xlat8 * u_xlat1.x;
    u_xlat8 = clamp(u_xlat8, 0.0, 1.0);
    u_xlat1.x = u_xlat8 * -2.0 + 3.0;
    u_xlat8 = u_xlat8 * u_xlat8;
    u_xlat8 = u_xlat8 * u_xlat1.x;
    u_xlatb4 = u_xlat4.x>=u_xlat0.x;
    u_xlat4.x = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat4.x = max(u_xlat4.x, u_xlat8);
    u_xlat0.x = u_xlat1.y * 0.00499999989 + u_xlat0.x;
    u_xlat0.x = u_xlat0.x * 200.0;
    u_xlat0.x = min(u_xlat0.x, 1.0);
    u_xlat8 = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = u_xlat0.x * u_xlat8;
    u_xlat0.x = u_xlat0.x * u_xlat4.x;
    u_xlatb4 = _Progress>=0.00100000005;
    u_xlat4.x = u_xlatb4 ? 1.0 : float(0.0);
    u_xlat0.x = u_xlat4.x * u_xlat0.x;
    u_xlat4.xy = i.uv.xy * _FillTex_ST.xy + _FillTex_ST.zw;
    u_xlat16_4 = tex2Dbias(_FillTex,float4(u_xlat4.xy,0,_GlobalMipBias.x)).x;
    u_xlat4.x = log2(u_xlat16_4);
    u_xlat4.x = u_xlat4.x * 0.349999994;
    u_xlat4.x = exp2(u_xlat4.x);
    u_xlat4.x = min(u_xlat4.x, 1.0);
    u_xlat4.x = u_xlat4.x * 0.75 + 0.25;
    u_xlat16_1.xyz = u_xlat4.xxx * _FillColor.xyz;
    u_xlat16_1.xyz = clamp(u_xlat16_1.xyz, 0.0, 1.0);
    u_xlat16_1.w = _FillColor.w;
    u_xlat16_1.w = clamp(u_xlat16_1.w, 0.0, 1.0);
    u_xlat16_2 = u_xlat16_1 * float4(-2.0, -2.0, -2.0, -2.0) + float4(3.0, 3.0, 3.0, 3.0);
    u_xlat16_1 = u_xlat16_1 * u_xlat16_1;
    u_xlat1 = u_xlat16_2 * u_xlat16_1 + (-_TrackColor);
    u_xlat1 = u_xlat0.xxxx * u_xlat1 + _TrackColor;
    u_xlat1 = u_xlat1 * i.color;
    u_xlat1.w = u_xlat12 * u_xlat1.w;
    result = u_xlat1;
    return result;

}
ENDCG
}
}
}
