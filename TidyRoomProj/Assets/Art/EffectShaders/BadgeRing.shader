// Radial-fill equations translated from the release's intact GLES fragment.
Shader "Tidy Room/Progress Ring"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture",2D)="white" {}
        _Color ("Tint",Color)=(1,1,1,1)
        _Fill ("Fill",Range(0,1))=1
        _StartAngle ("Start Angle",Float)=0
        _Clockwise ("Clockwise",Float)=1
        _UVRect ("Sprite UV Rect",Vector)=(0,0,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            sampler2D _MainTex;float4 _Color,_UVRect;float _Fill,_StartAngle,_Clockwise;
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
            half4 frag(v2f i):SV_Target
            {
                float2 p=2*(i.uv-_UVRect.xy)/_UVRect.zw-1;
                float angle=atan2(p.x,p.y)/6.28318530718;
                if(_Clockwise<=.5)angle=-angle;
                angle=frac(angle-_StartAngle/360);
                float width=max(length(fwidth(p)),.00001);
                float opacity=saturate(min(angle,_Fill-angle)*length(p)*6.28318530718/width+.5);
                if(_Fill<=0)opacity=0;
                if(_Fill>=.9999)opacity=1;
                half4 color=tex2D(_MainTex,i.uv)*i.color;color.a*=opacity;return color;
            }
            ENDCG
        }
    }
}
