using System;
using System.IO;
using System.Linq;
using TidyRoom;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool BasketIntegrationCheck=>SessionState.GetBool(Session+".BasketIntegration",false);
    static Move[] basketRoute;
    static int basketRouteIndex,filledOrder,filledCount;
    sealed class BasketFillAd : IRewardedAdProvider
    {
        public AdRequest Request;
        public Action<AdOutcome> Complete;
        public bool IsReady(AdPlacement placement)=>true;
        public void Load(AdPlacement placement,Action<bool> completed)=>completed(true);
        public void Show(AdRequest request,Action<AdOutcome> completed){Request=request;Complete=completed;}
    }
    static BasketFillAd basketFillAd;
    [MenuItem("Tidy Room/Verify Basket Flow Integration")]
    static void RunBasketIntegration(){SessionState.SetBool(Session+".BasketIntegration",true);Run();}
    static bool AnyBasketBusy=>game.levelView.GetComponentsInChildren<RoomBasketComplete>(true).Any(view=>view.Busy);
    static void TickBasketIntegration()
    {
        switch(step)
        {
            case 0:
                game.OpenLevel(1);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                basketRoute=JsonUtility.FromJson<Route>("{\"moves\":"+File.ReadAllText(Path.Combine(Output,"first-level-route.json"))+"}").moves;
                basketRouteIndex=0;Require(basketRoute.Length==26,"The integration reuses the original first-room 26-coordinate device trace, without generating a replacement route.");
                step++;break;
            case 1:
                if(HasFlights || AnyBasketBusy)return;
                if(basketRouteIndex<basketRoute.Length)
                {
                    Require(game.Dialog=="","The next original coordinate is accepted from a settled ordinary room.");
                    var move=basketRoute[basketRouteIndex];game.Tap(new Vector2(move.x*540f/1440,960-move.y*960f/2560));basketRouteIndex++;
                    Require(game.RemovedCount==basketRouteIndex && game.Pieces[move.index].Removed,
                        "Original coordinate "+basketRouteIndex+" collects its recorded item "+move.index+" under the restored arrival/order timing.");
                    return;
                }
                Require(game.Dialog=="LevelWinDialog" && game.Progress.basketOrders.All(order=>order<0) && game.Progress.coins==1000,
                    "All 26 original inputs and their shared basket callbacks settle into one win with its unclaimed original 20-coin reward.");
                step++;break;
            case 2:
                var win=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();if(!win.CanContinue)return;
                var button=win.GetComponentsInChildren<Transform>().First(view=>view.name=="ContinueButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(button.position));step++;break;
            case 3:
                if(!game.IsHome || typeof(RoomGame).GetField("coinCollection",PrivateInstance).GetValue(game)!=null)return;
                Require(game.LevelNumber==2 && game.Progress.coins==1020 && errors.Count==0,
                    "The existing reward claim and seven-coin collection still commit 20 once and reach the level-two home after the changed core flow.");
                game.OpenLevel(3);game.ApplyLayout(540,960,new Rect(0,0,540,960));
                filledOrder=game.Progress.basketOrders[0];filledCount=RoomCatalog.Level(3).Orders[filledOrder].Count;
                basketFillAd=new BasketFillAd();game.AdProvider=basketFillAd;
                var fill=game.levelView.Find("UI/Top/RoomHud/Baskets/Basket0/Root/Info/FillButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(fill.position));
                Require(game.IsAdPending && basketFillAd.Request?.Placement==AdPlacement.ObjectiveFillRewardedAd && game.RemovedCount==0,
                    "One actual Fill button sends the original placement and preserves the board before the controlled earned callback.");
                basketFillAd.Complete(AdOutcome.Rewarded);step++;break;
            case 4:
                if(game.IsAdPending)return;
                Require(game.RemovedCount==filledCount && game.Progress.basketOrders[0]==filledOrder && HasFlights && game.Progress.coins==1020,
                    "The earned Fill callback reserves exactly its required pieces and launches their real flights without taking the next order or spending currency early.");
                step++;break;
            case 5:
                if(HasFlights || AnyBasketBusy)return;
                Require(game.Progress.basketOrders[0]!=filledOrder && game.Progress.basketCounts[0]==0 && game.RemovedCount==filledCount &&
                    game.Progress.coins==1020 && game.Dialog=="" && errors.Count==0,
                    "The same callback settles through the restored basket completion/new-order family once, retaining its grant and balance.");
                report.Add("Scope: the changed core warranted one original 26-input first-room trace through actual reward claim, plus one controlled ObjectiveFill callback. All other routes, 199 layouts, provider duplicate/stale/error suites and platform tests are reused. No production service, device input or APK.");Finish(0);break;
        }
    }
}
