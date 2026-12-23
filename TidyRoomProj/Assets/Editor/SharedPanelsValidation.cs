using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LxHdCode;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool SharedPanelsInspect=>SessionState.GetBool(Connection+".SharedViews",false);
    static ChamberGroupTip sharedTip;
    static ChamberHoveringCopy sharedDecimal;
    static Vector3 decimalOrigin;
    static readonly HashSet<int> stockHits=new HashSet<int>();
    static bool stockPulse,stockCycle;
    static Transform stockTokenSymbol;
    [MenuItem("Tidy Room/Verify Shared View Helpers")]
    static void RunSharedPanels(){SessionState.SetBool(Connection+".SharedViews",true);RunEntryEntry();}
    static GameObject[] StockVisuals(string titleEntry)=>UnityEngine.Object.FindObjectsByType<SortingGroup>(FindObjectsSortMode.None)
        .Where(groupEntryEntry=>groupEntryEntry.name==titleEntry).Select(groupEntryEntry=>groupEntryEntry.gameObject).ToArray();
    static void PulseSharedPanels()
    {
        if(phaseEntryEntry==1 && sharedTip && sharedTip.CheckShown && sharedTip.Passed<.22f)return;
        if(phaseEntryEntry==3 && sharedDecimal && sharedDecimal.Passed<.32f)return;
        if(phaseEntryEntry==6)
        {
            foreach(var effectEntry in StockVisuals("CoinInventoryHit"))
            {
                if(stockHits.Add(effectEntry.GetInstanceID()) && stockHits.Count==1)
                    Assert(Mathf.Abs(effectEntry.transform.localScale.x-1.95f)<.0001f && effectEntry.GetComponent<SortingGroup>().sortingOrder==1000,
                        "The common coin-arrival effect uses native 1.95 scale and original particle sorting.");
            }
            stockPulse|=stockTokenSymbol && stockTokenSymbol.localScale.x<.999f;
            if(!stockCycle && stockHits.Count>=3){CaptureEntry("unity-inventory-coin-hits");stockCycle=true;}
            if(typeof(ChamberSession).GetField("tokenGathering",InternalInstance).GetValue(sessionEntry)!=null)return;
        }
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.EnterStage(3);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                sessionEntry.AdvanceEntryEntry.tray=new List<int>{0,1,2,3};InvokeSession("RenewHud");InvokeSession("PresentChamberMessage","OneSlotLeftToast");
                var symbolEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").GetComponent<SpriteRenderer>();
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(symbolEntry.bounds.center));sharedTip=UnityEngine.Object.FindFirstObjectByType<ChamberGroupTip>();
                Assert(sharedTip && sharedTip.CheckShown && sharedTip.Breadth>=.9f && sharedTip.Breadth<=2.6f &&
                    sharedTip.Background.All(panelEntry=>panelEntry.sprite.name=="CreamTooltipBackground") && sharedTip.SortingGroup.sortingOrder==220,
                    "One actual occupied-tray touch opens the original cream category view with its native width clamp, font theme and HUD+20 sorting.");
                Assert(sessionEntry.AdvanceEntryEntry.tray.Count==4 && sessionEntry.AdvanceEntryEntry.coins==1000 && sharedTip.TopArrow.activeSelf && !sharedTip.BottomArrow.activeSelf,
                    "The category action preserves the board/inventory and selects the original top arrow.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                summaryEntryEntry.Add("Tooltip observation: active="+sharedTip.gameObject.activeInHierarchy+", enabled="+sharedTip.enabled+", shown="+sharedTip.CheckShown+", elapsed="+sharedTip.Passed+", scale="+sharedTip.transform.localScale);
                CaptureEntry("unity-tray-category-tooltip");
                Assert(Mathf.Abs(sharedTip.transform.localScale.x-.5f)<.0001f,
                    "The same tooltip completes the native 0.2-second Back entry to its configured half scale.");
                var presentMessage=(Transform)typeof(ChamberSession).GetField("messageEntry",InternalInstance).GetValue(sessionEntry);
                Assert(presentMessage && Mathf.Abs(presentMessage.localPosition.y-.074f)<.001f,
                    "An already shown toast moves to the original category offset over 0.25 seconds without overlap.");
                CaptureEntry("unity-tray-category-tooltip");waitEntry=EditorApplication.timeSinceStartup+1.5;break;
            case 2:
                Assert(!sharedTip.gameObject.activeInHierarchy && !sharedTip.CheckShown,
                    "The 1.5-second unscaled hide deadline and native 0.2-second InBack exit retire the one tooltip.");
                sessionEntry.AdvanceEntryEntry.reserve=new List<int>{4};InvokeSession("RenewHold");
                var hold=sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/EgoSlots").GetComponentsInChildren<SpriteRenderer>()
                    .First(panelEntry=>panelEntry.name=="Icon" && panelEntry.enabled);
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(hold.bounds.center));
                Assert(sharedTip.CheckShown && sessionEntry.AdvanceEntryEntry.reserve.Count==1,
                    "The same category implementation also binds the original occupied reserve-slot entry.");
                sessionEntry.PresentPopup("EnterNamePopUp");
                Assert(!sharedTip.CheckShown,"Opening a dialog clears the category view and its shared toast offset.");
                IdentityTitle("A");IdentityTap("Root/NameInput/EnterButton");sharedDecimal=UnityEngine.Object.FindFirstObjectByType<ChamberHoveringCopy>();
                Assert(sharedDecimal && !string.IsNullOrEmpty(sharedDecimal.TextField.caption) &&
                    !UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(panelEntry=>panelEntry.name=="NotEnoughToast"),
                    "One actual invalid-name submission uses the original FloatingText prefab rather than the unrelated coin toast.");
                decimalOrigin=GameObject.Find("EnterNamePopUp").transform.Find("Root/NameInput").position;
                Assert(Vector3.Distance(sharedDecimal.transform.position,decimalOrigin)<.001f &&
                    sharedDecimal.TextField.GetComponent<TextMeshPro>().sortingLayerID==SortingLayer.NameToID("Dialog"),
                    "The floating error starts at the original input-controller position on the Dialog layer.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 3:
                float qEntry=1-Mathf.Pow(1-sharedDecimal.Passed/2,2);
                Assert(Mathf.Abs(sharedDecimal.transform.position.y-decimalOrigin.y-.75f*qEntry)<.025f &&
                    sharedDecimal.TextField.GetComponent<TextMeshPro>().color.a>.95f && sharedDecimal.transform.localScale.x>.99f,
                    "The native outer OutQuad sequence drives the 0.75-unit rise, 0.7-to-1 inner scale and fade-in at the expected time.");
                CaptureEntry("unity-native-floating-error");
                waitEntry=EditorApplication.timeSinceStartup+1.85;break;
            case 4:
                Assert(!sharedDecimal && !UnityEngine.Object.FindFirstObjectByType<ChamberHoveringCopy>(),
                    "The single two-second floating view completes its fade-out and destroys itself.");
                InvokeSession("DismissPopup");sessionEntry.AdvanceEntryEntry.tray.Clear();sessionEntry.AdvanceEntryEntry.reserve.Clear();sessionEntry.AdvanceEntryEntry.profileTutorialShown=true;
                sessionEntry.AdvanceEntryEntry.lives=3;sessionEntry.AdvanceEntryEntry.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();InvokeSession("PresentHome");
                InvokeSession("AssignHeartQuantity",4);InvokeSession("RenewHeartDisplay");
                var heartHits=StockVisuals("LifeInventoryHit");
                Assert(heartHits.Length==1 && Mathf.Abs(heartHits[0].transform.localScale.x-2.5f)<.0001f &&
                    heartHits[0].GetComponent<SortingGroup>().sortingOrder==1000 && sessionEntry.AdvanceEntryEntry.lives==4,
                    "One actual life increment binds the existing original hit particles at native 2.5 scale and original sorting without a second grant.");
                waitEntry=EditorApplication.timeSinceStartup+.08;break;
            case 5:
                CaptureEntry("unity-inventory-life-hit");
                stockTokenSymbol=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Icon");
                sessionEntry.AdvanceEntryEntry.coins=1020;stockHits.Clear();stockPulse=stockCycle=false;
                InvokeSession("BeginTokenGathering",20,1000);break;
            case 6:
                Assert(stockHits.Count==7 && stockPulse && stockCycle,
                    "One existing seven-coin collection binds every arrival to its original 1.95-scale burst and 0.95/1 icon pulse; reward logic is reused.");
                waitEntry=EditorApplication.timeSinceStartup+.2;break;
            case 7:
                if(StockVisuals("CoinInventoryHit").Length>0 || StockVisuals("LifeInventoryHit").Length>0){phaseEntryEntry--;return;}
                Assert(stockTokenSymbol.localScale==Vector3.one && sessionEntry.AdvanceEntryEntry.coins==1020 && sessionEntry.AdvanceEntryEntry.lives==4 && issuesEntry.Count==0,
                    "Particle completion cleans both inventory effects, restores the coin icon and leaves the once-committed balances unchanged with zero runtime errors.");
                summaryEntryEntry.Add("Scope: one ordinary tray tooltip/lifetime plus the shared reserve entry, one real invalid-name floating error, one life increment and one existing coin-collection presentation. No level completion or repeated gameplay/provider suites, production service, device input, clipboard operation or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
