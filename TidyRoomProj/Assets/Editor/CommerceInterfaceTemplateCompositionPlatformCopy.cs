using System;
using System.IO;
using System.Linq;
using TMPro;
using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object=UnityEngine.Object;

namespace LxHdCode.EditorTools
{
public static partial class CommerceInterfaceTemplateComposition {
    public static void ComposePlatformCopy(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before baking native UI");
        const string fontsEntry="Assets/Resources/Fonts/Baked/",stylesEntry="Assets/Art/Typography/BakedStyles/";
        Directory.CreateDirectory(fontsEntry);Directory.CreateDirectory(stylesEntry);AssetDatabase.Refresh();
        TMP_FontAsset Typeface(string titleEntry,string originEntryEntry){
            var routeEntry=fontsEntry+titleEntry+".asset";var assetEntry=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(routeEntry);if(assetEntry)return assetEntry;
            assetEntry=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>(originEntryEntry),90,9,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);assetEntry.name=titleEntry;assetEntry.isMultiAtlasTexturesEnabled=true;AssetDatabase.CreateAsset(assetEntry,routeEntry);AssetDatabase.AddObjectToAsset(assetEntry.material,assetEntry);return assetEntry;
        }
        var chineseEntry=Typeface("Chinese","Fonts/NotoSansSC-Black");var latinEntry=Typeface("Latin","Fonts/BangoPro");latinEntry.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{chineseEntry};
        Material Appearance(SceneCaption originEntryEntry,TMP_FontAsset typeface){
            var signatureEntryEntry=originEntryEntry.styleKey+originEntryEntry.face+originEntryEntry.edge+originEntryEntry.width+originEntryEntry.dilate+originEntryEntry.underlay+originEntryEntry.underColor+originEntryEntry.underOffsetX+originEntryEntry.underOffsetY+originEntryEntry.underDilate+originEntryEntry.underSoftness;
            var routeEntry=stylesEntry+typeface.name+"-"+Hash128.Compute(signatureEntryEntry)+".mat";var surfaceEntryEntry=AssetDatabase.LoadAssetAtPath<Material>(routeEntry);if(surfaceEntryEntry)return surfaceEntryEntry;
            surfaceEntryEntry=new Material(typeface.material);surfaceEntryEntry.shader=Shader.Find("TextMeshPro/Distance Field");surfaceEntryEntry.SetColor(ShaderUtilities.ID_FaceColor,originEntryEntry.face);surfaceEntryEntry.SetColor(ShaderUtilities.ID_OutlineColor,originEntryEntry.edge);surfaceEntryEntry.SetFloat(ShaderUtilities.ID_OutlineWidth,originEntryEntry.width);surfaceEntryEntry.SetFloat(ShaderUtilities.ID_FaceDilate,originEntryEntry.dilate);if(originEntryEntry.width>0)surfaceEntryEntry.EnableKeyword("OUTLINE_ON");
            if(originEntryEntry.underlay){surfaceEntryEntry.EnableKeyword("UNDERLAY_ON");surfaceEntryEntry.SetColor("_UnderlayColor",originEntryEntry.underColor);surfaceEntryEntry.SetFloat("_UnderlayOffsetX",originEntryEntry.underOffsetX);surfaceEntryEntry.SetFloat("_UnderlayOffsetY",originEntryEntry.underOffsetY);surfaceEntryEntry.SetFloat("_UnderlayDilate",originEntryEntry.underDilate);surfaceEntryEntry.SetFloat("_UnderlaySoftness",originEntryEntry.underSoftness);}
            AssetDatabase.CreateAsset(surfaceEntryEntry,routeEntry);return surfaceEntryEntry;
        }
        int prefabsEntry=0,labelsEntry=0;var captionGuid=AssetDatabase.AssetPathToGUID("Assets/Scripts/WorldLabel.cs");
        foreach(var guidEntry in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/Views"})){
            string routeEntry=AssetDatabase.GUIDToAssetPath(guidEntry);if(!File.ReadAllText(routeEntry).Contains(captionGuid))continue;
            var baseEntry=PrefabUtility.LoadPrefabContents(routeEntry);
            try{
                // The name-entry display is a fixed field, not a runtime-created text object.
                var entryEntry=baseEntry.transform.Find("Root/NameInput/Container/Input");
                if(entryEntry&&!entryEntry.Find("Entered Name")){
                    var originEntryEntry=entryEntry.Find("Canvas/InputField (TMP)/Text Area/Text").GetComponent<SceneCaption>();var elementEntryEntryEntry=new GameObject("Entered Name");elementEntryEntryEntry.transform.SetParent(entryEntry,false);var replicate=elementEntryEntryEntry.AddComponent<SceneCaption>();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(originEntryEntry),replicate);replicate.size*=.05f;replicate.minSize*=.05f;replicate.maxSize*=.05f;replicate.layerId=baseEntry.transform.Find("Root/NameInput/Container/Title").GetComponent<SceneCaption>().layerId;replicate.order=4;replicate.caption="";
                }
                foreach(var originEntryEntry in baseEntry.GetComponentsInChildren<SceneCaption>(true)){
                    var copyEntry=originEntryEntry.GetComponent<TextMeshPro>()??originEntryEntry.gameObject.AddComponent<TextMeshPro>();bool enableChinese=(originEntryEntry.caption??"").Any(chEntry=>chEntry>=0x2e80&&chEntry<=0xfeff);var typeface=enableChinese?chineseEntry:latinEntry;
                    typeface.TryAddCharacters(originEntryEntry.caption??"",out string missingEntry);copyEntry.font=typeface;copyEntry.fontSharedMaterial=Appearance(originEntryEntry,typeface);copyEntry.fontSize=originEntryEntry.size;copyEntry.margin=originEntryEntry.margin;copyEntry.enableAutoSizing=originEntryEntry.autoSize;if(originEntryEntry.autoSize){copyEntry.fontSizeMin=Mathf.Max(.1f,originEntryEntry.minSize);copyEntry.fontSizeMax=Mathf.Max(originEntryEntry.size,originEntryEntry.maxSize);}copyEntry.fontStyle=(FontStyles)originEntryEntry.fontStyle;copyEntry.horizontalAlignment=(HorizontalAlignmentOptions)originEntryEntry.horizontal;copyEntry.verticalAlignment=(VerticalAlignmentOptions)originEntryEntry.vertical;copyEntry.textWrappingMode=TextWrappingModes.NoWrap;copyEntry.overflowMode=TextOverflowModes.Overflow;copyEntry.sortingLayerID=originEntryEntry.layerId;copyEntry.sortingOrder=originEntryEntry.order;copyEntry.enableVertexGradient=originEntryEntry.vertexGradient;copyEntry.colorGradient=new VertexGradient(originEntryEntry.gradientTopLeft,originEntryEntry.gradientTopRight,originEntryEntry.gradientBottomLeft,originEntryEntry.gradientBottomRight);copyEntry.color=originEntryEntry.tint;copyEntry.text=originEntryEntry.caption;
                    originEntryEntry.AttachPreparedCopy(copyEntry,latinEntry,chineseEntry,Appearance(originEntryEntry,latinEntry),Appearance(originEntryEntry,chineseEntry));if(originEntryEntry.name=="Entered Name")copyEntry.rectTransform.sizeDelta=new Vector2(3,.65f);
                    if(originEntryEntry.curved){var arc=originEntryEntry.GetComponent<ChamberArchedCopy>()??originEntryEntry.gameObject.AddComponent<ChamberArchedCopy>();arc.ConfigureEntry(originEntryEntry.curveAngle,originEntryEntry.curveRadius);}
                    labelsEntry++;
                }
                PrefabUtility.SaveAsPrefabAsset(baseEntry,routeEntry);prefabsEntry++;
            }finally{PrefabUtility.UnloadPrefabContents(baseEntry);}
        }
        foreach(var typeface in new[]{latinEntry,chineseEntry}){foreach(var bitmap in typeface.atlasTextures)if(bitmap&&!AssetDatabase.Contains(bitmap))AssetDatabase.AddObjectToAsset(bitmap,typeface);EditorUtility.SetDirty(typeface);}
        AssetDatabase.SaveAssets();File.WriteAllText("../Analysis/LargeCashPrefabNativeText.json","{\"prefabs\":"+prefabsEntry+",\"authoredTextComponents\":"+labelsEntry+",\"runtimeFontConstruction\":false}");
    }
    public static void DisplayPlatformInterface(){
        var baseEntry=PrefabUtility.LoadPrefabContents("Assets/Resources/Views/LevelScenePrefab.prefab");
        try{
            var hudEntry=baseEntry.transform.Find("UI/NativeHudCanvas/Top/RoomHud");
            for(int iEntry=0;iEntry<3;iEntry++){
                var containerEntry=hudEntry.Find("Baskets/Basket"+iEntry);containerEntry.Find("Root").gameObject.SetActive(iEntry<2);containerEntry.Find("Locked").gameObject.SetActive(iEntry>=2);
                foreach(var captionEntry in containerEntry.GetComponentsInChildren<SceneCaption>(true)){
                    if(captionEntry.name=="Name")captionEntry.Assign("目标分类");
                    else if(captionEntry.transform.parent.name=="Count")captionEntry.Assign("0/5");
                    else if(captionEntry.transform.parent.parent.name=="FillButton")captionEntry.Assign("装满");
                    else if(captionEntry.transform.parent.parent.name=="AdRoot")captionEntry.Assign("解锁");
                }
                var lockedEntry=containerEntry.Find("Locked");if(lockedEntry.Find("AdRoot"))lockedEntry.Find("AdRoot").gameObject.SetActive(true);if(lockedEntry.Find("CoinRoot"))lockedEntry.Find("CoinRoot").gameObject.SetActive(false);
            }
            for(int iEntry=0;iEntry<7;iEntry++){
                var slotEntryEntry=hudEntry.Find("Tray/Slot"+iEntry);slotEntryEntry.Find("Root").gameObject.SetActive(iEntry<5);slotEntryEntry.Find("Locked").gameObject.SetActive(iEntry>=5);slotEntryEntry.Find("Root/Icon").GetComponent<SpriteRenderer>().enabled=false;
                var advert=slotEntryEntry.Find("Locked/Root/Button/AdIcon");if(advert)advert.gameObject.SetActive(true);var tokenEntry=slotEntryEntry.Find("Locked/Root/Button/CoinRoot");if(tokenEntry)tokenEntry.gameObject.SetActive(false);
            }
            PrefabUtility.SaveAsPrefabAsset(baseEntry,"Assets/Resources/Views/LevelScenePrefab.prefab");
        }finally{PrefabUtility.UnloadPrefabContents(baseEntry);}
        var chineseEntry=Resources.Load<TMP_FontAsset>("Fonts/Baked/Chinese");var latinEntry=Resources.Load<TMP_FontAsset>("Fonts/Baked/Latin");
        var copyEntry=string.Concat(Directory.GetFiles("Assets/Scripts","*.cs").Select(File.ReadAllText));
        string charactersEntry=new string(copyEntry.Where(cEntry=>cEntry>=0x2e80&&cEntry<=0xfeff).Concat("目标分类装满解锁零食文具套装0123456789/").Distinct().ToArray());
        chineseEntry.TryAddCharacters(charactersEntry,out string missingEntry);latinEntry.TryAddCharacters(new string(Enumerable.Range(32,95).Select(iEntry=>(char)iEntry).ToArray()),out missingEntry);
        foreach(var typeface in new[]{chineseEntry,latinEntry}){foreach(var bitmap in typeface.atlasTextures)if(bitmap&&!AssetDatabase.Contains(bitmap))AssetDatabase.AddObjectToAsset(bitmap,typeface);EditorUtility.SetDirty(typeface);}
        AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(chineseEntry),ImportAssetOptions.ForceUpdate);AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(latinEntry),ImportAssetOptions.ForceUpdate);
    }
}

}
