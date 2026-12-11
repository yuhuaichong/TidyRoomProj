using System;
using System.Collections.Generic;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool ViewRulesCheck=>SessionState.GetBool(Session+".ViewRules",false);
    static RoomFailurePreview failurePreview;
    static RoomVersionButton versionButton;
    static string copiedVersion;
    static int copyCount;
    static bool failureHop,failurePop,failureItemPunch,failureSlotPunch,failureStagger,failureFrame;
    static Vector3[] failureStarts,failureBaseScales,failureLandingScales;
    [MenuItem("Tidy Room/Verify Remaining View Rules")]
    static void RunViewRules(){SessionState.SetBool(Session+".ViewRules",true);Run();}
    static void TickViewRules()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        if(step==3)
        {
            float elapsed=failurePreview.Elapsed;
            for(int i=0;i<failurePreview.HopperCount;i++)
            {
                var hopper=failurePreview.Hopper(i);
                float landing=failurePreview.FirstHop+failurePreview.HopStagger*i+failurePreview.HopDuration;
                failureHop|=Vector3.Distance(hopper.localPosition,failureStarts[i])>.05f;
                if(elapsed<failurePreview.FirstHop)failurePop|=hopper.localScale.magnitude>failureBaseScales[i].magnitude*1.01f;
                if(elapsed>landing && elapsed<landing+failurePreview.LandPunchDuration)
                {
                    failureItemPunch|=hopper.localScale.magnitude>failureBaseScales[i].magnitude*1.01f;
                    failureSlotPunch|=failurePreview.EgoSlots[i].localScale.magnitude>failureLandingScales[i].magnitude*1.01f;
                }
            }
            failureStagger|=elapsed>failurePreview.PopOutStart+failurePreview.PopOutDuration &&
                elapsed<failurePreview.PopOutStart+failurePreview.PopOutDuration+failurePreview.PopInStagger*2 &&
                failurePreview.Hopper(0).localScale.sqrMagnitude<.000001f && failurePreview.Hopper(2).localScale.sqrMagnitude>.000001f;
            if(!failureFrame && elapsed>=1.65f){Capture("unity-failed-tray-native-preview");failureFrame=true;}
            if(failurePreview.CompletedLoops<1)return;
        }
        switch(step++)
        {
            case 0:
                game.OpenLevel(3);game.Progress.profileTutorialShown=true;game.Progress.server??=new RoomServerData();game.Progress.server.userId=742;
                InvokeGame("ShowHome");InvokeGame("SetHomePage","SettingsPage");
                versionButton=UnityEngine.Object.FindFirstObjectByType<RoomVersionButton>();
                Require(versionButton && !versionButton.Text.gameObject.activeSelf && versionButton.interactionTransform && versionButton.interactionSize.x>0,
                    "The actual settings keeps the original version collider active while its caption starts hidden.");
                copiedVersion=null;copyCount=0;versionButton.CopyToClipboard=value=>{copiedVersion=value;copyCount++;};
                Vector2 point=game.roomCamera.WorldToScreenPoint(versionButton.interactionTransform.TransformPoint(versionButton.interactionCenter));
                game.Tap(point);game.Tap(point);
                Require(!versionButton.Text.gameObject.activeSelf && copyCount==0,"Two ordinary touches do not reveal or copy the hidden version.");
                game.Tap(point);
                Require(versionButton.Text.gameObject.activeSelf && versionButton.Text.caption==Application.version+" / 742" && copiedVersion==versionButton.Text.caption && copyCount==1,
                    "The third actual settings touch reveals the native version / server UserId text and invokes the clipboard boundary exactly once.");
                Capture("unity-settings-hidden-version");
                game.Tap(point);game.Tap(point);game.Tap(point);
                Require(!versionButton.Text.gameObject.activeSelf && copyCount==1,"The next three touches hide the caption without a second clipboard write.");
                game.OpenLevel(3);game.Progress.bonuses.infiniteLivesEndUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+90;
                game.ShowDialog("LevelQuitDialog");wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                var quit=GameObject.Find("LevelQuitDialog").transform;
                var heart=quit.Find("Root/TextFrame/LivesIcon");var infinity=heart.Find("Infinite Icon");
                Require(infinity.gameObject.activeInHierarchy && infinity.GetComponent<SpriteRenderer>().sortingOrder>heart.GetComponent<SpriteRenderer>().sortingOrder &&
                    quit.GetComponentsInChildren<WorldLabel>().Any(label=>label.caption==RoomCatalog.Text("ARE_YOU_SURE","你确定吗？")),
                    "Infinite lives selects the original Are-you-sure text and visible infinity overlay instead of claiming a life will be lost.");
                Capture("unity-infinite-life-quit");
                InvokeGame("CloseDialog");game.Progress.bonuses.infiniteLivesEndUtc=0;
                game.ShowDialog("LevelRestartDialog");
                var restart=GameObject.Find("LevelRestartDialog").transform;
                Require(!restart.Find("Root/TextFrame/LivesIcon/Infinite Icon").gameObject.activeSelf &&
                    restart.GetComponentsInChildren<WorldLabel>().Any(label=>label.caption==RoomCatalog.Text("LOSE_LIFE_INFORMATION","你将失去：")),
                    "The shared normal-life restart retains its original loss warning and hides the infinity overlay.");
                InvokeGame("CloseDialog");game.Progress.tray=new List<int>{0,1,2,3,4};game.Progress.trayCapacity=5;
                game.ShowDialog("LevelTrayFullFailDialog");failurePreview=UnityEngine.Object.FindFirstObjectByType<RoomFailurePreview>();
                Require(failurePreview && failurePreview.Slots.Length==7 && failurePreview.Items.Length==7 && failurePreview.EgoSlots.Length==3 && failurePreview.HopperCount==3 &&
                    Mathf.Abs(failurePreview.LoopDuration-3.67f)<.0001f,
                    "The original failed-tray component retains all editable references and drives the three-item native 3.67-second staggered loop.");
                var jump=RoomFailurePreview.Jump(Vector3.zero,Vector3.one,.25f,.8f);
                Require(Mathf.Abs(jump.x-.14644661f)<.00001f && Mathf.Abs(jump.y-.67144661f)<.00001f &&
                    Mathf.Abs(RoomFailurePreview.LandingPunch(.22f/3,.22f)-1)<.00001f && RoomFailurePreview.LandingPunch(.22f,.22f)==0,
                    "The original InOutSine jump sequence, nested OutQuad vertical offset and two weighted landing-Punch segments match independent native knots.");
                failureStarts=Enumerable.Range(0,3).Select(i=>failurePreview.Hopper(i).localPosition).ToArray();
                var template=Resources.Load<GameObject>("Views/LevelTrayFullFailDialog").GetComponentInChildren<RoomFailurePreview>(true);
                failureBaseScales=Enumerable.Range(0,3).Select(i=>{
                    var sprite=failurePreview.Hopper(i).GetComponent<SpriteRenderer>().sprite;float size=failurePreview.IconMaxSize/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
                    return new Vector3(size,size,1);
                }).ToArray();
                failureLandingScales=template.EgoSlots.Select(slot=>slot.localScale).ToArray();
                failureHop=failurePop=failureItemPunch=failureSlotPunch=failureStagger=failureFrame=false;break;
            case 2:
                // The next tick observes this same loop, without replaying the failure.
                break;
            case 3:
                Require(failureHop && failurePop && failureItemPunch && failureSlotPunch && failureStagger && failureFrame,
                    "One displayed loop contains Back pop overshoot, all hops, item/slot landing punches and genuinely staggered Back shrink-out.");
                InvokeGame("PeekRoom",true);
                Require(!failurePreview.gameObject.activeInHierarchy && failurePreview.Hopper(0).localScale==Vector3.zero &&
                    Vector3.Distance(failurePreview.Hopper(0).localPosition,failureStarts[0])<.00001f && failurePreview.EgoSlots[0].localScale==failureLandingScales[0],
                    "The actual peek action rewinds the disabled preview's positions and scales before killing the loop, as the native StopLoop does.");
                InvokeGame("PeekRoom",false);
                Require(failurePreview.gameObject.activeInHierarchy && failurePreview.Elapsed<.05f,"Releasing peek restarts the same preview from its beginning.");
                InvokeGame("CloseDialog");wait=EditorApplication.timeSinceStartup+.06;break;
            case 4:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomFailurePreview>() && game.Progress.coins==1000 && game.Progress.tray.Count==5 && errors.Count==0,
                    "Closing the one preview leaves the board/balance unchanged and destroys its animation with zero runtime errors.");
                report.Add("Scope: six touches on one hidden-version control with a captured clipboard boundary, shared normal/infinite quit rule, one failed-tray loop and peek/close cleanup. Existing settings, loss, purchase, ad, gameplay and ratio suites reused. No actual clipboard content changed, transaction, level completion, original-device input or APK.");Finish(0);break;
        }
    }
}
