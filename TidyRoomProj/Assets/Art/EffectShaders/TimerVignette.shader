Shader "Tidy Room/Timer Vignette" {
	Properties {
		_MainTex ("Main Texture", 2D) = "white" {}
		_EdgeThickness ("Edge Thickness", Float) = 0.05
		_EdgeSmoothness ("Edge Smoothness", Range(0, 10)) = 1.7
		_CornerRadius ("Corner Radius", Float) = 0.06
		_AspectRatio ("Aspect Ratio", Float) = 0.4616601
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
float _EdgeThickness;
float _EdgeSmoothness;
float _CornerRadius;
float _AspectRatio;
float2 _GlobalMipBias;
v2f vert(appdata v) {
v2f o=(v2f)0;
float4x4 objectMatrix=transpose(unity_ObjectToWorld),vpMatrix=transpose(UNITY_MATRIX_VP);
float4 u_xlat0;
float4 u_xlat1;

    o.uv.xy = v.uv.xy;
    u_xlat0 = v.vertex.yyyy * objectMatrix[1];
    u_xlat0 = objectMatrix[0] * v.vertex.xxxx + u_xlat0;
    u_xlat0 = objectMatrix[2] * v.vertex.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + objectMatrix[3];
    u_xlat1 = u_xlat0.yyyy * vpMatrix[1];
    u_xlat1 = vpMatrix[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = vpMatrix[2] * u_xlat0.zzzz + u_xlat1;
    o.vertex = vpMatrix[3] * u_xlat0.wwww + u_xlat1;
    o.color = v.color;
    return o;

}
float4 frag(v2f i):SV_Target {
float4 result=0;
float2 u_xlat0;
float2 u_xlat1;
float2 u_xlat2;
bool2 u_xlatb2;
float u_xlat4;
float u_xlat6;

    u_xlat0.x = i.uv.y / _AspectRatio;
    u_xlat2.xy = (-i.uv.xy) + float2(1.0, 1.0);
    u_xlat4 = u_xlat2.y / _AspectRatio;
    u_xlat1.x = min(u_xlat2.x, i.uv.x);
    u_xlat1.y = min(u_xlat0.x, u_xlat4);
    u_xlat0.xy = (-u_xlat1.xy) + float2(float2(_CornerRadius, _CornerRadius));
    u_xlat0.xy = max(u_xlat0.xy, float2(0.0, 0.0));
    u_xlat0.x = dot(u_xlat0.xy, u_xlat0.xy);
    u_xlat0.x = sqrt(u_xlat0.x);
    u_xlat0.x = (-u_xlat0.x) + _CornerRadius;
    u_xlatb2.xy = (u_xlat1.xyxx < float4(_CornerRadius, _CornerRadius, _CornerRadius, _CornerRadius)).xy;
    u_xlat6 = min(u_xlat1.y, u_xlat1.x);
    u_xlatb2.x = u_xlatb2.y && u_xlatb2.x;
    u_xlat0.x = (u_xlatb2.x) ? u_xlat0.x : u_xlat6;
    u_xlat2.x = (-_EdgeSmoothness) + 1.0;
    u_xlat0.x = (-u_xlat2.x) * _EdgeThickness + u_xlat0.x;
    u_xlat2.x = (-u_xlat2.x) * _EdgeThickness + _EdgeThickness;
    u_xlat2.x = float(1.0) / u_xlat2.x;
    u_xlat0.x = u_xlat2.x * u_xlat0.x;
    u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
    u_xlat2.x = u_xlat0.x * -2.0 + 3.0;
    u_xlat0.x = u_xlat0.x * u_xlat0.x;
    u_xlat0.x = (-u_xlat2.x) * u_xlat0.x + 1.0;
    u_xlat0.x = u_xlat0.x * i.color.w;
    result.w = u_xlat0.x;
    result.xyz = i.color.xyz;
    return result;

}
ENDCG
}
}
}
