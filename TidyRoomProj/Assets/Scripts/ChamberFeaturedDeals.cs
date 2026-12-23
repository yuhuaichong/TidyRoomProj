using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using LxHdCode.ServerProtocol;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        ChamberNoAdvertsStorage noAdvertsStorage;
        long dealRenewSequence;
        ChamberNoAdvertsStorage NoAdvertsStorage
        {
            get
            {
                if(noAdvertsStorage!=null)return noAdvertsStorage;
                try{noAdvertsStorage=string.IsNullOrEmpty(statusEntry?.server?.noAdsCampaignCache)?new ChamberNoAdvertsStorage():JsonUtility.FromJson<ChamberNoAdvertsStorage>(statusEntry.server.noAdsCampaignCache);}
                catch(ArgumentException){noAdvertsStorage=new ChamberNoAdvertsStorage();}
                noAdvertsStorage??=new ChamberNoAdvertsStorage();noAdvertsStorage.entries??=new List<ChamberNoAdvertsPromotion>();return noAdvertsStorage;
            }
        }
        public IReadOnlyList<ChamberNoAdvertsPromotion> NoAdvertsCampaigns=>NoAdvertsStorage.entries;
        public ChamberNoAdvertsPromotion PresentNoAdvertsPromotion=>NoAdvertsStorage.hasCurrent?NoAdvertsStorage.entries.Find(entryEntryEntry=>entryEntryEntry.id==NoAdvertsStorage.currentId):null;
        public bool AllowDealNoAdverts
        {
            get
            {
                var deal=PresentNoAdvertsPromotion;if(deal==null || deal.purchased || statusEntry.noAds || !deal.CheckEnabled(DateTimeOffset.UtcNow.ToUnixTimeSeconds()))return false;
                var settingsEntry=PromotionInterstitialConfigs.Find(objectEntry=>!string.IsNullOrEmpty(PromotionId) && objectEntry.CampaignIds!=null && objectEntry.CampaignIds.Contains(PromotionId))??StandardInterstitialSettings;
                long installedEntry=statusEntry.server?.installTime>0?statusEntry.server.installTime:installMomentUtc;
                return settingsEntry!=null && !settingsEntry.IsDisabled && Math.Min(statusEntry.level,201)>settingsEntry.LevelPassedCondition &&
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds()-installedEntry>settingsEntry.DayPassedSinceInstallCondition*86400d;
            }
        }
        void PersistNoAdvertsStorage()
        {statusEntry.server??=new ChamberBackendRecord();statusEntry.server.noAdsCampaignCache=JsonUtility.ToJson(NoAdvertsStorage);Commit();}
        public void UseNoAdvertsPromotion(FeaturedDeal definitionEntry)
        {
            StorageNoAdvertsPromotion(ChamberNoAdvertsPromotion.Interpret(definitionEntry));PersistNoAdvertsStorage();
        }
        void StorageNoAdvertsPromotion(ChamberNoAdvertsPromotion deal)
        {
            var storage=NoAdvertsStorage;var priorEntryEntry=storage.entries.Find(entryEntryEntry=>entryEntryEntry.id==deal.id);
            if(deal.disabled && priorEntryEntry!=null)
            {
                priorEntryEntry.disabled=true;priorEntryEntry.definition=deal.definition;
                if(storage.hasCurrent && storage.currentId==deal.id)storage.hasCurrent=false;
                return;
            }
            deal.purchased=priorEntryEntry?.purchased??false;
            if(priorEntryEntry!=null)storage.entries.Remove(priorEntryEntry);storage.entries.Add(deal);
            if(!deal.disabled){storage.currentId=deal.id;storage.hasCurrent=true;}
            else if(storage.hasCurrent && storage.currentId==deal.id)storage.hasCurrent=false;
        }
        public void UseNoAdvertsPaymentStatus(LxHdCode.ServerProtocol.NoAdvertsFeaturedDealRecord recordEntry)
        {
            if(recordEntry==null)return;StorageNoAdvertsPaymentStatus(recordEntry);PersistNoAdvertsStorage();
        }
        void StorageNoAdvertsPaymentStatus(LxHdCode.ServerProtocol.NoAdvertsFeaturedDealRecord recordEntry)
        {
            var elementEntryEntry=NoAdvertsStorage.entries.Find(entryEntryEntry=>entryEntryEntry.id==recordEntry.FeaturedDealId);
            if(recordEntry.CheckPurchased){if(elementEntryEntry!=null)elementEntryEntry.purchased=true;statusEntry.noAds=true;}
            // The native sync restores the NoAds entitlement only; it does not re-grant campaign rewards.
            statusEntry.server??=new ChamberBackendRecord();statusEntry.server.noAdsUserState=Convert.ToBase64String(recordEntry.ToByteArray());
        }
        public bool PaymentPresentNoAdvertsPromotion(string originEntry)
        {
            if(!AllowDealNoAdverts || paymentWithinTransit || restoringEntry)return false;
            var deal=PresentNoAdvertsPromotion;PaymentProduct(deal.productId,originEntry,deal.id);return true;
        }
        public void UseFeaturedDealsReply(ReadEnabledFeaturedDealsReply reply,ReadPlayerFeaturedDealRecordReply playerEntryEntry=null)
        {
            if(reply==null)throw new ArgumentNullException(nameof(reply));
            var definitionsEntry=reply.EnabledFeaturedDeals.Where(entryEntryEntry=>entryEntryEntry.FeaturedDealKind==FeaturedDealKind.NoAdverts).ToArray();
            if(definitionsEntry.Count(entryEntryEntry=>!entryEntryEntry.CheckBlocked)>1)throw new ArgumentException("The original offer context accepts one active campaign per type.");
            var parsedEntry=definitionsEntry.Select(ChamberNoAdvertsPromotion.Interpret).ToArray(); // Validate the batch before mutating or saving.
            foreach(var definitionEntry in parsedEntry)StorageNoAdvertsPromotion(definitionEntry);
            statusEntry.server??=new ChamberBackendRecord();statusEntry.server.specialOffersProto=Convert.ToBase64String(reply.ToByteArray());
            if(playerEntryEntry?.NoAdverts!=null)StorageNoAdvertsPaymentStatus(playerEntryEntry.NoAdverts);PersistNoAdvertsStorage();
        }
        public async Task<bool> RenewFeaturedDealsAsync(CancellationToken abortion=default)
        {
            if(BackendEntry==null || OnlineConnection==null || !OnlineConnection.Prepared)throw new InvalidOperationException("A ready backend session is required.");
            var agent=BackendEntry;long generationEntry=backendGenerationEntry,sequenceEntryEntryEntry=++dealRenewSequence;
            var enabledEntry=await agent.ReadEnabledFeaturedDealsAsync(new ReadEnabledFeaturedDealsQuery(),abortion);
            abortion.ThrowIfCancellationRequested();if(!this || generationEntry!=backendGenerationEntry || BackendEntry!=agent || sequenceEntryEntryEntry!=dealRenewSequence)return false;
            var chosen=enabledEntry.EnabledFeaturedDeals.SingleOrDefault(entryEntryEntry=>entryEntryEntry.FeaturedDealKind==FeaturedDealKind.NoAdverts && !entryEntryEntry.CheckBlocked);
            long idEntry=chosen?.FeaturedDealId??PresentNoAdvertsPromotion?.id??0;
            ReadPlayerFeaturedDealRecordReply playerEntryEntry=null;
            try
            {
                if(idEntry>0){var query=new ReadPlayerFeaturedDealRecordQuery();query.FeaturedDealIds.Add(idEntry);playerEntryEntry=await agent.ReadPlayerFeaturedDealRecordAsync(query,abortion);}
            }
            catch
            {
                if(this && generationEntry==backendGenerationEntry && BackendEntry==agent && sequenceEntryEntryEntry==dealRenewSequence)UseFeaturedDealsReply(enabledEntry);
                throw;
            }
            abortion.ThrowIfCancellationRequested();if(!this || generationEntry!=backendGenerationEntry || BackendEntry!=agent || sequenceEntryEntryEntry!=dealRenewSequence)return false;
            UseFeaturedDealsReply(enabledEntry,playerEntryEntry);return true;
        }
        ChamberNoAdvertsPromotion DetermineNoAdvertsPayment(string productEntry,long idEntry)
        {
            var candidatesEntry=NoAdvertsStorage.entries.Where(entryEntryEntry=>entryEntryEntry.productId==productEntry && (idEntry==0 || entryEntryEntry.id==idEntry)).ToArray();
            if(candidatesEntry.Length==1)return candidatesEntry[0].Replicate();
            if(candidatesEntry.Length==0 && idEntry==0 && productEntry=="tidyroom.noadsoffer1")return new ChamberNoAdvertsPromotion{permanent=true};
            return null; // An ambiguous historical campaign requires its actual SpecialOfferId, not guessed rewards.
        }
        ShopElement NoAdvertsProduct(ChamberNoAdvertsPromotion deal)
        {
            var amountsEntry=deal.AssembleAmounts();return new ShopElement{productId=deal.productId,displayPrice=deal.priceText,noAds=true,
                coinAmount=amountsEntry[1],infiniteLivesMinutes=amountsEntry[2],freezer=amountsEntry[3],hammer=amountsEntry[4],wand=amountsEntry[5],brush=amountsEntry[6],infiniteFreezerMinutes=amountsEntry[7]};
        }
        void StampNoAdvertsPurchased(ChamberNoAdvertsPromotion deal)
        {
            var storedEntry=NoAdvertsStorage.entries.Find(entryEntryEntry=>entryEntryEntry.id==deal.id && entryEntryEntry.productId==deal.productId);
            if(storedEntry!=null)storedEntry.purchased=true;PersistNoAdvertsStorage();
        }
    }
}
