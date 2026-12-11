Shader "TidyRoom/Basket Tint"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _DesaturationStrength("Desaturation",Range(0,1))=0.69
        [HideInInspector] _RendererColor("Renderer Color",Color)=(1,1,1,1)
        [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Tint
            #include "UnitySprites.cginc"
            half _DesaturationStrength;
            fixed4 Tint(v2f input):SV_Target
            {
                fixed4 color=SampleSpriteTexture(input.texcoord)*input.color;
                half grey=dot(color.rgb,half3(0.299,0.587,0.114));
                color.rgb=lerp(color.rgb,grey.xxx,_DesaturationStrength)*color.a;
                return color;
            }
            ENDCG
        }
    }
}
