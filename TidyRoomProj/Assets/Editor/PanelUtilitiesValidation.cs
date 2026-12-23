using System;
using System.Linq;
using LxHdCode;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool PanelUtilitiesInspect=>SessionState.GetBool(Connection+".ViewHelpers",false);
    static TextMeshPro utilityLegend;
    static ChamberSolarBeams utilitySolar;
    static float utilitySolarMoment;
    [MenuItem("Tidy Room/Verify View Helpers")]
    static void RunPanelUtilities(){SessionState.SetBool(Connection+".ViewHelpers",true);RunEntryEntry();}
    static void PulsePanelUtilities()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.EnterStage(2);sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                utilityLegend=sessionEntry.levelView.Find("LevelTutorialView(Clone)/Bubble/Root/Background/Text").GetComponent<TextMeshPro>();
                Assert(utilityLegend && utilityLegend.maxVisibleCharacters==0,
                    "The actual second-level pinch guide begins with the same shared bubble reveal and hidden text used by the original typewriter path.");
                waitEntry=EditorApplication.timeSinceStartup+1.2;break;
            case 1:
                Assert(utilityLegend.maxVisibleCharacters==utilityLegend.textInfo.characterCount &&
                    utilityLegend.transform.parent.parent.localScale.sqrMagnitude>0,
                    "One real guide bubble finishes the 0.2-second Back scale and 0.02-second visible-character reveal without changing its final caption.");
                CaptureEntry("unity-pinch-bubble-caption");
                foreach(var titleEntry in new[]{"TrayUnlockDialog","BasketUnlockDialog"})
                {
                    var originEntryEntry=Resources.Load<GameObject>("Views/"+titleEntry).GetComponentInChildren<ChamberSolarBeams>(true);
                    Assert(originEntryEntry && originEntryEntry.japaneseSunTransform && originEntryEntry.speed==15,
                        titleEntry+" retains its original editable ray reference and 15-degree-per-second speed.");
                }
                sessionEntry.PresentPopup("BasketUnlockDialog");
                utilitySolar=GameObject.Find("BasketUnlockDialog").GetComponentInChildren<ChamberSolarBeams>();utilitySolarMoment=Time.time;
                Assert(utilitySolar && Mathf.Abs(Mathf.DeltaAngle(0,utilitySolar.japaneseSunTransform.localEulerAngles.z))<.001f,
                    "The actual confirmation dialog starts its ray rotation from zero.");
                waitEntry=EditorApplication.timeSinceStartup+.4;break;
            case 2:
                var angleEntry=Mathf.DeltaAngle(0,utilitySolar.japaneseSunTransform.localEulerAngles.z);
                Assert(angleEntry<-.1f && Mathf.Abs(angleEntry+(Time.time-utilitySolarMoment)*15)<.8f,
                    "The displayed ray group rotates clockwise at the native linear, speed-based 15 degrees per scaled second.");
                CaptureEntry("unity-unlock-rotating-rays");
                var stoppedEntry=utilitySolar.japaneseSunTransform.localRotation;
                utilitySolar.enabled=false;
                Assert(utilitySolar.japaneseSunTransform.localRotation==stoppedEntry,
                    "Disabling does not rewind the native killed rotation.");
                utilitySolar.enabled=true;
                Assert(Quaternion.Angle(utilitySolar.japaneseSunTransform.localRotation,Quaternion.identity)<.001f,
                    "Re-enabling starts the next ray loop from zero, matching OnEnable.");
                InvokeSession("DismissPopup");waitEntry=EditorApplication.timeSinceStartup+.08;break;
            case 3:
                Assert(!UnityEngine.Object.FindFirstObjectByType<ChamberSolarBeams>() && issuesEntry.Count==0,
                    "Closing destroys the live ray animation with zero runtime errors.");
                summaryEntryEntry.Add("Scope: one shared guide reveal and one real confirmation ray loop; both original serialized ray references inspected. Existing purchase, tray preview, profile guide, room rules and ratio tests reused. No level completion, device input, service or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
