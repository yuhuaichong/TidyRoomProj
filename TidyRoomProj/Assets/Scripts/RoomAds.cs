using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace TidyRoom
{
    public enum AdPlacement
    {
        None=-1, DoubleCoinRewardedAd, LevelEndInterstitialAd, LivesRewardedAd,
        EgoRewardedAd, SlotAddRewardedAd, ObjectiveAddRewardedAd, ObjectiveFillRewardedAd,
        CommercialClaim,CommercialLuckyReward,CommercialOnly,CommercialOpenScreen,CommercialHint
    }

    public enum AdOutcome { Rewarded, Closed, Failed, Unavailable, Displayed }

    public sealed class AdRequest
    {
        public string RequestId { get; }
        public AdPlacement Placement { get; }
        public int Level { get; }
        public AdRequest(string requestId,AdPlacement placement,int level)
        { RequestId=requestId;Placement=placement;Level=level; }
    }

    public interface IRewardedAdProvider
    {
        bool IsReady(AdPlacement placement);
        void Load(AdPlacement placement,Action<bool> completed);
        // Report Rewarded only after the SDK's earned-reward callback.
        void Show(AdRequest request,Action<AdOutcome> completed);
    }

    public sealed partial class RoomGame
    {
        public IRewardedAdProvider AdProvider { get; set; }
        public AdContinuationConfig ContinuationConfig { get; set; }
        public Func<DateTimeOffset> AdTimeProvider { get; set; }=()=>DateTimeOffset.UtcNow;
        int adContinuationSlots=1,adContinuationSeconds=30;
        public int AdContinuationSlots
        {
            get=>ContinuationConfig==null?adContinuationSlots:Mathf.Clamp(ContinuationConfig.SlotCount<1?3:ContinuationConfig.SlotCount,1,7);
            set=>adContinuationSlots=Mathf.Clamp(value,1,7);
        }
        public int AdContinuationSeconds
        {
            get=>Mathf.Max(0,ContinuationConfig==null?adContinuationSeconds:ContinuationConfig.TimeDuration);
            set=>adContinuationSeconds=Mathf.Max(0,value);
        }
        readonly ConcurrentQueue<Action> serviceCallbacks=new ConcurrentQueue<Action>();
        long adSequence;
        AdRequest pendingAd;
        public bool IsAdPending => pendingAd!=null;

        void UpdateServiceCallbacks()
        {
            while(serviceCallbacks.TryDequeue(out var callback))callback();
        }

        void ShowRewardedAd(AdPlacement placement,Action reward)
        {
            if(pendingAd!=null)return;
            if(placement==AdPlacement.EgoRewardedAd && !CanOfferContinuationAd()){ShowAdStatus();return;}
            var request=new AdRequest("rewarded-"+(++adSequence),placement,state.level);
            var progress=state;
            var originalDialog=modal;
            pendingAd=request;
            if(Commercial)
            {
                Commercial.PlayerAction();
                Commercial.Ads.Actively(placement.ToString(),()=>
                {
                    if(pendingAd!=request)return;pendingAd=null;
                    if(state!=progress||modal!=originalDialog)return;
                    if(placement==AdPlacement.EgoRewardedAd)RecordContinuationAd();
                    reward();Persist();
                },()=>{if(pendingAd==request){pendingAd=null;ShowAdStatus();}},()=>
                {if(pendingAd==request){pendingAd=null;ShowFloatingMessage(RoomCatalog.Text("AD_UNABLE_TO_CLAIM_REWARD","无法领取奖励"));}});
                return;
            }
            bool displayed=false;
            Action<AdOutcome> complete=outcome=>serviceCallbacks.Enqueue(()=>
            {
                if(pendingAd!=request)return;
                if(outcome==AdOutcome.Displayed)
                {
                    if(!displayed)
                    {
                        displayed=true;
                        if(placement==AdPlacement.EgoRewardedAd){RecordContinuationAd();Persist();}
                    }
                    return;
                }
                pendingAd=null;
                if(state!=progress || modal!=originalDialog)return;
                if(outcome==AdOutcome.Rewarded)
                {
                    if(placement==AdPlacement.EgoRewardedAd && !displayed)RecordContinuationAd();
                    reward();
                    Persist();
                }
                else if(outcome==AdOutcome.Closed)ShowFloatingMessage(RoomCatalog.Text("AD_UNABLE_TO_CLAIM_REWARD","无法领取奖励"));
                else ShowAdStatus();
            });
            if(AdProvider==null)
            {
                complete(AdOutcome.Unavailable);
                return;
            }
            var provider=AdProvider;
            bool showing=false;
            bool loadFinished=false;
            Action show=()=>
            {
                if(pendingAd!=request || showing || state!=progress || modal!=originalDialog)return;
                showing=true;
                try{provider.Show(request,complete);}
                catch(Exception){complete(AdOutcome.Failed);}
            };
            try
            {
                if(provider.IsReady(placement))show();
                else provider.Load(placement,ready=>serviceCallbacks.Enqueue(()=>
                {
                    if(loadFinished || pendingAd!=request)return;
                    loadFinished=true;
                    if(ready)show();else complete(AdOutcome.Unavailable);
                }));
            }
            catch(Exception){complete(AdOutcome.Failed);}
        }

        void RewardLife()
        {
            RestoreLives();
            SetLifeAmount(state.lives+1);
            RefreshLifeDisplay();
        }
        string ContinuationDay()=>(AdTimeProvider?.Invoke()??DateTimeOffset.UtcNow).ToString("yyyyMMdd");
        bool CanOfferContinuationAd()
        {
            if(ContinuationConfig==null)return true;
            int daily=state.adContinuationDay==ContinuationDay()?state.adContinuationDayCount:0;
            bool timeout=modal && modal.name=="LevelTimeOutFailDialog";
            return ContinuationConfig.Allows(state.level,state.coins,daily,timeout?state.timeoutFailures:state.trayFailures,timeout);
        }
        void RecordContinuationAd()
        {
            string day=ContinuationDay();
            if(state.adContinuationDay!=day){state.adContinuationDay=day;state.adContinuationDayCount=0;}
            state.adContinuationDayCount++;
        }
        void AddRewardedSlot()
        {
            if(state.trayCapacity>=MaximumTraySlots)return;
            state.trayCapacity++;
            trayWarningShown=state.tray.Count==state.trayCapacity-1;
            Sound(AudioClipType.Unlock);
            RefreshHud();
        }
        void AddRewardedBasket()
        {
            if(state.basketOrders.Length>=MaximumBaskets)return;
            int index=state.basketOrders.Length;
            Array.Resize(ref state.basketOrders,index+1);
            Array.Resize(ref state.basketCounts,index+1);
            state.basketOrders[index]=state.nextOrder<level.Orders.Length?state.nextOrder++:-1;
            PullWaitingItems();
            Sound(AudioClipType.Unlock);
            RefreshHud();
        }
        void FillRewardedBasket(int index)
        {
            int order=state.basketOrders[index];
            if(order<0)return;
            int type=level.Orders[order].Type;
            int remaining=level.Orders[order].Count-state.basketCounts[index];
            for(int i=pieces.Count-1;i>=0 && remaining>0 && state.basketOrders[index]==order;i--)
            {
                var piece=pieces[i];
                if(piece.Removed || piece.Type!=type)continue;
                Collect(piece,index);
                remaining--;
            }
        }
    }
}
