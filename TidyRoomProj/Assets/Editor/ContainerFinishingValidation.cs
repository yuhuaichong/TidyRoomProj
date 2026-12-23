using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LxHdCode;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ContainerSequenceInspect=>SessionState.GetBool(Connection+".BasketFlow",false);
    static ChamberContainerFinish containerMovement;
    static int containerDestination,pendingDestination,secondPendingDestination,leftoverDestination;
    static Vector3 secondPendingOrigin,leftoverOriginEntry;
    static string fullContainerPersist;
    static bool sawTerminalSequenceEntry;
    [MenuItem("Tidy Room/Verify Basket Completion")]
    static void RunContainerSequence()
    {
        SessionState.SetInt(Connection+".BasketSoundPreference",PlayerPrefs.GetInt("TidyRoom.Sound",1));
        PlayerPrefs.SetInt("TidyRoom.Sound",1);SessionState.SetBool(Connection+".BasketFlow",true);RunEntryEntry();
    }
    static bool ContainsFlights=>( (System.Collections.IList)typeof(ChamberSession).GetField("flightsEntry",InternalInstance).GetValue(sessionEntry)).Count>0;
    static void PulseContainerSequence()
    {
        switch(phaseEntryEntry)
        {
            case 0:
                var stageEntry=ChamberDirectory.StageEntry(1);
                containerDestination=Array.FindLastIndex(stageEntry.Items,objectEntry=>int.Parse(objectEntry.Id.Split('-')[0])==stageEntry.Orders[0].Type);
                pendingDestination=Array.FindIndex(stageEntry.Items,objectEntry=>int.Parse(objectEntry.Id.Split('-')[0])==stageEntry.Orders[2].Type);
                secondPendingDestination=Array.FindLastIndex(stageEntry.Items,objectEntry=>int.Parse(objectEntry.Id.Split('-')[0])==stageEntry.Orders[2].Type);
                leftoverDestination=Array.FindIndex(stageEntry.Items,objectEntry=>int.Parse(objectEntry.Id.Split('-')[0])==stageEntry.Orders[3].Type);
                var seedEntry=new ChamberAdvance{level=1,seconds=180,started=true,pinchLearned=true};
                seedEntry.removed=Enumerable.Range(0,stageEntry.Items.Length).Where(iEntry=>int.Parse(stageEntry.Items[iEntry].Id.Split('-')[0])==stageEntry.Orders[0].Type && iEntry!=containerDestination).ToList();
                seedEntry.removed.AddRange(new[]{pendingDestination,leftoverDestination,secondPendingDestination});seedEntry.tray.AddRange(new[]{pendingDestination,leftoverDestination,secondPendingDestination});seedEntry.basketCounts[0]=stageEntry.Orders[0].Count-1;
                sessionEntry.EnterStage(1,seedEntry);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                containerMovement=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0").GetComponent<ChamberContainerFinish>();
                var allMotionsEntry=sessionEntry.levelView.GetComponentsInChildren<ChamberContainerFinish>(true);
                Assert(allMotionsEntry.Length==3 && allMotionsEntry.All(panelEntry=>panelEntry.Root && panelEntry.CountRoot && panelEntry.Box && panelEntry.Lid && panelEntry.StampHalf && panelEntry.StampCheck &&
                    panelEntry.Star && panelEntry.AdditiveMaterial && !ShaderUtil.ShaderHasError(panelEntry.AdditiveMaterial.shader)),
                    "All three original basket identities bind the shared completion implementation with original lid, stamp/check/star sprites and supported additive material.");
                secondPendingOrigin=sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot2/Root/Icon").position;
                leftoverOriginEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot1/Root/Icon").position;
                CaptureEntry("unity-basket-before-completion");PlayedSoundsEntry.Clear();
                sessionEntry.TapEntryEntry(sessionEntry.TileLocation(containerDestination));
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders[0]==0 && sessionEntry.AdvanceEntryEntry.nextOrder==2 && sessionEntry.AdvanceEntryEntry.basketCounts[0]==stageEntry.Orders[0].Count &&
                    sessionEntry.Popup=="" && ContainsFlights && !containerMovement.BusyEntry,
                    "A real last-item tap reserves its original basket without taking the next order or completing the room before landing.");
                fullContainerPersist=JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry);
                phaseEntryEntry++;break;
            case 1:
                if(!containerMovement.BusyEntry)return;
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders[0]==0 && sessionEntry.AdvanceEntryEntry.nextOrder==2 && containerMovement.Lid.gameObject.activeSelf,
                    "Only the actual final landing starts the native completion; the full old order and its lid remain visible.");
                phaseEntryEntry++;break;
            case 2:
                if(containerMovement.Passed<.32f)return;
                var stampEntryEntry=containerMovement.transform.Find("BasketCompletionEffects/Stamp");
                Assert(stampEntryEntry && stampEntryEntry.childCount==3 && stampEntryEntry.GetComponentsInChildren<SpriteRenderer>().Count(panelEntry=>panelEntry.sprite==containerMovement.StampHalf)==2 &&
                    stampEntryEntry.GetComponentsInChildren<SpriteRenderer>().Count(panelEntry=>panelEntry.flipX)==1 && sessionEntry.AdvanceEntryEntry.nextOrder==2,
                    "The real native stamp uses two mirrored original halves and its check, while the completed old order is still held.");
                Assert(PlayedSoundsEntry.ContainsKey(SoundSampleKind.ContainerFinish),"Lid impact invokes the native BasketComplete sound at its first phase boundary.");
                CaptureEntry("unity-native-basket-stamp");phaseEntryEntry++;break;
            case 3:
                if(containerMovement.Passed<.75f)return;
                Assert(sessionEntry.AdvanceEntryEntry.nextOrder==2 && containerMovement.Box.color.a>0 && containerMovement.Box.color.a<1 && containerMovement.Root.localScale.x>1,
                    "The old basket fades and expands during the native final 0.24-second phase, without early replacement.");
                Assert(PlayedSoundsEntry.ContainsKey(SoundSampleKind.ContainerLeave) && containerMovement.transform.GetComponentsInChildren<SortingGroup>().Any(groupEntryEntry=>groupEntryEntry.sortingOrder==214) &&
                    containerMovement.transform.GetComponentsInChildren<SortingGroup>().Any(groupEntryEntry=>groupEntryEntry.sortingOrder==215),
                    "Stamp impact binds the original UI hit/burst at 214/215 and the leave boundary emits its distinct sound.");
                CaptureEntry("unity-native-basket-fade");phaseEntryEntry++;break;
            case 4:
                if(sessionEntry.AdvanceEntryEntry.nextOrder==2)return;
                Assert(sessionEntry.AdvanceEntryEntry.nextOrder==3 && sessionEntry.AdvanceEntryEntry.basketOrders[0]==2 && containerMovement.BusyEntry && sessionEntry.AdvanceEntryEntry.tray.Contains(pendingDestination) &&
                    sessionEntry.AdvanceEntryEntry.basketCounts[0]==0 && PlayedSoundsEntry.ContainsKey(SoundSampleKind.ContainerAppear),
                    "Completion takes the next order once, starts its native 0.35-second entry and leaves matching tray items untouched until entry ends.");
                phaseEntryEntry++;break;
            case 5:
                if(containerMovement.BusyEntry)return;
                Assert(!sessionEntry.AdvanceEntryEntry.tray.Contains(pendingDestination) && !sessionEntry.AdvanceEntryEntry.tray.Contains(secondPendingDestination) && sessionEntry.AdvanceEntryEntry.basketCounts[0]==2 && ContainsFlights && containerMovement.Root.localScale==Vector3.one,
                    "Only the completed new-order entry pulls both matching landed tray items into real basket flights; it does not credit instant invisible deposits.");
                var secondFlyEntry=UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Single(panelEntry=>panelEntry.name=="FlyingItem" && panelEntry.sprite==sessionEntry.Tiles[secondPendingDestination].PanelEntry.sprite);
                Assert(Vector3.Distance(secondFlyEntry.transform.position,secondPendingOrigin)<.01f &&
                    Vector3.Distance(sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").position,leftoverOriginEntry)<.01f &&
                    PlayedSoundsEntry.ContainsKey(SoundSampleKind.ItemsFlyOutside),
                    "The second pull retains its original pre-removal slot pose during the native 0.08-second stagger; the unmatched icon waits at its original position for delayed compaction.");
                CaptureEntry("unity-native-tray-to-basket");phaseEntryEntry++;break;
            case 6:
                if(ContainsFlights)return;
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders[0]==2 && sessionEntry.AdvanceEntryEntry.basketCounts[0]==2 && sessionEntry.AdvanceEntryEntry.coins==1000 && issuesEntry.Count==0 &&
                    sessionEntry.AdvanceEntryEntry.tray.SequenceEqual(new[]{leftoverDestination}) &&
                    sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon").localPosition.sqrMagnitude<.001f,
                    "Both queued flights land once and the unmatched icon completes its delayed 0.2-second OutQuad compaction, with unchanged currency and zero runtime errors.");
                var queued=JsonUtility.FromJson<ChamberAdvance>(fullContainerPersist);
                Assert((bool)typeof(ChamberSession).GetMethod("UsablePersist",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{queued}),
                    "A committed full basket is a valid pending-completion save rather than discarded corrupt progress.");
                sessionEntry.EnterStage(1,queued);containerMovement=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0").GetComponent<ChamberContainerFinish>();
                Assert(containerMovement.BusyEntry && sessionEntry.AdvanceEntryEntry.basketOrders[0]==0 && sessionEntry.Popup=="",
                    "Reopening that JSON resumes the held old basket completion without losing the once-collected item or advancing early.");
                sessionEntry.EnterStage(3);phaseEntryEntry++;waitEntry=EditorApplication.timeSinceStartup+.15;break;
            case 7:
                if(EditorApplication.timeSinceStartup<waitEntry)return;
                Assert(!containerMovement.BusyEntry && !containerMovement.transform.Find("BasketCompletionEffects") && !containerMovement.Lid.transform.Find("LidFlash") &&
                    sessionEntry.StageOrdinal==3 && sessionEntry.AdvanceEntryEntry.nextOrder==2 && sessionEntry.AdvanceEntryEntry.coins==1000,
                    "Changing rooms cancels the old callbacks and destroys its attached stamp/flash/particles before they can modify the new board.");
                var latestStage=ChamberDirectory.StageEntry(1);int latest=latestStage.Orders.Length-1;
                containerDestination=Array.FindLastIndex(latestStage.Items,objectEntry=>int.Parse(objectEntry.Id.Split('-')[0])==latestStage.Orders[latest].Type);
                var terminalEntry=new ChamberAdvance{level=1,seconds=180,started=true,pinchLearned=true,basketOrders=new[]{latest,-1},
                    basketCounts=new[]{latestStage.Orders[latest].Count-1,0},nextOrder=latestStage.Orders.Length,
                    removed=Enumerable.Range(0,latestStage.Items.Length).Where(iEntry=>iEntry!=containerDestination).ToList()};
                sessionEntry.EnterStage(1,terminalEntry);sessionEntry.TapEntryEntry(sessionEntry.TileLocation(containerDestination));sawTerminalSequenceEntry=false;
                Assert(sessionEntry.Popup=="" && sessionEntry.AdvanceEntryEntry.basketOrders[0]==latest,"The final room item also waits for landing and the original completion instead of opening rewards on tap.");
                phaseEntryEntry++;break;
            case 8:
                if(sessionEntry.Popup!="LevelWinDialog")
                {
                    if(containerMovement.BusyEntry)
                    {
                        if(sessionEntry.AdvanceEntryEntry.basketOrders[0]<0)throw new InvalidOperationException("The terminal order advanced before its sequence ended.");
                        if(!sawTerminalSequenceEntry)summaryEntryEntry.Add("The terminal sequence still holds its full old order.");sawTerminalSequenceEntry=true;
                    }
                    return;
                }
                Assert(sawTerminalSequenceEntry && sessionEntry.AdvanceEntryEntry.basketOrders.All(demand=>demand<0) && sessionEntry.AdvanceEntryEntry.coins==1000 && issuesEntry.Count==0,
                    "The terminal completion releases the last operation, then opens the existing win flow once without pre-crediting its reward.");
                summaryEntryEntry.Add("Scope: one seeded next-order completion with two queued tray items and one unmatched compaction, one pending-full-basket JSON reopen/cancellation, one terminal completion. Cached same-build native methods and original assets define expected phases. No full route, 200-room replay, production service, device input or APK.");
                FinishEntryEntry(0);break;
        }
    }
}

}
