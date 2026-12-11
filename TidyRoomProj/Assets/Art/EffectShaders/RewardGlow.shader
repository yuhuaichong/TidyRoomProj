// Enabled point-glow variant translated from the release GLES program.
Shader "Tidy Room/Reward Glow"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination", Float) = 1
        _GlowMin ("Minimum", Float) = 0
        _GlowMax ("Maximum", Float) = 1
        _MaxValue ("Clamp", Float) = 2
        _HdrMultiply ("HDR multiplier", Float) = 0
        _CFXR_GLOW_POW ("Glow power variant", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata {float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0;};
            float _GlowMin,_GlowMax,_MaxValue,_HdrMultiply,_CFXR_GLOW_POW;
            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float2 p=i.uv-.5;
                float glow=max(1-4*dot(p,p),0);
                if(_CFXR_GLOW_POW>.5)glow*=glow;
                if(_CFXR_GLOW_POW>1.5)glow*=glow;
                if(_CFXR_GLOW_POW>2.5)glow*=glow;
                float alpha=saturate(min(max(lerp(_GlowMin,_GlowMax,glow),0),_MaxValue)*saturate(glow*30)*i.color.a);
                float hdr=_HdrMultiply>0?max(1.055*pow(_HdrMultiply,1/2.4)-.055,0):1;
                return half4(i.color.rgb*hdr,alpha);
            }
            ENDCG
        }
    }
}
