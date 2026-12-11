using System;
using System.Collections.Generic;
using System.Globalization;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using TidyRoom.ServerProtocol;

namespace TidyRoom
{
    public enum RoomRewardCurrency {None,Coins,InfiniteLives,BoosterFreezer,BoosterHammer,BoosterWand,BoosterBrush,InfiniteFreezer,NoAds}
    [Serializable] public sealed class RoomOfferReward {public string Type;public long Amount;}
    [Serializable] public sealed class RoomNoAdsCampaign
    {
        public long id,start,end;
        public string productId="tidyroom.noadsoffer1",priceText="$7.99",definition="";
        public bool permanent,purchased,disabled;
        public List<RoomOfferReward> rewards=new List<RoomOfferReward>();
        public bool IsActive(long now)=>!disabled && (permanent || now>start && now<end);
        public bool IsExpired(long now)=>!permanent && now>end;
        public RoomNoAdsCampaign Clone()=>UnityEngine.JsonUtility.FromJson<RoomNoAdsCampaign>(UnityEngine.JsonUtility.ToJson(this));
        static Value Field(Struct data,string key)
        {foreach(var pair in data.Fields)if(string.Equals(pair.Key,key,StringComparison.OrdinalIgnoreCase))return pair.Value;return null;}
        public static RoomNoAdsCampaign Parse(SpecialOffer offer)
        {
            if(offer==null || offer.SpecialOfferType!=SpecialOfferType.NoAds)throw new ArgumentException("A NoAds definition is required.");
            var result=new RoomNoAdsCampaign{id=offer.SpecialOfferId,start=offer.StartTime,end=offer.EndTime,permanent=offer.IsPermanent,disabled=offer.IsDisabled,
                definition=Convert.ToBase64String(offer.ToByteArray())};
            if(offer.IsDisabled)return result;
            DateTimeOffset.FromUnixTimeSeconds(offer.StartTime);DateTimeOffset.FromUnixTimeSeconds(offer.EndTime);
            if(string.IsNullOrEmpty(offer.Config) || offer.Config.Trim()=="null")return result;
            var config=JsonParser.Default.Parse<Struct>(offer.Config);if(config==null)return result;
            var sku=Field(config,"OfferId");var price=Field(config,"PriceText");var rewards=Field(config,"Rewards");
            if(sku!=null && sku.KindCase!=Value.KindOneofCase.StringValue && sku.KindCase!=Value.KindOneofCase.NullValue ||
                price!=null && price.KindCase!=Value.KindOneofCase.StringValue && price.KindCase!=Value.KindOneofCase.NullValue)
                throw new FormatException("Offer identifiers and prices must be strings.");
            if(rewards!=null && rewards.KindCase!=Value.KindOneofCase.ListValue && rewards.KindCase!=Value.KindOneofCase.NullValue)
                throw new FormatException("Rewards must be an array.");
            if(sku!=null && !string.IsNullOrEmpty(sku.StringValue))result.productId=sku.StringValue;
            if(price!=null && !string.IsNullOrEmpty(price.StringValue))result.priceText=price.StringValue;
            if(rewards?.KindCase==Value.KindOneofCase.ListValue)
                foreach(var value in rewards.ListValue.Values)
                {
                    if(value.KindCase!=Value.KindOneofCase.StructValue)throw new FormatException("Each reward must be an object.");
                    var type=Field(value.StructValue,"Type");var amount=Field(value.StructValue,"Amount");
                    long count=amount==null?0:amount.KindCase==Value.KindOneofCase.StringValue?long.Parse(amount.StringValue,CultureInfo.InvariantCulture):checked((long)amount.NumberValue);
                    result.rewards.Add(new RoomOfferReward{Type=type?.StringValue??"",Amount=count});
                }
            result.BuildAmounts();return result;
        }
        public int[] BuildAmounts()
        {
            var amounts=new int[9];
            rewards??=new List<RoomOfferReward>();
            foreach(var reward in rewards)
            {
                if(reward==null || !System.Enum.TryParse<RoomRewardCurrency>(reward.Type,out var currency) || !System.Enum.IsDefined(typeof(RoomRewardCurrency),currency))
                    throw new ArgumentException("Unknown original reward currency.");
                if(reward.Amount<0 || reward.Amount>int.MaxValue)throw new ArgumentOutOfRangeException(nameof(reward.Amount));
                amounts[(int)currency]=checked(amounts[(int)currency]+(int)reward.Amount);
            }
            amounts[(int)RoomRewardCurrency.NoAds]=checked(amounts[(int)RoomRewardCurrency.NoAds]+1);
            return amounts;
        }
    }
    [Serializable] sealed class RoomNoAdsCache
    {
        public long currentId;
        public bool hasCurrent;
        public List<RoomNoAdsCampaign> entries=new List<RoomNoAdsCampaign>();
    }
}
