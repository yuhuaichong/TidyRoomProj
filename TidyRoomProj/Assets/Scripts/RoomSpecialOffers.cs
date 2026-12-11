using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using TidyRoom.ServerProtocol;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        RoomNoAdsCache noAdsCache;
        long offerRefreshSequence;
        RoomNoAdsCache NoAdsCache
        {
            get
            {
                if(noAdsCache!=null)return noAdsCache;
                try{noAdsCache=string.IsNullOrEmpty(state?.server?.noAdsCampaignCache)?new RoomNoAdsCache():JsonUtility.FromJson<RoomNoAdsCache>(state.server.noAdsCampaignCache);}
                catch(ArgumentException){noAdsCache=new RoomNoAdsCache();}
                noAdsCache??=new RoomNoAdsCache();noAdsCache.entries??=new List<RoomNoAdsCampaign>();return noAdsCache;
            }
        }
        public IReadOnlyList<RoomNoAdsCampaign> NoAdsCampaigns=>NoAdsCache.entries;
        public RoomNoAdsCampaign CurrentNoAdsCampaign=>NoAdsCache.hasCurrent?NoAdsCache.entries.Find(value=>value.id==NoAdsCache.currentId):null;
        public bool CanOfferNoAds
        {
            get
            {
                var offer=CurrentNoAdsCampaign;if(offer==null || offer.purchased || state.noAds || !offer.IsActive(DateTimeOffset.UtcNow.ToUnixTimeSeconds()))return false;
                var config=CampaignInterstitialConfigs.Find(item=>!string.IsNullOrEmpty(CampaignId) && item.CampaignIds!=null && item.CampaignIds.Contains(CampaignId))??DefaultInterstitialConfig;
                long installed=state.server?.installTime>0?state.server.installTime:installTimeUtc;
                return config!=null && !config.IsDisabled && Math.Min(state.level,201)>config.LevelPassedCondition &&
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds()-installed>config.DayPassedSinceInstallCondition*86400d;
            }
        }
        void SaveNoAdsCache()
        {state.server??=new RoomServerData();state.server.noAdsCampaignCache=JsonUtility.ToJson(NoAdsCache);Persist();}
        public void ApplyNoAdsCampaign(SpecialOffer definition)
        {
            CacheNoAdsCampaign(RoomNoAdsCampaign.Parse(definition));SaveNoAdsCache();
        }
        void CacheNoAdsCampaign(RoomNoAdsCampaign offer)
        {
            var cache=NoAdsCache;var prior=cache.entries.Find(value=>value.id==offer.id);
            if(offer.disabled && prior!=null)
            {
                prior.disabled=true;prior.definition=offer.definition;
                if(cache.hasCurrent && cache.currentId==offer.id)cache.hasCurrent=false;
                return;
            }
            offer.purchased=prior?.purchased??false;
            if(prior!=null)cache.entries.Remove(prior);cache.entries.Add(offer);
            if(!offer.disabled){cache.currentId=offer.id;cache.hasCurrent=true;}
            else if(cache.hasCurrent && cache.currentId==offer.id)cache.hasCurrent=false;
        }
        public void ApplyNoAdsPurchaseState(TidyRoom.ServerProtocol.NoAdsSpecialOfferData data)
        {
            if(data==null)return;CacheNoAdsPurchaseState(data);SaveNoAdsCache();
        }
        void CacheNoAdsPurchaseState(TidyRoom.ServerProtocol.NoAdsSpecialOfferData data)
        {
            var entry=NoAdsCache.entries.Find(value=>value.id==data.SpecialOfferId);
            if(data.IsPurchased){if(entry!=null)entry.purchased=true;state.noAds=true;}
            // The native sync restores the NoAds entitlement only; it does not re-grant campaign rewards.
            state.server??=new RoomServerData();state.server.noAdsUserState=Convert.ToBase64String(data.ToByteArray());
        }
        public bool PurchaseCurrentNoAdsCampaign(string origin)
        {
            if(!CanOfferNoAds || purchaseInFlight || restoring)return false;
            var offer=CurrentNoAdsCampaign;PurchaseProduct(offer.productId,origin,offer.id);return true;
        }
        public void ApplySpecialOffersResponse(GetActiveSpecialOffersResponse response,GetUserSpecialOfferDataResponse user=null)
        {
            if(response==null)throw new ArgumentNullException(nameof(response));
            var definitions=response.ActiveSpecialOffers.Where(value=>value.SpecialOfferType==SpecialOfferType.NoAds).ToArray();
            if(definitions.Count(value=>!value.IsDisabled)>1)throw new ArgumentException("The original offer context accepts one active campaign per type.");
            var parsed=definitions.Select(RoomNoAdsCampaign.Parse).ToArray(); // Validate the batch before mutating or saving.
            foreach(var definition in parsed)CacheNoAdsCampaign(definition);
            state.server??=new RoomServerData();state.server.specialOffersProto=Convert.ToBase64String(response.ToByteArray());
            if(user?.NoAds!=null)CacheNoAdsPurchaseState(user.NoAds);SaveNoAdsCache();
        }
        public async Task<bool> RefreshSpecialOffersAsync(CancellationToken cancellation=default)
        {
            if(Backend==null || OnlineSession==null || !OnlineSession.Ready)throw new InvalidOperationException("A ready backend session is required.");
            var client=Backend;long generation=backendGeneration,sequence=++offerRefreshSequence;
            var active=await client.GetActiveSpecialOffersAsync(new GetActiveSpecialOffersRequest(),cancellation);
            cancellation.ThrowIfCancellationRequested();if(!this || generation!=backendGeneration || Backend!=client || sequence!=offerRefreshSequence)return false;
            var selected=active.ActiveSpecialOffers.SingleOrDefault(value=>value.SpecialOfferType==SpecialOfferType.NoAds && !value.IsDisabled);
            long id=selected?.SpecialOfferId??CurrentNoAdsCampaign?.id??0;
            GetUserSpecialOfferDataResponse user=null;
            try
            {
                if(id>0){var request=new GetUserSpecialOfferDataRequest();request.SpecialOfferIds.Add(id);user=await client.GetUserSpecialOfferDataAsync(request,cancellation);}
            }
            catch
            {
                if(this && generation==backendGeneration && Backend==client && sequence==offerRefreshSequence)ApplySpecialOffersResponse(active);
                throw;
            }
            cancellation.ThrowIfCancellationRequested();if(!this || generation!=backendGeneration || Backend!=client || sequence!=offerRefreshSequence)return false;
            ApplySpecialOffersResponse(active,user);return true;
        }
        RoomNoAdsCampaign ResolveNoAdsPurchase(string product,long id)
        {
            var candidates=NoAdsCache.entries.Where(value=>value.productId==product && (id==0 || value.id==id)).ToArray();
            if(candidates.Length==1)return candidates[0].Clone();
            if(candidates.Length==0 && id==0 && product=="tidyroom.noadsoffer1")return new RoomNoAdsCampaign{permanent=true};
            return null; // An ambiguous historical campaign requires its actual SpecialOfferId, not guessed rewards.
        }
        ShopEntry NoAdsProduct(RoomNoAdsCampaign offer)
        {
            var amounts=offer.BuildAmounts();return new ShopEntry{productId=offer.productId,displayPrice=offer.priceText,noAds=true,
                coinAmount=amounts[1],infiniteLivesMinutes=amounts[2],freezer=amounts[3],hammer=amounts[4],wand=amounts[5],brush=amounts[6],infiniteFreezerMinutes=amounts[7]};
        }
        void MarkNoAdsPurchased(RoomNoAdsCampaign offer)
        {
            var cached=NoAdsCache.entries.Find(value=>value.id==offer.id && value.productId==offer.productId);
            if(cached!=null)cached.purchased=true;SaveNoAdsCache();
        }
    }
}
