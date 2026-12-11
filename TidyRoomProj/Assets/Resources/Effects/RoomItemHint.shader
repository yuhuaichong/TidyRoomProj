Shader "TidyRoom/Room Item Hint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        _Color ("Tint",Color)=(1,1,1,1)
        _InnerOutlineColor ("Inner outline",Color)=(1.6,1.35,.45,1)
        _SineGlowColor ("Glow",Color)=(.3,.24,.06,0)
        _SineGlowFrequency ("Glow frequency",Float)=5
        _SineGlowMax ("Glow maximum",Float)=.8
        [HideInInspector] _RendererColor ("Renderer Color",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Hint
            #include "UnitySprites.cginc"
            half4 _InnerOutlineColor,_SineGlowColor;
            float4 _MainTex_TexelSize;
            half _SineGlowFrequency,_SineGlowMax;
            fixed4 Hint(v2f input):SV_Target
            {
                float2 uv=input.texcoord;
                float2 shift=_MainTex_TexelSize.xy*4;
                half4 color=SampleSpriteTexture(uv)*input.color;
                half neighbors=min(min(SampleSpriteTexture(uv+float2(shift.x,0)).a,SampleSpriteTexture(uv-float2(shift.x,0)).a),
                    min(SampleSpriteTexture(uv+float2(0,shift.y)).a,SampleSpriteTexture(uv-float2(0,shift.y)).a));
                half pulse=(.5+.5*sin(_Time.y*_SineGlowFrequency))*_SineGlowMax;
                color.rgb=lerp(color.rgb,_InnerOutlineColor.rgb,saturate(color.a-neighbors));
                color.rgb=(color.rgb+_SineGlowColor.rgb*pulse)*color.a;
                return color;
            }
            ENDCG
        }
    }
}
