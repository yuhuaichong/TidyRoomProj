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
        ChamberOnlineSettingsRepository onlineConfigs;
        int identityLessonStage=3;
        int configuredMaximumHearts=5,doublePrizeReleaseStage=1;
        bool doublePrizeEnabled=true;
        float smartContactRadius=30;
        ChamberClueSettings clueSettings=new ChamberClueSettings();
        ChamberCycleSettings cycleSettings=new ChamberCycleSettings();
        public ChamberCycleSettings CycleSettings=>cycleSettings;
        ChamberStage FetchChamberStage(int ordinal,int originOverride=0)=>ChamberDirectory.StageEntry(ordinal,cycleSettings,originOverride);
        public ChamberClueSettings ClueSettings=>clueSettings;
        public int MaximumHearts=>statusEntry?.maxLifeAmountOverride>0?statusEntry.maxLifeAmountOverride:configuredMaximumHearts;
        public bool AllowDealDoublePrize=>doublePrizeEnabled && statusEntry!=null && Math.Min(statusEntry.level,201)>=doublePrizeReleaseStage;
        public float EffectiveSmartContactRadius=>smartContactRadius/magnification;
        public ChamberOnlineSettingsRepository OnlineConfigs=>onlineConfigs??=ChamberOnlineSettingsRepository.Fetch(statusEntry?.server?.remoteConfigCache);
        public event Action<string> OnlineSettingsUpdated;
        [Serializable] sealed class OnlineIdentityPreferences
        {public int TutorialLevel=9,NameMinLength=3,NameMaxLength=15;public int[] NameChangeCosts={900,1900,2900};}
        void PrepareOnlineSettings(){UseOnlineBindings(OnlineConfigs.EntriesEntry.Select(elementEntryEntry=>elementEntryEntry.key));}
        public ChamberSettingsContext AssembleOnlineSettingsContext()
        {
            var contextEntry=new ChamberSettingsContext{Progress=statusEntry,Region=statusEntry?.server?.region??"",Version=BackendEntry?.RevisionEntryEntry??"86",Os=BackendEntry?.OsEntry??"Android",
                Level=Math.Min(statusEntry?.level??1,201),InstallDate=statusEntry?.server?.installTime??0,
                HasAnyPurchase=(statusEntry?.purchaseTransactions?.Count??0)>0 || (statusEntry?.server?.purchases?.Count??0)>0};
            if(statusEntry?.server!=null)
            {
                foreach(var pairEntryEntry in statusEntry.server.pairs)contextEntry.PairsEntry[pairEntryEntry.key]=pairEntryEntry.value;
                if(!string.IsNullOrEmpty(statusEntry.server.loginProto))
                    foreach(var pairEntryEntry in SignInReply.Reader.ParseFrom(Convert.FromBase64String(statusEntry.server.loginProto)).AbTestsEntry)
                        if(!contextEntry.AbTestsEntry.ContainsKey(pairEntryEntry.Key))contextEntry.AbTestsEntry.Add(pairEntryEntry.Key,pairEntryEntry.Value);
                if(!string.IsNullOrEmpty(statusEntry.server.syncProto))
                {
                    var promotion=ReconcileRecordReply.Reader.ParseFrom(Convert.FromBase64String(statusEntry.server.syncProto)).PromotionEntry;
                    if(promotion!=null){contextEntry.CampaignId=promotion.PromotionId;contextEntry.InterstitialCpm=promotion.InterstitialCpmEntry;}
                }
            }
            return contextEntry;
        }
        public IReadOnlyList<string> UseOnlineSettingsReply(FetchAllOnlineConfigsReply reply)
        {
            var modified=OnlineConfigs.Use(reply,AssembleOnlineSettingsContext());CommitOnlineConfigs(modified);return modified;
        }
        public IReadOnlyList<string> ReevaluateOnlineConfigs()
        {
            var modified=OnlineConfigs.ReevaluateEntry(AssembleOnlineSettingsContext());CommitOnlineConfigs(modified);return modified;
        }
        public void RestoreOnlineSettingsRevision(){OnlineConfigs.RestoreRevision();CommitOnlineConfigs(Array.Empty<string>());}
        public async Task<IReadOnlyList<string>> RenewOnlineConfigsAsync(CancellationToken abortion=default)
        {
            abortion.ThrowIfCancellationRequested();
            if(BackendEntry==null || OnlineConnection==null || !OnlineConnection.Prepared)throw new InvalidOperationException("A ready backend session is required.");
            var agent=BackendEntry;long generationEntry=backendGenerationEntry;
            var modified=OnlineConfigs.ReevaluateEntry(AssembleOnlineSettingsContext());
            try
            {
                var reply=await agent.FetchAllOnlineConfigsAsync(new FetchAllOnlineConfigsQuery{RevisionEntryEntry=OnlineConfigs.RevisionEntryEntry},abortion);
                if(!this || generationEntry!=backendGenerationEntry || BackendEntry!=agent)return Array.Empty<string>();
                foreach(string codeEntry in OnlineConfigs.Use(reply,AssembleOnlineSettingsContext()))if(!modified.Contains(codeEntry))modified.Add(codeEntry);
                CommitOnlineConfigs(modified);return modified;
            }
            catch
            {
                if(this && generationEntry==backendGenerationEntry && BackendEntry==agent)CommitOnlineConfigs(modified);
                throw;
            }
        }
        void CommitOnlineConfigs(IReadOnlyList<string> modified)
        {
            UseOnlineBindings(modified);statusEntry.server??=new ChamberBackendRecord();statusEntry.server.remoteConfigCache=OnlineConfigs.Pack();Commit();
            foreach(string codeEntry in modified)OnlineSettingsUpdated?.Invoke(codeEntry);
        }
        void UseOnlineBindings(IEnumerable<string> modified)
        {
            var keysEntry=new HashSet<string>(modified,StringComparer.Ordinal);
            void Quantity(string codeEntry,Action<int> assignEntry){if(keysEntry.Contains(codeEntry) && OnlineConfigs.AttemptRead<int>(codeEntry,out var entryEntryEntry) && entryEntryEntry>=0)assignEntry(entryEntryEntry);}
            Quantity("BaseCoinReward",entryEntryEntry=>BaseVictoryTokens=entryEntryEntry);
            Quantity("NormalLevelCoinRewardMultiplier",entryEntryEntry=>normalVictoryFactor=entryEntryEntry);
            Quantity("HardLevelCoinRewardMultiplier",entryEntryEntry=>hardVictoryFactor=entryEntryEntry);
            Quantity("SuperHardLevelCoinRewardMultiplier",entryEntryEntry=>superVictoryFactor=entryEntryEntry);
            Quantity("RefillLivesPrice",entryEntryEntry=>RefillHeartsPrice=entryEntryEntry);
            if(keysEntry.Contains("MaxLifeAmount") && OnlineConfigs.AttemptRead<int>("MaxLifeAmount",out var maximumHearts) && maximumHearts>0)configuredMaximumHearts=maximumHearts;
            Quantity("DoubleRewardUnlockLevel",entryEntryEntry=>doublePrizeReleaseStage=entryEntryEntry);
            if(keysEntry.Contains("IsDoubleRewardActive") && OnlineConfigs.AttemptRead<bool>("IsDoubleRewardActive",out var doubledEntry))doublePrizeEnabled=doubledEntry;
            if(keysEntry.Contains("SmartTouchRadius") && OnlineConfigs.AttemptRead<float>("SmartTouchRadius",out var radiusEntry) && float.IsFinite(radiusEntry))smartContactRadius=radiusEntry;
            if(keysEntry.Contains("HintConfig") && OnlineConfigs.AttemptRead<string>("HintConfig",out var clueJson))clueSettings=ChamberClueSettings.Interpret(clueJson);
            if(keysEntry.Contains("SlotConfig") && OnlineConfigs.AttemptRead<string>("SlotConfig",out var slotsEntry))configuredSlotsEntry=ChamberReleaseSettings.Interpret(slotsEntry,ChamberReleaseSettings.StandardSlot);
            if(keysEntry.Contains("BucketConfig") && OnlineConfigs.AttemptRead<string>("BucketConfig",out var basketsEntry))configuredBasketsEntry=ChamberReleaseSettings.Interpret(basketsEntry,ChamberReleaseSettings.StandardBucket);
            if(keysEntry.Contains("IsFillButtonActive") && OnlineConfigs.AttemptRead<bool>("IsFillButtonActive",out var fillEntry))configuredFillEnabled=fillEntry;
            if(keysEntry.Contains("LoopingLevelsIndices") && OnlineConfigs.AttemptRead<string>("LoopingLevelsIndices",out var cycleIndices))cycleSettings.AssignIndices(cycleIndices);
            if(keysEntry.Contains("LoopingLevelsTimeReductionRates") && OnlineConfigs.AttemptRead<string>("LoopingLevelsTimeReductionRates",out var cycleRates))cycleSettings.AssignRates(cycleRates);
            if(keysEntry.Contains("LoopingLevelsMinTime") && OnlineConfigs.AttemptRead<int>("LoopingLevelsMinTime",out var cycleLowerLimit))cycleSettings.LowerLimitMoment=cycleLowerLimit;
            for(int iEntry=0;iEntry<3;iEntry++)
            {
                int offsetEntry=iEntry;Quantity("EGOPrice"+(iEntry+1),entryEntryEntry=>ResumePrices[offsetEntry]=entryEntryEntry);
                Quantity("TimeEGODuration"+(iEntry+1),entryEntryEntry=>paidResumptionTimes[offsetEntry]=entryEntryEntry);
            }
            if(keysEntry.Contains("LifeRegenerationTimeInMinutes") && OnlineConfigs.AttemptRead<float>("LifeRegenerationTimeInMinutes",out var minutesEntry) &&
                float.IsFinite(minutesEntry) && minutesEntry>0 && minutesEntry<=int.MaxValue/60f)HeartPeriodDuration=Mathf.Max(1,Mathf.RoundToInt(minutesEntry*60));
            if(keysEntry.Contains("IsLevelTimerActive") && OnlineConfigs.AttemptRead<bool>("IsLevelTimerActive",out var clock))
            {enableLevelTimer=clock;if(upperEntry)Enabled(upperEntry,"TimerView",clock);}
            if(keysEntry.Contains("ProfileConfig") && OnlineConfigs.AttemptRead<string>("ProfileConfig",out var jsonEntry))
            {
                try
                {
                    var preferences=new OnlineIdentityPreferences();JsonUtility.FromJsonOverwrite(jsonEntry,preferences);
                    if(preferences!=null && preferences.NameMinLength>0 && preferences.NameMaxLength>=preferences.NameMinLength &&
                        preferences.NameChangeCosts!=null && preferences.NameChangeCosts.All(priceEntry=>priceEntry>=0))
                    {
                        IdentitySettings=new ChamberIdentitySettings{nameMinLength=preferences.NameMinLength,nameMaxLength=preferences.NameMaxLength,nameChangeCosts=preferences.NameChangeCosts};
                        if(preferences.TutorialLevel>0)identityLessonStage=preferences.TutorialLevel;
                    }
                }
                catch(ArgumentException){} // Keep the last accepted settings if the serialized config cannot be read.
            }
            if(keysEntry.Count>0 && Prepared)
            {
                if(homeEntry)AssignHomePage(homePageEntry);else RenewHud();
                if(popupEntryEntry && popupEntryEntry.name=="MoreLivesDialog")RenewHeartDisplay();
            }
        }
    }
}
