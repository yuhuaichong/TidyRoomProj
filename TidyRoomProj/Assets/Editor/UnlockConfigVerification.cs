using System;
using System.Linq;
using System.Reflection;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool UnlockConfigCheck=>SessionState.GetBool(Session+".UnlockConfig",false);
    sealed class UnlockAds:IRewardedAdProvider
    {
        public AdRequest Request;
        public Action<AdOutcome> Complete;
        public bool IsReady(AdPlacement placement)=>true;
        public void Load(AdPlacement placement,Action<bool> completed)=>completed(true);
        public void Show(AdRequest request,Action<AdOutcome> completed){Request=request;Complete=completed;}
    }
    static UnlockAds unlockAds;
    static void TouchUnlockButton(string name,string button)
    {
        var root=GameObject.Find(name).transform;
        var target=root.GetComponentsInChildren<Transform>().First(t=>t.name==button);
        game.Tap(game.roomCamera.WorldToScreenPoint(target.position));
    }
    static void TouchUnlockHud(string path)
    {
        var target=game.levelView.Find("UI/Top/RoomHud/"+path);
        game.Tap(game.roomCamera.WorldToScreenPoint(target.position));
    }
    [MenuItem("Tidy Room/Verify Unlock Config")]
    static void RunUnlockConfig(){SessionState.SetBool(Session+".UnlockConfig",true);RunRemoteConfig();}
    static void TickUnlockConfig()
    {
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                var raw=RoomUnlockConfig.Parse("{\"InitialCount\":0,\"Unlocks\":[null,{\"Type\":9},{\"Type\":\"Coin\",\"Price\":0},{\"Type\":1,\"Price\":123}]}",RoomUnlockConfig.DefaultSlot);
                Require(raw.Initial(7)==1 && raw.Maximum(7)==4 && raw.Unlocks.Count==3 && raw.Unlocks[0].Type==RoomUnlockCost.Ad && raw.Unlocks[1].Type==RoomUnlockCost.Ad && raw.StepAt(3,7).Price==123,
                    "Native parsing removes nulls, converts undefined/zero-price Coin types to Ad and clamps initial counts only at HUD application.");
                var partial=RoomUnlockConfig.Parse("{\"Unlocks\":[]}",RoomUnlockConfig.DefaultBucket);
                Require(partial.Initial(3)==1 && partial.Maximum(3)==1 && partial.StepAt(1,3)==null,
                    "A partial object retains the original zero/empty constructor fields, producing one initial basket and no unlock steps.");
                Require(RoomUnlockConfig.Parse("null",RoomUnlockConfig.DefaultSlot).Initial(7)==5 && RoomUnlockConfig.Parse("{}",RoomUnlockConfig.DefaultSlot).Initial(7)==5 &&
                    RoomUnlockConfig.Parse("{\"initialcount\":99,\"unlocks\":[{\"type\":\"coin\",\"price\":\"12\"}]}",RoomUnlockConfig.DefaultBucket).Maximum(3)==3,
                    "Null and the exact empty-object marker use the native fallback; case-insensitive names and numeric-string prices retain original JSON compatibility and physical caps.");
                var response=new FetchAllRemoteConfigsResponse{Version=30};
                response.Configs.Add(Config("SlotConfig","{\"InitialCount\":4,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":123},{\"Type\":\"Ad\"}]}"));
                response.Configs.Add(Config("BucketConfig","{\"InitialCount\":1,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":77},{\"Type\":\"Ad\"}]}"));
                response.Configs.Add(Config("IsFillButtonActive","false"));game.ApplyRemoteConfigResponse(response);
                Require(game.Progress.trayCapacity==5 && game.Progress.basketOrders.Length==2 && game.Progress.fillButtonActive,
                    "A mid-round response leaves the current saved unlock definitions and fill switch intact.");
                game.OpenLevel(3);game.Progress.coins=1000;game.ApplyLayout(540,960,new Rect(0,0,540,960));
                unlockAds=new UnlockAds();game.AdProvider=unlockAds;
                var hud=game.levelView.Find("UI/Top/RoomHud");
                Require(game.Progress.trayCapacity==4 && game.MaximumTraySlots==6 && game.Progress.basketOrders.Length==1 && game.MaximumBaskets==3 && !game.Progress.fillButtonActive &&
                    !hud.Find("Tray/Slot6").gameObject.activeSelf && hud.Find("Tray/Slot4/Locked/Root/Button/CoinRoot").gameObject.activeSelf &&
                    !hud.Find("Baskets/Basket0/Root/Info/FillButton").gameObject.activeSelf,
                    "The next actual round applies custom initial counts, maximums, original coin/ad groups and the disabled Fill entry.");
                var oneBasket=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));
                Require((bool)typeof(RoomGame).GetMethod("UsableSave",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{oneBasket}),
                    "The normal save validator accepts legitimate configured one-basket/four-slot rounds.");
                TouchUnlockHud("Baskets/Basket2/Locked");
                Require(game.Dialog=="" && unlockAds.Request==null,"A later basket cannot bypass the native sequential unlock rule.");
                TouchUnlockHud("Tray/Slot4/Locked");
                Require(game.Dialog=="TrayUnlockDialog" && game.Progress.coins==1000 && game.Progress.trayCapacity==4,"A Coin tray step opens the original confirmation without spending or unlocking early.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                var dialog=GameObject.Find("TrayUnlockDialog");
                Require(dialog.transform.Find("Root/BuyButton").gameObject.activeSelf && !dialog.transform.Find("Root/WatchAdButton").gameObject.activeSelf &&
                    dialog.GetComponentsInChildren<WorldLabel>().Any(label=>label.name=="CostText" && label.caption=="123"),
                    "The original dialog displays only its Coin button and the configured price.");
                Capture("unity-configured-slot-unlock");TouchUnlockButton("TrayUnlockDialog","BuyButton");
                Require(game.Dialog=="" && game.Progress.coins==877 && game.Progress.trayCapacity==5,"One real Buy touch spends 123 coins, adds exactly one slot and closes the dialog.");
                TouchUnlockHud("Tray/Slot5/Locked");
                Require(game.IsAdPending && game.Dialog=="" && unlockAds.Request.Placement==AdPlacement.SlotAddRewardedAd && game.Progress.trayCapacity==5,
                    "The next Ad step directly calls the existing placement without showing a Coin confirmation or granting early.");
                unlockAds.Complete(AdOutcome.Rewarded);break;
            case 2:
                Require(game.Progress.trayCapacity==6 && !game.IsAdPending,"The controlled earned callback unlocks the final configured slot.");
                game.Progress.coins=76;TouchUnlockHud("Baskets/Basket1/Locked");
                Require(game.Dialog=="BasketUnlockDialog","The basket Coin step uses its own original confirmation prefab.");
                wait=EditorApplication.timeSinceStartup+.3;break;
            case 3:
                Capture("unity-configured-basket-unlock");TouchUnlockButton("BasketUnlockDialog","BuyButton");
                Require(game.Dialog=="ShopDialog" && game.Progress.coins==76 && game.Progress.basketOrders.Length==1,
                    "Insufficient coins open the existing shop without spending or adding a basket.");
                TouchUnlockButton("ShopDialog","CloseButton");
                Require(game.Dialog=="BasketUnlockDialog","Closing the shop returns to the same basket offer.");
                game.Progress.coins=200;TouchUnlockButton("BasketUnlockDialog","BuyButton");
                Require(game.Dialog=="" && game.Progress.coins==123 && game.Progress.basketOrders.SequenceEqual(new[]{0,1}) && game.Progress.nextOrder==2,
                    "A real affordable basket purchase spends 77 and takes the next order through the shared unlock path.");
                TouchUnlockHud("Baskets/Basket2/Locked");
                Require(game.IsAdPending && unlockAds.Request.Placement==AdPlacement.ObjectiveAddRewardedAd,"The next basket correctly switches from Coin to the original objective Ad placement.");
                unlockAds.Complete(AdOutcome.Rewarded);break;
            case 4:
                Require(game.Progress.basketOrders.Length==3 && game.Progress.nextOrder==3,"The controlled basket callback adds the third distinct order.");
                var change=new FetchAllRemoteConfigsResponse{Version=31};
                change.Configs.Add(Config("SlotConfig","{\"InitialCount\":1,\"Unlocks\":[]}"));
                change.Configs.Add(Config("BucketConfig","{\"InitialCount\":3,\"Unlocks\":[]}"));change.Configs.Add(Config("IsFillButtonActive","true"));game.ApplyRemoteConfigResponse(change);
                var saved=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));game.OpenLevel(3,saved);
                Require(game.Progress.trayCapacity==6 && game.MaximumTraySlots==6 && game.Progress.basketOrders.Length==3 && !game.Progress.fillButtonActive && game.Progress.coins==123,
                    "JSON round snapshots retain purchased counts, captured definitions, fill switch and balance after a later config response and reload.");
                game.OpenLevel(4);
                Require(game.Progress.trayCapacity==1 && game.MaximumTraySlots==1 && game.Progress.basketOrders.Length==3 && game.MaximumBaskets==3 && game.Progress.fillButtonActive,
                    "A subsequent new round consumes the replacement initial counts and no-unlock caps without carrying prior upgrades.");
                Require(errors.Count==0,"Configured unlock parsing, both confirmations, shop return, callbacks and saved reload captured zero runtime errors.");
                report.Add("Scope: one shared parser/bounds family, one Coin and one controlled Ad unlock per collection, one insufficient-coins return and one changed-config reload. Existing default gameplay, provider duplicate/stale callback and payment tests reused. No APK, production service or real ad/purchase.");Finish(0);break;
        }
    }
}
