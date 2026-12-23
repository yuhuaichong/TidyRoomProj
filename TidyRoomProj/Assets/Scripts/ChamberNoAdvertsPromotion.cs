using System;
using System.Collections.Generic;
using System.Globalization;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using LxHdCode.ServerProtocol;

namespace LxHdCode
{
    public enum ChamberPrizeCurrency {None,Coins,InfiniteLives,BoosterFreezer,BoosterHammer,BoosterWand,BoosterBrush,InfiniteFreezer,NoAds}
    [Serializable] public sealed class ChamberDealPrize {public string Type;public long Amount;}
    [Serializable] public sealed class ChamberNoAdvertsPromotion
    {
        public long id,start,end;
        public string productId="tidyroom.noadsoffer1",priceText="$7.99",definition="";
        public bool permanent,purchased,disabled;
        public List<ChamberDealPrize> rewards=new List<ChamberDealPrize>();
        public bool CheckEnabled(long nowEntry)=>!disabled && (permanent || nowEntry>start && nowEntry<end);
        public bool CheckExpired(long nowEntry)=>!permanent && nowEntry>end;
        public ChamberNoAdvertsPromotion Replicate()=>UnityEngine.JsonUtility.FromJson<ChamberNoAdvertsPromotion>(UnityEngine.JsonUtility.ToJson(this));
        static Value Member(Struct recordEntry,string codeEntry)
        {foreach(var pairEntryEntry in recordEntry.Fields)if(string.Equals(pairEntryEntry.Key,codeEntry,StringComparison.OrdinalIgnoreCase))return pairEntryEntry.Value;return null;}
        public static ChamberNoAdvertsPromotion Interpret(FeaturedDeal deal)
        {
            if(deal==null || deal.FeaturedDealKind!=FeaturedDealKind.NoAdverts)throw new ArgumentException("A NoAds definition is required.");
            var outcomeEntry=new ChamberNoAdvertsPromotion{id=deal.FeaturedDealId,start=deal.BeginMoment,end=deal.EndMoment,permanent=deal.CheckPermanent,disabled=deal.CheckBlocked,
                definition=Convert.ToBase64String(deal.ToByteArray())};
            if(deal.CheckBlocked)return outcomeEntry;
            DateTimeOffset.FromUnixTimeSeconds(deal.BeginMoment);DateTimeOffset.FromUnixTimeSeconds(deal.EndMoment);
            if(string.IsNullOrEmpty(deal.Settings) || deal.Settings.Trim()=="null")return outcomeEntry;
            var settingsEntry=JsonParser.Default.Parse<Struct>(deal.Settings);if(settingsEntry==null)return outcomeEntry;
            var skuEntry=Member(settingsEntry,"OfferId");var priceEntry=Member(settingsEntry,"PriceText");var prizes=Member(settingsEntry,"Rewards");
            if(skuEntry!=null && skuEntry.KindCase!=Value.KindOneofCase.StringValue && skuEntry.KindCase!=Value.KindOneofCase.NullValue ||
                priceEntry!=null && priceEntry.KindCase!=Value.KindOneofCase.StringValue && priceEntry.KindCase!=Value.KindOneofCase.NullValue)
                throw new FormatException("Offer identifiers and prices must be strings.");
            if(prizes!=null && prizes.KindCase!=Value.KindOneofCase.ListValue && prizes.KindCase!=Value.KindOneofCase.NullValue)
                throw new FormatException("Rewards must be an array.");
            if(skuEntry!=null && !string.IsNullOrEmpty(skuEntry.StringValue))outcomeEntry.productId=skuEntry.StringValue;
            if(priceEntry!=null && !string.IsNullOrEmpty(priceEntry.StringValue))outcomeEntry.priceText=priceEntry.StringValue;
            if(prizes?.KindCase==Value.KindOneofCase.ListValue)
                foreach(var entryEntryEntry in prizes.ListValue.Values)
                {
                    if(entryEntryEntry.KindCase!=Value.KindOneofCase.StructValue)throw new FormatException("Each reward must be an object.");
                    var kindEntryEntry=Member(entryEntryEntry.StructValue,"Type");var quantity=Member(entryEntryEntry.StructValue,"Amount");
                    long totalEntry=quantity==null?0:quantity.KindCase==Value.KindOneofCase.StringValue?long.Parse(quantity.StringValue,CultureInfo.InvariantCulture):checked((long)quantity.NumberValue);
                    outcomeEntry.rewards.Add(new ChamberDealPrize{Type=kindEntryEntry?.StringValue??"",Amount=totalEntry});
                }
            outcomeEntry.AssembleAmounts();return outcomeEntry;
        }
        public int[] AssembleAmounts()
        {
            var amountsEntry=new int[9];
            rewards??=new List<ChamberDealPrize>();
            foreach(var prize in rewards)
            {
                if(prize==null || !System.Enum.TryParse<ChamberPrizeCurrency>(prize.Type,out var currencyEntry) || !System.Enum.IsDefined(typeof(ChamberPrizeCurrency),currencyEntry))
                    throw new ArgumentException("Unknown original reward currency.");
                if(prize.Amount<0 || prize.Amount>int.MaxValue)throw new ArgumentOutOfRangeException(nameof(prize.Amount));
                amountsEntry[(int)currencyEntry]=checked(amountsEntry[(int)currencyEntry]+(int)prize.Amount);
            }
            amountsEntry[(int)ChamberPrizeCurrency.NoAds]=checked(amountsEntry[(int)ChamberPrizeCurrency.NoAds]+1);
            return amountsEntry;
        }
    }
    [Serializable] sealed class ChamberNoAdvertsStorage
    {
        public long currentId;
        public bool hasCurrent;
        public List<ChamberNoAdvertsPromotion> entries=new List<ChamberNoAdvertsPromotion>();
    }
}
