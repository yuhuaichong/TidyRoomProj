using System;
using System.IO;
using System.Linq;
using LxHdCode;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace LxHdCode.EditorTools
{
public static class CommerceInterfaceTemplateInspection {
    public static void RunEntryEntry(){
        var issuesEntryEntry=new JArray();int prefabsEntry=0,labelsEntry=0;var pathsEntry=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LargeCash","Assets/Resources/Views"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        foreach(var routeEntry in pathsEntry){var baseEntry=AssetDatabase.LoadAssetAtPath<GameObject>(routeEntry);prefabsEntry++;foreach(var tEntry in baseEntry.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tEntry.gameObject)>0)issuesEntryEntry.Add(routeEntry+":"+tEntry.name);foreach(var captionEntry in baseEntry.GetComponentsInChildren<SceneCaption>(true)){labelsEntry++;if(!captionEntry.GetComponent<TextMeshPro>()||!captionEntry.bakedChineseFont||!captionEntry.bakedLatinFont||!captionEntry.bakedChineseStyle||!captionEntry.bakedLatinStyle)issuesEntryEntry.Add(routeEntry+": unbaked text "+captionEntry.name);}}
        var templateEntry=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Views/LevelScenePrefab.prefab");var panelEntry=templateEntry.GetComponentInChildren<CommerceSurfacePanel>(true);if(!panelEntry||!panelEntry.hud||!panelEntry.overlayRoot||!panelEntry.safeArea||!panelEntry.waiting||panelEntry.popupPrefabs.Any(pEntry=>!pEntry))issuesEntryEntry.Add("Level commercial references incomplete");
        var application=Object.FindFirstObjectByType<GrandPayoutApplication>();var chamber=Object.FindFirstObjectByType<ChamberSession>();var differencesEntry=new JArray();
        if(EditorApplication.isPlaying&&application&&application.InitializedEntry&&chamber&&chamber.Prepared){
            foreach(string titleEntry in new[]{"wallet_band","nav_left_bg","money_text","withdraw_btn","nav_right_bg","btn_set","btn_change","txt_level"}){
                var aEntry=(RectTransform)GrandPayoutApplication.Locate(panelEntry.hud,titleEntry);var bEntry=(RectTransform)GrandPayoutApplication.Locate(application.SessionPanel,titleEntry);
                if(Vector2.Distance(aEntry.anchoredPosition,bEntry.anchoredPosition)>.01f||Vector2.Distance(aEntry.sizeDelta,bEntry.sizeDelta)>.01f||Vector3.Distance(aEntry.localScale,bEntry.localScale)>.01f)differencesEntry.Add(titleEntry);
            }
            foreach(string routeEntry in new[]{"RestartButton","PauseButton","RoomHud/Baskets/Basket0","RoomHud/Baskets/Basket1","RoomHud/Baskets/Basket2","RoomHud/Tray"}){
                var aEntry=templateEntry.transform.Find("UI/NativeHudCanvas/Top/"+routeEntry);var bEntry=chamber.levelView.Find("UI/NativeHudCanvas/Top/"+routeEntry);
                if(Vector3.Distance(aEntry.localPosition,bEntry.localPosition)>.01f||Vector3.Distance(aEntry.localScale,bEntry.localScale)>.01f)differencesEntry.Add(routeEntry);
            }
        }
        var sourcesEntry=Directory.GetFiles("Assets/LargeCash/Runtime","*.cs");var constructorsEntry=new JArray(sourcesEntry.Where(pEntry=>File.ReadAllText(pEntry).Contains("new GameObject(")).Select(pEntry=>pEntry.Replace('\\','/')));
        var summaryEntryEntry=new JObject{{"utc",DateTimeOffset.UtcNow.ToString("o")},{"prefabsInspected",prefabsEntry},{"nativeAuthoredLabels",labelsEntry},{"issues",issuesEntryEntry},{"runtimeStaticLayoutDifferences",differencesEntry},{"commercialRuntimeGameObjectConstructors",constructorsEntry},{"nativeNoticePrefab",AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Views/RoomNotice.prefab")!=null},{"runtimeChecked",EditorApplication.isPlaying&&application&&application.InitializedEntry}};
        Directory.CreateDirectory("../Analysis/LargeCashPrefab20261223");File.WriteAllText("../Analysis/LargeCashPrefab20261223/prefab-authoring-audit.json",summaryEntryEntry.ToString());if(issuesEntryEntry.Count>0||differencesEntry.Count>0||constructorsEntry.Count>0)throw new Exception("Prefab audit found material issues; see report");
    }
}

}
