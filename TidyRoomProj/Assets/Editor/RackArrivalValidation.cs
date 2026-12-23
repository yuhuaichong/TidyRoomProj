using System;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool RackArrivalInspect=>SessionState.GetBool(Connection+".TrayLanding",false);
    static Transform arrivalSymbol;
    static Vector3 arrivalRest;
    static int arrivalObject;
    static bool sawArrivalPunch;
    [MenuItem("Tidy Room/Verify Tray Landing")]
    static void RunRackArrivalEntry(){SessionState.SetBool(Connection+".TrayLanding",true);RunEntryEntry();}
    static void PulseRackArrival()
    {
        switch(phaseEntryEntry)
        {
            case 0:
                sessionEntry.EnterStage(2);sessionEntry.AdvanceEntryEntry.pinchLearned=true;InvokeSession("SetupSpread");
                var lessonMember=typeof(ChamberSession).GetField("lesson",InternalInstance);var lesson=(Transform)lessonMember.GetValue(sessionEntry);
                if(lesson){UnityEngine.Object.Destroy(lesson.gameObject);lessonMember.SetValue(sessionEntry,null);}
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                var destinationEntryEntry=sessionEntry.Tiles.Last(tile=>!tile.Removed && (int)InvokeSession("ContainerRegarding",tile.KindEntry)<0 && !sessionEntry.CheckCovered(tile));
                arrivalObject=destinationEntryEntry.OffsetEntry;sessionEntry.TapEntryEntry(sessionEntry.TileLocation(arrivalObject));
                Assert(sessionEntry.AdvanceEntryEntry.tray.SequenceEqual(new[]{arrivalObject}) && ContainsFlights,"One real unmatched-item touch enters the ordinary tray flight without completing an order.");
                arrivalSymbol=sessionEntry.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon");
                var imageEntry=destinationEntryEntry.PanelEntry.sprite;float adapt=.23728834f/Mathf.Max(imageEntry.bounds.size.x,imageEntry.bounds.size.y);
                var originEntryEntry=ChamberDirectory.StageEntry(2).Items[arrivalObject];arrivalRest=new Vector3(Mathf.Sign(originEntryEntry.ScaleX)*adapt,Mathf.Sign(originEntryEntry.ScaleY)*adapt,1);
                sawArrivalPunch=false;phaseEntryEntry++;break;
            case 1:
                if(ContainsFlights)return;
                sawArrivalPunch|=Mathf.Abs(arrivalSymbol.localScale.x)>Mathf.Abs(arrivalRest.x)*1.03f;
                if(!sawArrivalPunch)return;
                Assert(Mathf.Abs(arrivalSymbol.localScale.x)<=Mathf.Abs(arrivalRest.x)*1.151f && sessionEntry.AdvanceEntryEntry.tray.Count==1,
                    "Its actual landing uses the native 0.15 icon-scale Punch rather than replaying collection or changing the tray contents.");
                CaptureEntry("unity-native-tray-landing");waitEntry=EditorApplication.timeSinceStartup+.3;phaseEntryEntry++;break;
            case 2:
                if(EditorApplication.timeSinceStartup<waitEntry)return;
                Assert(Vector3.Distance(arrivalSymbol.localScale,arrivalRest)<.0001f && sessionEntry.AdvanceEntryEntry.tray.SequenceEqual(new[]{arrivalObject}) &&
                    sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.Popup=="" && issuesEntry.Count==0,
                    "The native 0.22-second two-knot OutQuad Punch restores the exact mirrored icon scale and leaves balances/state unchanged with zero errors.");
                sessionEntry.EnterStage(3);
                Assert(Vector3.Distance(arrivalSymbol.localScale,arrivalRest)<.0001f,"Changing rooms retains no landing routine or leftover icon scaling.");
                summaryEntryEntry.Add("Source: TraySlotView.PlayLand 0x2857c0c, duration .22, strength .15, vibrato1/elasticity0; existing native Punch math supplies the two 1/3 and2/3 OutQuad segments. Scope: one ordinary tray landing/cleanup only; no route, provider suite, emulator input, APK or production service.");FinishEntryEntry(0);break;
        }
    }
}

}
