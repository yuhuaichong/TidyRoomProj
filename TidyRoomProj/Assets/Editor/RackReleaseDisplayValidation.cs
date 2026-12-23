using System;
using System.Linq;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool RackDisplayInspect=>SessionState.GetBool(Connection+".TrayPreview",false);
    static ChamberRackReleaseDisplay rackDisplay,rackTemplate;
    static float displayMinimumBreadth,displayMaximumBreadth;
    static bool displayConcealedSlot,displayPop,displayEmblem,displayOrientation,displayBurst,displayExpandedCycle,displayContractedCycle;
    static bool[] displayStreaks,displayPapers;
    [MenuItem("Tidy Room/Verify Tray Unlock Preview")]
    static void RunRackDisplay(){SessionState.SetBool(Connection+".TrayPreview",true);RunOnlineSettings();}
    static void PulseRackDisplay()
    {
        if(phaseEntryEntry==1)
        {
            displayMinimumBreadth=Mathf.Min(displayMinimumBreadth,rackDisplay.TrayLeft.size.x);displayMaximumBreadth=Mathf.Max(displayMaximumBreadth,rackDisplay.TrayLeft.size.x);
            float passedEntry=rackDisplay.Passed;
            displayConcealedSlot|=passedEntry>.02f && passedEntry<.3f && rackDisplay.NewSlot.localScale.sqrMagnitude<.000001f;
            displayPop|=rackDisplay.NewSlot.localScale.x>rackTemplate.NewSlot.localScale.x*1.01f;
            displayEmblem|=rackDisplay.Badge.localScale.x>rackTemplate.Badge.localScale.x*1.01f;
            displayOrientation|=Quaternion.Angle(rackDisplay.Badge.localRotation,rackTemplate.Badge.localRotation)>1;
            displayBurst|=rackDisplay.Burst.color.a>.2f && rackDisplay.Burst.transform.localScale.x>.01f;
            for(int iEntry=0;iEntry<displayStreaks.Length;iEntry++)displayStreaks[iEntry]|=rackDisplay.Streaks[iEntry].color.a>.2f &&
                Mathf.Abs(rackDisplay.Streaks[iEntry].transform.localPosition.x-rackTemplate.Streaks[iEntry].transform.localPosition.x)>.001f;
            for(int iEntry=0;iEntry<displayPapers.Length;iEntry++)displayPapers[iEntry]|=passedEntry>.8f && rackDisplay.Confetti[iEntry].color.a>.2f &&
                rackDisplay.Confetti[iEntry].transform.localScale.sqrMagnitude>.00001f &&
                Vector3.Distance(rackDisplay.Confetti[iEntry].transform.localPosition,rackTemplate.Confetti[iEntry].transform.localPosition)>.001f;
            if(!displayExpandedCycle && passedEntry>=.82f){CaptureEntry("unity-tray-unlock-preview-expanded");displayExpandedCycle=true;}
            if(!displayContractedCycle && passedEntry>=3.02f){CaptureEntry("unity-tray-unlock-preview-contracted");displayContractedCycle=true;}
            if(rackDisplay.DoneLoops<1)return;
        }
        switch(phaseEntryEntry++)
        {
            case 0:
                var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=40};
                reply.ConfigsEntry.Add(Settings("SlotConfig","{\"InitialCount\":5,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":900},{\"Type\":\"Ad\"}]}"));
                sessionEntry.UseOnlineSettingsReply(reply);sessionEntry.EnterStage(3);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                rackTemplate=Resources.Load<GameObject>("Views/TrayUnlockDialog").GetComponentInChildren<ChamberRackReleaseDisplay>(true);
                Assert(rackTemplate && rackTemplate.Streaks.Length==3 && rackTemplate.Confetti.Length==8 && rackTemplate.SlotSpacing==.308f && rackTemplate.BurstScale==.3f,
                    "The original component owns editable tray/slot/burst/badge references, three streaks, eight confetti pieces and the original serialized parameters.");
                Assert(ChamberRackReleaseDisplay.EmblemPunch(0)==0 && Mathf.Abs(ChamberRackReleaseDisplay.EmblemPunch(1f/12f)-20)<.0001f &&
                    Mathf.Abs(ChamberRackReleaseDisplay.EmblemPunch(.25f)+20f/3f)<.0001f && ChamberRackReleaseDisplay.EmblemPunch(.5f)==0,
                    "The badge uses native three-waypoint Punch knots and weighted 1/12, 1/6, 1/4-second segments rather than a sine approximation.");
                ContactReleaseHud("Tray/Slot5/Locked");
                rackDisplay=GameObject.Find("TrayUnlockDialog").GetComponentInChildren<ChamberRackReleaseDisplay>();
                Assert(rackDisplay && rackDisplay.enabled && sessionEntry.AdvanceEntryEntry.trayCapacity==5 && sessionEntry.AdvanceEntryEntry.coins==1000,
                    "One normal Coin-unlock touch starts the preview without purchasing or changing the board.");
                displayMinimumBreadth=displayMaximumBreadth=rackDisplay.TrayLeft.size.x;
                displayStreaks=new bool[3];displayPapers=new bool[8];break;
            case 1:
                Assert(displayMinimumBreadth<rackTemplate.TrayLeft.size.x-.01f && displayMaximumBreadth>rackTemplate.TrayLeft.size.x+.001f,
                    "One actual cycle contracts both halves, stretches with the native Back overshoot and then contracts again.");
                Assert(displayConcealedSlot && displayPop && displayEmblem && displayOrientation,
                    "The new slot hides, pops and shrinks while the +1 badge scales and rotates on its separate native phases.");
                Assert(displayBurst && displayStreaks.All(entryEntryEntry=>entryEntryEntry) && displayPapers.All(entryEntryEntry=>entryEntryEntry),
                    "The burst, all three independently delayed streaks and all eight jumping/fading confetti pieces run during the same cycle.");
                Assert(displayExpandedCycle && displayContractedCycle && rackDisplay.DoneLoops==1 && Math.Abs(ChamberRackReleaseDisplay.CycleTimespan-3.22f)<.0001f,
                    "The 2.7-second shrink, 0.22-second contraction and 0.3-second interval restart one 3.22-second cycle.");
                ContactReleaseControl("TrayUnlockDialog","CloseButton");
                Assert(!rackDisplay.gameObject.activeInHierarchy && rackDisplay.TrayLeft.size==rackTemplate.TrayLeft.size &&
                    rackDisplay.TrayRight.size==rackTemplate.TrayRight.size && rackDisplay.NewSlot.localScale==rackTemplate.NewSlot.localScale &&
                    rackDisplay.Badge.localRotation==rackTemplate.Badge.localRotation && rackDisplay.Confetti[0].color==rackTemplate.Confetti[0].color,
                    "The actual close touch rewinds original widths, scales, rotations and colors before destroying the linked preview.");
                waitEntry=EditorApplication.timeSinceStartup+.05;break;
            case 2:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberRackReleaseDisplay>() && sessionEntry.AdvanceEntryEntry.trayCapacity==5 && sessionEntry.AdvanceEntryEntry.coins==1000 && issuesEntry.Count==0,
                    "Preview cleanup leaves no live animation, purchase side effect or runtime error.");
                summaryEntryEntry.Add("Scope: original reference/phase families, native Punch boundary knots, one actual 3.22-second Coin-dialog cycle and close cleanup. Existing Coin purchases, Ad callbacks, ratios, native flight math and board rules reused. No APK, device input or production service.");FinishEntryEntry(0);break;
        }
    }
}

}
