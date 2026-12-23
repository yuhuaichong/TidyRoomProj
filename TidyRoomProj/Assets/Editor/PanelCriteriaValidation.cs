using System;
using System.Collections.Generic;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool PanelCriteriaInspect=>SessionState.GetBool(Connection+".ViewRules",false);
    static ChamberLossDisplay lossDisplay;
    static ChamberRevisionControl revisionControl;
    static string copiedRevision;
    static int duplicateTotal;
    static bool lossHop,lossPop,lossObjectPunch,lossSlotPunch,lossStagger,lossCycle;
    static Vector3[] lossStarts,lossBaseScales,lossArrivalScales;
    [MenuItem("Tidy Room/Verify Remaining View Rules")]
    static void RunPanelCriteria(){SessionState.SetBool(Connection+".ViewRules",true);RunEntryEntry();}
    static void PulsePanelCriteria()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        if(phaseEntryEntry==3)
        {
            float passedEntry=lossDisplay.Passed;
            for(int iEntry=0;iEntry<lossDisplay.HopperTotal;iEntry++)
            {
                var hopperEntry=lossDisplay.HopperEntry(iEntry);
                float arrival=lossDisplay.EarliestHop+lossDisplay.HopStagger*iEntry+lossDisplay.HopDuration;
                lossHop|=Vector3.Distance(hopperEntry.localPosition,lossStarts[iEntry])>.05f;
                if(passedEntry<lossDisplay.EarliestHop)lossPop|=hopperEntry.localScale.magnitude>lossBaseScales[iEntry].magnitude*1.01f;
                if(passedEntry>arrival && passedEntry<arrival+lossDisplay.LandPunchDuration)
                {
                    lossObjectPunch|=hopperEntry.localScale.magnitude>lossBaseScales[iEntry].magnitude*1.01f;
                    lossSlotPunch|=lossDisplay.EgoSlots[iEntry].localScale.magnitude>lossArrivalScales[iEntry].magnitude*1.01f;
                }
            }
            lossStagger|=passedEntry>lossDisplay.PopOutsideBegin+lossDisplay.PopOutDuration &&
                passedEntry<lossDisplay.PopOutsideBegin+lossDisplay.PopOutDuration+lossDisplay.PopInStagger*2 &&
                lossDisplay.HopperEntry(0).localScale.sqrMagnitude<.000001f && lossDisplay.HopperEntry(2).localScale.sqrMagnitude>.000001f;
            if(!lossCycle && passedEntry>=1.65f){CaptureEntry("unity-failed-tray-native-preview");lossCycle=true;}
            if(lossDisplay.DoneLoops<1)return;
        }
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.EnterStage(3);sessionEntry.AdvanceEntryEntry.profileTutorialShown=true;sessionEntry.AdvanceEntryEntry.server??=new ChamberBackendRecord();sessionEntry.AdvanceEntryEntry.server.userId=742;
                InvokeSession("PresentHome");InvokeSession("AssignHomePage","SettingsPage");
                revisionControl=UnityEngine.Object.FindFirstObjectByType<ChamberRevisionControl>();
                Assert(revisionControl && !revisionControl.Text.gameObject.activeSelf && revisionControl.interactionTransform && revisionControl.interactionSize.x>0,
                    "The actual settings keeps the original version collider active while its caption starts hidden.");
                copiedRevision=null;duplicateTotal=0;revisionControl.DuplicateTowardClipboard=entryEntryEntry=>{copiedRevision=entryEntryEntry;duplicateTotal++;};
                Vector2 spot=sessionEntry.roomCamera.WorldToScreenPoint(revisionControl.interactionTransform.TransformPoint(revisionControl.interactionCenter));
                sessionEntry.TapEntryEntry(spot);sessionEntry.TapEntryEntry(spot);
                Assert(!revisionControl.Text.gameObject.activeSelf && duplicateTotal==0,"Two ordinary touches do not reveal or copy the hidden version.");
                sessionEntry.TapEntryEntry(spot);
                Assert(revisionControl.Text.gameObject.activeSelf && revisionControl.Text.caption==Application.version+" / 742" && copiedRevision==revisionControl.Text.caption && duplicateTotal==1,
                    "The third actual settings touch reveals the native version / server UserId text and invokes the clipboard boundary exactly once.");
                CaptureEntry("unity-settings-hidden-version");
                sessionEntry.TapEntryEntry(spot);sessionEntry.TapEntryEntry(spot);sessionEntry.TapEntryEntry(spot);
                Assert(!revisionControl.Text.gameObject.activeSelf && duplicateTotal==1,"The next three touches hide the caption without a second clipboard write.");
                sessionEntry.EnterStage(3);sessionEntry.AdvanceEntryEntry.bonuses.infiniteLivesEndUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+90;
                sessionEntry.PresentPopup("LevelQuitDialog");waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                var quitEntry=GameObject.Find("LevelQuitDialog").transform;
                var heartEntry=quitEntry.Find("Root/TextFrame/LivesIcon");var infinityEntry=heartEntry.Find("Infinite Icon");
                Assert(infinityEntry.gameObject.activeInHierarchy && infinityEntry.GetComponent<SpriteRenderer>().sortingOrder>heartEntry.GetComponent<SpriteRenderer>().sortingOrder &&
                    quitEntry.GetComponentsInChildren<SceneCaption>().Any(captionEntry=>captionEntry.caption==ChamberDirectory.CopyEntry("ARE_YOU_SURE","你确定吗？")),
                    "Infinite lives selects the original Are-you-sure text and visible infinity overlay instead of claiming a life will be lost.");
                CaptureEntry("unity-infinite-life-quit");
                InvokeSession("DismissPopup");sessionEntry.AdvanceEntryEntry.bonuses.infiniteLivesEndUtc=0;
                sessionEntry.PresentPopup("LevelRestartDialog");
                var restartEntry=GameObject.Find("LevelRestartDialog").transform;
                Assert(!restartEntry.Find("Root/TextFrame/LivesIcon/Infinite Icon").gameObject.activeSelf &&
                    restartEntry.GetComponentsInChildren<SceneCaption>().Any(captionEntry=>captionEntry.caption==ChamberDirectory.CopyEntry("LOSE_LIFE_INFORMATION","你将失去：")),
                    "The shared normal-life restart retains its original loss warning and hides the infinity overlay.");
                InvokeSession("DismissPopup");sessionEntry.AdvanceEntryEntry.tray=new List<int>{0,1,2,3,4};sessionEntry.AdvanceEntryEntry.trayCapacity=5;
                sessionEntry.PresentPopup("LevelTrayFullFailDialog");lossDisplay=UnityEngine.Object.FindFirstObjectByType<ChamberLossDisplay>();
                Assert(lossDisplay && lossDisplay.Slots.Length==7 && lossDisplay.Items.Length==7 && lossDisplay.EgoSlots.Length==3 && lossDisplay.HopperTotal==3 &&
                    Mathf.Abs(lossDisplay.CycleTimespan-3.67f)<.0001f,
                    "The original failed-tray component retains all editable references and drives the three-item native 3.67-second staggered loop.");
                var jumpEntry=ChamberLossDisplay.JumpEntry(Vector3.zero,Vector3.one,.25f,.8f);
                Assert(Mathf.Abs(jumpEntry.x-.14644661f)<.00001f && Mathf.Abs(jumpEntry.y-.67144661f)<.00001f &&
                    Mathf.Abs(ChamberLossDisplay.ArrivalPunch(.22f/3,.22f)-1)<.00001f && ChamberLossDisplay.ArrivalPunch(.22f,.22f)==0,
                    "The original InOutSine jump sequence, nested OutQuad vertical offset and two weighted landing-Punch segments match independent native knots.");
                lossStarts=Enumerable.Range(0,3).Select(iEntry=>lossDisplay.HopperEntry(iEntry).localPosition).ToArray();
                var templateEntryEntry=Resources.Load<GameObject>("Views/LevelTrayFullFailDialog").GetComponentInChildren<ChamberLossDisplay>(true);
                lossBaseScales=Enumerable.Range(0,3).Select(iEntry=>{
                    var imageEntry=lossDisplay.HopperEntry(iEntry).GetComponent<SpriteRenderer>().sprite;float extent=lossDisplay.IconMaxSize/Mathf.Max(imageEntry.bounds.size.x,imageEntry.bounds.size.y);
                    return new Vector3(extent,extent,1);
                }).ToArray();
                lossArrivalScales=templateEntryEntry.EgoSlots.Select(slotEntryEntry=>slotEntryEntry.localScale).ToArray();
                lossHop=lossPop=lossObjectPunch=lossSlotPunch=lossStagger=lossCycle=false;break;
            case 2:
                // The next tick observes this same loop, without replaying the failure.
                break;
            case 3:
                Assert(lossHop && lossPop && lossObjectPunch && lossSlotPunch && lossStagger && lossCycle,
                    "One displayed loop contains Back pop overshoot, all hops, item/slot landing punches and genuinely staggered Back shrink-out.");
                InvokeSession("PeekChamber",true);
                Assert(!lossDisplay.gameObject.activeInHierarchy && lossDisplay.HopperEntry(0).localScale==Vector3.zero &&
                    Vector3.Distance(lossDisplay.HopperEntry(0).localPosition,lossStarts[0])<.00001f && lossDisplay.EgoSlots[0].localScale==lossArrivalScales[0],
                    "The actual peek action rewinds the disabled preview's positions and scales before killing the loop, as the native StopLoop does.");
                InvokeSession("PeekChamber",false);
                Assert(lossDisplay.gameObject.activeInHierarchy && lossDisplay.Passed<.05f,"Releasing peek restarts the same preview from its beginning.");
                InvokeSession("DismissPopup");waitEntry=EditorApplication.timeSinceStartup+.06;break;
            case 4:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberLossDisplay>() && sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.AdvanceEntryEntry.tray.Count==5 && issuesEntry.Count==0,
                    "Closing the one preview leaves the board/balance unchanged and destroys its animation with zero runtime errors.");
                summaryEntryEntry.Add("Scope: six touches on one hidden-version control with a captured clipboard boundary, shared normal/infinite quit rule, one failed-tray loop and peek/close cleanup. Existing settings, loss, purchase, ad, gameplay and ratio suites reused. No actual clipboard content changed, transaction, level completion, original-device input or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
