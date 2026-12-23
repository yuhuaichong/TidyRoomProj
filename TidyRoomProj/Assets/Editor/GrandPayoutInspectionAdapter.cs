using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using LxHdCode;
using Object=UnityEngine.Object;

namespace LxHdCode.EditorTools
{
[InitializeOnLoad]
public static class GrandPayoutInspectionAdapter {
    const string CommandEntry="UserSettings/LargeCashCommand.json";
    static string Exit=>Path.GetFullPath("../Analysis/LargeCashPrefab20261223");
    static GrandPayoutInspectionAdapter(){EditorApplication.update+=Pulse;}
    static void Pulse(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(CommandEntry))return;
        try{
            var cEntry=JObject.Parse(File.ReadAllText(CommandEntry));File.Delete(CommandEntry);Directory.CreateDirectory(Exit);
            switch(cEntry["action"]?.ToString()){
                case "play":
                    if(!EditorApplication.isPlaying){
                        EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity");
                        var gEntry=Object.FindFirstObjectByType<ChamberSession>();
                        if(cEntry["qa"]?.Value<bool>()==true){gEntry.useSave=true;gEntry.saveSlot="TidyRoom.LargeCash.CompactReview";gEntry.initialLevel=cEntry["level"]?.Value<int>()??1;if(cEntry["reset"]?.Value<bool>()==true){PlayerPrefs.DeleteKey(gEntry.saveSlot);PlayerPrefs.DeleteKey(gEntry.saveSlot+".PrivacyAccepted");PlayerPrefs.DeleteKey("LargeCash.tidyroom:"+gEntry.saveSlot+".Progress");PlayerPrefs.DeleteKey("arrow_newbie_withdraw_guide_v1:"+Uri.EscapeDataString("tidyroom:"+gEntry.saveSlot));PlayerPrefs.Save();}}
                        EditorApplication.isPlaying=true;
                    }break;
                case "resume-editor":EditorApplication.isPaused=false;break;
                case "stop":EditorApplication.isPlaying=false;break;
                case "native-name-fixture":
                    var titleSession=Object.FindFirstObjectByType<ChamberSession>();if(!titleSession||!titleSession.saveSlot.Contains("LargeCash.CompactReview"))throw new Exception("QA save required");titleSession.PresentPopup("EnterNamePopUp");break;
                case "notice-fixture":
                    var announcementSession=Object.FindFirstObjectByType<ChamberSession>();if(!announcementSession||!announcementSession.saveSlot.Contains("LargeCash.CompactReview"))throw new Exception("QA save required");PlayerPrefs.DeleteKey(announcementSession.saveSlot+".PrivacyAccepted");PlayerPrefs.Save();break;
                case "restore-editor":
                    if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
                    UnityEditor.SceneManagement.StageUtility.GoToMainStage();EditorSceneManager.OpenScene("Assets/Scenes/TidyRoom.unity");ChamberDisplay.Long();var normalEntry=Object.FindFirstObjectByType<ChamberSession>();
                    File.WriteAllText(Path.Combine(Exit,"restored-editor.json"),new JObject{{"playing",EditorApplication.isPlaying},{"scene","Assets/Scenes/TidyRoom.unity"},{"saveSlot",normalEntry.saveSlot},{"useSave",normalEntry.useSave},{"enableLargeCash",normalEntry.enableLargeCash}}.ToString());break;
                case "focus":ChamberDisplay.Long();var wEntry=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));wEntry.maximized=true;wEntry.Focus();break;
                case "size":if(cEntry["height"].Value<int>()==960)ChamberDisplay.Regular();else if(cEntry["height"].Value<int>()==1260)ChamberDisplay.BroadHandset();else ChamberDisplay.Long();break;
                case "export":AssetDatabase.ExportPackage("Assets/LargeCash",cEntry["path"].ToString(),ExportPackageOptions.Recurse);break;
                case "audit":
                    var issuesEntryEntry=new JArray();var prefabsEntry=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LargeCash"});
                    foreach(var guidEntry in prefabsEntry){string routeEntry=AssetDatabase.GUIDToAssetPath(guidEntry);var templateEntry=AssetDatabase.LoadAssetAtPath<GameObject>(routeEntry);foreach(var tEntry in templateEntry.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tEntry.gameObject)>0)issuesEntryEntry.Add(routeEntry+":"+tEntry.name);}
                    if(!Resources.Load<Shader>("LargeCash/Shaders/SourceRewardHalo"))issuesEntryEntry.Add("Missing dynamic reward Shader");
                    File.WriteAllText(Path.Combine(Exit,"resource-audit.json"),new JObject{{"prefabs",prefabsEntry.Length},{"missingScriptsOrShader",issuesEntryEntry},{"unity",Application.unityVersion},{"consoleLogPath",Application.consoleLogPath}}.ToString());break;
                case "prefab-audit":CommerceInterfaceTemplateInspection.RunEntryEntry();break;
                case "author-preview-camera":CommerceInterfaceTemplateComposition.ComposeDisplayLens();break;
                case "prefab-review":CommerceInterfaceTemplateComposition.InspectionStageTemplate();break;
                case "author-native-notice":CommerceInterfaceTemplateComposition.ComposePlatformAnnouncementDirector();break;
                case "author-notice":CommerceInterfaceTemplateComposition.ComposeAnnouncement();break;
                case "preview-native-ui":CommerceInterfaceTemplateComposition.DisplayPlatformInterface();break;
                case "finalize-ui":CommerceInterfaceTemplateComposition.FinalizeBindingsEntry();break;
                case "author-native-text":CommerceInterfaceTemplateComposition.ComposePlatformCopy();break;
                case "author-other":CommerceInterfaceTemplateComposition.ComposeOtherInterface();break;
                case "author-level":CommerceInterfaceTemplateComposition.CaptureStage();break;
                case "probe":ProbeEntry();break;
                case "capture":Object.FindFirstObjectByType<GrandPayoutApplication>().StartCoroutine(CaptureEntry(cEntry["name"].ToString()));break;
                case "seed":
                    if(!EditorApplication.isPlaying||!Object.FindFirstObjectByType<ChamberSession>().saveSlot.Contains("LargeCash.CompactReview"))throw new Exception("QA save required");
                    var aEntry=Object.FindFirstObjectByType<GrandPayoutApplication>();if(aEntry.ContainsPopupEntryEntry)throw new Exception("Close popup before seeding");
                    var statusEntry=DeviceAdvanceRepository.Checkpoint;statusEntry.Merge(cEntry["state"],new JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});PlayerPrefs.SetString(GrandPayoutApplication.PersistPrefix+".Progress",statusEntry.ToString());PlayerPrefs.Save();aEntry.RenewPlayer();ProbeEntry();break;
                case "pending-win-fixture":
                    var sessionEntry=Object.FindFirstObjectByType<ChamberSession>();if(!sessionEntry||!sessionEntry.saveSlot.Contains("LargeCash.CompactReview")||sessionEntry.Commerce.ContainsPopupEntryEntry)throw new Exception("QA save without popup required");
                    var roundEntry=(ChamberStage)typeof(ChamberSession).GetField("level",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(sessionEntry);
                    var advance=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));advance.atHome=false;advance.basketOrders=advance.basketOrders.Select(ignoredEntry=>-1).ToArray();advance.basketCounts=advance.basketCounts.Select(ignoredEntry=>0).ToArray();advance.nextOrder=roundEntry.Orders.Length;
                    PlayerPrefs.SetString(sessionEntry.saveSlot,JsonUtility.ToJson(advance));
                    var storedEntryEntry=DeviceAdvanceRepository.Checkpoint;var queued=DeviceAdvanceRepository.HandleEntry("ArrowRewardSettle",new JObject{{"settlement_id","win:room:"+sessionEntry.StageOrdinal},{"level_passed",1},{"progress_ver",storedEntryEntry["progress_ver"]},{"arrow_level_id",sessionEntry.StageOrdinal}});
                    PlayerPrefs.Save();File.WriteAllText(Path.Combine(Exit,"pending-win-fixture.json"),new JObject{{"fixture","QA completed-order snapshot, not an actually played extra room"},{"level",sessionEntry.StageOrdinal},{"quote",queued}}.ToString());
                    // Disable the normal quit save so this explicit disk snapshot survives the stop.
                    sessionEntry.useSave=false;break;
                default:throw new Exception("Unknown command");
            }
        }catch(IOException){return;}catch(Exception eEntry){File.WriteAllText(Path.Combine(Exit,"command-error.txt"),eEntry.ToString());Debug.LogException(eEntry);}
    }
    static void ProbeEntry(){
        var aEntry=Object.FindFirstObjectByType<GrandPayoutApplication>();var gEntry=Object.FindFirstObjectByType<ChamberSession>();
        var oEntry=new JObject{{"utc",DateTimeOffset.UtcNow.ToString("o")},{"playing",EditorApplication.isPlaying},{"paused",EditorApplication.isPaused},{"frame",Time.frameCount},{"screen",new JArray(Screen.width,Screen.height)},{"unity",Application.unityVersion},{"consoleLogPath",Application.consoleLogPath}};
        if(gEntry){oEntry["room"]=new JObject{{"ready",gEntry.Prepared},{"level",gEntry.Prepared?gEntry.StageOrdinal:0},{"removed",gEntry.Prepared?gEntry.DiscardedTotal:0},{"dialog",gEntry.Popup}};if(gEntry.Prepared){oEntry["room"]["baskets"]=new JArray(gEntry.AdvanceEntryEntry.basketOrders.Select(idEntry=>idEntry<0?-1:ChamberDirectory.StageEntry(gEntry.StageOrdinal).Orders[idEntry].Type));oEntry["pieces"]=new JArray(gEntry.Tiles.Where(pEntry=>!pEntry.Removed).Select(pEntry=>{var vEntry=gEntry.TileLocation(pEntry.OffsetEntry);return new JObject{{"index",pEntry.OffsetEntry},{"type",pEntry.KindEntry},{"x",vEntry.x},{"y",vEntry.y},{"covered",gEntry.CheckCovered(pEntry)}};}));}}
        if(aEntry){oEntry["popup"]=aEntry.PopupTitle;oEntry["balance"]=aEntry.userData?["cash_balance"];oEntry["snapshot"]=DeviceAdvanceRepository.Checkpoint;oEntry["guide"]=aEntry.withdrawGuide?.StatusEntry;var redeem=aEntry.UpperPopup?aEntry.UpperPopup.GetComponent<RedeemPane>():null;if(redeem)oEntry["withdrawPage"]=redeem.EvidenceEntry;oEntry["buttons"]=new JArray(aEntry.GetComponentsInChildren<Button>(true).Where(bEntry=>bEntry.gameObject.activeInHierarchy).Select(bEntry=>{var vEntry=RectTransformUtility.WorldToScreenPoint(null,bEntry.transform.position);return new JObject{{"name",bEntry.name},{"x",vEntry.x},{"y",vEntry.y},{"interactable",bEntry.IsInteractable()}};}));oEntry["labels"]=new JArray(aEntry.GetComponentsInChildren<Text>(true).Where(tEntry=>tEntry.gameObject.activeInHierarchy&&!string.IsNullOrEmpty(tEntry.text)).Select(tEntry=>new JObject{{"name",tEntry.name},{"text",tEntry.text}}));}
        if(gEntry&&gEntry.Popup=="EnterNamePopUp"){
            var popupEntry=GameObject.Find("EnterNamePopUp");var entryEntry=popupEntry.transform.Find("Root/NameInput/Container/Input/InputField");var pEntry=gEntry.roomCamera.WorldToScreenPoint(entryEntry.position);var copyEntry=popupEntry.transform.Find("Root/NameInput/Container/Input/Entered Name").GetComponent<SceneCaption>();oEntry["nativeNameInput"]=new JObject{{"x",pEntry.x},{"y",pEntry.y},{"text",copyEntry.caption},{"hasAuthoredText",copyEntry.GetComponent<TMPro.TextMeshPro>()!=null}};
        }
        var announcement=Object.FindFirstObjectByType<ChamberAnnouncementPanel>();if(announcement)oEntry["noticeButtons"]=new JArray(announcement.GetComponentsInChildren<Button>().Select(bEntry=>{var pEntry=RectTransformUtility.WorldToScreenPoint(null,bEntry.transform.position);return new JObject{{"name",bEntry.name},{"x",pEntry.x},{"y",pEntry.y}};}));
        if(aEntry&&gEntry&&gEntry.saveSlot.Contains("LargeCash.CompactReview"))oEntry["inputs"]=new JArray(aEntry.GetComponentsInChildren<InputField>(true).Select(fEntry=>new JObject{{"name",fEntry.name},{"value",fEntry.text},{"display",fEntry.textComponent?fEntry.textComponent.text:"missing"},{"displayActive",fEntry.textComponent&&fEntry.textComponent.gameObject.activeInHierarchy},{"displayEnabled",fEntry.textComponent&&fEntry.textComponent.enabled},{"displayAlpha",fEntry.textComponent?fEntry.textComponent.color.a:0}}));
        if(aEntry&&gEntry&&gEntry.Prepared)oEntry["compactHud"]=MeasureHudEntry(gEntry,aEntry);
        var totalEntry=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries")?.GetMethod("GetCountsByType",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
        if(totalEntry!=null){object[] countsEntry={0,0,0};totalEntry.Invoke(null,countsEntry);oEntry["console"]=new JObject{{"errors",(int)countsEntry[0]},{"warnings",(int)countsEntry[1]},{"logs",(int)countsEntry[2]}};}
        var panelEntry=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(wEntry=>wEntry.GetType().Name=="GameView");if(panelEntry){oEntry["gameViewWindow"]=new JArray(panelEntry.position.x,panelEntry.position.y,panelEntry.position.width,panelEntry.position.height);var propertyEntry=panelEntry.GetType().GetProperty("targetInParent",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);if(propertyEntry!=null){var rectEntry=(Rect)propertyEntry.GetValue(panelEntry);float dpiEntry=EditorGUIUtility.pixelsPerPoint;var originEntry=(panelEntry.position.position+rectEntry.position)*dpiEntry;oEntry["renderOnDesktop"]=new JArray(originEntry.x,originEntry.y,rectEntry.width*dpiEntry,rectEntry.height*dpiEntry);}}
        if(EditorApplication.isPlaying)oEntry["legacyMouse"]=new JArray(Input.mousePosition.x,Input.mousePosition.y);
        File.WriteAllText(Path.Combine(Exit,"latest-state.json"),oEntry.ToString());
    }
    static JObject MeasureHudEntry(ChamberSession sessionEntry,GrandPayoutApplication application){
        float lowEntry=Screen.safeArea.yMax;var groupsEntry=new JObject();
        foreach(string titleEntry in new[]{"wallet_band","nav_left_bg","icon","money_text","withdraw_btn","nav_right_bg","btn_set","btn_change","txt_level","barrage_track_0"}){
            var elementEntryEntryEntry=GrandPayoutApplication.Locate(application.SessionPanel,titleEntry) as RectTransform;if(!elementEntryEntryEntry||!elementEntryEntryEntry.gameObject.activeInHierarchy)continue;
            var cornersEntry=new Vector3[4];elementEntryEntryEntry.GetWorldCorners(cornersEntry);float minimumEntry=cornersEntry.Min(vEntry=>vEntry.y),maximumEntry=cornersEntry.Max(vEntry=>vEntry.y);lowEntry=Mathf.Min(lowEntry,minimumEntry);
            groupsEntry[titleEntry]=new JArray(minimumEntry,maximumEntry);
        }
        foreach(string routeEntry in new[]{"UI/NativeHudCanvas/Top/RestartButton","UI/NativeHudCanvas/Top/PauseButton","UI/NativeHudCanvas/Top/RoomHud/Baskets","UI/NativeHudCanvas/Top/RoomHud/Tray"}){
            var elementEntryEntryEntry=sessionEntry.levelView.Find(routeEntry);if(!elementEntryEntryEntry||!elementEntryEntryEntry.gameObject.activeInHierarchy)continue;bool anyEntry=false;Bounds limits=default;
            foreach(var rendererEntry in elementEntryEntryEntry.GetComponentsInChildren<Renderer>())if(rendererEntry.enabled&&rendererEntry.gameObject.activeInHierarchy&&(rendererEntry is SpriteRenderer||rendererEntry is MeshRenderer)){if(!anyEntry){limits=rendererEntry.bounds;anyEntry=true;}else limits.Encapsulate(rendererEntry.bounds);}
            if(!anyEntry)continue;float minimumEntry=sessionEntry.roomCamera.WorldToScreenPoint(limits.min).y,maximumEntry=sessionEntry.roomCamera.WorldToScreenPoint(limits.max).y;lowEntry=Mathf.Min(lowEntry,minimumEntry);groupsEntry[routeEntry]=new JArray(minimumEntry,maximumEntry);groupsEntry[routeEntry+"/widthDesign"]= (sessionEntry.roomCamera.WorldToScreenPoint(limits.max).x-sessionEntry.roomCamera.WorldToScreenPoint(limits.min).x)/(Screen.width/750f);
        }
        var ratiosEntry=new JObject();foreach(string routeEntry in new[]{"UI/NativeHudCanvas/Top/RestartButton","UI/NativeHudCanvas/Top/PauseButton","UI/NativeHudCanvas/Top/RoomHud/Tray","UI/NativeHudCanvas/Top/RoomHud/Baskets/Basket0","UI/NativeHudCanvas/Top/RoomHud/Baskets/Basket1","UI/NativeHudCanvas/Top/RoomHud/Baskets/Basket2"}){var tEntry=sessionEntry.levelView.Find(routeEntry);if(tEntry)ratiosEntry[routeEntry]=tEntry.localScale.x/tEntry.localScale.y;}
        var aspectsEntry=new JObject();foreach(string titleEntry in new[]{"wallet_band","withdraw_btn","nav_right_bg","btn_set","btn_change"}){var tEntry=GrandPayoutApplication.Locate(application.SessionPanel,titleEntry);if(tEntry&&tEntry.TryGetComponent<Image>(out var imEntry))aspectsEntry[titleEntry]=imEntry.preserveAspect;}
        var bodyEntryEntry=sessionEntry.levelView.Find("UI/Room/Content");var alphaEntry=new JObject();foreach(string titleEntry in new[]{"nav_left_bg","nav_right_bg","btn_set","btn_change"}){var elementEntryEntryEntry=GrandPayoutApplication.Locate(application.SessionPanel,titleEntry);if(elementEntryEntryEntry&&elementEntryEntryEntry.TryGetComponent<Image>(out var picture))alphaEntry[titleEntry]=picture.color.a;}
        float depthEntry=Screen.safeArea.yMax-lowEntry;return new JObject{{"depthPixels",depthEntry},{"depthDesignPixels",depthEntry/(Screen.width/750f)},{"limitDesignPixels",CommerceHudArrangement.ReservedAltitude},{"withinBudget",depthEntry/(Screen.width/750f)<=CommerceHudArrangement.ReservedAltitude+.5f},{"containerAlpha",alphaEntry},{"roomScaleXY",new JArray(bodyEntryEntry.localScale.x,bodyEntryEntry.localScale.y)},{"groups",groupsEntry},{"nativeScaleXYRatios",ratiosEntry},{"imagePreserveAspect",aspectsEntry}};
    }
    static System.Collections.IEnumerator CaptureEntry(string titleEntry){yield return new WaitForEndOfFrame();var bitmap=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes(Path.Combine(Exit,titleEntry+".png"),bitmap.EncodeToPNG());ProbeEntry();}finally{Object.Destroy(bitmap);}}
}

}
