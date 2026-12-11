using System;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool DeliveryReview=>SessionState.GetBool(Session+".DeliveryReview",false);
    [MenuItem("Tidy Room/Review Current Delivery")]
    static void RunDeliveryReview(){SessionState.SetBool(Session+".DeliveryReview",true);Run();}
    static void CaptureReview(string name,int width,int height,Rect safe)
    {
        game.roomCamera.targetTexture=null;
        frame.Release();UnityEngine.Object.DestroyImmediate(frame);
        frame=new RenderTexture(width,height,24);frame.Create();game.roomCamera.targetTexture=frame;
        game.roomCamera.aspect=(float)width/height;game.ApplyLayout(width,height,safe);Capture(name);
    }
    static void TickDeliveryReview()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                Require(game.LevelNumber==1 && game.PieceCount==26 && game.Progress.trayCapacity==5 && game.Progress.basketOrders.Length==2 && game.Progress.coins==1000,
                    "The current source opens its ordinary first room with the original default layout, counts and initial balance.");
                CaptureReview("review-current-first",540,960,new Rect(0,0,540,960));
                game.ShowDialog("LevelPauseDialog");wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                CaptureReview("review-current-pause",540,960,new Rect(0,0,540,960));
                Require(GameObject.Find("LevelPauseDialog").GetComponent<RoomDialogPresentation>(),"The current pause uses the restored common native presentation.");
                game.Progress.level=2;game.Progress.sourceLevel=2;game.Progress.coins=1020;game.Progress.avatar="Farmer";
                game.Progress.lives=5;game.Progress.lifeTick=DateTimeOffset.UtcNow.ToUnixTimeSeconds();game.Progress.profileTutorialShown=true;
                InvokeGame("ShowHome");
                CaptureReview("review-current-home",540,960,new Rect(0,0,540,960));
                CaptureReview("review-current-home-tall",540,1170,new Rect(0,0,540,1170));
                Require(game.IsHome && game.Progress.coins==1020 && game.LevelNumber==2,"The current home comparison uses the archived original's level-two/1020-coin state without replaying a level.");
                game.OpenLevel(2);game.Progress.pinchLearned=true;game.ShowDialog("LevelPauseDialog");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 2:
                var safe=new Rect(0,24,540,1164);
                CaptureReview("review-current-pause-cutout",540,1260,safe);
                var pause=game.levelView.Find("UI/Top/PauseButton");var screen=game.roomCamera.WorldToScreenPoint(pause.position);
                Require(safe.Contains(screen),"The current 9:21 top control remains inside the injected top/bottom safe area.");
                var root=GameObject.Find("LevelPauseDialog").transform.Find("Root");var center=game.roomCamera.WorldToScreenPoint(root.position);
                Require(Math.Abs(center.y-safe.center.y)<1 && Math.Abs(center.x-safe.center.x)<1,
                    "The shared dialog remains centered in the safe area after its native entry finishes.");
                Require(errors.Count==0,"The current-source first room, shared dialog, home and safe-area review captured zero runtime errors.");
                report.Add("Scope: five current-source review frames (9:16 room/dialog/home, 9:19.5 home, 9:21 cutout dialog). Existing rule, module, three-ratio and Android cutout evidence reused. No route playback, device input, APK or production service.");Finish(0);break;
        }
    }
}
