using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TidyRoom
{
    // Values on the prefab come from its original text component and shared font material.
    public sealed class WorldLabel : MonoBehaviour
    {
        public string caption,styleKey;
        public float size=2,width,dilate,minSize,maxSize;
        public Color tint=Color.white,face=Color.white,edge=Color.black,underColor;
        public bool vertexGradient;
        public bool curved;
        public float curveAngle,curveRadius;
        public Color gradientTopLeft=Color.white,gradientTopRight=Color.white,gradientBottomLeft=Color.white,gradientBottomRight=Color.white;
        public int layerId,order,horizontal=2,vertical=512,fontStyle;
        public bool autoSize,underlay;
        public float underOffsetX,underOffsetY,underDilate,underSoftness;
        public Vector4 margin;
        TextMeshPro label;
        static TMP_FontAsset chinese,latin;
        static readonly Dictionary<(string,bool),Material> materials=new Dictionary<(string,bool),Material>();
        static TMP_FontAsset GetFont(bool useChinese)
        {
            if(!chinese)
            {
                chinese=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Fonts/NotoSansSC-Black"));
                latin=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Fonts/BangoPro"));
                chinese.isMultiAtlasTexturesEnabled=true;
                latin.fallbackFontAssetTable=new List<TMP_FontAsset>{chinese};
                materials.Clear();
            }
            return useChinese?chinese:latin;
        }
        void OnEnable()
        {
            if(!label)
            {
                if(!TryGetComponent<TextMeshPro>(out label))label=gameObject.AddComponent<TextMeshPro>();
                label.fontSize=size;label.margin=margin;
                label.enableAutoSizing=autoSize;
                if(autoSize){label.fontSizeMin=Mathf.Max(.1f,minSize);label.fontSizeMax=Mathf.Max(size,maxSize);}
                label.fontStyle=(FontStyles)fontStyle;
                label.horizontalAlignment=(HorizontalAlignmentOptions)horizontal;
                label.verticalAlignment=(VerticalAlignmentOptions)vertical;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.overflowMode=TextOverflowModes.Overflow;
                label.sortingLayerID=layerId;label.sortingOrder=order;
                label.enableVertexGradient=vertexGradient;
                label.colorGradient=new VertexGradient(gradientTopLeft,gradientTopRight,gradientBottomLeft,gradientBottomRight);
            }
            Set(caption);
            if(curved)
            {
                if(!TryGetComponent<RoomCurvedText>(out var curve))curve=gameObject.AddComponent<RoomCurvedText>();
                curve.Configure(curveAngle,curveRadius);
            }
        }
        public void Set(string value)
        {
            caption=value;
            if(!label)return;
            bool useChinese=false;
            if(value!=null)foreach(char ch in value)if(ch>=0x2e80 && ch<=0xfeff){useChinese=true;break;}
            var font=GetFont(useChinese);
            var key=(styleKey??"",useChinese);
            if(!materials.TryGetValue(key,out var style))
            {
                style=new Material(font.material);
                var distanceField=Shader.Find("TextMeshPro/Distance Field");
                if(distanceField&&distanceField.isSupported)style.shader=distanceField;
                style.SetColor(ShaderUtilities.ID_FaceColor,face);
                style.SetColor(ShaderUtilities.ID_OutlineColor,edge);
                style.SetFloat(ShaderUtilities.ID_OutlineWidth,width);
                style.SetFloat(ShaderUtilities.ID_FaceDilate,dilate);
                if(width>0)style.EnableKeyword("OUTLINE_ON");
                if(underlay)
                {
                    style.EnableKeyword("UNDERLAY_ON");
                    style.SetColor("_UnderlayColor",underColor);
                    style.SetFloat("_UnderlayOffsetX",underOffsetX);style.SetFloat("_UnderlayOffsetY",underOffsetY);
                    style.SetFloat("_UnderlayDilate",underDilate);style.SetFloat("_UnderlaySoftness",underSoftness);
                }
                materials[key]=style;
            }
            label.font=font;label.fontSharedMaterial=style;label.color=tint;label.text=value;
        }
    }
}
