using System;
using System.Linq;
using LxHdCode;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ResponseJolt=>SessionState.GetBool(Connection+".FeedbackShake",false);
    static bool joltShifted;
    [MenuItem("Tidy Room/Verify Feedback Shake")]
    static void RunResponseJolt(){SessionState.SetBool(Connection+".FeedbackShake",true);RunEntryEntry();}
    static void PulseResponseJolt()
    {
        if(phaseEntryEntry==1)
        {
            var enabledEntry=GameObject.Find("OnFireFeedback");
            if(enabledEntry)joltShifted|=Mathf.Abs(enabledEntry.transform.Find("FireWord").localPosition.x)>.0001f;
        }
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var strengthEntry=new Vector3(.06f,.04f,0);
                var routeEntry=ChamberJoltRoute.Construct(.25f,strengthEntry,30,90,(minimumEntry,maximumEntry)=>minimumEntry==0 && maximumEntry==360?0:(minimumEntry+maximumEntry)*.5f);
                Assert(routeEntry.pointsEntry.Length==7 && routeEntry.durationsEntry.Length==7,"The native floor(duration*vibrato) rule yields seven waypoints for this effect.");
                Assert(Mathf.Abs(routeEntry.durationsEntry.Sum()-.25f)<.000001f && Mathf.Abs(routeEntry.durationsEntry[0]-.25f/28)<.000001f &&
                    Mathf.Abs(routeEntry.durationsEntry[6]-.0625f)<.000001f,"The native increasing segment durations normalize to exactly a quarter second, with the independently derived 1:7 endpoint ratio.");
                Assert((routeEntry.pointsEntry[0]-Vector3.right*strengthEntry.magnitude).sqrMagnitude<1e-10f &&
                    (routeEntry.pointsEntry[1]+Vector3.right*(strengthEntry.magnitude*6/7)).sqrMagnitude<1e-10f,
                    "Zero angular variation alternates native endpoints and decreases their full vector radius rather than clamping to an ellipse.");
                Assert(routeEntry.pointsEntry[6]==Vector3.zero && routeEntry.SampleEntryEntry(0)==Vector3.zero && routeEntry.SampleEntryEntry(.25f)==Vector3.zero,
                    "The final waypoint and both time boundaries return to the original local position.");
                Assert((routeEntry.SampleEntryEntry(routeEntry.durationsEntry[0]*.5f)-routeEntry.pointsEntry[0]*.5f).sqrMagnitude<1e-10f,
                    "SetShake's explicit Linear ease places the half-segment sample at its midpoint, not at an OutQuad value.");
                sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));CursorElement("ShowFireFeedback",Vector3.zero);
                waitEntry=EditorApplication.timeSinceStartup+.55;break;
            case 1:
                Assert(joltShifted,"The runtime fire-word node uses the random path during the original shake interval.");
                var wordEntry=GameObject.Find("OnFireFeedback").transform.Find("FireWord");
                Assert(Mathf.Abs(wordEntry.localPosition.x)<.000001f && wordEntry.localPosition.y>0 && wordEntry.localPosition.y<.3f,
                    "The shake returns X to zero while the overlapping native Y-only rise continues.");
                CaptureEntry("unity-native-fire-shake");sessionEntry.EnterStage(2);waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                Assert(!GameObject.Find("OnFireFeedback") && issuesEntry.Count==0,"Room change cleans the changed shake presentation without runtime errors.");
                summaryEntryEntry.Add("Scope: native path timing/endpoint fixtures and one changed OnFire preview. Earlier chain, material, particle and level checks reused; no APK build.");
                FinishEntryEntry(0);break;
        }
    }
}

}
