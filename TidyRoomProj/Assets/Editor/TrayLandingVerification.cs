using System;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool TrayLandingCheck=>SessionState.GetBool(Session+".TrayLanding",false);
    static Transform landingIcon;
    static Vector3 landingRest;
    static int landingItem;
    static bool sawLandingPunch;
    [MenuItem("Tidy Room/Verify Tray Landing")]
    static void RunTrayLanding(){SessionState.SetBool(Session+".TrayLanding",true);Run();}
    static void TickTrayLanding()
    {
        switch(step)
        {
            case 0:
                game.OpenLevel(2);game.Progress.pinchLearned=true;InvokeGame("SetupPinch");
                var tutorialField=typeof(RoomGame).GetField("tutorial",PrivateInstance);var tutorial=(Transform)tutorialField.GetValue(game);
                if(tutorial){UnityEngine.Object.Destroy(tutorial.gameObject);tutorialField.SetValue(game,null);}
                game.ApplyLayout(540,960,new Rect(0,0,540,960));
                var target=game.Pieces.Last(piece=>!piece.Removed && (int)InvokeGame("BasketFor",piece.Type)<0 && !game.IsCovered(piece));
                landingItem=target.Index;game.Tap(game.PiecePosition(landingItem));
                Require(game.Progress.tray.SequenceEqual(new[]{landingItem}) && HasFlights,"One real unmatched-item touch enters the ordinary tray flight without completing an order.");
                landingIcon=game.levelView.Find("UI/Top/RoomHud/Tray/Slot0/Root/Icon");
                var sprite=target.View.sprite;float fit=.23728834f/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
                var source=RoomCatalog.Level(2).Items[landingItem];landingRest=new Vector3(Mathf.Sign(source.ScaleX)*fit,Mathf.Sign(source.ScaleY)*fit,1);
                sawLandingPunch=false;step++;break;
            case 1:
                if(HasFlights)return;
                sawLandingPunch|=Mathf.Abs(landingIcon.localScale.x)>Mathf.Abs(landingRest.x)*1.03f;
                if(!sawLandingPunch)return;
                Require(Mathf.Abs(landingIcon.localScale.x)<=Mathf.Abs(landingRest.x)*1.151f && game.Progress.tray.Count==1,
                    "Its actual landing uses the native 0.15 icon-scale Punch rather than replaying collection or changing the tray contents.");
                Capture("unity-native-tray-landing");wait=EditorApplication.timeSinceStartup+.3;step++;break;
            case 2:
                if(EditorApplication.timeSinceStartup<wait)return;
                Require(Vector3.Distance(landingIcon.localScale,landingRest)<.0001f && game.Progress.tray.SequenceEqual(new[]{landingItem}) &&
                    game.Progress.coins==1000 && game.Dialog=="" && errors.Count==0,
                    "The native 0.22-second two-knot OutQuad Punch restores the exact mirrored icon scale and leaves balances/state unchanged with zero errors.");
                game.OpenLevel(3);
                Require(Vector3.Distance(landingIcon.localScale,landingRest)<.0001f,"Changing rooms retains no landing routine or leftover icon scaling.");
                report.Add("Source: TraySlotView.PlayLand 0x2857c0c, duration .22, strength .15, vibrato1/elasticity0; existing native Punch math supplies the two 1/3 and2/3 OutQuad segments. Scope: one ordinary tray landing/cleanup only; no route, provider suite, emulator input, APK or production service.");Finish(0);break;
        }
    }
}
