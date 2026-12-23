using System;
using System.Collections.Generic;
using System.Globalization;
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
    static bool OnlineSettingsInspect=>SessionState.GetBool(Connection+".RemoteConfig",false);
    static bool SettingsPrizeCheckpoint=>SessionState.GetBool(Connection+".ConfigRewardSnapshot",false);
    static SettingsCarrier settingsCarrier;
    static Task<IReadOnlyList<string>> settingsMission;
    sealed class SettingsCarrier:HttpMessageHandler
    {
        public readonly List<long> VersionsEntry=new List<long>();
        public bool Hold,Requested;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage notification,CancellationToken credential)
        {
            var query=Query.Reader.ParseFrom(await notification.Content.ReadAsByteArrayAsync());IMessage contentsEntry;
            if(query.ActionEntry==QueryAction.SignIn)contentsEntry=new SignInReply{Credential="remote-config-fixture",PlayerId=7123,DisplayName="ConfigUser",Zone="CN",Identity=new LxHdCode.ServerProtocol.Identity{Portrait="Jones"}};
            else if(query.ActionEntry==QueryAction.SignInHandshake)contentsEntry=new SignInHandshakeReply();
            else if(query.ActionEntry==QueryAction.FetchAllOnlineConfigs)
            {
                VersionsEntry.Add(query.Contents.Unpack<FetchAllOnlineConfigsQuery>().RevisionEntryEntry);Requested=true;
                if(Hold)await Release.Task;credential.ThrowIfCancellationRequested();
                var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=Hold?99:7};
                reply.ConfigsEntry.Add(Settings("BaseCoinReward",Hold?"999":"25"));
                reply.ConfigsEntry.Add(Settings("HardLevelCoinRewardMultiplier","4"));
                reply.ConfigsEntry.Add(Settings("EGOPrice1","123"));reply.ConfigsEntry.Add(Settings("TimeEGODuration1","47"));
                reply.ConfigsEntry.Add(Settings("LifeRegenerationTimeInMinutes","15"));reply.ConfigsEntry.Add(Settings("RefillLivesPrice","500"));
                reply.ConfigsEntry.Add(Settings("ProfileConfig","{\"TutorialLevel\":8,\"NameMinLength\":4,\"NameMaxLength\":12,\"NameChangeCosts\":[100,200]}"));
                contentsEntry=reply;
            }
            else throw new InvalidOperationException("Unexpected remote-config fixture command.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry)}.ToByteArray())};
        }
    }
    static ConditionPairEntry PairEntry(string kindEntryEntry,string entryEntryEntry)=>new ConditionPairEntry{KindEntry=kindEntryEntry,EntryEntryEntry=entryEntryEntry};
    static OnlineSettings Settings(string codeEntry,string entryEntryEntry,bool dynamicEntry=true,long priorityEntry=0,params ConditionPairEntry[] pairsEntry)
    {
        var elementEntryEntry=new OnlineSettings{Code=codeEntry,DynamicChangeEntry=dynamicEntry};var conditionEntry=new ConditionEntry{PriorityEntry=priorityEntry,OnlineSettingsEntry=entryEntryEntry};
        conditionEntry.PairsEntry.Add(pairsEntry);elementEntryEntry.Predicates.Add(conditionEntry);return elementEntryEntry;
    }
    [MenuItem("Tidy Room/Verify Remote Config")]
    static void RunOnlineSettings(){SessionState.SetBool(Connection+".RemoteConfig",true);RunCheckpoint();}
    [MenuItem("Tidy Room/Verify Config Reward Snapshot")]
    static void RunSettingsPrizeCheckpoint(){SessionState.SetBool(Connection+".ConfigRewardSnapshot",true);RunOnlineSettings();}
    static void InspectSettingsCriteria()
    {
        var contextEntry=new ChamberSettingsContext{Region="CN",Os="Android",Version="86",CampaignId="Spring",Level=4,InstallDate=123,InterstitialCpm=500,
            Progress=new ChamberAdvance{coins=1000,lives=3,bonuses=new ChamberBoostStock{freezer=2,hammer=3,wand=4,brush=5}},HasAnyPurchase=true};
        contextEntry.PairsEntry["Gate"]="B";contextEntry.AbTestsEntry["Trial"]="VariantA";
        foreach(var pairEntryEntry in new[]{PairEntry("region","=cn,us"),PairEntry("os","!=ios"),PairEntry("campaign_id","SPRING"),PairEntry("version"," >=86 "),PairEntry("level",">=<4,8"),
            PairEntry("install_date","=123"),PairEntry("interstitial_cpm",">=500"),PairEntry("inventory","Coins>=1000"),PairEntry("is_payer","true"),
            PairEntry("kvp","=Gate:A,B"),PairEntry("kvp_exists","Gate,Other"),PairEntry("userab","trial"),PairEntry("userab_variant","trial:varianta")})
            Assert(ChamberSettingsPredicates.Inspect(contextEntry,pairEntryEntry),"Native condition family accepts its representative rule: "+pairEntryEntry.KindEntry);
        Assert(ChamberSettingsPredicates.AllEntry(contextEntry,Array.Empty<ConditionPairEntry>()) && !ChamberSettingsPredicates.AllEntry(contextEntry,new[]{PairEntry("region","CN"),PairEntry("unknown","anything")}),
            "Empty condition lists match, all pairs use AND and unknown types cannot match.");
        foreach(var lineEntryEntry in new[]{("><4,8",false,false),(">=<4,8",true,false),("><=4,8",false,true),(">=<=4,8",true,true)})
            Assert(ChamberSettingsPredicates.ContrastOrdinal(lineEntryEntry.Item1,4)==lineEntryEntry.Item2 && ChamberSettingsPredicates.ContrastOrdinal(lineEntryEntry.Item1,8)==lineEntryEntry.Item3 && ChamberSettingsPredicates.ContrastOrdinal(lineEntryEntry.Item1,6),
                "The native range syntax preserves both endpoint rules: "+lineEntryEntry.Item1);
        Assert(ChamberSettingsPredicates.ContrastOrdinal("<5",4) && ChamberSettingsPredicates.ContrastOrdinal("<=4",4) && ChamberSettingsPredicates.ContrastOrdinal("=4",4) &&
            ChamberSettingsPredicates.ContrastOrdinal(">=4",4) && ChamberSettingsPredicates.ContrastOrdinal(">3",4) &&
            !ChamberSettingsPredicates.ContrastOrdinal("!=4",5) && !ChamberSettingsPredicates.ContrastOrdinal("4",4) && !ChamberSettingsPredicates.ContrastOrdinal(">=bad",4),
            "All native numeric operators work; unsupported inequality, bare numbers and malformed bounds fail closed.");
        Assert(!ChamberSettingsPredicates.Inspect(contextEntry,PairEntry("inventory","coins >=1")) && ChamberSettingsPredicates.Inspect(contextEntry,PairEntry("kvp_exists","!=Missing")) &&
            !ChamberSettingsPredicates.Inspect(contextEntry,PairEntry("kvp_exists","gate")),"The source's inventory spacing and case-sensitive KVP-key semantics are retained.");
        contextEntry.Version="86.0";Assert(!ChamberSettingsPredicates.Inspect(contextEntry,PairEntry("version",">=86")),"The native version condition requires an integer build string.");contextEntry.Version="86";
        var repository=new ChamberOnlineSettingsRepository();var reply=new FetchAllOnlineConfigsReply{RevisionEntryEntry=7};
        var codeEntry=Settings("Choice","later",true,10);codeEntry.Predicates.Add(Settings("unused","first",true,1,PairEntry("level",">=4")).Predicates[0]);reply.ConfigsEntry.Add(codeEntry);
        reply.ConfigsEntry.Add(Settings("Fixed","old",false,0,PairEntry("level",">=4")));
        Assert(repository.Use(reply,contextEntry).Count==2 && repository.ReadEntry("Choice","")=="first","The first matching condition is selected by ascending native priority.");
        var restoredEntry=ChamberOnlineSettingsRepository.Fetch(repository.Pack());contextEntry.Level=2;
        Assert(restoredEntry.ReevaluateEntry(contextEntry).Single()=="Choice" && restoredEntry.ReadEntry("Choice","")=="later" && restoredEntry.ReadEntry("Fixed","")=="old",
            "Persisted conditions re-evaluate only DynamicChange entries and retain fixed values.");
        var unmatchedEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=8};unmatchedEntry.ConfigsEntry.Add(Settings("Choice","new",true,0,PairEntry("level",">=100")));
        Assert(restoredEntry.Use(unmatchedEntry,contextEntry).Count==0 && restoredEntry.ReadEntry("Choice","")=="later" && restoredEntry.ReadEntry("Fixed","")=="old",
            "No match retains the last selected value; omitted response keys are preserved.");
        var typedEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=9};typedEntry.ConfigsEntry.Add(Settings("Number","1.25"));typedEntry.ConfigsEntry.Add(Settings("InvalidInt","no"));typedEntry.ConfigsEntry.Add(Settings("Bool","true"));
        restoredEntry.Use(typedEntry,contextEntry);var cultureEntry=CultureInfo.CurrentCulture;
        try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");Assert(restoredEntry.ReadEntry("Number",0f)==1.25f && restoredEntry.ReadEntry("InvalidInt",42)==42 && restoredEntry.ReadEntry("Bool",false),
            "Typed values use the original invariant conversion and retain caller defaults on invalid input.");}finally{CultureInfo.CurrentCulture=cultureEntry;}
        restoredEntry.RestoreRevision();Assert(restoredEntry.RevisionEntryEntry==0 && restoredEntry.ReadEntry("Fixed","")=="old","Resetting the version keeps cached values, matching the native reset method.");
    }
    static void PulseOnlineSettings()
    {
        if(NoAdvertsPromotionInspect){PulseNoAdvertsPromotion();return;}
        if(RackDisplayInspect){PulseRackDisplay();return;}
        if(ReleaseSettingsInspect){PulseReleaseSettings();return;}
        if(CycleSettingsInspect){PulseCycleSettings();return;}
        if(SettingsStandardsInspect){PulseSettingsStandards();return;}
        if(ClueSettingsInspect){PulseClueSettings();return;}
        if(GameplaySettingsInspect){PulseGameplaySettings();return;}
        if(SettingsPrizeCheckpoint){PulseSettingsPrizeCheckpoint();return;}
        if(phaseEntryEntry==1 && !checkpointMission.IsCompleted)return;
        if((phaseEntryEntry==2 || phaseEntryEntry==6) && !settingsMission.IsCompleted)return;
        if(phaseEntryEntry==3 && (!victoryPanel.RevealedEntry || victoryPanel.PrizePassed<1.15f))return;
        if(phaseEntryEntry==5 && !settingsCarrier.Requested)return;
        switch(phaseEntryEntry++)
        {
            case 0:
                InspectSettingsCriteria();sessionEntry.EnterStage(4);settingsCarrier=new SettingsCarrier();
                var agent=new BackendAgent(settingsCarrier);checkpointClients.Add(agent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery{DeviceIdEntry="config-fixture",RevisionEntryEntry="86"});break;
            case 1:
                Assert(checkpointMission.GetAwaiter().GetResult(),"The controlled session is ready for the existing remote-config command.");
                settingsMission=sessionEntry.RenewOnlineConfigsAsync();break;
            case 2:
                Assert(settingsMission.GetAwaiter().GetResult().Count==7 && settingsCarrier.VersionsEntry.SequenceEqual(new long[]{0}) && sessionEntry.OnlineConfigs.RevisionEntryEntry==7,
                    "The runtime fetch sends the cached version and applies the typed response once.");
                Assert(sessionEntry.IdentitySettings.nameMinLength==4 && sessionEntry.IdentitySettings.CostEntry(1)==100 && !ChamberIdentityCriteria.CheckSound("ABC",sessionEntry.IdentitySettings,out _),
                    "The accepted ProfileConfig changes actual name validation and cost rules.");
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(PersistEntry));
                Assert(ChamberOnlineSettingsRepository.Fetch(savedEntry.server.remoteConfigCache).ReadEntry("BaseCoinReward",0)==25,"The selected values and original condition definitions are persisted with the room save.");
                sessionEntry.PresentPopup("LevelWinDialog");victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();break;
            case 3:
                Assert(VictoryQuantity().caption=="100","The live native reward presentation uses configured base reward 25 and hard multiplier 4.");
                CaptureEntry("unity-configured-win-reward");TapVictoryResume();
                Assert(sessionEntry.CheckHome && sessionEntry.StageOrdinal==5 && sessionEntry.AdvanceEntryEntry.coins==1100,"One real continue touch claims the configured reward exactly once.");break;
            case 4:
                settingsCarrier.Hold=true;settingsCarrier.Requested=false;settingsMission=sessionEntry.RenewOnlineConfigsAsync();break;
            case 5:
                Assert(settingsCarrier.VersionsEntry.SequenceEqual(new long[]{0,7}),"A later fetch sends the persisted remote version without another login.");
                sessionEntry.BackendEntry=null;settingsCarrier.Release.SetResult(true);break;
            case 6:
                Assert(settingsMission.GetAwaiter().GetResult().Count==0 && sessionEntry.OnlineConfigs.RevisionEntryEntry==7 && sessionEntry.OnlineConfigs.ReadEntry("BaseCoinReward",0)==25,
                    "A late config response from a replaced backend cannot overwrite the active cache.");
                Assert(issuesEntry.Count==0,"The changed conditional config pipeline and representative runtime binding captured zero errors.");
                summaryEntryEntry.Add("Scope: original comparison families, cache/dynamic rules, controlled versioned fetch, one changed reward claim and one stale response. Existing gameplay, profile, platform and service checks reused. No APK build or production request.");FinishEntryEntry(0);break;
        }
    }
    static void PulseSettingsPrizeCheckpoint()
    {
        if((phaseEntryEntry==1 || phaseEntryEntry==2) && (!victoryPanel.RevealedEntry || victoryPanel.PrizePassed<1.15f))return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.EnterStage(4);var initialEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=7};
                initialEntry.ConfigsEntry.Add(Settings("BaseCoinReward","25"));initialEntry.ConfigsEntry.Add(Settings("HardLevelCoinRewardMultiplier","4"));
                var stageEntryEntry=Settings("StageMarker","after",true,0,PairEntry("level",">=5"));stageEntryEntry.Predicates.Add(new ConditionEntry{PriorityEntry=1,OnlineSettingsEntry="before"});initialEntry.ConfigsEntry.Add(stageEntryEntry);
                sessionEntry.UseOnlineSettingsReply(initialEntry);sessionEntry.PresentPopup("LevelWinDialog");
                victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();break;
            case 1:
                Assert(VictoryQuantity().caption=="100","The first settlement captured its configured 25 times 4 reward.");
                var updatedEntry=new FetchAllOnlineConfigsReply{RevisionEntryEntry=8};updatedEntry.ConfigsEntry.Add(Settings("BaseCoinReward","35"));sessionEntry.UseOnlineSettingsReply(updatedEntry);
                Assert(VictoryQuantity().caption=="100" && sessionEntry.OnlineConfigs.ReadEntry("BaseCoinReward",0)==35,"A changed configuration does not rewrite the amount already presented by the open settlement.");
                TapVictoryResume();Assert(sessionEntry.AdvanceEntryEntry.coins==1100 && sessionEntry.CheckHome,"The claim commits the captured hundred coins despite the newer remote base value.");
                Assert(sessionEntry.OnlineConfigs.ReadEntry("StageMarker","")=="after","Returning home after the level advances automatically re-evaluates cached dynamic conditions without a server request.");
                sessionEntry.EnterStage(4);sessionEntry.PresentPopup("LevelWinDialog");victoryPanel=GameObject.Find("LevelWinDialog").GetComponent<ChamberVictoryDisplay>();break;
            case 2:
                Assert(VictoryQuantity().caption=="140","The next settlement uses the updated 35 times 4 configuration.");
                sessionEntry.RestoreOnlineSettingsRevision();
                var savedEntry=JsonUtility.FromJson<ChamberAdvance>(PlayerPrefs.GetString(PersistEntry));
                Assert(ChamberOnlineSettingsRepository.Fetch(savedEntry.server.remoteConfigCache).RevisionEntryEntry==0,"The runtime reset persists the zero version while retaining selected values.");
                sessionEntry.EnterStage(2);Assert(issuesEntry.Count==0,"The changed settlement snapshot branch captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: only mid-settlement config updates and the next preview; previous condition, transport, profile and ordinary reward tests reused. One real claim; no gameplay replay, production request or APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
