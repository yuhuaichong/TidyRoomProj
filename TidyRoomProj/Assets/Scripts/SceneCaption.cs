using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LxHdCode
{
    // Values on the prefab come from its original text component and shared font material.
    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "WorldLabel")]
public sealed class SceneCaption : MonoBehaviour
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
        [SerializeField] TextMeshPro label;
        public TMP_FontAsset bakedLatinFont,bakedChineseFont;
        public Material bakedLatinStyle,bakedChineseStyle;
#if UNITY_EDITOR
        public void AttachPreparedCopy(TextMeshPro copyEntry,TMP_FontAsset latinTypeface,TMP_FontAsset chineseTypeface,Material latinSurface,Material chineseSurface){label=copyEntry;bakedLatinFont=latinTypeface;bakedChineseFont=chineseTypeface;bakedLatinStyle=latinSurface;bakedChineseStyle=chineseSurface;}
#endif
        static TMP_FontAsset chineseEntry,latinEntry;
        static readonly Dictionary<(string,bool),Material> materialsEntry=new Dictionary<(string,bool),Material>();
        static TMP_FontAsset ReadTypeface(bool enableChinese)
        {
            if(!chineseEntry)
            {
                chineseEntry=Resources.Load<TMP_FontAsset>("Fonts/Baked/Chinese");
                latinEntry=Resources.Load<TMP_FontAsset>("Fonts/Baked/Latin");
                chineseEntry.isMultiAtlasTexturesEnabled=true;
                latinEntry.fallbackFontAssetTable=new List<TMP_FontAsset>{chineseEntry};
                materialsEntry.Clear();
            }
            return enableChinese?chineseEntry:latinEntry;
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
            Assign(caption);
            if(curved)
            {
                if(!TryGetComponent<ChamberArchedCopy>(out var arc))arc=gameObject.AddComponent<ChamberArchedCopy>();
                arc.ConfigureEntry(curveAngle,curveRadius);
            }
        }
        public void Assign(string entryEntryEntry)
        {
            caption=entryEntryEntry;
            if(!label)return;
            bool enableChinese=false;
            if(entryEntryEntry!=null)foreach(char chEntry in entryEntryEntry)if(chEntry>=0x2e80 && chEntry<=0xfeff){enableChinese=true;break;}
            var preparedTypeface=enableChinese?bakedChineseFont:bakedLatinFont;
            var preparedAppearance=enableChinese?bakedChineseStyle:bakedLatinStyle;
            if(preparedTypeface&&preparedAppearance){
                if(label.font!=preparedTypeface){label.font=preparedTypeface;label.fontSharedMaterial=preparedAppearance;}
                label.text=entryEntryEntry;return;
            }
            var typeface=ReadTypeface(enableChinese);
            var codeEntry=(styleKey??"",enableChinese);
            if(!materialsEntry.TryGetValue(codeEntry,out var appearanceEntryEntry))
            {
                appearanceEntryEntry=new Material(typeface.material);
                var separationMember=Shader.Find("TextMeshPro/Distance Field");
                if(separationMember&&separationMember.isSupported)appearanceEntryEntry.shader=separationMember;
                appearanceEntryEntry.SetColor(ShaderUtilities.ID_FaceColor,face);
                appearanceEntryEntry.SetColor(ShaderUtilities.ID_OutlineColor,edge);
                appearanceEntryEntry.SetFloat(ShaderUtilities.ID_OutlineWidth,width);
                appearanceEntryEntry.SetFloat(ShaderUtilities.ID_FaceDilate,dilate);
                if(width>0)appearanceEntryEntry.EnableKeyword("OUTLINE_ON");
                if(underlay)
                {
                    appearanceEntryEntry.EnableKeyword("UNDERLAY_ON");
                    appearanceEntryEntry.SetColor("_UnderlayColor",underColor);
                    appearanceEntryEntry.SetFloat("_UnderlayOffsetX",underOffsetX);appearanceEntryEntry.SetFloat("_UnderlayOffsetY",underOffsetY);
                    appearanceEntryEntry.SetFloat("_UnderlayDilate",underDilate);appearanceEntryEntry.SetFloat("_UnderlaySoftness",underSoftness);
                }
                materialsEntry[codeEntry]=appearanceEntryEntry;
            }
            label.font=typeface;label.fontSharedMaterial=appearanceEntryEntry;label.color=tint;label.text=entryEntryEntry;
        }
    }
}
