using System;
using System.Linq;
using System.Reflection;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool GameplayConfigCheck=>SessionState.GetBool(Session+".GameplayConfig",false);
    static readonly BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;
    static object InvokeGame(string name,params object[] values)=>typeof(RoomGame).GetMethod(name,PrivateInstance).Invoke(game,values);
    [MenuItem("Tidy Room/Verify Gameplay Config Consumers")]
    static void RunGameplayConfig(){SessionState.SetBool(Session+".GameplayConfig",true);RunRemoteConfig();}
    static void TickGameplayConfig()
    {
        if(step==1 && !winView.CanContinue)return;
        switch(step++)
        {
            case 0:
                var config=new FetchAllRemoteConfigsResponse{Version=11};
                config.Configs.Add(Config("MaxLifeAmount","7"));config.Configs.Add(Config("IsDoubleRewardActive","true"));
                config.Configs.Add(Config("DoubleRewardUnlockLevel","4"));config.Configs.Add(Config("SmartTouchRadius","0"));
                game.ApplyRemoteConfigResponse(config);
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();game.Progress.lives=4;game.Progress.lifeTick=now-3610;
                game.ShowDialog("MoreLivesDialog");
                Require(game.MaxLives==7 && game.Progress.lives==6 && Math.Abs(game.Progress.lifeTick-(now-10))<=1,
                    "The configured cap permits recovery above five and retains the partial regeneration interval.");
                InvokeGame("RewardLife");long fullTick=game.Progress.lifeTick;
                InvokeGame("RewardLife");
                Require(game.Progress.lives==7 && fullTick>=now && game.Progress.lifeTick==fullTick,
                    "The ad callback stops at the configured cap and preserves the original full-life timestamp rule.");
                game.Progress.lives=1;game.Progress.coins=1000;game.Progress.lifeTick=now;
                game.ShowDialog("MoreLivesDialog");var refill=GameObject.Find("MoreLivesDialog").transform.Find("Root/RefillButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(refill.position));
                Require(game.Progress.lives==7 && game.Progress.coins==100 && game.Dialog=="",
                    "One real refill touch buys the configured maximum rather than a fixed five lives.");
                var time=DateTime.Now;long next=new DateTimeOffset(time.AddMinutes(30)).ToUnixTimeSeconds();
                var plan=RoomNotificationSchedule.Build(time,5,next,1800,false,null,7);
                Require(Math.Abs((plan.Single(entry=>entry.Identifier==40).Delivery-time).TotalSeconds-3600)<2,
                    "The full-life reminder uses the configured missing-life count.");
                Require(RoomNotificationSchedule.Build(time,5,next,1800,false).All(entry=>entry.Identifier!=40),
                    "The existing default five-life plan still has no restoration reminder when full.");
                game.Progress.maxLifeAmountOverride=3;game.Progress.lives=3;game.OpenLevel(3);
                Require(game.MaxLives==3 && game.Progress.maxLifeAmountOverride==3,"The original positive per-save life override takes precedence and survives room changes.");
                game.Progress.maxLifeAmountOverride=0;game.Progress.lives=7;
                var room=RoomCatalog.Level(3);var types=room.Orders.Take(2).Select(order=>order.Type).ToArray();
                var item=game.Pieces.First(piece=>!piece.Removed && types.Contains(piece.Type) && !game.IsCovered(piece));
                Vector2 probe=item.Touch[0];
                Require(InvokeGame("FindNearbyOrderItem",probe)==null,"A zero configured smart-touch radius disables the actual nearby-item query.");
                var radius=new FetchAllRemoteConfigsResponse{Version=12};radius.Configs.Add(Config("SmartTouchRadius","30"));game.ApplyRemoteConfigResponse(radius);
                Require(InvokeGame("FindNearbyOrderItem",probe)!=null,"The original thirty-unit radius restores the same shared nearby-item query.");
                typeof(RoomGame).GetField("zoom",PrivateInstance).SetValue(game,2f);
                Require(game.EffectiveSmartTouchRadius==15,"The configured room-coordinate radius is divided by zoom, preserving the native unit convention.");
                typeof(RoomGame).GetField("zoom",PrivateInstance).SetValue(game,1f);
                game.Progress.coins=1000;game.ShowDialog("LevelWinDialog");winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();
                Require(!winView.transform.Find("Root/DoubleReward").gameObject.activeSelf && winView.transform.Find("Root/Single").gameObject.activeSelf,
                    "Below the configured unlock level the native single-continue group replaces the double-reward group.");break;
            case 1:
                Capture("unity-config-single-reward");var single=winView.transform.Find("Root/Single/ContinueButton");
                game.Tap(game.roomCamera.WorldToScreenPoint(single.position));
                Require(game.IsHome && game.LevelNumber==4 && game.Progress.coins==1020,
                    "The newly selected single button claims the ordinary reward through the real input path.");
                game.OpenLevel(4);game.ShowDialog("LevelWinDialog");winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();
                Require(winView.transform.Find("Root/DoubleReward").gameObject.activeSelf && !winView.transform.Find("Root/Single").gameObject.activeSelf,
                    "The native unlock-level comparison includes the exact configured boundary.");
                var disabled=new FetchAllRemoteConfigsResponse{Version=13};disabled.Configs.Add(Config("IsDoubleRewardActive","false"));game.ApplyRemoteConfigResponse(disabled);
                game.ShowDialog("LevelWinDialog");
                Require(!GameObject.Find("LevelWinDialog").transform.Find("Root/DoubleReward").gameObject.activeSelf,
                    "The explicit disabled switch wins over an already reached unlock level.");
                game.OpenLevel(2);break;
            case 2:
                Require(errors.Count==0,"The changed life, reward-eligibility and touch-radius consumers captured zero runtime errors.");
                report.Add("Scope: one custom life cap and override, one refill, pure reminder delta, one shared nearby query and below/at/disabled reward gates. Prior life/notification schedules, default rewards and all level-family evidence reused; no APK or production service.");Finish(0);break;
        }
    }
}
