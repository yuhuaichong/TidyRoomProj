using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Any=Google.Protobuf.WellKnownTypes.Any;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool NoAdsCampaignCheck=>SessionState.GetBool(Session+".NoAdsCampaign",false);
    [Serializable] sealed class NoAdsSettings {public string OfferId,PriceText;public RoomOfferReward[] Rewards;}
    static SpecialOffer OfferDefinition(long id,string product,int coins)=>new SpecialOffer
    {
        SpecialOfferId=id,SpecialOfferType=SpecialOfferType.NoAds,StartTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-30,
        EndTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+3600,
        Config=JsonUtility.ToJson(new NoAdsSettings{OfferId=product,PriceText="$4.99",Rewards=new[]{
            new RoomOfferReward{Type="Coins",Amount=coins},new RoomOfferReward{Type="BoosterFreezer",Amount=2},
            new RoomOfferReward{Type="BoosterHammer",Amount=3},new RoomOfferReward{Type="BoosterWand",Amount=4},
            new RoomOfferReward{Type="BoosterBrush",Amount=5},new RoomOfferReward{Type="InfiniteLives",Amount=15},
            new RoomOfferReward{Type="InfiniteFreezer",Amount=7}}})
    };
    sealed class OfferStore:IPurchaseProvider,IPurchaseVerifier
    {
        public PurchaseRequest Request;public PurchaseResult Verification;
        public Action<PurchaseResult> Complete;public Action<bool> Verified;
        public int Calls,Confirmed;
        public void Purchase(PurchaseRequest request,Action<PurchaseResult> completed){Request=request;Complete=completed;Calls++;}
        public void Verify(PurchaseResult result,Action<bool> completed){Verification=result;Verified=completed;}
        public void Confirm(PurchaseResult result){Confirmed++;}
        public void Restore(Action<PurchaseResult> purchase,Action<bool> completed){purchase(Receipt("tidyroom.noadsbundle4","offer-restore",74));completed(true);}
        public static PurchaseResult Receipt(string product,string transaction,long id=0)=>new PurchaseResult{
            Outcome=PurchaseOutcome.Purchased,ProductId=product,TransactionId=transaction,Receipt="controlled-offer-fixture",PriceCents=499,Currency="USD",SpecialOfferId=id};
    }
    sealed class OfferTransport:HttpMessageHandler
    {
        public bool Hold,Requested;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        public readonly List<long> RequestedIds=new List<long>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken cancellation)
        {
            var request=Request.Parser.ParseFrom(await message.Content.ReadAsByteArrayAsync());IMessage payload;
            if(request.Action==RequestAction.Login)payload=new LoginResponse{Token="offer-fixture",UserId=7123,Region="QA",Username="OfferUser",Profile=new TidyRoom.ServerProtocol.Profile{Avatar="Jones"}};
            else if(request.Action==RequestAction.LoginHandshake)payload=new LoginHandshakeResponse();
            else if(request.Action==RequestAction.GetActiveSpecialOffers)
            {
                var active=new GetActiveSpecialOffersResponse();active.ActiveSpecialOffers.Add(OfferDefinition(Hold?76:75,"tidyroom.noadsbundle5",111));payload=active;
            }
            else if(request.Action==RequestAction.GetUserSpecialOfferData)
            {
                long id=request.Payload.Unpack<GetUserSpecialOfferDataRequest>().SpecialOfferIds.Single();RequestedIds.Add(id);Requested=true;
                if(Hold)await Release.Task;cancellation.ThrowIfCancellationRequested();
                payload=new GetUserSpecialOfferDataResponse{NoAds=new TidyRoom.ServerProtocol.NoAdsSpecialOfferData{SpecialOfferId=id}};
            }
            else throw new InvalidOperationException("Unexpected offer fixture request.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new Response{Result=ResponseResult.Success,Payload=Any.Pack(payload)}.ToByteArray())};
        }
    }
    static OfferStore offerStore;static OfferTransport offerTransport;static Task<bool> offerFetch,oldOfferFetch;
    static long offerBeforeTime;
    [MenuItem("Tidy Room/Verify NoAds Campaign")]
    static void RunNoAdsCampaign(){SessionState.SetBool(Session+".NoAdsCampaign",true);RunRemoteConfig();}
    static void TickNoAdsCampaign()
    {
        if(step==6 && !snapshotTask.IsCompleted || (step==7 || step==9 || step==12) && !offerFetch.IsCompleted ||
            step==10 && !oldOfferFetch.IsCompleted || (step==8 || step==11) && !offerTransport.Requested)return;
        switch(step++)
        {
            case 0:
                var fallback=RoomNoAdsCampaign.Parse(new SpecialOffer{SpecialOfferType=SpecialOfferType.NoAds,IsPermanent=true});
                Require(fallback.productId=="tidyroom.noadsoffer1" && fallback.priceText=="$7.99" && fallback.rewards.Count==0 && fallback.BuildAmounts()[8]==1,
                    "The original default is the named $7.99 NoAds product, an empty reward array and one NoAds entitlement, not guessed bundle contents.");
                var boundary=new RoomNoAdsCampaign{start=10,end=20};
                Require(!boundary.IsActive(10) && boundary.IsActive(11) && !boundary.IsActive(20) && !boundary.IsExpired(20) && boundary.IsExpired(21),
                    "The campaign window is strict at both ends and expiration is strictly after EndTime, matching the native methods.");
                game.OpenLevel(27);game.Progress.coins=1000;game.Progress.server??=new RoomServerData();
                game.Progress.server.installTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-86400;
                game.ApplyNoAdsCampaign(OfferDefinition(73,"tidyroom.noadsbundle3",321));
                Require(game.CanOfferNoAds,"The configured campaign respects the original interstitial-level and install-age eligibility.");
                Require((bool)InvokeGame("ServerProductGrantsNoAds","tidyroom.noadsoffer1") && (bool)InvokeGame("ServerProductGrantsNoAds","tidyroom.noadsbundle3") &&
                    !(bool)InvokeGame("ServerProductGrantsNoAds","tidyroom.noadsbundle6"),
                    "Purchase-history sync recognizes the native default and registered campaign entitlement without guessing an unconfigured SKU's bonuses.");
                var invalid=OfferDefinition(99,"tidyroom.noadsbundle6",999);invalid.Config="{\"Rewards\":[{\"Type\":\"coins\",\"Amount\":1}]}";
                bool rejected=false;try{game.ApplyNoAdsCampaign(invalid);}catch(ArgumentException){rejected=true;}
                Require(rejected && game.CurrentNoAdsCampaign.id==73,"Invalid case-sensitive reward types fail before changing the cached active offer.");
                game.ApplyNoAdsCampaign(new SpecialOffer{SpecialOfferId=73,SpecialOfferType=SpecialOfferType.NoAds,IsDisabled=true,Config="unused-invalid-config"});
                Require(game.CurrentNoAdsCampaign==null && game.NoAdsCampaigns.Single().rewards[0].Amount==321,
                    "A native disable instruction bypasses unused config parsing, hides the offer and retains its archived receipt definition.");
                game.ApplyNoAdsCampaign(OfferDefinition(73,"tidyroom.noadsbundle3",321));
                offerStore=new OfferStore();game.PurchaseProvider=offerStore;game.PurchaseVerifier=offerStore;
                Require(game.PurchaseCurrentNoAdsCampaign("ControlledCampaign"),"The explicit eligible purchase entry starts its configured product.");
                game.PurchaseProduct("tidyroom.coinoffer1","duplicate-public-call");
                Require(offerStore.Calls==1 && offerStore.Request.SpecialOfferId==73 && offerStore.Request.ProductId=="tidyroom.noadsbundle3",
                    "The request carries the actual campaign ID and the shared public entry suppresses a concurrent purchase.");
                game.ApplyNoAdsCampaign(OfferDefinition(73,"tidyroom.noadsbundle3",9999));
                offerBeforeTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds();offerStore.Complete(OfferStore.Receipt("tidyroom.noadsbundle3","offer-first"));break;
            case 1:
                Require(offerStore.Verification?.SpecialOfferId==73 && game.Progress.coins==1000 && !game.Progress.noAds,
                    "The earned transaction enters verification with the captured campaign ID and grants nothing before acceptance.");
                offerStore.Verified(true);break;
            case 2:
                var bonus=game.Progress.bonuses;
                Require(game.Progress.coins==1321 && game.Progress.noAds && bonus.freezer==2 && bonus.hammer==3 && bonus.wand==4 && bonus.brush==5 &&
                    Math.Abs(bonus.infiniteLivesEndUtc-(offerBeforeTime+900))<3 && Math.Abs(bonus.infiniteFreezerEndUtc-(offerBeforeTime+420))<3,
                    "Verification grants the captured 321 coins, four independent booster counts, minute-based durations and NoAds despite the newer 9999 config.");
                Require(game.CurrentNoAdsCampaign.purchased && !game.CanOfferNoAds && offerStore.Confirmed==1 && game.Progress.purchaseTransactions.Contains("offer-first"),
                    "Entitlements, the purchased campaign and the transaction are saved before confirming the store order.");
                offerStore.Complete(OfferStore.Receipt("tidyroom.noadsbundle3","offer-first"));break;
            case 3:
                Require(game.Progress.coins==1321 && offerStore.Confirmed==2,"Campaign redelivery confirms its saved receipt without granting a hot-updated reward.");
                game.OpenLevel(28);
                game.ApplyNoAdsCampaign(OfferDefinition(74,"tidyroom.noadsbundle4",777));
                game.ApplyNoAdsPurchaseState(new TidyRoom.ServerProtocol.NoAdsSpecialOfferData{SpecialOfferId=74,IsPurchased=true});
                InvokeGame("RestorePurchases");break;
            case 4:
                Require(offerStore.Verification?.SpecialOfferId==74 && game.Progress.coins==1321,"Backend-purchased status restores only the entitlement while the actual receipt still uses its original campaign ID.");
                offerStore.Verified(true);break;
            case 5:
                Require(game.Progress.coins==1321 && game.Progress.bonuses.freezer==2 && offerStore.Confirmed==3 && game.Progress.purchaseTransactions.Contains("offer-restore"),
                    "Store restore after a backend purchase does not replay the campaign's bonus inventory.");
                var saved=JsonUtility.FromJson<RoomProgress>(JsonUtility.ToJson(game.Progress));game.OpenLevel(28,saved);
                typeof(RoomGame).GetField("noAdsCache",PrivateInstance).SetValue(game,null);
                Require(game.CurrentNoAdsCampaign.id==74 && game.CurrentNoAdsCampaign.purchased && game.NoAdsCampaigns.Count==2,
                    "The actual JSON round save and lazy load retain current and historical campaign definitions across room changes.");
                offerTransport=new OfferTransport();var client=new ServerClient(offerTransport);snapshotClients.Add(client);
                snapshotTask=game.StartBackendSessionAsync(client,new LoginRequest{DeviceId="offer-fixture",Version="86"});break;
            case 6:
                snapshotTask.GetAwaiter().GetResult();offerFetch=game.RefreshSpecialOffersAsync();break;
            case 7:
                Require(offerFetch.GetAwaiter().GetResult() && offerTransport.RequestedIds.SequenceEqual(new long[]{75}) && game.CurrentNoAdsCampaign.id==75,
                    "One controlled fetch sends the original active-offers command then the selected ID to the typed user-state command.");
                offerTransport.Hold=true;offerTransport.Requested=false;offerFetch=game.RefreshSpecialOffersAsync();break;
            case 8:
                oldOfferFetch=offerFetch;offerTransport.Hold=false;offerFetch=game.RefreshSpecialOffersAsync();break;
            case 9:
                Require(offerFetch.GetAwaiter().GetResult() && game.CurrentNoAdsCampaign.id==75,"A newer two-command offer refresh completes while the older user-state response is held.");
                offerTransport.Release.SetResult(true);break;
            case 10:
                bool superseded=false;try{oldOfferFetch.GetAwaiter().GetResult();}catch(OperationCanceledException){superseded=true;}
                Require(superseded && game.CurrentNoAdsCampaign.id==75 && game.NoAdsCampaigns.All(value=>value.id!=76),
                    "Newest-command cancellation cannot commit the superseded pipeline's already-fetched definition from its failure branch.");
                offerTransport.Release=new TaskCompletionSource<bool>();offerTransport.Hold=true;offerTransport.Requested=false;offerFetch=game.RefreshSpecialOffersAsync();break;
            case 11:
                game.Backend=null;offerTransport.Release.SetResult(true);break;
            case 12:
                Require(!offerFetch.GetAwaiter().GetResult() && game.CurrentNoAdsCampaign.id==75 && game.NoAdsCampaigns.All(value=>value.id!=76),
                    "A replaced backend cannot apply a late campaign definition or user-state response.");
                Require(errors.Count==0,"Configured NoAds parsing, captured purchase, backend/store restore, persistence and controlled fetch captured zero runtime errors.");
                report.Add("Scope: native default/window/currency/disable rules, one configured purchase with a hot update, entitlement-only restore and controlled fetch/newest/stale boundaries. Original store cancellation/failure and general provider suites reused; no actual transaction, ad, server connection, level replay or APK.");Finish(0);break;
        }
    }
}
