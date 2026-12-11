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
using TidyRoom;
using TidyRoom.ServerProtocol;
using UnityEditor;
using UnityEngine;

public static partial class PickupEffectsVerification
{
    static bool RemoteConfigCheck=>SessionState.GetBool(Session+".RemoteConfig",false);
    static bool ConfigRewardSnapshot=>SessionState.GetBool(Session+".ConfigRewardSnapshot",false);
    static ConfigTransport configTransport;
    static Task<IReadOnlyList<string>> configTask;
    sealed class ConfigTransport:HttpMessageHandler
    {
        public readonly List<long> Versions=new List<long>();
        public bool Hold,Requested;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            var request=Request.Parser.ParseFrom(await message.Content.ReadAsByteArrayAsync());IMessage payload;
            if(request.Action==RequestAction.Login)payload=new LoginResponse{Token="remote-config-fixture",UserId=7123,Username="ConfigUser",Region="CN",Profile=new TidyRoom.ServerProtocol.Profile{Avatar="Jones"}};
            else if(request.Action==RequestAction.LoginHandshake)payload=new LoginHandshakeResponse();
            else if(request.Action==RequestAction.FetchAllRemoteConfigs)
            {
                Versions.Add(request.Payload.Unpack<FetchAllRemoteConfigsRequest>().Version);Requested=true;
                if(Hold)await Release.Task;token.ThrowIfCancellationRequested();
                var response=new FetchAllRemoteConfigsResponse{Version=Hold?99:7};
                response.Configs.Add(Config("BaseCoinReward",Hold?"999":"25"));
                response.Configs.Add(Config("HardLevelCoinRewardMultiplier","4"));
                response.Configs.Add(Config("EGOPrice1","123"));response.Configs.Add(Config("TimeEGODuration1","47"));
                response.Configs.Add(Config("LifeRegenerationTimeInMinutes","15"));response.Configs.Add(Config("RefillLivesPrice","500"));
                response.Configs.Add(Config("ProfileConfig","{\"TutorialLevel\":8,\"NameMinLength\":4,\"NameMaxLength\":12,\"NameChangeCosts\":[100,200]}"));
                payload=response;
            }
            else throw new InvalidOperationException("Unexpected remote-config fixture command.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new Response{Result=ResponseResult.Success,Payload=Any.Pack(payload)}.ToByteArray())};
        }
    }
    static ConditionPair Pair(string type,string value)=>new ConditionPair{Type=type,Value=value};
    static RemoteConfig Config(string key,string value,bool dynamic=true,long priority=0,params ConditionPair[] pairs)
    {
        var entry=new RemoteConfig{Key=key,DynamicChange=dynamic};var condition=new Condition{Priority=priority,RemoteConfigValue=value};
        condition.Pairs.Add(pairs);entry.Conditions.Add(condition);return entry;
    }
    [MenuItem("Tidy Room/Verify Remote Config")]
    static void RunRemoteConfig(){SessionState.SetBool(Session+".RemoteConfig",true);RunSnapshot();}
    [MenuItem("Tidy Room/Verify Config Reward Snapshot")]
    static void RunConfigRewardSnapshot(){SessionState.SetBool(Session+".ConfigRewardSnapshot",true);RunRemoteConfig();}
    static void CheckConfigRules()
    {
        var context=new RoomConfigContext{Region="CN",Os="Android",Version="86",CampaignId="Spring",Level=4,InstallDate=123,InterstitialCpm=500,
            Progress=new RoomProgress{coins=1000,lives=3,bonuses=new RoomBonusInventory{freezer=2,hammer=3,wand=4,brush=5}},HasAnyPurchase=true};
        context.Pairs["Gate"]="B";context.AbTests["Trial"]="VariantA";
        foreach(var pair in new[]{Pair("region","=cn,us"),Pair("os","!=ios"),Pair("campaign_id","SPRING"),Pair("version"," >=86 "),Pair("level",">=<4,8"),
            Pair("install_date","=123"),Pair("interstitial_cpm",">=500"),Pair("inventory","Coins>=1000"),Pair("is_payer","true"),
            Pair("kvp","=Gate:A,B"),Pair("kvp_exists","Gate,Other"),Pair("userab","trial"),Pair("userab_variant","trial:varianta")})
            Require(RoomConfigConditions.Check(context,pair),"Native condition family accepts its representative rule: "+pair.Type);
        Require(RoomConfigConditions.All(context,Array.Empty<ConditionPair>()) && !RoomConfigConditions.All(context,new[]{Pair("region","CN"),Pair("unknown","anything")}),
            "Empty condition lists match, all pairs use AND and unknown types cannot match.");
        foreach(var row in new[]{("><4,8",false,false),(">=<4,8",true,false),("><=4,8",false,true),(">=<=4,8",true,true)})
            Require(RoomConfigConditions.CompareNumber(row.Item1,4)==row.Item2 && RoomConfigConditions.CompareNumber(row.Item1,8)==row.Item3 && RoomConfigConditions.CompareNumber(row.Item1,6),
                "The native range syntax preserves both endpoint rules: "+row.Item1);
        Require(RoomConfigConditions.CompareNumber("<5",4) && RoomConfigConditions.CompareNumber("<=4",4) && RoomConfigConditions.CompareNumber("=4",4) &&
            RoomConfigConditions.CompareNumber(">=4",4) && RoomConfigConditions.CompareNumber(">3",4) &&
            !RoomConfigConditions.CompareNumber("!=4",5) && !RoomConfigConditions.CompareNumber("4",4) && !RoomConfigConditions.CompareNumber(">=bad",4),
            "All native numeric operators work; unsupported inequality, bare numbers and malformed bounds fail closed.");
        Require(!RoomConfigConditions.Check(context,Pair("inventory","coins >=1")) && RoomConfigConditions.Check(context,Pair("kvp_exists","!=Missing")) &&
            !RoomConfigConditions.Check(context,Pair("kvp_exists","gate")),"The source's inventory spacing and case-sensitive KVP-key semantics are retained.");
        context.Version="86.0";Require(!RoomConfigConditions.Check(context,Pair("version",">=86")),"The native version condition requires an integer build string.");context.Version="86";
        var store=new RoomRemoteConfigStore();var response=new FetchAllRemoteConfigsResponse{Version=7};
        var key=Config("Choice","later",true,10);key.Conditions.Add(Config("unused","first",true,1,Pair("level",">=4")).Conditions[0]);response.Configs.Add(key);
        response.Configs.Add(Config("Fixed","old",false,0,Pair("level",">=4")));
        Require(store.Apply(response,context).Count==2 && store.Get("Choice","")=="first","The first matching condition is selected by ascending native priority.");
        var restored=RoomRemoteConfigStore.Load(store.Serialize());context.Level=2;
        Require(restored.Reevaluate(context).Single()=="Choice" && restored.Get("Choice","")=="later" && restored.Get("Fixed","")=="old",
            "Persisted conditions re-evaluate only DynamicChange entries and retain fixed values.");
        var unmatched=new FetchAllRemoteConfigsResponse{Version=8};unmatched.Configs.Add(Config("Choice","new",true,0,Pair("level",">=100")));
        Require(restored.Apply(unmatched,context).Count==0 && restored.Get("Choice","")=="later" && restored.Get("Fixed","")=="old",
            "No match retains the last selected value; omitted response keys are preserved.");
        var typed=new FetchAllRemoteConfigsResponse{Version=9};typed.Configs.Add(Config("Number","1.25"));typed.Configs.Add(Config("InvalidInt","no"));typed.Configs.Add(Config("Bool","true"));
        restored.Apply(typed,context);var culture=CultureInfo.CurrentCulture;
        try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");Require(restored.Get("Number",0f)==1.25f && restored.Get("InvalidInt",42)==42 && restored.Get("Bool",false),
            "Typed values use the original invariant conversion and retain caller defaults on invalid input.");}finally{CultureInfo.CurrentCulture=culture;}
        restored.ResetVersion();Require(restored.Version==0 && restored.Get("Fixed","")=="old","Resetting the version keeps cached values, matching the native reset method.");
    }
    static void TickRemoteConfig()
    {
        if(NoAdsCampaignCheck){TickNoAdsCampaign();return;}
        if(TrayPreviewCheck){TickTrayPreview();return;}
        if(UnlockConfigCheck){TickUnlockConfig();return;}
        if(LoopConfigCheck){TickLoopConfig();return;}
        if(ConfigDefaultsCheck){TickConfigDefaults();return;}
        if(HintConfigCheck){TickHintConfig();return;}
        if(GameplayConfigCheck){TickGameplayConfig();return;}
        if(ConfigRewardSnapshot){TickConfigRewardSnapshot();return;}
        if(step==1 && !snapshotTask.IsCompleted)return;
        if((step==2 || step==6) && !configTask.IsCompleted)return;
        if(step==3 && (!winView.Revealed || winView.RewardElapsed<1.15f))return;
        if(step==5 && !configTransport.Requested)return;
        switch(step++)
        {
            case 0:
                CheckConfigRules();game.OpenLevel(4);configTransport=new ConfigTransport();
                var client=new ServerClient(configTransport);snapshotClients.Add(client);
                snapshotTask=game.StartBackendSessionAsync(client,new LoginRequest{DeviceId="config-fixture",Version="86"});break;
            case 1:
                Require(snapshotTask.GetAwaiter().GetResult(),"The controlled session is ready for the existing remote-config command.");
                configTask=game.RefreshRemoteConfigsAsync();break;
            case 2:
                Require(configTask.GetAwaiter().GetResult().Count==7 && configTransport.Versions.SequenceEqual(new long[]{0}) && game.RemoteConfigs.Version==7,
                    "The runtime fetch sends the cached version and applies the typed response once.");
                Require(game.ProfileConfig.nameMinLength==4 && game.ProfileConfig.Cost(1)==100 && !RoomProfileRules.IsValid("ABC",game.ProfileConfig,out _),
                    "The accepted ProfileConfig changes actual name validation and cost rules.");
                var saved=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(Save));
                Require(RoomRemoteConfigStore.Load(saved.server.remoteConfigCache).Get("BaseCoinReward",0)==25,"The selected values and original condition definitions are persisted with the room save.");
                game.ShowDialog("LevelWinDialog");winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();break;
            case 3:
                Require(WinAmount().caption=="100","The live native reward presentation uses configured base reward 25 and hard multiplier 4.");
                Capture("unity-configured-win-reward");TapWinContinue();
                Require(game.IsHome && game.LevelNumber==5 && game.Progress.coins==1100,"One real continue touch claims the configured reward exactly once.");break;
            case 4:
                configTransport.Hold=true;configTransport.Requested=false;configTask=game.RefreshRemoteConfigsAsync();break;
            case 5:
                Require(configTransport.Versions.SequenceEqual(new long[]{0,7}),"A later fetch sends the persisted remote version without another login.");
                game.Backend=null;configTransport.Release.SetResult(true);break;
            case 6:
                Require(configTask.GetAwaiter().GetResult().Count==0 && game.RemoteConfigs.Version==7 && game.RemoteConfigs.Get("BaseCoinReward",0)==25,
                    "A late config response from a replaced backend cannot overwrite the active cache.");
                Require(errors.Count==0,"The changed conditional config pipeline and representative runtime binding captured zero errors.");
                report.Add("Scope: original comparison families, cache/dynamic rules, controlled versioned fetch, one changed reward claim and one stale response. Existing gameplay, profile, platform and service checks reused. No APK build or production request.");Finish(0);break;
        }
    }
    static void TickConfigRewardSnapshot()
    {
        if((step==1 || step==2) && (!winView.Revealed || winView.RewardElapsed<1.15f))return;
        switch(step++)
        {
            case 0:
                game.OpenLevel(4);var initial=new FetchAllRemoteConfigsResponse{Version=7};
                initial.Configs.Add(Config("BaseCoinReward","25"));initial.Configs.Add(Config("HardLevelCoinRewardMultiplier","4"));
                var stage=Config("StageMarker","after",true,0,Pair("level",">=5"));stage.Conditions.Add(new Condition{Priority=1,RemoteConfigValue="before"});initial.Configs.Add(stage);
                game.ApplyRemoteConfigResponse(initial);game.ShowDialog("LevelWinDialog");
                winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();break;
            case 1:
                Require(WinAmount().caption=="100","The first settlement captured its configured 25 times 4 reward.");
                var updated=new FetchAllRemoteConfigsResponse{Version=8};updated.Configs.Add(Config("BaseCoinReward","35"));game.ApplyRemoteConfigResponse(updated);
                Require(WinAmount().caption=="100" && game.RemoteConfigs.Get("BaseCoinReward",0)==35,"A changed configuration does not rewrite the amount already presented by the open settlement.");
                TapWinContinue();Require(game.Progress.coins==1100 && game.IsHome,"The claim commits the captured hundred coins despite the newer remote base value.");
                Require(game.RemoteConfigs.Get("StageMarker","")=="after","Returning home after the level advances automatically re-evaluates cached dynamic conditions without a server request.");
                game.OpenLevel(4);game.ShowDialog("LevelWinDialog");winView=GameObject.Find("LevelWinDialog").GetComponent<RoomWinPresentation>();break;
            case 2:
                Require(WinAmount().caption=="140","The next settlement uses the updated 35 times 4 configuration.");
                game.ResetRemoteConfigVersion();
                var saved=JsonUtility.FromJson<RoomProgress>(PlayerPrefs.GetString(Save));
                Require(RoomRemoteConfigStore.Load(saved.server.remoteConfigCache).Version==0,"The runtime reset persists the zero version while retaining selected values.");
                game.OpenLevel(2);Require(errors.Count==0,"The changed settlement snapshot branch captured zero runtime errors.");
                report.Add("Scope: only mid-settlement config updates and the next preview; previous condition, transport, profile and ordinary reward tests reused. One real claim; no gameplay replay, production request or APK build.");Finish(0);break;
        }
    }
}
