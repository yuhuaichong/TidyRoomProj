using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool Snapshot=>SessionState.GetBool(Session+".Snapshot",false);
    static bool SnapshotFailure=>SessionState.GetBool(Session+".SnapshotFailure",false);
    static string snapshotBefore;
    static Task<bool> snapshotTask;
    static SnapshotTransport snapshotTransport;
    static readonly List<ServerClient> snapshotClients=new List<ServerClient>();
    static long snapshotNow;
    sealed class SnapshotTransport:HttpMessageHandler
    {
        public bool Hold,SyncRequested,InvalidInventory;
        public readonly TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        public readonly List<RequestAction> Actions=new List<RequestAction>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            var request=Request.Parser.ParseFrom(await message.Content.ReadAsByteArrayAsync());Actions.Add(request.Action);
            IMessage payload;
            if(request.Action==RequestAction.Login)payload=new LoginResponse{Token="fixture-access",SessionToken="fixture-session",UserId=7123,
                Username="CloudUser",Region="QA",SyncNeeded=true,Profile=new TidyRoom.ServerProtocol.Profile{Avatar="Jones",NameChangeCount=2}};
            else if(request.Action==RequestAction.SyncData)
            {
                SyncRequested=true;if(Hold)await Release.Task;
                token.ThrowIfCancellationRequested();var sync=SnapshotPayload();sync.Level=10;sync.Pairs.Clear();
                if(InvalidInventory)sync.Inventory.Coins=long.MaxValue;payload=sync;
            }
            else if(request.Action==RequestAction.LoginHandshake)payload=new LoginHandshakeResponse();
            else throw new InvalidOperationException("Unexpected command in controlled snapshot fixture.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new Response{Result=ResponseResult.Success,Payload=Any.Pack(payload)}.ToByteArray())};
        }
    }
    [MenuItem("Tidy Room/Verify Server Snapshot Application")]
    static void RunSnapshot(){SessionState.SetBool(Session+".Snapshot",true);Run();}
    [MenuItem("Tidy Room/Verify Snapshot Session Failures")]
    static void RunSnapshotFailure(){SessionState.SetBool(Session+".SnapshotFailure",true);RunSnapshot();}
    static SyncDataResponse SnapshotPayload()
    {
        var result=new SyncDataResponse{Level=201,FirstTryWinCount=12,Inventory=new Inventory{Coins=50,Lives=4,LastLifeTimerStartTime=snapshotNow,
            BoosterFreezer=2,BoosterHammer=3,BoosterWand=4,BoosterBrush=5,InfiniteFreezerEndTime=snapshotNow+500,
            InfiniteHammerEndTime=snapshotNow+600,InfiniteWandEndTime=snapshotNow+700,InfiniteBrushEndTime=snapshotNow+800,
            InfiniteLivesEndTime=snapshotNow+900},AdStats=new AdStats{UpdatedAt=100}};
        result.Pairs.Add(new KVP{Key="CurrentRound",Value="3"});result.Pairs.Add(new KVP{Key="CloudFlag",Value="native-value"});
        result.Purchases.Add(new PurchaseData{ProductId="tidyroom.shopbundle0",Cents=699});
        result.AdStats.Placements["fixture"]=new AdPlacementStats{Shown=3,Rewarded=2,RevenueUsd=.25};
        return result;
    }
    static void CheckSnapshotRules()
    {
        snapshotNow=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var original=new RoomProgress{level=8,coins=1000,username="Local",nameChangeCount=4,
            server=new RoomServerData{pairs=new List<RoomServerPair>{new RoomServerPair{key="LocalFlag",value="keep"}}}};
        var login=new LoginResponse{UserId=7123,Username="CloudUser",SyncNeeded=true,Profile=new TidyRoom.ServerProtocol.Profile{Avatar="Jones",NameChangeCount=2}};
        var sync=SnapshotPayload();string before=JsonUtility.ToJson(original);
        var merged=RoomServerSnapshot.Merge(original,login,sync,key=>key=="tidyroom.shopbundle0");
        Require(merged.level==203 && RoomServerSnapshot.SignedLevel(merged.level)==-3,"Native CurrentRound and signed level map correctly into the editable continuous level number.");
        Require(merged.coins==50 && merged.lives==4 && merged.lifeTick==snapshotNow && merged.bonuses.brush==5 &&
            merged.bonuses.infiniteFreezerEndUtc==snapshotNow+500 && merged.bonuses.infiniteLivesEndUtc==snapshotNow+900,
            "Cloud inventory and all life/booster times replace local amounts, including a smaller coin balance.");
        Require(merged.nameChangeCount==4 && merged.avatar=="Jones" && merged.username=="CloudUser" && merged.firstTryWinCount==12,
            "Profile merge preserves the native monotonic name-change count and applies cloud avatar, name and first-try count.");
        Require(merged.noAds && merged.server.purchases.Single().count==1 && merged.server.pairs.Any(pair=>pair.key=="LocalFlag") &&
            SyncDataResponse.Parser.ParseFrom(Convert.FromBase64String(merged.server.syncProto)).Equals(sync),
            "Known no-ads entitlement, merged keys and the complete typed sync payload survive save serialization.");
        var localStats=AdStats.Parser.ParseFrom(Convert.FromBase64String(merged.server.adStatsProto));localStats.Placements["fixture"].Shown=9;
        merged.server.adStatsProto=Convert.ToBase64String(localStats.ToByteArray());
        var repeated=RoomServerSnapshot.Merge(merged,login,sync,key=>true);
        Require(repeated.coins==50 && repeated.server.purchases.Single().count==1 &&
            AdStats.Parser.ParseFrom(Convert.FromBase64String(repeated.server.adStatsProto)).Placements["fixture"].Shown==9,
            "Repeated cloud snapshots do not grant purchases again or decrease cumulative ad statistics.");
        sync.Level=30;sync.Pairs[0].Value="7";
        Require(RoomServerSnapshot.Merge(original,login,sync).level==36,"The native old-campaign migration adds the round offset before the 200-level boundary.");
        sync.Inventory.Coins=long.MaxValue;
        try{RoomServerSnapshot.Merge(original,login,sync);throw new InvalidOperationException("Invalid cloud amount accepted.");}catch(ArgumentOutOfRangeException){}
        Require(JsonUtility.ToJson(original)==before,"An invalid inventory fails before changing any current save field.");
        try{RoomServerSnapshot.Merge(original,login,null);throw new InvalidOperationException("Missing required sync accepted.");}catch(ArgumentException){}
        report.Add("A required but missing sync response cannot commit a partial login snapshot.");
    }
    static void DisposeSnapshot()
    {
        if(HintConfigCheck)DisposeHintConfig();
        configTransport?.Release.TrySetResult(true);
        backfillTransport?.Release.TrySetResult(true);
        snapshotTransport?.Release.TrySetResult(true);foreach(var client in snapshotClients)client.Dispose();snapshotClients.Clear();
    }
    static void TickSnapshot()
    {
        if(RemoteConfigCheck){TickRemoteConfig();return;}
        if(AvatarBackfill){TickBackfill();return;}
        if(SnapshotFailure){TickSnapshotFailure();return;}
        if((step==1 || step==4) && !snapshotTask.IsCompleted)return;
        if(step==3 && !snapshotTransport.SyncRequested)return;
        if(EditorApplication.timeSinceStartup<wait)return;
        switch(step++)
        {
            case 0:
                CheckSnapshotRules();snapshotTransport=new SnapshotTransport();
                var client=new ServerClient(snapshotTransport);snapshotClients.Add(client);
                snapshotTask=game.StartBackendSessionAsync(client,new LoginRequest{DeviceId="fixture-device",Version="86"});break;
            case 1:
                Require(snapshotTask.GetAwaiter().GetResult() && game.OnlineSession.Ready && game.IsHome && game.LevelNumber==10 && game.Progress.coins==50 &&
                    game.Progress.lives==4 && !game.Progress.lifeReserved,"A controlled login/sync/handshake applies its cloud save and opens the synchronized home without charging a life.");
                Require(snapshotTransport.Actions.SequenceEqual(new[]{RequestAction.Login,RequestAction.SyncData,RequestAction.LoginHandshake}),
                    "Only the required three-command session path was exercised, without production network access.");
                var saved=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(Save));
                Require(saved.server.userId==7123 && saved.server.syncProto==game.Progress.server.syncProto && saved.coins==50,
                    "The runtime bridge persists the same synchronized data it displays.");
                Capture("unity-controlled-cloud-snapshot");wait=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                snapshotTransport=new SnapshotTransport{Hold=true};var staleClient=new ServerClient(snapshotTransport);snapshotClients.Add(staleClient);
                snapshotTask=game.StartBackendSessionAsync(staleClient,new LoginRequest{DeviceId="old-fixture",Version="86"});break;
            case 3:
                game.Backend=null;game.Progress.coins=73;snapshotTransport.Release.SetResult(true);break;
            case 4:
                Require(!snapshotTask.GetAwaiter().GetResult() && game.Progress.coins==73 && game.OnlineSession==null,
                    "Replacing the backend discards a late cloud response instead of rolling back current progress.");
                game.OpenLevel(11);
                Require(game.Progress.server.userId==7123 && game.Progress.firstTryWinCount==12 && game.Progress.bonuses.infiniteHammerEndUtc==snapshotNow+600,
                    "Normal room changes retain the new server metadata, first-try count and booster expiry times.");
                Require(errors.Count==0,"The isolated snapshot application and callback cleanup captured zero runtime errors.");
                report.Add("Scope: pure merge boundaries plus one live home application and one stale callback. Existing transport, profile, level and platform checks reused. No APK build or live service connection.");
                Finish(0);break;
        }
    }
    static void TickSnapshotFailure()
    {
        if(step==1 && !snapshotTask.IsCompleted)return;
        switch(step++)
        {
            case 0:
                snapshotNow=DateTimeOffset.UtcNow.ToUnixTimeSeconds();snapshotTransport=new SnapshotTransport{InvalidInventory=true};
                var client=new ServerClient(snapshotTransport);snapshotClients.Add(client);snapshotBefore=JsonUtility.ToJson(game.Progress);
                using(var cancelled=new CancellationTokenSource())
                {
                    cancelled.Cancel();var early=game.StartBackendSessionAsync(client,new LoginRequest(),cancelled.Token);
                    try{early.GetAwaiter().GetResult();throw new InvalidOperationException("Cancellation accepted.");}catch(OperationCanceledException){}
                }
                Require(snapshotTransport.Actions.Count==0 && game.Backend==null,"An already-cancelled bootstrap leaves the backend unchanged and sends nothing.");
                snapshotTask=game.StartBackendSessionAsync(client,new LoginRequest{DeviceId="invalid-fixture",Version="86"});break;
            case 1:
                try{snapshotTask.GetAwaiter().GetResult();throw new InvalidOperationException("Invalid snapshot accepted.");}catch(ArgumentOutOfRangeException){}
                Require(game.Backend==null && game.OnlineSession==null && JsonUtility.ToJson(game.Progress)==snapshotBefore,
                    "A malformed synchronized inventory clears the failed session without changing the current save.");
                Require(errors.Count==0,"The new failure cleanup branch captured zero runtime errors.");
                report.Add("Scope: only already-cancelled bootstrap and post-handshake invalid inventory; previous successful snapshot and stale-callback evidence reused.");Finish(0);break;
        }
    }
}
