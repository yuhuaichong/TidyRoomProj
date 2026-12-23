using System;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool HandoverInspection=>SessionState.GetBool(Connection+".DeliveryReview",false);
    [MenuItem("Tidy Room/Review Current Delivery")]
    static void RunHandoverInspection(){SessionState.SetBool(Connection+".DeliveryReview",true);RunEntryEntry();}
    static void CaptureInspection(string titleEntry,int breadth,int altitude,Rect usableEntry)
    {
        sessionEntry.roomCamera.targetTexture=null;
        cycleEntryEntry.Release();UnityEngine.Object.DestroyImmediate(cycleEntryEntry);
        cycleEntryEntry=new RenderTexture(breadth,altitude,24);cycleEntryEntry.Create();sessionEntry.roomCamera.targetTexture=cycleEntryEntry;
        sessionEntry.roomCamera.aspect=(float)breadth/altitude;sessionEntry.UseArrangement(breadth,altitude,usableEntry);CaptureEntry(titleEntry);
    }
    static void PulseHandoverInspection()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                Assert(sessionEntry.StageOrdinal==1 && sessionEntry.TileTotal==26 && sessionEntry.AdvanceEntryEntry.trayCapacity==5 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==2 && sessionEntry.AdvanceEntryEntry.coins==1000,
                    "The current source opens its ordinary first room with the original default layout, counts and initial balance.");
                CaptureInspection("review-current-first",540,960,new Rect(0,0,540,960));
                sessionEntry.PresentPopup("LevelPauseDialog");waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                CaptureInspection("review-current-pause",540,960,new Rect(0,0,540,960));
                Assert(GameObject.Find("LevelPauseDialog").GetComponent<ChamberPopupDisplay>(),"The current pause uses the restored common native presentation.");
                sessionEntry.AdvanceEntryEntry.level=2;sessionEntry.AdvanceEntryEntry.sourceLevel=2;sessionEntry.AdvanceEntryEntry.coins=1020;sessionEntry.AdvanceEntryEntry.avatar="Farmer";
                sessionEntry.AdvanceEntryEntry.lives=5;sessionEntry.AdvanceEntryEntry.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();sessionEntry.AdvanceEntryEntry.profileTutorialShown=true;
                InvokeSession("PresentHome");
                CaptureInspection("review-current-home",540,960,new Rect(0,0,540,960));
                CaptureInspection("review-current-home-tall",540,1170,new Rect(0,0,540,1170));
                Assert(sessionEntry.CheckHome && sessionEntry.AdvanceEntryEntry.coins==1020 && sessionEntry.StageOrdinal==2,"The current home comparison uses the archived original's level-two/1020-coin state without replaying a level.");
                sessionEntry.EnterStage(2);sessionEntry.AdvanceEntryEntry.pinchLearned=true;sessionEntry.PresentPopup("LevelPauseDialog");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 2:
                var usableEntry=new Rect(0,24,540,1164);
                CaptureInspection("review-current-pause-cutout",540,1260,usableEntry);
                var pauseEntryEntry=sessionEntry.levelView.Find("UI/Top/PauseButton");var displayEntryEntryEntryEntry=sessionEntry.roomCamera.WorldToScreenPoint(pauseEntryEntry.position);
                Assert(usableEntry.Contains(displayEntryEntryEntryEntry),"The current 9:21 top control remains inside the injected top/bottom safe area.");
                var baseEntry=GameObject.Find("LevelPauseDialog").transform.Find("Root");var middleEntry=sessionEntry.roomCamera.WorldToScreenPoint(baseEntry.position);
                Assert(Math.Abs(middleEntry.y-usableEntry.center.y)<1 && Math.Abs(middleEntry.x-usableEntry.center.x)<1,
                    "The shared dialog remains centered in the safe area after its native entry finishes.");
                Assert(issuesEntry.Count==0,"The current-source first room, shared dialog, home and safe-area review captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: five current-source review frames (9:16 room/dialog/home, 9:19.5 home, 9:21 cutout dialog). Existing rule, module, three-ratio and Android cutout evidence reused. No route playback, device input, APK or production service.");FinishEntryEntry(0);break;
        }
    }
}

}
