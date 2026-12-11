// Enabled unlit additive variant translated from the release GLES program.
Shader "Tidy Room/Reward Rays"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _SingleChannel ("Single channel", Float) = 1
        _HdrMultiply ("HDR multiplier", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination", Float) = 1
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
            sampler2D _MainTex;float _SingleChannel,_HdrMultiply;
            v2f vert(appdata v)
            {v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
            half4 frag(v2f i):SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv);
                c=_SingleChannel>0?half4(1,1,1,c.r):c;
                c*=i.color;c.a=min(c.a,1);
                if(_HdrMultiply>0)c.rgb*=max(1.055*pow(_HdrMultiply,1/2.4)-.055,0);
                return c;
            }
            ENDCG
        }
    }
}
