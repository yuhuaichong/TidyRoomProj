using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TidyRoom;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PickupEffectsVerification
{
    static bool SharedViewsCheck=>SessionState.GetBool(Session+".SharedViews",false);
    static RoomCategoryTooltip sharedTooltip;
    static RoomFloatingText sharedFloat;
    static Vector3 floatOrigin;
    static readonly HashSet<int> inventoryHits=new HashSet<int>();
    static bool inventoryPulse,inventoryFrame;
    static Transform inventoryCoinIcon;
    [MenuItem("Tidy Room/Verify Shared View Helpers")]
    static void RunSharedViews(){SessionState.SetBool(Session+".SharedViews",true);Run();}
    static GameObject[] InventoryEffects(string name)=>UnityEngine.Object.FindObjectsByType<SortingGroup>(FindObjectsSortMode.None)
        .Where(group=>group.name==name).Select(group=>group.gameObject).ToArray();
    static void TickSharedViews()
    {
        if(step==1 && sharedTooltip && sharedTooltip.IsShown && sharedTooltip.Elapsed<.22f)return;
        if(step==3 && sharedFloat && sharedFloat.Elapsed<.32f)return;
        if(step==6)
        {
            foreach(var effect in InventoryEffects("CoinInventoryHit"))
            {
                if(inventoryHits.Add(effect.GetInstanceID()) && inventoryHits.Count==1)
                    Require(Mathf.Abs(effect.transform.localScale.x-1.95f)<.0001f && effect.GetComponent<SortingGroup>().sortingOrder==1000,
                        "The common coin-arrival effect uses native 1.95 scale and original particle sorting.");
            }
            inventoryPulse|=inventoryCoinIcon && inventoryCoinIcon.localScale.x<.999f;
            if(!inventoryFrame && inventoryHits.Count>=3){Capture("unity-inventory-coin-hits");inventoryFrame=true;}
            if(typeof(RoomGame).GetField("coinCollection",PrivateInstance).GetValue(game)!=null)return;
        }
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                game.OpenLevel(3);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                game.Progress.tray=new List<int>{0,1,2,3};InvokeGame("RefreshHud");InvokeGame("ShowRoomToast","OneSlotLeftToast");
                var icon=game.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").GetComponent<SpriteRenderer>();
                game.Tap(game.roomCamera.WorldToScreenPoint(icon.bounds.center));sharedTooltip=UnityEngine.Object.FindFirstObjectByType<RoomCategoryTooltip>();
                Require(sharedTooltip && sharedTooltip.IsShown && sharedTooltip.Width>=.9f && sharedTooltip.Width<=2.6f &&
                    sharedTooltip.Background.All(view=>view.sprite.name=="CreamTooltipBackground") && sharedTooltip.SortingGroup.sortingOrder==220,
                    "One actual occupied-tray touch opens the original cream category view with its native width clamp, font theme and HUD+20 sorting.");
                Require(game.Progress.tray.Count==4 && game.Progress.coins==1000 && sharedTooltip.TopArrow.activeSelf && !sharedTooltip.BottomArrow.activeSelf,
                    "The category action preserves the board/inventory and selects the original top arrow.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                report.Add("Tooltip observation: active="+sharedTooltip.gameObject.activeInHierarchy+", enabled="+sharedTooltip.enabled+", shown="+sharedTooltip.IsShown+", elapsed="+sharedTooltip.Elapsed+", scale="+sharedTooltip.transform.localScale);
                Capture("unity-tray-category-tooltip");
                Require(Mathf.Abs(sharedTooltip.transform.localScale.x-.5f)<.0001f,
                    "The same tooltip completes the native 0.2-second Back entry to its configured half scale.");
                var currentToast=(Transform)typeof(RoomGame).GetField("toast",PrivateInstance).GetValue(game);
                Require(currentToast && Mathf.Abs(currentToast.localPosition.y-.074f)<.001f,
                    "An already shown toast moves to the original category offset over 0.25 seconds without overlap.");
                Capture("unity-tray-category-tooltip");wait=EditorApplication.timeSinceStartup+1.5;break;
            case 2:
                Require(!sharedTooltip.gameObject.activeInHierarchy && !sharedTooltip.IsShown,
                    "The 1.5-second unscaled hide deadline and native 0.2-second InBack exit retire the one tooltip.");
                game.Progress.reserve=new List<int>{4};InvokeGame("RefreshReserve");
                var reserve=game.levelView.Find("UI/Top/RoomHud/Tray/EgoSlots").GetComponentsInChildren<SpriteRenderer>()
                    .First(view=>view.name=="Icon" && view.enabled);
                game.Tap(game.roomCamera.WorldToScreenPoint(reserve.bounds.center));
                Require(sharedTooltip.IsShown && game.Progress.reserve.Count==1,
                    "The same category implementation also binds the original occupied reserve-slot entry.");
                game.ShowDialog("EnterNamePopUp");
                Require(!sharedTooltip.IsShown,"Opening a dialog clears the category view and its shared toast offset.");
                ProfileName("A");ProfileTap("Root/NameInput/EnterButton");sharedFloat=UnityEngine.Object.FindFirstObjectByType<RoomFloatingText>();
                Require(sharedFloat && !string.IsNullOrEmpty(sharedFloat.TextField.caption) &&
                    !UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(view=>view.name=="NotEnoughToast"),
                    "One actual invalid-name submission uses the original FloatingText prefab rather than the unrelated coin toast.");
                floatOrigin=GameObject.Find("EnterNamePopUp").transform.Find("Root/NameInput").position;
                Require(Vector3.Distance(sharedFloat.transform.position,floatOrigin)<.001f &&
                    sharedFloat.TextField.GetComponent<TextMeshPro>().sortingLayerID==SortingLayer.NameToID("Dialog"),
                    "The floating error starts at the original input-controller position on the Dialog layer.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 3:
                float q=1-Mathf.Pow(1-sharedFloat.Elapsed/2,2);
                Require(Mathf.Abs(sharedFloat.transform.position.y-floatOrigin.y-.75f*q)<.025f &&
                    sharedFloat.TextField.GetComponent<TextMeshPro>().color.a>.95f && sharedFloat.transform.localScale.x>.99f,
                    "The native outer OutQuad sequence drives the 0.75-unit rise, 0.7-to-1 inner scale and fade-in at the expected time.");
                Capture("unity-native-floating-error");
                wait=EditorApplication.timeSinceStartup+1.85;break;
            case 4:
                Require(!sharedFloat && !UnityEngine.Object.FindFirstObjectByType<RoomFloatingText>(),
                    "The single two-second floating view completes its fade-out and destroys itself.");
                InvokeGame("CloseDialog");game.Progress.tray.Clear();game.Progress.reserve.Clear();game.Progress.profileTutorialShown=true;
                game.Progress.lives=3;game.Progress.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();InvokeGame("ShowHome");
                InvokeGame("SetLifeAmount",4);InvokeGame("RefreshLifeDisplay");
                var lifeHits=InventoryEffects("LifeInventoryHit");
                Require(lifeHits.Length==1 && Mathf.Abs(lifeHits[0].transform.localScale.x-2.5f)<.0001f &&
                    lifeHits[0].GetComponent<SortingGroup>().sortingOrder==1000 && game.Progress.lives==4,
                    "One actual life increment binds the existing original hit particles at native 2.5 scale and original sorting without a second grant.");
                wait=EditorApplication.timeSinceStartup+.08;break;
            case 5:
                Capture("unity-inventory-life-hit");
                inventoryCoinIcon=GameObject.Find("HomeScenePrefab(Clone)").transform.Find("UI/Pages/Root/HomePage/TopUI/CoinsButton/Button/PressDownTransform/Icon");
                game.Progress.coins=1020;inventoryHits.Clear();inventoryPulse=inventoryFrame=false;
                InvokeGame("StartCoinCollection",20,1000);break;
            case 6:
                Require(inventoryHits.Count==7 && inventoryPulse && inventoryFrame,
                    "One existing seven-coin collection binds every arrival to its original 1.95-scale burst and 0.95/1 icon pulse; reward logic is reused.");
                wait=EditorApplication.timeSinceStartup+.2;break;
            case 7:
                if(InventoryEffects("CoinInventoryHit").Length>0 || InventoryEffects("LifeInventoryHit").Length>0){step--;return;}
                Require(inventoryCoinIcon.localScale==Vector3.one && game.Progress.coins==1020 && game.Progress.lives==4 && errors.Count==0,
                    "Particle completion cleans both inventory effects, restores the coin icon and leaves the once-committed balances unchanged with zero runtime errors.");
                report.Add("Scope: one ordinary tray tooltip/lifetime plus the shared reserve entry, one real invalid-name floating error, one life increment and one existing coin-collection presentation. No level completion or repeated gameplay/provider suites, production service, device input, clipboard operation or APK.");Finish(0);break;
        }
    }
}
