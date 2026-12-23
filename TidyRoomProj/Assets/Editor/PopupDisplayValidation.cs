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
    static bool PopupMovement=>SessionState.GetBool(Connection+".DialogMotion",false);
    static ChamberPopupDisplay popupMovement;
    static Transform popupBody;
    static SpriteRenderer popupShade;
    static float popupSizeMinimum,popupSizeMaximum,popupDestinationAlpha;
    [Serializable] sealed class PopupCapture {public string name,root,shade;public int kind;}
    [Serializable] sealed class PopupRecords {public PopupCapture[] entries;}
    [MenuItem("Tidy Room/Verify Dialog Presentation")]
    static void RunPopupMovement(){SessionState.SetBool(Connection+".DialogMotion",true);RunEntryEntry();}
    static void PopupFamily(string titleEntry)
    {
        sessionEntry.PresentPopup(titleEntry);popupMovement=GameObject.Find(titleEntry).GetComponent<ChamberPopupDisplay>();
        popupBody=popupMovement.transform.Find("Root");popupShade=popupMovement.transform.Find("Blackout").GetComponent<SpriteRenderer>();
        popupDestinationAlpha=Resources.Load<GameObject>("Views/"+titleEntry).transform.Find("Blackout").GetComponent<SpriteRenderer>().color.a;
    }
    static void PulsePopupMovement()
    {
        if(phaseEntryEntry==1)
        {
            float sizeEntry=popupBody.localScale.x/popupMovement.BaseSize.x;
            popupSizeMinimum=Mathf.Min(popupSizeMinimum,sizeEntry);popupSizeMaximum=Mathf.Max(popupSizeMaximum,sizeEntry);
            if(popupMovement.Passed<.25f)return;
        }
        if((phaseEntryEntry==2 || phaseEntryEntry==3) && popupMovement.Passed<.15f)return;
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var recordsEntry=JsonUtility.FromJson<PopupRecords>(Resources.Load<TextAsset>("DialogPresentation").text).entries;
                Assert(recordsEntry.Length==27 && recordsEntry.Count(capture=>capture.kind==0)==24 && recordsEntry.Count(capture=>capture.kind==1)==2 && recordsEntry.Count(capture=>capture.kind==2)==1,
                    "All 27 original base dialogs are assigned to their native standard, failure and no-scale families.");
                foreach(var capture in recordsEntry)
                {
                    var templateEntry=Resources.Load<GameObject>("Views/"+capture.name);
                    Assert(templateEntry && templateEntry.transform.Find(capture.root) && (string.IsNullOrEmpty(capture.shade) || templateEntry.transform.Find(capture.shade).GetComponent<SpriteRenderer>()),
                        "Original root and shade references remain editable: "+capture.name);
                }
                PopupFamily("LevelPauseDialog");
                Assert(Mathf.Abs(popupBody.localScale.x/popupMovement.BaseSize.x-1.01f)<.00001f && popupShade.color.a==0,
                    "The standard dialog begins at the original 1.01 scale and transparent shade.");
                popupSizeMinimum=popupSizeMaximum=1.01f;break;
            case 1:
                Assert(popupSizeMaximum>1.012f && popupSizeMinimum<.9995f && (popupBody.localScale-popupMovement.BaseSize).sqrMagnitude<.000001f,
                    "The live three-phase standard entry overshoots, undershoots and returns to its layout scale.");
                Assert(Mathf.Abs(popupShade.color.a-popupDestinationAlpha)<.0001f,"The shared fade reaches the original serialized shade opacity.");
                CaptureEntry("unity-native-dialog-pause");
                sessionEntry.UseArrangement(540,1260,new Rect(0,36,540,1188));
                Assert((popupBody.localScale-popupMovement.BaseSize).sqrMagnitude<.000001f && Mathf.Abs(popupBody.localPosition.y)<.0001f,
                    "Safe-area layout changes preserve the completed native scale without accumulating animation multipliers.");
                PopupFamily("LevelTimeOutFailDialog");break;
            case 2:
                Assert(Mathf.Abs(popupBody.localScale.x/popupMovement.BaseSize.x-1.02f)<.00001f,
                    "The failure family ends at its native 1.02 scale instead of adding the standard return phases.");
                Assert(Mathf.Abs(popupShade.color.a-popupDestinationAlpha)<.0001f,"Failure uses the same original shade fade.");
                CaptureEntry("unity-native-dialog-failure");PopupFamily("ShopDialog");
                Assert((popupBody.localScale-popupMovement.BaseSize).sqrMagnitude<.000001f && popupShade.color.a==0,
                    "The shop override suppresses scale animation while retaining the shared shade fade.");break;
            case 3:
                Assert((popupBody.localScale-popupMovement.BaseSize).sqrMagnitude<.000001f && Mathf.Abs(popupShade.color.a-popupDestinationAlpha)<.0001f,
                    "The shop remains at its layout scale after the fade.");
                CaptureEntry("unity-native-dialog-shop");var priorEntry=popupMovement.gameObject;
                sessionEntry.EnterStage(2);Assert(!priorEntry.activeSelf,"Closing a dialog hides it immediately, matching native Hide without an invented exit tween.");
                waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 4:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberPopupDisplay>() && issuesEntry.Count==0,
                    "Dialog replacement and close leave no live presentation component or runtime error.");
                summaryEntryEntry.Add("Scope: source reference coverage for 27 dialogs, one representative per three animation families and one layout change. Existing business, reward, input and aspect-ratio checks reused. No APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
