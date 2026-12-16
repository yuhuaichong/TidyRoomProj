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
        RoomRemoteConfigStore remoteConfigs;
        int profileTutorialLevel=3;
        int configuredMaxLives=5,doubleRewardUnlockLevel=1;
        bool doubleRewardActive=true;
        float smartTouchRadius=30;
        RoomHintConfig hintConfig=new RoomHintConfig();
        RoomLoopConfig loopConfig=new RoomLoopConfig();
        public RoomLoopConfig LoopConfig=>loopConfig;
        RoomLevel LoadRoomLevel(int number,int sourceOverride=0)=>RoomCatalog.Level(number,loopConfig,sourceOverride);
        public RoomHintConfig HintConfig=>hintConfig;
        public int MaxLives=>state?.maxLifeAmountOverride>0?state.maxLifeAmountOverride:configuredMaxLives;
        public bool CanOfferDoubleReward=>doubleRewardActive && state!=null && Math.Min(state.level,201)>=doubleRewardUnlockLevel;
        public float EffectiveSmartTouchRadius=>smartTouchRadius/zoom;
        public RoomRemoteConfigStore RemoteConfigs=>remoteConfigs??=RoomRemoteConfigStore.Load(state?.server?.remoteConfigCache);
        public event Action<string> RemoteConfigUpdated;
        [Serializable] sealed class RemoteProfileSettings
        {public int TutorialLevel=9,NameMinLength=3,NameMaxLength=15;public int[] NameChangeCosts={900,1900,2900};}
        void InitializeRemoteConfig(){ApplyRemoteBindings(RemoteConfigs.Entries.Select(entry=>entry.key));}
        public RoomConfigContext BuildRemoteConfigContext()
        {
            var context=new RoomConfigContext{Progress=state,Region=state?.server?.region??"",Version=Backend?.Version??"86",Os=Backend?.Os??"Android",
                Level=Math.Min(state?.level??1,201),InstallDate=state?.server?.installTime??0,
                HasAnyPurchase=(state?.purchaseTransactions?.Count??0)>0 || (state?.server?.purchases?.Count??0)>0};
            if(state?.server!=null)
            {
                foreach(var pair in state.server.pairs)context.Pairs[pair.key]=pair.value;
                if(!string.IsNullOrEmpty(state.server.loginProto))
                    foreach(var pair in LoginResponse.Parser.ParseFrom(Convert.FromBase64String(state.server.loginProto)).AbTests)
                        if(!context.AbTests.ContainsKey(pair.Key))context.AbTests.Add(pair.Key,pair.Value);
                if(!string.IsNullOrEmpty(state.server.syncProto))
                {
                    var marketing=SyncDataResponse.Parser.ParseFrom(Convert.FromBase64String(state.server.syncProto)).Marketing;
                    if(marketing!=null){context.CampaignId=marketing.CampaignId;context.InterstitialCpm=marketing.InterstitialCpm;}
                }
            }
            return context;
        }
        public IReadOnlyList<string> ApplyRemoteConfigResponse(FetchAllRemoteConfigsResponse response)
        {
            var changed=RemoteConfigs.Apply(response,BuildRemoteConfigContext());CommitRemoteConfigs(changed);return changed;
        }
        public IReadOnlyList<string> ReevaluateRemoteConfigs()
        {
            var changed=RemoteConfigs.Reevaluate(BuildRemoteConfigContext());CommitRemoteConfigs(changed);return changed;
        }
        public void ResetRemoteConfigVersion(){RemoteConfigs.ResetVersion();CommitRemoteConfigs(Array.Empty<string>());}
        public async Task<IReadOnlyList<string>> RefreshRemoteConfigsAsync(CancellationToken cancellation=default)
        {
            cancellation.ThrowIfCancellationRequested();
            if(Backend==null || OnlineSession==null || !OnlineSession.Ready)throw new InvalidOperationException("A ready backend session is required.");
            var client=Backend;long generation=backendGeneration;
            var changed=RemoteConfigs.Reevaluate(BuildRemoteConfigContext());
            try
            {
                var response=await client.FetchAllRemoteConfigsAsync(new FetchAllRemoteConfigsRequest{Version=RemoteConfigs.Version},cancellation);
                if(!this || generation!=backendGeneration || Backend!=client)return Array.Empty<string>();
                foreach(string key in RemoteConfigs.Apply(response,BuildRemoteConfigContext()))if(!changed.Contains(key))changed.Add(key);
                CommitRemoteConfigs(changed);return changed;
            }
            catch
            {
                if(this && generation==backendGeneration && Backend==client)CommitRemoteConfigs(changed);
                throw;
            }
        }
        void CommitRemoteConfigs(IReadOnlyList<string> changed)
        {
            ApplyRemoteBindings(changed);state.server??=new RoomServerData();state.server.remoteConfigCache=RemoteConfigs.Serialize();Persist();
            foreach(string key in changed)RemoteConfigUpdated?.Invoke(key);
        }
        void ApplyRemoteBindings(IEnumerable<string> changed)
        {
            var keys=new HashSet<string>(changed,StringComparer.Ordinal);
            if(Commercial&&keys.Contains("Commercialization")&&RemoteConfigs.TryGet<string>("Commercialization",out var commercialPayload))Commercial.ApplyConfig(commercialPayload);
            void Amount(string key,Action<int> assign){if(keys.Contains(key) && RemoteConfigs.TryGet<int>(key,out var value) && value>=0)assign(value);}
            Amount("BaseCoinReward",value=>BaseWinCoins=value);
            Amount("NormalLevelCoinRewardMultiplier",value=>normalWinMultiplier=value);
            Amount("HardLevelCoinRewardMultiplier",value=>hardWinMultiplier=value);
            Amount("SuperHardLevelCoinRewardMultiplier",value=>superWinMultiplier=value);
            Amount("RefillLivesPrice",value=>RefillLivesPrice=value);
            if(keys.Contains("MaxLifeAmount") && RemoteConfigs.TryGet<int>("MaxLifeAmount",out var maxLives) && maxLives>0)configuredMaxLives=maxLives;
            Amount("DoubleRewardUnlockLevel",value=>doubleRewardUnlockLevel=value);
            if(keys.Contains("IsDoubleRewardActive") && RemoteConfigs.TryGet<bool>("IsDoubleRewardActive",out var doubled))doubleRewardActive=doubled;
            if(keys.Contains("SmartTouchRadius") && RemoteConfigs.TryGet<float>("SmartTouchRadius",out var radius) && float.IsFinite(radius))smartTouchRadius=radius;
            if(keys.Contains("HintConfig") && RemoteConfigs.TryGet<string>("HintConfig",out var hintJson))hintConfig=RoomHintConfig.Parse(hintJson);
            if(keys.Contains("SlotConfig") && RemoteConfigs.TryGet<string>("SlotConfig",out var slots))configuredSlots=RoomUnlockConfig.Parse(slots,RoomUnlockConfig.DefaultSlot);
            if(keys.Contains("BucketConfig") && RemoteConfigs.TryGet<string>("BucketConfig",out var baskets))configuredBaskets=RoomUnlockConfig.Parse(baskets,RoomUnlockConfig.DefaultBucket);
            if(keys.Contains("IsFillButtonActive") && RemoteConfigs.TryGet<bool>("IsFillButtonActive",out var fill))configuredFillActive=fill;
            if(keys.Contains("LoopingLevelsIndices") && RemoteConfigs.TryGet<string>("LoopingLevelsIndices",out var loopIndices))loopConfig.SetIndices(loopIndices);
            if(keys.Contains("LoopingLevelsTimeReductionRates") && RemoteConfigs.TryGet<string>("LoopingLevelsTimeReductionRates",out var loopRates))loopConfig.SetRates(loopRates);
            if(keys.Contains("LoopingLevelsMinTime") && RemoteConfigs.TryGet<int>("LoopingLevelsMinTime",out var loopMinimum))loopConfig.MinimumTime=loopMinimum;
            for(int i=0;i<3;i++)
            {
                int index=i;Amount("EGOPrice"+(i+1),value=>ContinuePrices[index]=value);
                Amount("TimeEGODuration"+(i+1),value=>paidContinuationTimes[index]=value);
            }
            if(keys.Contains("LifeRegenerationTimeInMinutes") && RemoteConfigs.TryGet<float>("LifeRegenerationTimeInMinutes",out var minutes) &&
                float.IsFinite(minutes) && minutes>0 && minutes<=int.MaxValue/60f)LifeIntervalSeconds=Mathf.Max(1,Mathf.RoundToInt(minutes*60));
            if(keys.Contains("IsLevelTimerActive") && RemoteConfigs.TryGet<bool>("IsLevelTimerActive",out var timer))
            {enableLevelTimer=timer;if(top)Active(top,"TimerView",timer);}
            if(keys.Contains("ProfileConfig") && RemoteConfigs.TryGet<string>("ProfileConfig",out var json))
            {
                try
                {
                    var settings=new RemoteProfileSettings();JsonUtility.FromJsonOverwrite(json,settings);
                    if(settings!=null && settings.NameMinLength>0 && settings.NameMaxLength>=settings.NameMinLength &&
                        settings.NameChangeCosts!=null && settings.NameChangeCosts.All(price=>price>=0))
                    {
                        ProfileConfig=new RoomProfileConfig{nameMinLength=settings.NameMinLength,nameMaxLength=settings.NameMaxLength,nameChangeCosts=settings.NameChangeCosts};
                        if(settings.TutorialLevel>0)profileTutorialLevel=settings.TutorialLevel;
                    }
                }
                catch(ArgumentException){} // Keep the last accepted settings if the serialized config cannot be read.
            }
            if(keys.Count>0 && Ready)
            {
                if(home)SetHomePage(homePage);else RefreshHud();
                if(modal && modal.name=="MoreLivesDialog")RefreshLifeDisplay();
            }
        }
    }
}
