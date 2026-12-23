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
using LxHdCode;
using LxHdCode.ServerProtocol;
using UnityEditor;
using UnityEngine;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool Checkpoint=>SessionState.GetBool(Connection+".Snapshot",false);
    static bool CheckpointLoss=>SessionState.GetBool(Connection+".SnapshotFailure",false);
    static string checkpointEarlier;
    static Task<bool> checkpointMission;
    static CheckpointCarrier checkpointCarrier;
    static readonly List<BackendAgent> checkpointClients=new List<BackendAgent>();
    static long checkpointNow;
    sealed class CheckpointCarrier:HttpMessageHandler
    {
        public bool Hold,SyncRequested,InvalidInventory;
        public readonly TaskCompletionSource<bool> Free=new TaskCompletionSource<bool>();
        public readonly List<QueryAction> ActionsEntry=new List<QueryAction>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage notification,CancellationToken credential)
        {
            var query=Query.Reader.ParseFrom(await notification.Content.ReadAsByteArrayAsync());ActionsEntry.Add(query.ActionEntry);
            IMessage contentsEntry;
            if(query.ActionEntry==QueryAction.SignIn)contentsEntry=new SignInReply{Credential="fixture-access",ConnectionCredential="fixture-session",PlayerId=7123,
                DisplayName="CloudUser",Zone="QA",ReconcileNeeded=true,Identity=new LxHdCode.ServerProtocol.Identity{Portrait="Jones",TitleChangeTotal=2}};
            else if(query.ActionEntry==QueryAction.ReconcileRecord)
            {
                SyncRequested=true;if(Hold)await Free.Task;
                credential.ThrowIfCancellationRequested();var reconcile=CheckpointContents();reconcile.StageEntry=10;reconcile.PairsEntry.Clear();
                if(InvalidInventory)reconcile.Stock.Tokens=long.MaxValue;contentsEntry=reconcile;
            }
            else if(query.ActionEntry==QueryAction.SignInHandshake)contentsEntry=new SignInHandshakeReply();
            else throw new InvalidOperationException("Unexpected command in controlled snapshot fixture.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry)}.ToByteArray())};
        }
    }
    [MenuItem("Tidy Room/Verify Server Snapshot Application")]
    static void RunCheckpoint(){SessionState.SetBool(Connection+".Snapshot",true);RunEntryEntry();}
    [MenuItem("Tidy Room/Verify Snapshot Session Failures")]
    static void RunCheckpointLoss(){SessionState.SetBool(Connection+".SnapshotFailure",true);RunCheckpoint();}
    static ReconcileRecordReply CheckpointContents()
    {
        var outcomeEntry=new ReconcileRecordReply{StageEntry=201,EarliestAttemptVictoryTotal=12,Stock=new Stock{Tokens=50,Hearts=4,LatestHeartClockBeginMoment=checkpointNow,
            BoosterFreezerEntry=2,BoosterHammerEntry=3,BoosterWandEntry=4,BoosterBrushEntry=5,InfiniteFreezerEndMoment=checkpointNow+500,
            InfiniteHammerEndMoment=checkpointNow+600,InfiniteWandEndMoment=checkpointNow+700,InfiniteBrushEndMoment=checkpointNow+800,
            InfiniteHeartsEndMoment=checkpointNow+900},AdvertStats=new AdvertStats{UpdatedOn=100}};
        outcomeEntry.PairsEntry.Add(new KeyValues{Code="CurrentRound",EntryEntryEntry="3"});outcomeEntry.PairsEntry.Add(new KeyValues{Code="CloudFlag",EntryEntryEntry="native-value"});
        outcomeEntry.OrdersEntry.Add(new PaymentRecord{ProductIdEntry="tidyroom.shopbundle0",CentsEntry=699});
        outcomeEntry.AdvertStats.PlacementsEntry["fixture"]=new AdvertSlotStats{ShownEntry=3,Incentivized=2,RevenueUsdEntry=.25};
        return outcomeEntry;
    }
    static void InspectCheckpointCriteria()
    {
        checkpointNow=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var initialEntryEntry=new ChamberAdvance{level=8,coins=1000,username="Local",nameChangeCount=4,
            server=new ChamberBackendRecord{pairs=new List<ChamberBackendPair>{new ChamberBackendPair{key="LocalFlag",value="keep"}}}};
        var signIn=new SignInReply{PlayerId=7123,DisplayName="CloudUser",ReconcileNeeded=true,Identity=new LxHdCode.ServerProtocol.Identity{Portrait="Jones",TitleChangeTotal=2}};
        var reconcile=CheckpointContents();string earlier=JsonUtility.ToJson(initialEntryEntry);
        var mergedEntry=ChamberBackendCheckpoint.Combine(initialEntryEntry,signIn,reconcile,codeEntry=>codeEntry=="tidyroom.shopbundle0");
        Assert(mergedEntry.level==203 && ChamberBackendCheckpoint.SignedStage(mergedEntry.level)==-3,"Native CurrentRound and signed level map correctly into the editable continuous level number.");
        Assert(mergedEntry.coins==50 && mergedEntry.lives==4 && mergedEntry.lifeTick==checkpointNow && mergedEntry.bonuses.brush==5 &&
            mergedEntry.bonuses.infiniteFreezerEndUtc==checkpointNow+500 && mergedEntry.bonuses.infiniteLivesEndUtc==checkpointNow+900,
            "Cloud inventory and all life/booster times replace local amounts, including a smaller coin balance.");
        Assert(mergedEntry.nameChangeCount==4 && mergedEntry.avatar=="Jones" && mergedEntry.username=="CloudUser" && mergedEntry.firstTryWinCount==12,
            "Profile merge preserves the native monotonic name-change count and applies cloud avatar, name and first-try count.");
        Assert(mergedEntry.noAds && mergedEntry.server.purchases.Single().count==1 && mergedEntry.server.pairs.Any(pairEntryEntry=>pairEntryEntry.key=="LocalFlag") &&
            ReconcileRecordReply.Reader.ParseFrom(Convert.FromBase64String(mergedEntry.server.syncProto)).Equals(reconcile),
            "Known no-ads entitlement, merged keys and the complete typed sync payload survive save serialization.");
        var deviceStats=AdvertStats.Reader.ParseFrom(Convert.FromBase64String(mergedEntry.server.adStatsProto));deviceStats.PlacementsEntry["fixture"].ShownEntry=9;
        mergedEntry.server.adStatsProto=Convert.ToBase64String(deviceStats.ToByteArray());
        var recurring=ChamberBackendCheckpoint.Combine(mergedEntry,signIn,reconcile,codeEntry=>true);
        Assert(recurring.coins==50 && recurring.server.purchases.Single().count==1 &&
            AdvertStats.Reader.ParseFrom(Convert.FromBase64String(recurring.server.adStatsProto)).PlacementsEntry["fixture"].ShownEntry==9,
            "Repeated cloud snapshots do not grant purchases again or decrease cumulative ad statistics.");
        reconcile.StageEntry=30;reconcile.PairsEntry[0].EntryEntryEntry="7";
        Assert(ChamberBackendCheckpoint.Combine(initialEntryEntry,signIn,reconcile).level==36,"The native old-campaign migration adds the round offset before the 200-level boundary.");
        reconcile.Stock.Tokens=long.MaxValue;
        try{ChamberBackendCheckpoint.Combine(initialEntryEntry,signIn,reconcile);throw new InvalidOperationException("Invalid cloud amount accepted.");}catch(ArgumentOutOfRangeException){}
        Assert(JsonUtility.ToJson(initialEntryEntry)==earlier,"An invalid inventory fails before changing any current save field.");
        try{ChamberBackendCheckpoint.Combine(initialEntryEntry,signIn,null);throw new InvalidOperationException("Missing required sync accepted.");}catch(ArgumentException){}
        summaryEntryEntry.Add("A required but missing sync response cannot commit a partial login snapshot.");
    }
    static void DisposeCheckpoint()
    {
        if(ClueSettingsInspect)DisposeClueSettings();
        settingsCarrier?.Release.TrySetResult(true);
        fillCarrier?.Release.TrySetResult(true);
        checkpointCarrier?.Free.TrySetResult(true);foreach(var agent in checkpointClients)agent.Dispose();checkpointClients.Clear();
    }
    static void PulseCheckpoint()
    {
        if(OnlineSettingsInspect){PulseOnlineSettings();return;}
        if(PortraitFill){PulseFill();return;}
        if(CheckpointLoss){PulseCheckpointLoss();return;}
        if((phaseEntryEntry==1 || phaseEntryEntry==4) && !checkpointMission.IsCompleted)return;
        if(phaseEntryEntry==3 && !checkpointCarrier.SyncRequested)return;
        if(EditorApplication.timeSinceStartup<waitEntry)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                InspectCheckpointCriteria();checkpointCarrier=new CheckpointCarrier();
                var agent=new BackendAgent(checkpointCarrier);checkpointClients.Add(agent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery{DeviceIdEntry="fixture-device",RevisionEntryEntry="86"});break;
            case 1:
                Assert(checkpointMission.GetAwaiter().GetResult() && sessionEntry.OnlineConnection.Prepared && sessionEntry.CheckHome && sessionEntry.StageOrdinal==10 && sessionEntry.AdvanceEntryEntry.coins==50 &&
                    sessionEntry.AdvanceEntryEntry.lives==4 && !sessionEntry.AdvanceEntryEntry.lifeReserved,"A controlled login/sync/handshake applies its cloud save and opens the synchronized home without charging a life.");
                Assert(checkpointCarrier.ActionsEntry.SequenceEqual(new[]{QueryAction.SignIn,QueryAction.ReconcileRecord,QueryAction.SignInHandshake}),
                    "Only the required three-command session path was exercised, without production network access.");
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(PersistEntry));
                Assert(savedEntry.server.userId==7123 && savedEntry.server.syncProto==sessionEntry.AdvanceEntryEntry.server.syncProto && savedEntry.coins==50,
                    "The runtime bridge persists the same synchronized data it displays.");
                CaptureEntry("unity-controlled-cloud-snapshot");waitEntry=EditorApplication.timeSinceStartup+.1;break;
            case 2:
                checkpointCarrier=new CheckpointCarrier{Hold=true};var staleAgent=new BackendAgent(checkpointCarrier);checkpointClients.Add(staleAgent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(staleAgent,new SignInQuery{DeviceIdEntry="old-fixture",RevisionEntryEntry="86"});break;
            case 3:
                sessionEntry.BackendEntry=null;sessionEntry.AdvanceEntryEntry.coins=73;checkpointCarrier.Free.SetResult(true);break;
            case 4:
                Assert(!checkpointMission.GetAwaiter().GetResult() && sessionEntry.AdvanceEntryEntry.coins==73 && sessionEntry.OnlineConnection==null,
                    "Replacing the backend discards a late cloud response instead of rolling back current progress.");
                sessionEntry.EnterStage(11);
                Assert(sessionEntry.AdvanceEntryEntry.server.userId==7123 && sessionEntry.AdvanceEntryEntry.firstTryWinCount==12 && sessionEntry.AdvanceEntryEntry.bonuses.infiniteHammerEndUtc==checkpointNow+600,
                    "Normal room changes retain the new server metadata, first-try count and booster expiry times.");
                Assert(issuesEntry.Count==0,"The isolated snapshot application and callback cleanup captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: pure merge boundaries plus one live home application and one stale callback. Existing transport, profile, level and platform checks reused. No APK build or live service connection.");
                FinishEntryEntry(0);break;
        }
    }
    static void PulseCheckpointLoss()
    {
        if(phaseEntryEntry==1 && !checkpointMission.IsCompleted)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                checkpointNow=DateTimeOffset.UtcNow.ToUnixTimeSeconds();checkpointCarrier=new CheckpointCarrier{InvalidInventory=true};
                var agent=new BackendAgent(checkpointCarrier);checkpointClients.Add(agent);checkpointEarlier=JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry);
                using(var cancelledEntry=new CancellationTokenSource())
                {
                    cancelledEntry.Cancel();var earlyEntry=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery(),cancelledEntry.Token);
                    try{earlyEntry.GetAwaiter().GetResult();throw new InvalidOperationException("Cancellation accepted.");}catch(OperationCanceledException){}
                }
                Assert(checkpointCarrier.ActionsEntry.Count==0 && sessionEntry.BackendEntry==null,"An already-cancelled bootstrap leaves the backend unchanged and sends nothing.");
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery{DeviceIdEntry="invalid-fixture",RevisionEntryEntry="86"});break;
            case 1:
                try{checkpointMission.GetAwaiter().GetResult();throw new InvalidOperationException("Invalid snapshot accepted.");}catch(ArgumentOutOfRangeException){}
                Assert(sessionEntry.BackendEntry==null && sessionEntry.OnlineConnection==null && JsonUtility.ToJson(sessionEntry.AdvanceEntryEntry)==checkpointEarlier,
                    "A malformed synchronized inventory clears the failed session without changing the current save.");
                Assert(issuesEntry.Count==0,"The new failure cleanup branch captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: only already-cancelled bootstrap and post-handshake invalid inventory; previous successful snapshot and stale-callback evidence reused.");FinishEntryEntry(0);break;
        }
    }
}

}
