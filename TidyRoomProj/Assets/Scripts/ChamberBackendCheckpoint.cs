using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Google.Protobuf;
using LxHdCode.ServerProtocol;
using UnityEngine;

namespace LxHdCode
{
    [Serializable] public sealed class ChamberBackendPair {public string key,value;}
    [Serializable] public sealed class ChamberBackendPayment {public string productId;public int count;public long cents;}
    [Serializable] public sealed class ChamberBackendRecord
    {
        public long userId,installTime;
        public string region="",sessionToken="",loginProto="",syncProto="",adStatsProto="";
        public string remoteConfigCache="";
        public string noAdsCampaignCache="",specialOffersProto="",noAdsUserState="";
        public List<ChamberBackendPair> pairs=new List<ChamberBackendPair>();
        public List<ChamberBackendPayment> purchases=new List<ChamberBackendPayment>();
    }

    public static class ChamberBackendCheckpoint
    {
        static int Total(long entryEntryEntry,string member)
        {
            if(entryEntryEntry<0 || entryEntryEntry>int.MaxValue)throw new ArgumentOutOfRangeException(member);
            return (int)entryEntryEntry;
        }
        static long UnixEntry(long entryEntryEntry){DateTimeOffset.FromUnixTimeSeconds(entryEntryEntry);return entryEntryEntry;}
        public static int SignedStage(int deviceStage)=>deviceStage<=200?deviceStage:-(deviceStage-200);
        public static ChamberAdvance Combine(ChamberAdvance presentEntry,SignInReply signIn,ReconcileRecordReply reconcile,
            Func<string,bool> grantsNoAdverts=null)
        {
            if(presentEntry==null || signIn==null)throw new ArgumentNullException();
            if(signIn.ReconcileNeeded && reconcile==null)throw new ArgumentException("The login requires its complete sync response.");
            // Construct and validate a detached value first. Failed responses cannot partly alter a save.
            var following=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(presentEntry));
            following.server??=new ChamberBackendRecord();var recordEntry=following.server;
            recordEntry.userId=signIn.PlayerId;recordEntry.region=signIn.Zone;recordEntry.installTime=UnixEntry(signIn.InstallMoment);recordEntry.sessionToken=signIn.ConnectionCredential;
            var usableSignIn=signIn.Clone();usableSignIn.Credential="";usableSignIn.ConnectionCredential="";
            recordEntry.loginProto=Convert.ToBase64String(usableSignIn.ToByteArray());
            following.username=signIn.DisplayName;
            if(signIn.Identity!=null)
            {
                if(!string.IsNullOrEmpty(signIn.Identity.Portrait))following.avatar=signIn.Identity.Portrait;
                following.nameChangeCount=Math.Max(presentEntry.nameChangeCount,Total(signIn.Identity.TitleChangeTotal,"NameChangeCount"));
            }
            if(reconcile==null)return following;
            if(reconcile.Stock==null)throw new ArgumentException("The sync response has no inventory.");
            var stock=reconcile.Stock;
            following.coins=Total(stock.Tokens,"Coins");following.lives=Total(stock.Hearts,"Lives");
            following.maxLifeAmountOverride=0;
            following.lifeTick=UnixEntry(stock.LatestHeartClockBeginMoment);
            following.bonuses??=new ChamberBoostStock();var boost=following.bonuses;
            boost.freezer=Total(stock.BoosterFreezerEntry,"BoosterFreezer");boost.hammer=Total(stock.BoosterHammerEntry,"BoosterHammer");
            boost.wand=Total(stock.BoosterWandEntry,"BoosterWand");boost.brush=Total(stock.BoosterBrushEntry,"BoosterBrush");
            boost.infiniteLivesEndUtc=UnixEntry(stock.InfiniteHeartsEndMoment);
            boost.infiniteFreezerEndUtc=UnixEntry(stock.InfiniteFreezerEndMoment);boost.infiniteHammerEndUtc=UnixEntry(stock.InfiniteHammerEndMoment);
            boost.infiniteWandEndUtc=UnixEntry(stock.InfiniteWandEndMoment);boost.infiniteBrushEndUtc=UnixEntry(stock.InfiniteBrushEndMoment);
            following.firstTryWinCount=Total(reconcile.EarliestAttemptVictoryTotal,"FirstTryWinCount");
            recordEntry.pairs??=new List<ChamberBackendPair>();
            foreach(var pairEntryEntry in reconcile.PairsEntry)
            {
                var priorEntryEntry=recordEntry.pairs.Find(entryEntryEntry=>entryEntryEntry.key==pairEntryEntry.Code);
                if(priorEntryEntry!=null)priorEntryEntry.value=pairEntryEntry.EntryEntryEntry;else recordEntry.pairs.Add(new ChamberBackendPair{key=pairEntryEntry.Code,value=pairEntryEntry.EntryEntryEntry});
            }
            int roundEntry=presentEntry.level>200?presentEntry.level-200:1;
            var roundPairEntry=recordEntry.pairs.Find(entryEntryEntry=>entryEntryEntry.key=="CurrentRound");
            if(roundPairEntry!=null && (!int.TryParse(roundPairEntry.value,NumberStyles.Integer,CultureInfo.InvariantCulture,out roundEntry) || roundEntry<1))
                throw new ArgumentException("Invalid CurrentRound.");
            int stageEntry=Total(reconcile.StageEntry,"Level");if(stageEntry==0)throw new ArgumentException("Invalid server level.");
            // Native MigrateProgressionScale: old campaigns add their round offset before moving beyond 200.
            long reachedEntry=stageEntry<=200 && roundEntry>1?(long)stageEntry-1+roundEntry:stageEntry>200?200L+roundEntry:stageEntry;
            following.level=Total(reachedEntry,"LocalLevel");
            recordEntry.purchases??=new List<ChamberBackendPayment>();
            foreach(var groupEntryEntry in reconcile.OrdersEntry.GroupBy(entryEntryEntry=>entryEntryEntry.ProductIdEntry))
            {
                long centsEntry=0;foreach(var payment in groupEntryEntry){if(payment.CentsEntry<0)throw new ArgumentException("Invalid purchase cents.");centsEntry=checked(centsEntry+payment.CentsEntry);}
                var priorEntryEntry=recordEntry.purchases.Find(entryEntryEntry=>entryEntryEntry.productId==groupEntryEntry.Key);
                if(priorEntryEntry==null){priorEntryEntry=new ChamberBackendPayment{productId=groupEntryEntry.Key};recordEntry.purchases.Add(priorEntryEntry);}
                // Snapshot history is not a new purchase callback. Reapplying it must not grant items or count twice.
                priorEntryEntry.count=Math.Max(priorEntryEntry.count,groupEntryEntry.Count());priorEntryEntry.cents=Math.Max(priorEntryEntry.cents,centsEntry);
                if(grantsNoAdverts?.Invoke(groupEntryEntry.Key)==true)following.noAds=true;
            }
            var statsEntry=string.IsNullOrEmpty(recordEntry.adStatsProto)?new AdvertStats():AdvertStats.Reader.ParseFrom(Convert.FromBase64String(recordEntry.adStatsProto));
            if(reconcile.AdvertStats!=null)
                foreach(var slotEntry in reconcile.AdvertStats.PlacementsEntry)
                {
                    if(!statsEntry.PlacementsEntry.TryGetValue(slotEntry.Key,out var priorEntryEntry)){statsEntry.PlacementsEntry[slotEntry.Key]=slotEntry.Value.Clone();continue;}
                    var entryEntryEntry=slotEntry.Value;
                    priorEntryEntry.ShownEntry=Math.Max(priorEntryEntry.ShownEntry,entryEntryEntry.ShownEntry);priorEntryEntry.Incentivized=Math.Max(priorEntryEntry.Incentivized,entryEntryEntry.Incentivized);
                    priorEntryEntry.NotIncentivized=Math.Max(priorEntryEntry.NotIncentivized,entryEntryEntry.NotIncentivized);priorEntryEntry.DisplayRejected=Math.Max(priorEntryEntry.DisplayRejected,entryEntryEntry.DisplayRejected);
                    priorEntryEntry.RevenueUsdEntry=Math.Max(priorEntryEntry.RevenueUsdEntry,entryEntryEntry.RevenueUsdEntry);
                }
            if(reconcile.AdvertStats!=null)statsEntry.UpdatedOn=Math.Max(statsEntry.UpdatedOn,reconcile.AdvertStats.UpdatedOn);
            recordEntry.adStatsProto=Convert.ToBase64String(statsEntry.ToByteArray());
            recordEntry.syncProto=Convert.ToBase64String(reconcile.ToByteArray()); // Retain marketing, social identities and unknown protobuf fields.
            return following;
        }
    }
}
