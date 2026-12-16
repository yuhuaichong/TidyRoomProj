using System;
using System.Collections;
using TidyRoom;
using TidyCommercial.XrCode;
using UnityEngine;

namespace TidyCommercial
{
    public enum CommercialAdKind {Rewarded,Interstitial,AppOpen}
    public enum CommercialAdSignal {Displayed,Rewarded,Closed,Failed,Unavailable}
    public interface ICommercialAdProvider
    {
        bool IsReady(CommercialAdKind kind,string placement);
        void Show(CommercialAdKind kind,string requestId,string placement,Action<CommercialAdSignal> signal);
    }
    public sealed class CommercialAds
    {
        readonly CommercialController owner;
        FullscreenAdRequest pending;
        int sequence,onlyCount,threshold;
        public bool Busy=>pending!=null;
        public int OnlyCount=>onlyCount;
        public int Threshold=>threshold;
        public CommercialAds(CommercialController owner){this.owner=owner;RollThreshold();}
        public void EnterLevel(){RollThreshold();Warmup();}
        void Warmup()
        {
            var provider=owner.Host.AdProvider;if(provider==null)return;
            try{provider.Load(AdPlacement.CommercialClaim,ready=>owner.Post(()=>owner.Record("ad_loaded",ready.ToString())));}
            catch(Exception error){owner.Record("ad_load_failed",error.GetType().Name);}
        }
        static int Segment(int[] bounds,int level)
        {if(bounds==null||bounds.Length==0)return 0;for(int i=0;i<bounds.Length;i++)if(level<=bounds[i])return i;return bounds.Length-1;}
        public static int Weight(int[] bounds,int[] weights,int level)=>weights==null||weights.Length==0?0:weights[Math.Min(Segment(bounds,level),weights.Length-1)];
        int Logical=>FacadeWithdraw.GetLogicalLevel?.Invoke()??1;
        public void Actively(string placement,Action success,Action failure,Action closed=null)
        {
            ShowWeighted(placement,Weight(GameDefines.ActiveAdLvArr,GameDefines.ActiveAdWeightArr,Logical),()=>
            {if(GameDefines.ActAdResetPsv)onlyCount=0;success?.Invoke();},failure,closed==null?null:()=>{if(GameDefines.ActAdResetPsv)onlyCount=0;closed();});
        }
        public void Only(string placement,Action full,Action small)
        {
            if(Busy)return;
            onlyCount++;
            owner.Record("only",onlyCount+"/"+threshold);
            if(onlyCount<threshold){small();return;}
            ShowWeighted(placement,Weight(GameDefines.PassiveAdLvArr,GameDefines.PassiveAdWeightArr,Logical),()=>
            {onlyCount=0;RollThreshold();full();},small,()=>{onlyCount=0;RollThreshold();small();});
        }
        void RollThreshold()
        {
            var candidates=GameDefines.PassiveCountArr;var strings=GameDefines.PsvCountWeight;
            if(candidates==null||candidates.Length==0){threshold=3;return;}
            int index=Segment(GameDefines.PassiveCountLvArr,Logical);
            string weights=strings==null||strings.Length==0?"":strings[Math.Min(index,strings.Length-1)]??"";
            int total=0;for(int i=0;i<Math.Min(candidates.Length,weights.Length);i++)if(char.IsDigit(weights[i]))total+=weights[i]-'0';
            if(total==0){threshold=Math.Max(1,candidates[0]);return;}
            int roll=UnityEngine.Random.Range(0,total);
            for(int i=0;i<candidates.Length;i++)
            {roll-=i<weights.Length&&char.IsDigit(weights[i])?weights[i]-'0':0;if(roll<0){threshold=Math.Max(1,candidates[i]);return;}}
            threshold=Math.Max(1,candidates[candidates.Length-1]);
        }
        bool Ready(CommercialAdKind kind,string placement)
        {
            try
            {
                if(owner.Host.CommercialAdsProvider!=null)return owner.Host.CommercialAdsProvider.IsReady(kind,placement);
                if(kind==CommercialAdKind.Rewarded)return owner.Host.AdProvider?.IsReady(Placement(placement))??false;
                if(kind==CommercialAdKind.Interstitial)return owner.Host.InterstitialProvider?.IsReady??false;
                return false;
            }
            catch(Exception error){owner.Record("ad_ready_failed",error.GetType().Name);return false;}
        }
        static AdPlacement Placement(string placement)
        {
            if(Enum.TryParse(placement,out AdPlacement known))return known;
            if(placement=="HintProp")return AdPlacement.CommercialHint;
            return placement=="lucky"?AdPlacement.CommercialLuckyReward:placement=="only"?AdPlacement.CommercialOnly:AdPlacement.CommercialClaim;
        }
        void ShowWeighted(string placement,int weight,Action success,Action failure,Action closed)
        {
            if(Busy)return;
            var chosen=UnityEngine.Random.Range(1,101)<weight?CommercialAdKind.Rewarded:CommercialAdKind.Interstitial;
            if(!Ready(chosen,placement))chosen=chosen==CommercialAdKind.Rewarded?CommercialAdKind.Interstitial:CommercialAdKind.Rewarded;
            if(!Ready(chosen,placement)){owner.Record("ad_unavailable",placement);failure?.Invoke();return;}
            Show(chosen,placement,success,failure,closed);
        }
        public void AppOpen(Action completed)
        {
            if(!Ready(CommercialAdKind.AppOpen,"open")){completed();return;}
            Show(CommercialAdKind.AppOpen,"open",completed,completed,completed);
        }
        void Show(CommercialAdKind kind,string placement,Action success,Action failure,Action closed)
        {
            if(Busy)return;
            string id="commercial-"+(++sequence);
            FullscreenAdRequest request=null;
            request=new FullscreenAdRequest(kind==CommercialAdKind.Rewarded?EAdType.EReward:kind==CommercialAdKind.Interstitial?EAdType.EInterstitial:EAdType.EAppOpen,
                EAdSource.RewardSuccessReward,_=>success?.Invoke(),_=>failure?.Invoke(),closed,r=>{if(pending==r)pending=null;});
            pending=request;owner.Record("ad_request",id+" "+kind+" "+placement);
            Action<CommercialAdSignal> signal=value=>owner.Post(()=>
            {
                if(pending!=request)return;
                owner.Record("ad_signal",id+" "+value);
                if(value==CommercialAdSignal.Displayed)return;
                if(value==CommercialAdSignal.Rewarded){if(kind==CommercialAdKind.Rewarded)request.TryReward(1);return;}
                if(value==CommercialAdSignal.Failed||value==CommercialAdSignal.Unavailable){request.Fail(value.ToString());return;}
                if(value==CommercialAdSignal.Closed)
                {
                    request.MarkClosed();
                    if(kind!=CommercialAdKind.Rewarded)request.TryReward(1);
                    else if(!request.Settled)owner.Delay(1,()=>{if(pending==request)request.ResolveClosedWithoutReward();});
                }
            });
            owner.Delay(Mathf.Max(5,owner.Settings.adTimeoutSeconds),()=>{if(pending==request)request.Fail("timeout");});
            try
            {
                if(owner.Host.CommercialAdsProvider!=null)owner.Host.CommercialAdsProvider.Show(kind,id,placement,signal);
                else
                {
                    Action<AdOutcome> callback=outcome=>
                    {
                        if(outcome==AdOutcome.Displayed)signal(CommercialAdSignal.Displayed);
                        else if(outcome==AdOutcome.Rewarded){signal(CommercialAdSignal.Rewarded);signal(CommercialAdSignal.Closed);}
                        else signal(outcome==AdOutcome.Closed?CommercialAdSignal.Closed:outcome==AdOutcome.Unavailable?CommercialAdSignal.Unavailable:CommercialAdSignal.Failed);
                    };
                    var hostRequest=new AdRequest(id,Placement(placement),owner.Host.LevelNumber);
                    if(kind==CommercialAdKind.Rewarded)owner.Host.AdProvider.Show(hostRequest,callback);
                    else owner.Host.InterstitialProvider.Show(hostRequest,callback);
                }
            }
            catch(Exception error){signal(CommercialAdSignal.Failed);owner.Record("ad_exception",error.GetType().Name);}
        }
        public void Dispose(){pending?.Cancel();pending=null;}
    }
}
