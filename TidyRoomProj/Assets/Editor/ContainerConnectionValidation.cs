using System;
using System.IO;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ContainerConnectionInspect=>SessionState.GetBool(Connection+".BasketIntegration",false);
    static MoveEntry[] containerRoute;
    static int containerRouteOffset,filledDemand,filledTotal;
    sealed class ContainerFillAdvert : IIncentivizedAdvertSupplier
    {
        public AdvertQuery Request;
        public Action<AdvertResolution> Complete;
        public bool CheckPrepared(AdvertSlot slotEntry)=>true;
        public void Fetch(AdvertSlot slotEntry,Action<bool> doneEntry)=>doneEntry(true);
        public void PresentEntryEntryEntry(AdvertQuery query,Action<AdvertResolution> doneEntry){Request=query;Complete=doneEntry;}
    }
    static ContainerFillAdvert containerFillAdvert;
    [MenuItem("Tidy Room/Verify Basket Flow Integration")]
    static void RunContainerConnection(){SessionState.SetBool(Connection+".BasketIntegration",true);RunEntryEntry();}
    static bool AnyContainerBusy=>sessionEntry.levelView.GetComponentsInChildren<ChamberContainerFinish>(true).Any(panelEntry=>panelEntry.BusyEntry);
    static void PulseContainerConnection()
    {
        switch(phaseEntryEntry)
        {
            case 0:
                sessionEntry.EnterStage(1);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                containerRoute=JsonUtility.FromJson<RouteEntry>("{\"moves\":"+File.ReadAllText(Path.Combine(Exit,"first-level-route.json"))+"}").moves;
                containerRouteOffset=0;Assert(containerRoute.Length==26,"The integration reuses the original first-room 26-coordinate device trace, without generating a replacement route.");
                phaseEntryEntry++;break;
            case 1:
                if(ContainsFlights || AnyContainerBusy)return;
                if(containerRouteOffset<containerRoute.Length)
                {
                    Assert(sessionEntry.Popup=="","The next original coordinate is accepted from a settled ordinary room.");
                    var moveEntry=containerRoute[containerRouteOffset];sessionEntry.TapEntryEntry(new Vector2(moveEntry.x*540f/1440,960-moveEntry.y*960f/2560));containerRouteOffset++;
                    Assert(sessionEntry.DiscardedTotal==containerRouteOffset && sessionEntry.Tiles[moveEntry.index].Removed,
                        "Original coordinate "+containerRouteOffset+" collects its recorded item "+moveEntry.index+" under the restored arrival/order timing.");
                    return;
                }
                Assert(sessionEntry.Popup=="LevelWinDialog" && sessionEntry.AdvanceEntryEntry.basketOrders.All(demand=>demand<0) && sessionEntry.AdvanceEntryEntry.coins==1000,
                    "All 26 original inputs and their shared basket callbacks settle into one win with its unclaimed original 20-coin reward.");
                phaseEntryEntry++;break;
            case 2:
                var victory=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();if(!victory.AllowResume)return;
                var controlEntry=victory.GetComponentsInChildren<Transform>().First(panelEntry=>panelEntry.name=="ContinueButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(controlEntry.position));phaseEntryEntry++;break;
            case 3:
                if(!sessionEntry.CheckHome || typeof(ChamberSession).GetField("tokenGathering",InternalInstance).GetValue(sessionEntry)!=null)return;
                Assert(sessionEntry.StageOrdinal==2 && sessionEntry.AdvanceEntryEntry.coins==1020 && issuesEntry.Count==0,
                    "The existing reward claim and seven-coin collection still commit 20 once and reach the level-two home after the changed core flow.");
                sessionEntry.EnterStage(3);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                filledDemand=sessionEntry.AdvanceEntryEntry.basketOrders[0];filledTotal=ChamberDirectory.StageEntry(3).Orders[filledDemand].Count;
                containerFillAdvert=new ContainerFillAdvert();sessionEntry.AdvertSupplier=containerFillAdvert;
                var fillEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/Baskets/Basket0/Root/Info/FillButton");
                sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(fillEntry.position));
                Assert(sessionEntry.CheckAdvertQueued && containerFillAdvert.Request?.Slot==AdvertSlot.ObjectiveFillIncentivizedAdvert && sessionEntry.DiscardedTotal==0,
                    "One actual Fill button sends the original placement and preserves the board before the controlled earned callback.");
                containerFillAdvert.Complete(AdvertResolution.Incentivized);phaseEntryEntry++;break;
            case 4:
                if(sessionEntry.CheckAdvertQueued)return;
                Assert(sessionEntry.DiscardedTotal==filledTotal && sessionEntry.AdvanceEntryEntry.basketOrders[0]==filledDemand && ContainsFlights && sessionEntry.AdvanceEntryEntry.coins==1020,
                    "The earned Fill callback reserves exactly its required pieces and launches their real flights without taking the next order or spending currency early.");
                phaseEntryEntry++;break;
            case 5:
                if(ContainsFlights || AnyContainerBusy)return;
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders[0]!=filledDemand && sessionEntry.AdvanceEntryEntry.basketCounts[0]==0 && sessionEntry.DiscardedTotal==filledTotal &&
                    sessionEntry.AdvanceEntryEntry.coins==1020 && sessionEntry.Popup=="" && issuesEntry.Count==0,
                    "The same callback settles through the restored basket completion/new-order family once, retaining its grant and balance.");
                summaryEntryEntry.Add("Scope: the changed core warranted one original 26-input first-room trace through actual reward claim, plus one controlled ObjectiveFill callback. All other routes, 199 layouts, provider duplicate/stale/error suites and platform tests are reused. No production service, device input or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
