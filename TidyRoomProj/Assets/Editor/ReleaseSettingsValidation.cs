using System;
using System.Linq;
using System.Reflection;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool ReleaseSettingsInspect=>SessionState.GetBool(Connection+".UnlockConfig",false);
    sealed class ReleaseAdverts:IIncentivizedAdvertSupplier
    {
        public AdvertQuery Request;
        public Action<AdvertResolution> Complete;
        public bool CheckPrepared(AdvertSlot slotEntry)=>true;
        public void Fetch(AdvertSlot slotEntry,Action<bool> doneEntry)=>doneEntry(true);
        public void PresentEntryEntryEntry(AdvertQuery query,Action<AdvertResolution> doneEntry){Request=query;Complete=doneEntry;}
    }
    static ReleaseAdverts releaseAdverts;
    static void ContactReleaseControl(string titleEntry,string controlEntry)
    {
        var baseEntry=GameObject.Find(titleEntry).transform;
        var destinationEntryEntry=baseEntry.GetComponentsInChildren<Transform>().First(tEntry=>tEntry.name==controlEntry);
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(destinationEntryEntry.position));
    }
    static void ContactReleaseHud(string routeEntry)
    {
        var destinationEntryEntry=sessionEntry.levelView.Find("UI/Top/RoomHud/"+routeEntry);
        sessionEntry.TapEntryEntry(sessionEntry.roomCamera.WorldToScreenPoint(destinationEntryEntry.position));
    }
    [MenuItem("Tidy Room/Verify Unlock Config")]
    static void RunReleaseSettings(){SessionState.SetBool(Connection+".UnlockConfig",true);RunOnlineSettings();}
    static void PulseReleaseSettings()
    {
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var rawEntry=ChamberReleaseSettings.Interpret("{\"InitialCount\":0,\"Unlocks\":[null,{\"Type\":9},{\"Type\":\"Coin\",\"Price\":0},{\"Type\":1,\"Price\":123}]}",ChamberReleaseSettings.StandardSlot);
                Assert(rawEntry.InitialEntry(7)==1 && rawEntry.UpperLimit(7)==4 && rawEntry.Unlocks.Count==3 && rawEntry.Unlocks[0].Type==ChamberReleaseCost.Ad && rawEntry.Unlocks[1].Type==ChamberReleaseCost.Ad && rawEntry.PhaseOn(3,7).Price==123,
                    "Native parsing removes nulls, converts undefined/zero-price Coin types to Ad and clamps initial counts only at HUD application.");
                var partialEntry=ChamberReleaseSettings.Interpret("{\"Unlocks\":[]}",ChamberReleaseSettings.StandardBucket);
                Assert(partialEntry.InitialEntry(3)==1 && partialEntry.UpperLimit(3)==1 && partialEntry.PhaseOn(1,3)==null,
                    "A partial object retains the original zero/empty constructor fields, producing one initial basket and no unlock steps.");
                Assert(ChamberReleaseSettings.Interpret("null",ChamberReleaseSettings.StandardSlot).InitialEntry(7)==5 && ChamberReleaseSettings.Interpret("{}",ChamberReleaseSettings.StandardSlot).InitialEntry(7)==5 &&
                    ChamberReleaseSettings.Interpret("{\"initialcount\":99,\"unlocks\":[{\"type\":\"coin\",\"price\":\"12\"}]}",ChamberReleaseSettings.StandardBucket).UpperLimit(3)==3,
                    "Null and the exact empty-object marker use the native fallback; case-insensitive names and numeric-string prices retain original JSON compatibility and physical caps.");
                var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=30};
                reply.ConfigsEntry.Add(Settings("SlotConfig","{\"InitialCount\":4,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":123},{\"Type\":\"Ad\"}]}"));
                reply.ConfigsEntry.Add(Settings("BucketConfig","{\"InitialCount\":1,\"Unlocks\":[{\"Type\":\"Coin\",\"Price\":77},{\"Type\":\"Ad\"}]}"));
                reply.ConfigsEntry.Add(Settings("IsFillButtonActive","false"));sessionEntry.UseOnlineSettingsReply(reply);
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==5 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==2 && sessionEntry.AdvanceEntryEntry.fillButtonActive,
                    "A mid-round response leaves the current saved unlock definitions and fill switch intact.");
                sessionEntry.EnterStage(3);sessionEntry.AdvanceEntryEntry.coins=1000;sessionEntry.UseArrangement(540,960,new Rect(0,0,540,960));
                releaseAdverts=new ReleaseAdverts();sessionEntry.AdvertSupplier=releaseAdverts;
                var hudEntry=sessionEntry.levelView.Find("UI/Top/RoomHud");
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==4 && sessionEntry.UpperLimitRackSlots==6 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==1 && sessionEntry.UpperLimitBaskets==3 && !sessionEntry.AdvanceEntryEntry.fillButtonActive &&
                    !hudEntry.Find("Tray/Slot6").gameObject.activeSelf && hudEntry.Find("Tray/Slot4/Locked/Root/Button/CoinRoot").gameObject.activeSelf &&
                    !hudEntry.Find("Baskets/Basket0/Root/Info/FillButton").gameObject.activeSelf,
                    "The next actual round applies custom initial counts, maximums, original coin/ad groups and the disabled Fill entry.");
                var oneContainer=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));
                Assert((bool)typeof(ChamberSession).GetMethod("UsablePersist",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{oneContainer}),
                    "The normal save validator accepts legitimate configured one-basket/four-slot rounds.");
                ContactReleaseHud("Baskets/Basket2/Locked");
                Assert(sessionEntry.Popup=="" && releaseAdverts.Request==null,"A later basket cannot bypass the native sequential unlock rule.");
                ContactReleaseHud("Tray/Slot4/Locked");
                Assert(sessionEntry.Popup=="TrayUnlockDialog" && sessionEntry.AdvanceEntryEntry.coins==1000 && sessionEntry.AdvanceEntryEntry.trayCapacity==4,"A Coin tray step opens the original confirmation without spending or unlocking early.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 1:
                var popupEntry=GameObject.Find("TrayUnlockDialog");
                Assert(popupEntry.transform.Find("Root/BuyButton").gameObject.activeSelf && !popupEntry.transform.Find("Root/WatchAdButton").gameObject.activeSelf &&
                    popupEntry.GetComponentsInChildren<SceneCaption>().Any(captionEntry=>captionEntry.name=="CostText" && captionEntry.caption=="123"),
                    "The original dialog displays only its Coin button and the configured price.");
                CaptureEntry("unity-configured-slot-unlock");ContactReleaseControl("TrayUnlockDialog","BuyButton");
                Assert(sessionEntry.Popup=="" && sessionEntry.AdvanceEntryEntry.coins==877 && sessionEntry.AdvanceEntryEntry.trayCapacity==5,"One real Buy touch spends 123 coins, adds exactly one slot and closes the dialog.");
                ContactReleaseHud("Tray/Slot5/Locked");
                Assert(sessionEntry.CheckAdvertQueued && sessionEntry.Popup=="" && releaseAdverts.Request.Slot==AdvertSlot.SlotAppendIncentivizedAdvert && sessionEntry.AdvanceEntryEntry.trayCapacity==5,
                    "The next Ad step directly calls the existing placement without showing a Coin confirmation or granting early.");
                releaseAdverts.Complete(AdvertResolution.Incentivized);break;
            case 2:
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==6 && !sessionEntry.CheckAdvertQueued,"The controlled earned callback unlocks the final configured slot.");
                sessionEntry.AdvanceEntryEntry.coins=76;ContactReleaseHud("Baskets/Basket1/Locked");
                Assert(sessionEntry.Popup=="BasketUnlockDialog","The basket Coin step uses its own original confirmation prefab.");
                waitEntry=EditorApplication.timeSinceStartup+.3;break;
            case 3:
                CaptureEntry("unity-configured-basket-unlock");ContactReleaseControl("BasketUnlockDialog","BuyButton");
                Assert(sessionEntry.Popup=="ShopDialog" && sessionEntry.AdvanceEntryEntry.coins==76 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==1,
                    "Insufficient coins open the existing shop without spending or adding a basket.");
                ContactReleaseControl("ShopDialog","CloseButton");
                Assert(sessionEntry.Popup=="BasketUnlockDialog","Closing the shop returns to the same basket offer.");
                sessionEntry.AdvanceEntryEntry.coins=200;ContactReleaseControl("BasketUnlockDialog","BuyButton");
                Assert(sessionEntry.Popup=="" && sessionEntry.AdvanceEntryEntry.coins==123 && sessionEntry.AdvanceEntryEntry.basketOrders.SequenceEqual(new[]{0,1}) && sessionEntry.AdvanceEntryEntry.nextOrder==2,
                    "A real affordable basket purchase spends 77 and takes the next order through the shared unlock path.");
                ContactReleaseHud("Baskets/Basket2/Locked");
                Assert(sessionEntry.CheckAdvertQueued && releaseAdverts.Request.Slot==AdvertSlot.ObjectiveAppendIncentivizedAdvert,"The next basket correctly switches from Coin to the original objective Ad placement.");
                releaseAdverts.Complete(AdvertResolution.Incentivized);break;
            case 4:
                Assert(sessionEntry.AdvanceEntryEntry.basketOrders.Length==3 && sessionEntry.AdvanceEntryEntry.nextOrder==3,"The controlled basket callback adds the third distinct order.");
                var changeEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=31};
                changeEntry.ConfigsEntry.Add(Settings("SlotConfig","{\"InitialCount\":1,\"Unlocks\":[]}"));
                changeEntry.ConfigsEntry.Add(Settings("BucketConfig","{\"InitialCount\":3,\"Unlocks\":[]}"));changeEntry.ConfigsEntry.Add(Settings("IsFillButtonActive","true"));sessionEntry.UseOnlineSettingsReply(changeEntry);
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));sessionEntry.EnterStage(3,savedEntry);
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==6 && sessionEntry.UpperLimitRackSlots==6 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==3 && !sessionEntry.AdvanceEntryEntry.fillButtonActive && sessionEntry.AdvanceEntryEntry.coins==123,
                    "JSON round snapshots retain purchased counts, captured definitions, fill switch and balance after a later config response and reload.");
                sessionEntry.EnterStage(4);
                Assert(sessionEntry.AdvanceEntryEntry.trayCapacity==1 && sessionEntry.UpperLimitRackSlots==1 && sessionEntry.AdvanceEntryEntry.basketOrders.Length==3 && sessionEntry.UpperLimitBaskets==3 && sessionEntry.AdvanceEntryEntry.fillButtonActive,
                    "A subsequent new round consumes the replacement initial counts and no-unlock caps without carrying prior upgrades.");
                Assert(issuesEntry.Count==0,"Configured unlock parsing, both confirmations, shop return, callbacks and saved reload captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: one shared parser/bounds family, one Coin and one controlled Ad unlock per collection, one insufficient-coins return and one changed-config reload. Existing default gameplay, provider duplicate/stale callback and payment tests reused. No APK, production service or real ad/purchase.");FinishEntryEntry(0);break;
        }
    }
}

}
