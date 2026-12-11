using System;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool FeedbackShake=>SessionState.GetBool(Session+".FeedbackShake",false);
    static bool shakeMoved;
    [MenuItem("Tidy Room/Verify Feedback Shake")]
    static void RunFeedbackShake(){SessionState.SetBool(Session+".FeedbackShake",true);Run();}
    static void TickFeedbackShake()
    {
        if(step==1)
        {
            var active=GameObject.Find("OnFireFeedback");
            if(active)shakeMoved|=Mathf.Abs(active.transform.Find("FireWord").localPosition.x)>.0001f;
        }
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var strength=new Vector3(.06f,.04f,0);
                var path=RoomShakePath.Create(.25f,strength,30,90,(min,max)=>min==0 && max==360?0:(min+max)*.5f);
                Require(path.points.Length==7 && path.durations.Length==7,"The native floor(duration*vibrato) rule yields seven waypoints for this effect.");
                Require(Mathf.Abs(path.durations.Sum()-.25f)<.000001f && Mathf.Abs(path.durations[0]-.25f/28)<.000001f &&
                    Mathf.Abs(path.durations[6]-.0625f)<.000001f,"The native increasing segment durations normalize to exactly a quarter second, with the independently derived 1:7 endpoint ratio.");
                Require((path.points[0]-Vector3.right*strength.magnitude).sqrMagnitude<1e-10f &&
                    (path.points[1]+Vector3.right*(strength.magnitude*6/7)).sqrMagnitude<1e-10f,
                    "Zero angular variation alternates native endpoints and decreases their full vector radius rather than clamping to an ellipse.");
                Require(path.points[6]==Vector3.zero && path.Sample(0)==Vector3.zero && path.Sample(.25f)==Vector3.zero,
                    "The final waypoint and both time boundaries return to the original local position.");
                Require((path.Sample(path.durations[0]*.5f)-path.points[0]*.5f).sqrMagnitude<1e-10f,
                    "SetShake's explicit Linear ease places the half-segment sample at its midpoint, not at an OutQuad value.");
                game.ApplyLayout(540,960,new Rect(0,0,540,960));PointerEntry("ShowFireFeedback",Vector3.zero);
                wait=EditorApplication.timeSinceStartup+.55;break;
            case 1:
                Require(shakeMoved,"The runtime fire-word node uses the random path during the original shake interval.");
                var word=GameObject.Find("OnFireFeedback").transform.Find("FireWord");
                Require(Mathf.Abs(word.localPosition.x)<.000001f && word.localPosition.y>0 && word.localPosition.y<.3f,
                    "The shake returns X to zero while the overlapping native Y-only rise continues.");
                Capture("unity-native-fire-shake");game.OpenLevel(2);wait=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                Require(!GameObject.Find("OnFireFeedback") && errors.Count==0,"Room change cleans the changed shake presentation without runtime errors.");
                report.Add("Scope: native path timing/endpoint fixtures and one changed OnFire preview. Earlier chain, material, particle and level checks reused; no APK build.");
                Finish(0);break;
        }
    }
}
