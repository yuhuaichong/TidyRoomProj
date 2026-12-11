using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Google.Protobuf;
using TidyRoom.ServerProtocol;
using UnityEngine;

namespace TidyRoom
{
    [Serializable] public sealed class RoomServerPair {public string key,value;}
    [Serializable] public sealed class RoomServerPurchase {public string productId;public int count;public long cents;}
    [Serializable] public sealed class RoomServerData
    {
        public long userId,installTime;
        public string region="",sessionToken="",loginProto="",syncProto="",adStatsProto="";
        public string remoteConfigCache="";
        public string noAdsCampaignCache="",specialOffersProto="",noAdsUserState="";
        public List<RoomServerPair> pairs=new List<RoomServerPair>();
        public List<RoomServerPurchase> purchases=new List<RoomServerPurchase>();
    }

    public static class RoomServerSnapshot
    {
        static int Count(long value,string field)
        {
            if(value<0 || value>int.MaxValue)throw new ArgumentOutOfRangeException(field);
            return (int)value;
        }
        static long Unix(long value){DateTimeOffset.FromUnixTimeSeconds(value);return value;}
        public static int SignedLevel(int localLevel)=>localLevel<=200?localLevel:-(localLevel-200);
        public static RoomProgress Merge(RoomProgress current,LoginResponse login,SyncDataResponse sync,
            Func<string,bool> grantsNoAds=null)
        {
            if(current==null || login==null)throw new ArgumentNullException();
            if(login.SyncNeeded && sync==null)throw new ArgumentException("The login requires its complete sync response.");
            // Construct and validate a detached value first. Failed responses cannot partly alter a save.
            var next=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(current));
            next.server??=new RoomServerData();var data=next.server;
            data.userId=login.UserId;data.region=login.Region;data.installTime=Unix(login.InstallTime);data.sessionToken=login.SessionToken;
            var safeLogin=login.Clone();safeLogin.Token="";safeLogin.SessionToken="";
            data.loginProto=Convert.ToBase64String(safeLogin.ToByteArray());
            next.username=login.Username;
            if(login.Profile!=null)
            {
                if(!string.IsNullOrEmpty(login.Profile.Avatar))next.avatar=login.Profile.Avatar;
                next.nameChangeCount=Math.Max(current.nameChangeCount,Count(login.Profile.NameChangeCount,"NameChangeCount"));
            }
            if(sync==null)return next;
            if(sync.Inventory==null)throw new ArgumentException("The sync response has no inventory.");
            var inventory=sync.Inventory;
            next.coins=Count(inventory.Coins,"Coins");next.lives=Count(inventory.Lives,"Lives");
            next.maxLifeAmountOverride=0;
            next.lifeTick=Unix(inventory.LastLifeTimerStartTime);
            next.bonuses??=new RoomBonusInventory();var bonus=next.bonuses;
            bonus.freezer=Count(inventory.BoosterFreezer,"BoosterFreezer");bonus.hammer=Count(inventory.BoosterHammer,"BoosterHammer");
            bonus.wand=Count(inventory.BoosterWand,"BoosterWand");bonus.brush=Count(inventory.BoosterBrush,"BoosterBrush");
            bonus.infiniteLivesEndUtc=Unix(inventory.InfiniteLivesEndTime);
            bonus.infiniteFreezerEndUtc=Unix(inventory.InfiniteFreezerEndTime);bonus.infiniteHammerEndUtc=Unix(inventory.InfiniteHammerEndTime);
            bonus.infiniteWandEndUtc=Unix(inventory.InfiniteWandEndTime);bonus.infiniteBrushEndUtc=Unix(inventory.InfiniteBrushEndTime);
            next.firstTryWinCount=Count(sync.FirstTryWinCount,"FirstTryWinCount");
            data.pairs??=new List<RoomServerPair>();
            foreach(var pair in sync.Pairs)
            {
                var prior=data.pairs.Find(value=>value.key==pair.Key);
                if(prior!=null)prior.value=pair.Value;else data.pairs.Add(new RoomServerPair{key=pair.Key,value=pair.Value});
            }
            int round=current.level>200?current.level-200:1;
            var roundPair=data.pairs.Find(value=>value.key=="CurrentRound");
            if(roundPair!=null && (!int.TryParse(roundPair.value,NumberStyles.Integer,CultureInfo.InvariantCulture,out round) || round<1))
                throw new ArgumentException("Invalid CurrentRound.");
            int level=Count(sync.Level,"Level");if(level==0)throw new ArgumentException("Invalid server level.");
            // Native MigrateProgressionScale: old campaigns add their round offset before moving beyond 200.
            long reached=level<=200 && round>1?(long)level-1+round:level>200?200L+round:level;
            next.level=Count(reached,"LocalLevel");
            data.purchases??=new List<RoomServerPurchase>();
            foreach(var group in sync.Purchases.GroupBy(value=>value.ProductId))
            {
                long cents=0;foreach(var purchase in group){if(purchase.Cents<0)throw new ArgumentException("Invalid purchase cents.");cents=checked(cents+purchase.Cents);}
                var prior=data.purchases.Find(value=>value.productId==group.Key);
                if(prior==null){prior=new RoomServerPurchase{productId=group.Key};data.purchases.Add(prior);}
                // Snapshot history is not a new purchase callback. Reapplying it must not grant items or count twice.
                prior.count=Math.Max(prior.count,group.Count());prior.cents=Math.Max(prior.cents,cents);
                if(grantsNoAds?.Invoke(group.Key)==true)next.noAds=true;
            }
            var stats=string.IsNullOrEmpty(data.adStatsProto)?new AdStats():AdStats.Parser.ParseFrom(Convert.FromBase64String(data.adStatsProto));
            if(sync.AdStats!=null)
                foreach(var placement in sync.AdStats.Placements)
                {
                    if(!stats.Placements.TryGetValue(placement.Key,out var prior)){stats.Placements[placement.Key]=placement.Value.Clone();continue;}
                    var value=placement.Value;
                    prior.Shown=Math.Max(prior.Shown,value.Shown);prior.Rewarded=Math.Max(prior.Rewarded,value.Rewarded);
                    prior.NotRewarded=Math.Max(prior.NotRewarded,value.NotRewarded);prior.DisplayFailed=Math.Max(prior.DisplayFailed,value.DisplayFailed);
                    prior.RevenueUsd=Math.Max(prior.RevenueUsd,value.RevenueUsd);
                }
            if(sync.AdStats!=null)stats.UpdatedAt=Math.Max(stats.UpdatedAt,sync.AdStats.UpdatedAt);
            data.adStatsProto=Convert.ToBase64String(stats.ToByteArray());
            data.syncProto=Convert.ToBase64String(sync.ToByteArray()); // Retain marketing, social identities and unknown protobuf fields.
            return next;
        }
    }
}
