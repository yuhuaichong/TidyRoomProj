using System;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// One-time Editor migration. Runtime never executes these authoring steps.
namespace LxHdCode.EditorTools
{
public static partial class CommerceInterfaceTemplateComposition {
    const string Base="Assets/LargeCash/Resources/LargeCash/Views/LargeCashRoot.prefab";
    const string StageEntry="Assets/Resources/Views/LevelScenePrefab.prefab";
    public static void CaptureStage(){
        var application=Object.FindFirstObjectByType<GrandPayoutApplication>();var chamber=Object.FindFirstObjectByType<ChamberSession>();
        if(!EditorApplication.isPlaying||!application||application.ContainsPopupEntryEntry||!chamber.Prepared)throw new Exception("Ready QA level without popup required");
        var hostEntry=new GameObject("LargeCashRoot");
        var panelEntry=hostEntry.AddComponent<CommerceSurfacePanel>();
        var surfaceEntry=Object.Instantiate(application.LayerBase.gameObject,hostEntry.transform);surfaceEntry.name="LargeCashCanvas";
        panelEntry.overlayRoot=surfaceEntry.GetComponent<RectTransform>();
        panelEntry.safeArea=surfaceEntry.GetComponentsInChildren<DisplayUsableRegion>(true).First().GetComponent<RectTransform>();
        panelEntry.hud=(RectTransform)panelEntry.safeArea.Find("CommercialHUD");
        foreach(Transform descendant in panelEntry.overlayRoot)if(descendant!=panelEntry.safeArea)Object.DestroyImmediate(descendant.gameObject);
        string[] keepEntry={"wallet_band","nav_left_bg","icon","money_text","withdraw_btn","nav_right_bg","btn_set","btn_change","txt_level","barrage_track_0","big_barrage_panel"};
        foreach(Transform descendant in panelEntry.hud.Cast<Transform>().ToArray())if(!keepEntry.Contains(descendant.name))Object.DestroyImmediate(descendant.gameObject);
        foreach(var elementEntryEntryEntryEntry in hostEntry.GetComponentsInChildren<OriginElement>(true))Object.DestroyImmediate(elementEntryEntryEntryEntry);
        GrandPayoutApplication.CopyOn(panelEntry.hud,"money_text","$0.00");GrandPayoutApplication.CopyOn(panelEntry.hud,"txt_level","Level 1");
        GrandPayoutApplication.CopyOn(panelEntry.hud,"pop_text","Earn $500.00 more to\nwithdraw $500.00");
        var bandEntry=GrandPayoutApplication.Locate(panelEntry.hud,"wallet_band").GetComponent<Image>();
        const string skinEntry="Assets/LargeCash/Resources/LargeCash/Artwork/WalletPanel9Slice.asset";
        if(!AssetDatabase.LoadAssetAtPath<Sprite>(skinEntry))AssetDatabase.CreateAsset(Object.Instantiate(bandEntry.sprite),skinEntry);
        bandEntry.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(skinEntry);
        OffsetEntry(panelEntry.hud.gameObject);
        var eventsEntry=new GameObject("CommercialEventSystem",typeof(EventSystem),typeof(StandaloneInputModule));eventsEntry.transform.SetParent(hostEntry.transform,false);
        panelEntry.eventSystem=eventsEntry.GetComponent<EventSystem>();panelEntry.popupPrefabs=application.popupPrefabs;
        hostEntry.AddComponent<GrandPayoutApplication>();
        var baseTemplate=PrefabUtility.SaveAsPrefabAsset(hostEntry,Base);Object.DestroyImmediate(hostEntry);
        var stageEntry=PrefabUtility.LoadPrefabContents(StageEntry);
        try{
            var interfaceEntry=stageEntry.transform.Find("UI");var oldUpper=interfaceEntry.Find("Top");
            var platform=new GameObject("NativeHudCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));platform.transform.SetParent(interfaceEntry,false);
            var cEntry=platform.GetComponent<Canvas>();cEntry.renderMode=RenderMode.ScreenSpaceCamera;cEntry.planeDistance=8;cEntry.sortingOrder=200;
            var scalerEntry=platform.GetComponent<CanvasScaler>();scalerEntry.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scalerEntry.referenceResolution=new Vector2(750,1334);scalerEntry.matchWidthOrHeight=0;
            var upperEntry=new GameObject("Top",typeof(RectTransform),typeof(DisplayUsableRegion)).GetComponent<RectTransform>();upperEntry.SetParent(platform.transform,false);upperEntry.anchorMin=Vector2.zero;upperEntry.anchorMax=Vector2.one;upperEntry.pivot=new Vector2(0,1);upperEntry.offsetMin=upperEntry.offsetMax=Vector2.zero;
            foreach(Transform descendant in oldUpper.Cast<Transform>().ToArray())descendant.SetParent(upperEntry,false);
            Object.DestroyImmediate(oldUpper.gameObject);
            var originEntryEntry=chamber.levelView.Find("UI/Top");
            float unitEntry=chamber.roomCamera.orthographicSize*2*chamber.roomCamera.aspect/750;
            void Duplicate(Transform elementEntryEntryEntry,Transform srcEntry){
                var pEntry=chamber.roomCamera.WorldToScreenPoint(srcEntry.position);
                elementEntryEntryEntry.localPosition=new Vector3(pEntry.x/Screen.width*750,-(Screen.safeArea.yMax-pEntry.y)/Screen.width*750,0);
                elementEntryEntryEntry.localRotation=srcEntry.rotation;elementEntryEntryEntry.localScale=srcEntry.lossyScale/unitEntry;
            }
            foreach(Transform descendant in upperEntry){if(descendant.name=="RoomHud")continue;var srcEntry=originEntryEntry.Find(descendant.name);if(srcEntry)Duplicate(descendant,srcEntry);}
            var hudEntry=upperEntry.Find("RoomHud");hudEntry.localPosition=Vector3.zero;hudEntry.localScale=Vector3.one;
            foreach(Transform descendant in hudEntry){
                if(descendant.name=="Baskets"){
                    descendant.localPosition=Vector3.zero;descendant.localScale=Vector3.one;
                    foreach(Transform containerEntry in descendant){var srcEntry=originEntryEntry.Find("RoomHud/Baskets/"+containerEntry.name);if(srcEntry)Duplicate(containerEntry,srcEntry);}
                }else {var srcEntry=originEntryEntry.Find("RoomHud/"+descendant.name);if(srcEntry)Duplicate(descendant,srcEntry);}
            }
            var nestedEntry=(GameObject)PrefabUtility.InstantiatePrefab(baseTemplate,stageEntry.scene);nestedEntry.transform.SetParent(interfaceEntry,false);
            PrefabUtility.SaveAsPrefabAsset(stageEntry,StageEntry);
        }finally{PrefabUtility.UnloadPrefabContents(stageEntry);}
        AssetDatabase.SaveAssets();
        File.WriteAllText("../Analysis/LargeCashPrefab20261223-level.json","{\"level\":\""+StageEntry+"\",\"commercialRoot\":\""+Base+"\",\"nativeLayout\":\"CanvasScaler and authored transforms\"}");
    }
    public static void OffsetEntry(GameObject goEntry){
        var offsetEntry=goEntry.GetComponent<TemplateInterfacePanel>();if(!offsetEntry)offsetEntry=goEntry.AddComponent<TemplateInterfacePanel>();
        offsetEntry.nodes=goEntry.GetComponentsInChildren<Transform>(true);
    }
    public static void InspectionStageTemplate(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before prefab review");
        var sessionEntry=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(wEntry=>wEntry.GetType().Name=="GameView");if(sessionEntry)sessionEntry.maximized=false;
        var stageEntryEntry=UnityEditor.SceneManagement.PrefabStageUtility.OpenPrefab(StageEntry);
        EditorApplication.delayCall+=()=>{
            foreach(var displayEntryEntryEntry in stageEntryEntry.prefabContentsRoot.GetComponentsInChildren<InterfaceTemplateDisplayLens>())displayEntryEntryEntry.Renew();Canvas.ForceUpdateCanvases();
            var interfaceEntry=stageEntryEntry.prefabContentsRoot.transform.Find("UI");Bounds limits=default;bool anyEntry=false;
            foreach(var rendererEntry in interfaceEntry.GetComponentsInChildren<Renderer>())if(rendererEntry.enabled){if(!anyEntry){limits=rendererEntry.bounds;anyEntry=true;}else limits.Encapsulate(rendererEntry.bounds);}
            foreach(var drawing in interfaceEntry.GetComponentsInChildren<Graphic>())if(drawing.enabled){var cornersEntry=new Vector3[4];drawing.rectTransform.GetWorldCorners(cornersEntry);foreach(var cornerEntry in cornersEntry){if(!anyEntry){limits=new Bounds(cornerEntry,Vector3.one);anyEntry=true;}else limits.Encapsulate(cornerEntry);}}
            var panelEntry=SceneView.lastActiveSceneView??EditorWindow.GetWindow<SceneView>();panelEntry.in2DMode=true;
            var surfaceEntry=stageEntryEntry.prefabContentsRoot.GetComponentInChildren<CommerceSurfacePanel>().overlayRoot;
            var middleEntry=surfaceEntry.position;middleEntry.z=-250;float aspectEntry=Mathf.Max(.1f,panelEntry.position.width/Mathf.Max(1,panelEntry.position.height));
            float extent=Mathf.Max(surfaceEntry.rect.height*surfaceEntry.lossyScale.y/2,surfaceEntry.rect.width*surfaceEntry.lossyScale.x/aspectEntry/2)*1.1f;
            panelEntry.pivot=middleEntry;panelEntry.rotation=Quaternion.identity;panelEntry.size=extent;panelEntry.orthographic=true;panelEntry.Show();panelEntry.Focus();Selection.activeGameObject=surfaceEntry.gameObject;SceneView.RepaintAll();
        };
    }
    public static void ComposeDisplayLens(){
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var stageEntry=PrefabUtility.LoadPrefabContents(StageEntry);
        try{
            var existingEntry=stageEntry.GetComponentInChildren<InterfaceTemplateDisplayLens>();
            if(!existingEntry){var elementEntryEntryEntry=new GameObject("PrefabPreviewCamera",typeof(Camera),typeof(InterfaceTemplateDisplayLens));elementEntryEntryEntry.transform.SetParent(stageEntry.transform,false);existingEntry=elementEntryEntryEntry.GetComponent<InterfaceTemplateDisplayLens>();}
            existingEntry.referenceCanvas=stageEntry.GetComponentInChildren<CommerceSurfacePanel>().overlayRoot;existingEntry.nativeCanvas=stageEntry.transform.Find("UI/NativeHudCanvas").GetComponent<Canvas>();existingEntry.runtimePlaneDistance=8;existingEntry.Renew();PrefabUtility.SaveAsPrefabAsset(stageEntry,StageEntry);
        }finally{PrefabUtility.UnloadPrefabContents(stageEntry);}
    }
}

}
