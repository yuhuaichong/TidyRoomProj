using System;
using System.Linq;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool TrayPreviewCheck=>SessionState.GetBool(Session+".TrayPreview",false);
    static RoomTrayUnlockPreview trayPreview,trayTemplate;
    static float previewMinWidth,previewMaxWidth;
    static bool previewHiddenSlot,previewPop,previewBadge,previewRotation,previewBurst,previewExpandedFrame,previewContractedFrame;
    static bool[] previewStreaks,previewPapers;
    [MenuItem("Tidy Room/Verify Tray Unlock Preview")]
    static void RunTrayPreview(){SessionState.SetBool(Session+".TrayPreview",true);RunRemoteConfig();}
    static void TickTrayPreview()
    {
        if(step==1)
        {
            previewMinWidth=Mathf.Min(previewMinWidth,trayPreview.TrayLeft.size.x);previewMaxWidth=Mathf.Max(previewMaxWidth,trayPreview.TrayLeft.size.x);
            float elapsed=trayPreview.Elapsed;
            previewHiddenSlot|=elapsed>.02f && elapsed<.3f && trayPreview.NewSlot.localScale.sqrMagnitude<.000001f;
            previewPop|=trayPreview.NewSlot.localScale.x>trayTemplate.NewSlot.localScale.x*1.01f;
            previewBadge|=trayPreview.Badge.localScale.x>trayTemplate.Badge.localScale.x*1.01f;
            previewRotation|=Quaternion.Angle(trayPreview.Badge.localRotation,trayTemplate.Badge.localRotation)>1;
            previewBurst|=trayPreview.Burst.color.a>.2f && trayPreview.Burst.transform.localScale.x>.01f;
            for(int i=0;i<previewStreaks.Length;i++)previewStreaks[i]|=trayPreview.Streaks[i].color.a>.2f &&
                Mathf.Abs(trayPreview.Streaks[i].transform.localPosition.x-trayTemplate.Streaks[i].transform.localPosition.x)>.001f;
            for(int i=0;i<previewPapers.Length;i++)previewPapers[i]|=elapsed>.8f && trayPreview.Confetti[i].color.a>.2f &&
                trayPreview.Confetti[i].transform.localScale.sqrMagnitude>.00001f &&
                Vector3.Distance(trayPreview.Confetti[i].transform.localPosition,trayTemplate.Confetti[i].transform.localPosition)>.001f;
            if(!previewExpandedFrame && elapsed>=.82f){Capture("unity-tray-unlock-preview-expanded");previewExpandedFrame=true;}
            if(!previewContractedFrame && elapsed>=3.02f){Capture("unity-tray-unlock-preview-contracted");previewContractedFrame=true;}
            if(trayPreview.CompletedLoops<1)return;
        }
        switch(step++)
        {
            case 0:
                var response=new FetchAllRemoteConfigsResponse{Version=40};
                response.Configs.Add(Config("SlotConfig","{\"InitialCount\":5,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":900},{\"Type\":\"Ad\"}]}"));
                game.ApplyRemoteConfigResponse(response);game.OpenLevel(3);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                trayTemplate=Resources.Load<GameObject>("Views/TrayUnlockDialog").GetComponentInChildren<RoomTrayUnlockPreview>(true);
                Require(trayTemplate && trayTemplate.Streaks.Length==3 && trayTemplate.Confetti.Length==8 && trayTemplate.SlotSpacing==.308f && trayTemplate.BurstScale==.3f,
                    "The original component owns editable tray/slot/burst/badge references, three streaks, eight confetti pieces and the original serialized parameters.");
                Require(RoomTrayUnlockPreview.BadgePunch(0)==0 && Mathf.Abs(RoomTrayUnlockPreview.BadgePunch(1f/12f)-20)<.0001f &&
                    Mathf.Abs(RoomTrayUnlockPreview.BadgePunch(.25f)+20f/3f)<.0001f && RoomTrayUnlockPreview.BadgePunch(.5f)==0,
                    "The badge uses native three-waypoint Punch knots and weighted 1/12, 1/6, 1/4-second segments rather than a sine approximation.");
                TouchUnlockHud("Tray/Slot5/Locked");
                trayPreview=GameObject.Find("TrayUnlockDialog").GetComponentInChildren<RoomTrayUnlockPreview>();
                Require(trayPreview && trayPreview.enabled && game.Progress.trayCapacity==5 && game.Progress.coins==1000,
                    "One normal Coin-unlock touch starts the preview without purchasing or changing the board.");
                previewMinWidth=previewMaxWidth=trayPreview.TrayLeft.size.x;
                previewStreaks=new bool[3];previewPapers=new bool[8];break;
            case 1:
                Require(previewMinWidth<trayTemplate.TrayLeft.size.x-.01f && previewMaxWidth>trayTemplate.TrayLeft.size.x+.001f,
                    "One actual cycle contracts both halves, stretches with the native Back overshoot and then contracts again.");
                Require(previewHiddenSlot && previewPop && previewBadge && previewRotation,
                    "The new slot hides, pops and shrinks while the +1 badge scales and rotates on its separate native phases.");
                Require(previewBurst && previewStreaks.All(value=>value) && previewPapers.All(value=>value),
                    "The burst, all three independently delayed streaks and all eight jumping/fading confetti pieces run during the same cycle.");
                Require(previewExpandedFrame && previewContractedFrame && trayPreview.CompletedLoops==1 && Math.Abs(RoomTrayUnlockPreview.LoopDuration-3.22f)<.0001f,
                    "The 2.7-second shrink, 0.22-second contraction and 0.3-second interval restart one 3.22-second cycle.");
                TouchUnlockButton("TrayUnlockDialog","CloseButton");
                Require(!trayPreview.gameObject.activeInHierarchy && trayPreview.TrayLeft.size==trayTemplate.TrayLeft.size &&
                    trayPreview.TrayRight.size==trayTemplate.TrayRight.size && trayPreview.NewSlot.localScale==trayTemplate.NewSlot.localScale &&
                    trayPreview.Badge.localRotation==trayTemplate.Badge.localRotation && trayPreview.Confetti[0].color==trayTemplate.Confetti[0].color,
                    "The actual close touch rewinds original widths, scales, rotations and colors before destroying the linked preview.");
                wait=EditorApplication.timeSinceStartup+.05;break;
            case 2:
                Require(!UnityEngine.Object.FindFirstObjectByType<RoomTrayUnlockPreview>() && game.Progress.trayCapacity==5 && game.Progress.coins==1000 && errors.Count==0,
                    "Preview cleanup leaves no live animation, purchase side effect or runtime error.");
                report.Add("Scope: original reference/phase families, native Punch boundary knots, one actual 3.22-second Coin-dialog cycle and close cleanup. Existing Coin purchases, Ad callbacks, ratios, native flight math and board rules reused. No APK, device input or production service.");Finish(0);break;
        }
    }
}
