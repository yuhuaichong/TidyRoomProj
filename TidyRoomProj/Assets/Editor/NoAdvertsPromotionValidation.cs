using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Any=Google.Protobuf.WellKnownTypes.Any;
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool NoAdvertsPromotionInspect=>SessionState.GetBool(Connection+".NoAdsCampaign",false);
    [Serializable] sealed class NoAdvertsPreferences {public string OfferId,PriceText;public ChamberDealPrize[] Rewards;}
    static FeaturedDeal DealDefinition(long idEntry,string productEntry,int tokens)=>new FeaturedDeal
    {
        FeaturedDealId=idEntry,FeaturedDealKind=FeaturedDealKind.NoAdverts,BeginMoment=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-30,
        EndMoment=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+3600,
        Settings=JsonUtility.ToJson(new NoAdvertsPreferences{OfferId=productEntry,PriceText="$4.99",Rewards=new[]{
            new ChamberDealPrize{Type="Coins",Amount=tokens},new ChamberDealPrize{Type="BoosterFreezer",Amount=2},
            new ChamberDealPrize{Type="BoosterHammer",Amount=3},new ChamberDealPrize{Type="BoosterWand",Amount=4},
            new ChamberDealPrize{Type="BoosterBrush",Amount=5},new ChamberDealPrize{Type="InfiniteLives",Amount=15},
            new ChamberDealPrize{Type="InfiniteFreezer",Amount=7}}})
    };
    sealed class DealRepository:IPaymentSupplier,IPaymentValidator
    {
        public PaymentQuery Request;public PaymentOutcome Verification;
        public Action<PaymentOutcome> Complete;public Action<bool> Verified;
        public int Calls,Confirmed;
        public void Payment(PaymentQuery query,Action<PaymentOutcome> doneEntry){Request=query;Complete=doneEntry;Calls++;}
        public void VerifyEntry(PaymentOutcome outcomeEntry,Action<bool> doneEntry){Verification=outcomeEntry;Verified=doneEntry;}
        public void Approve(PaymentOutcome outcomeEntry){Confirmed++;}
        public void RestoreEntry(Action<PaymentOutcome> payment,Action<bool> doneEntry){payment(Voucher("tidyroom.noadsbundle4","offer-restore",74));doneEntry(true);}
        public static PaymentOutcome Voucher(string productEntry,string transactionEntry,long idEntry=0)=>new PaymentOutcome{
            Outcome=PaymentResolution.PurchasedEntry,ProductId=productEntry,TransactionId=transactionEntry,Receipt="controlled-offer-fixture",PriceCents=499,Currency="USD",SpecialOfferId=idEntry};
    }
    sealed class DealCarrier:HttpMessageHandler
    {
        public bool Hold,Requested;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        public readonly List<long> RequestedIdsEntry=new List<long>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage notification,CancellationToken abortion)
        {
            var query=Query.Reader.ParseFrom(await notification.Content.ReadAsByteArrayAsync());IMessage contentsEntry;
            if(query.ActionEntry==QueryAction.SignIn)contentsEntry=new SignInReply{Credential="offer-fixture",PlayerId=7123,Zone="QA",DisplayName="OfferUser",Identity=new LxHdCode.ServerProtocol.Identity{Portrait="Jones"}};
            else if(query.ActionEntry==QueryAction.SignInHandshake)contentsEntry=new SignInHandshakeReply();
            else if(query.ActionEntry==QueryAction.ReadEnabledFeaturedDeals)
            {
                var enabledEntry=new ReadEnabledFeaturedDealsReply();enabledEntry.EnabledFeaturedDeals.Add(DealDefinition(Hold?76:75,"tidyroom.noadsbundle5",111));contentsEntry=enabledEntry;
            }
            else if(query.ActionEntry==QueryAction.ReadPlayerFeaturedDealRecord)
            {
                long idEntry=query.Contents.Unpack<ReadPlayerFeaturedDealRecordQuery>().FeaturedDealIds.Single();RequestedIdsEntry.Add(idEntry);Requested=true;
                if(Hold)await Release.Task;abortion.ThrowIfCancellationRequested();
                contentsEntry=new ReadPlayerFeaturedDealRecordReply{NoAdverts=new LxHdCode.ServerProtocol.NoAdvertsFeaturedDealRecord{FeaturedDealId=idEntry}};
            }
            else throw new InvalidOperationException("Unexpected offer fixture request.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry)}.ToByteArray())};
        }
    }
    static DealRepository dealRepository;static DealCarrier dealCarrier;static Task<bool> dealFetch,oldDealFetch;
    static long dealEarlierMoment;
    [MenuItem("Tidy Room/Verify NoAds Campaign")]
    static void RunNoAdvertsPromotion(){SessionState.SetBool(Connection+".NoAdsCampaign",true);RunOnlineSettings();}
    static void PulseNoAdvertsPromotion()
    {
        if(phaseEntryEntry==6 && !checkpointMission.IsCompleted || (phaseEntryEntry==7 || phaseEntryEntry==9 || phaseEntryEntry==12) && !dealFetch.IsCompleted ||
            phaseEntryEntry==10 && !oldDealFetch.IsCompleted || (phaseEntryEntry==8 || phaseEntryEntry==11) && !dealCarrier.Requested)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                var fallbackEntry=ChamberNoAdvertsPromotion.Interpret(new FeaturedDeal{FeaturedDealKind=FeaturedDealKind.NoAdverts,CheckPermanent=true});
                Assert(fallbackEntry.productId=="tidyroom.noadsoffer1" && fallbackEntry.priceText=="$7.99" && fallbackEntry.rewards.Count==0 && fallbackEntry.AssembleAmounts()[8]==1,
                    "The original default is the named $7.99 NoAds product, an empty reward array and one NoAds entitlement, not guessed bundle contents.");
                var boundaryEntry=new ChamberNoAdvertsPromotion{start=10,end=20};
                Assert(!boundaryEntry.CheckEnabled(10) && boundaryEntry.CheckEnabled(11) && !boundaryEntry.CheckEnabled(20) && !boundaryEntry.CheckExpired(20) && boundaryEntry.CheckExpired(21),
                    "The campaign window is strict at both ends and expiration is strictly after EndTime, matching the native methods.");
                sessionEntry.EnterStage(27);sessionEntry.AdvanceEntryEntry.coins=1000;sessionEntry.AdvanceEntryEntry.server??=new ChamberBackendRecord();
                sessionEntry.AdvanceEntryEntry.server.installTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-86400;
                sessionEntry.UseNoAdvertsPromotion(DealDefinition(73,"tidyroom.noadsbundle3",321));
                Assert(sessionEntry.AllowDealNoAdverts,"The configured campaign respects the original interstitial-level and install-age eligibility.");
                Assert((bool)InvokeSession("BackendProductGrantsNoAdverts","tidyroom.noadsoffer1") && (bool)InvokeSession("BackendProductGrantsNoAdverts","tidyroom.noadsbundle3") &&
                    !(bool)InvokeSession("BackendProductGrantsNoAdverts","tidyroom.noadsbundle6"),
                    "Purchase-history sync recognizes the native default and registered campaign entitlement without guessing an unconfigured SKU's bonuses.");
                var malformed=DealDefinition(99,"tidyroom.noadsbundle6",999);malformed.Settings="{\"Rewards\":[{\"Type\":\"coins\",\"Amount\":1}]}";
                bool rejectedEntryEntry=false;try{sessionEntry.UseNoAdvertsPromotion(malformed);}catch(ArgumentException){rejectedEntryEntry=true;}
                Assert(rejectedEntryEntry && sessionEntry.PresentNoAdvertsPromotion.id==73,"Invalid case-sensitive reward types fail before changing the cached active offer.");
                sessionEntry.UseNoAdvertsPromotion(new FeaturedDeal{FeaturedDealId=73,FeaturedDealKind=FeaturedDealKind.NoAdverts,CheckBlocked=true,Settings="unused-invalid-config"});
                Assert(sessionEntry.PresentNoAdvertsPromotion==null && sessionEntry.NoAdvertsCampaigns.Single().rewards[0].Amount==321,
                    "A native disable instruction bypasses unused config parsing, hides the offer and retains its archived receipt definition.");
                sessionEntry.UseNoAdvertsPromotion(DealDefinition(73,"tidyroom.noadsbundle3",321));
                dealRepository=new DealRepository();sessionEntry.PaymentSupplier=dealRepository;sessionEntry.PaymentValidator=dealRepository;
                Assert(sessionEntry.PaymentPresentNoAdvertsPromotion("ControlledCampaign"),"The explicit eligible purchase entry starts its configured product.");
                sessionEntry.PaymentProduct("tidyroom.coinoffer1","duplicate-public-call");
                Assert(dealRepository.Calls==1 && dealRepository.Request.SpecialOfferId==73 && dealRepository.Request.ProductId=="tidyroom.noadsbundle3",
                    "The request carries the actual campaign ID and the shared public entry suppresses a concurrent purchase.");
                sessionEntry.UseNoAdvertsPromotion(DealDefinition(73,"tidyroom.noadsbundle3",9999));
                dealEarlierMoment=DateTimeOffset.UtcNow.ToUnixTimeSeconds();dealRepository.Complete(DealRepository.Voucher("tidyroom.noadsbundle3","offer-first"));break;
            case 1:
                Assert(dealRepository.Verification?.SpecialOfferId==73 && sessionEntry.AdvanceEntryEntry.coins==1000 && !sessionEntry.AdvanceEntryEntry.noAds,
                    "The earned transaction enters verification with the captured campaign ID and grants nothing before acceptance.");
                dealRepository.Verified(true);break;
            case 2:
                var boost=sessionEntry.AdvanceEntryEntry.bonuses;
                Assert(sessionEntry.AdvanceEntryEntry.coins==1321 && sessionEntry.AdvanceEntryEntry.noAds && boost.freezer==2 && boost.hammer==3 && boost.wand==4 && boost.brush==5 &&
                    Math.Abs(boost.infiniteLivesEndUtc-(dealEarlierMoment+900))<3 && Math.Abs(boost.infiniteFreezerEndUtc-(dealEarlierMoment+420))<3,
                    "Verification grants the captured 321 coins, four independent booster counts, minute-based durations and NoAds despite the newer 9999 config.");
                Assert(sessionEntry.PresentNoAdvertsPromotion.purchased && !sessionEntry.AllowDealNoAdverts && dealRepository.Confirmed==1 && sessionEntry.AdvanceEntryEntry.purchaseTransactions.Contains("offer-first"),
                    "Entitlements, the purchased campaign and the transaction are saved before confirming the store order.");
                dealRepository.Complete(DealRepository.Voucher("tidyroom.noadsbundle3","offer-first"));break;
            case 3:
                Assert(sessionEntry.AdvanceEntryEntry.coins==1321 && dealRepository.Confirmed==2,"Campaign redelivery confirms its saved receipt without granting a hot-updated reward.");
                sessionEntry.EnterStage(28);
                sessionEntry.UseNoAdvertsPromotion(DealDefinition(74,"tidyroom.noadsbundle4",777));
                sessionEntry.UseNoAdvertsPaymentStatus(new LxHdCode.ServerProtocol.NoAdvertsFeaturedDealRecord{FeaturedDealId=74,CheckPurchased=true});
                InvokeSession("RestoreOrders");break;
            case 4:
                Assert(dealRepository.Verification?.SpecialOfferId==74 && sessionEntry.AdvanceEntryEntry.coins==1321,"Backend-purchased status restores only the entitlement while the actual receipt still uses its original campaign ID.");
                dealRepository.Verified(true);break;
            case 5:
                Assert(sessionEntry.AdvanceEntryEntry.coins==1321 && sessionEntry.AdvanceEntryEntry.bonuses.freezer==2 && dealRepository.Confirmed==3 && sessionEntry.AdvanceEntryEntry.purchaseTransactions.Contains("offer-restore"),
                    "Store restore after a backend purchase does not replay the campaign's bonus inventory.");
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry));sessionEntry.EnterStage(28,savedEntry);
                typeof(ChamberSession).GetField("noAdvertsStorage",InternalInstance).SetValue(sessionEntry,null);
                Assert(sessionEntry.PresentNoAdvertsPromotion.id==74 && sessionEntry.PresentNoAdvertsPromotion.purchased && sessionEntry.NoAdvertsCampaigns.Count==2,
                    "The actual JSON round save and lazy load retain current and historical campaign definitions across room changes.");
                dealCarrier=new DealCarrier();var agent=new BackendAgent(dealCarrier);checkpointClients.Add(agent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery{DeviceIdEntry="offer-fixture",RevisionEntryEntry="86"});break;
            case 6:
                checkpointMission.GetAwaiter().GetResult();dealFetch=sessionEntry.RenewFeaturedDealsAsync();break;
            case 7:
                Assert(dealFetch.GetAwaiter().GetResult() && dealCarrier.RequestedIdsEntry.SequenceEqual(new long[]{75}) && sessionEntry.PresentNoAdvertsPromotion.id==75,
                    "One controlled fetch sends the original active-offers command then the selected ID to the typed user-state command.");
                dealCarrier.Hold=true;dealCarrier.Requested=false;dealFetch=sessionEntry.RenewFeaturedDealsAsync();break;
            case 8:
                oldDealFetch=dealFetch;dealCarrier.Hold=false;dealFetch=sessionEntry.RenewFeaturedDealsAsync();break;
            case 9:
                Assert(dealFetch.GetAwaiter().GetResult() && sessionEntry.PresentNoAdvertsPromotion.id==75,"A newer two-command offer refresh completes while the older user-state response is held.");
                dealCarrier.Release.SetResult(true);break;
            case 10:
                bool supersededEntry=false;try{oldDealFetch.GetAwaiter().GetResult();}catch(OperationCanceledException){supersededEntry=true;}
                Assert(supersededEntry && sessionEntry.PresentNoAdvertsPromotion.id==75 && sessionEntry.NoAdvertsCampaigns.All(entryEntryEntry=>entryEntryEntry.id!=76),
                    "Newest-command cancellation cannot commit the superseded pipeline's already-fetched definition from its failure branch.");
                dealCarrier.Release=new TaskCompletionSource<bool>();dealCarrier.Hold=true;dealCarrier.Requested=false;dealFetch=sessionEntry.RenewFeaturedDealsAsync();break;
            case 11:
                sessionEntry.BackendEntry=null;dealCarrier.Release.SetResult(true);break;
            case 12:
                Assert(!dealFetch.GetAwaiter().GetResult() && sessionEntry.PresentNoAdvertsPromotion.id==75 && sessionEntry.NoAdvertsCampaigns.All(entryEntryEntry=>entryEntryEntry.id!=76),
                    "A replaced backend cannot apply a late campaign definition or user-state response.");
                Assert(issuesEntry.Count==0,"Configured NoAds parsing, captured purchase, backend/store restore, persistence and controlled fetch captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: native default/window/currency/disable rules, one configured purchase with a hot update, entitlement-only restore and controlled fetch/newest/stale boundaries. Original store cancellation/failure and general provider suites reused; no actual transaction, ad, server connection, level replay or APK.");FinishEntryEntry(0);break;
        }
    }
}

}
