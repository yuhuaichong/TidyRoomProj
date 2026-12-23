using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    [Serializable]
    public sealed class InterstitialSettings
    {
        public List<string> CampaignIds=new List<string>();
        public string LevelEndCondition="Both";
        public int IntervalInSeconds=200;
        public int LevelPassedCondition=26;
        public int DayPassedSinceInstallCondition;
        public bool IsDisabled;

        public bool CheckEligible(bool checkVictory,int stageEntry,double installedDaysEntry,double passedSinceAdvert,bool containsShown,bool noAdverts)
        {
            bool matchesEntry=LevelEndCondition=="Both" || LevelEndCondition=="Win" && checkVictory ||
                LevelEndCondition=="Lose" && !checkVictory;
            return matchesEntry && !IsDisabled && !noAdverts && stageEntry>LevelPassedCondition &&
                installedDaysEntry>DayPassedSinceInstallCondition && (!containsShown || passedSinceAdvert>IntervalInSeconds);
        }
    }

    public interface IInterstitialAdvertSupplier
    {
        bool CheckPrepared { get; }
        void PresentEntryEntryEntry(AdvertQuery query,Action<AdvertResolution> doneEntry);
    }

    public sealed partial class ChamberSession
    {
        public IInterstitialAdvertSupplier InterstitialSupplier { get; set; }
        public InterstitialSettings StandardInterstitialSettings { get; set; }=new InterstitialSettings();
        public List<InterstitialSettings> PromotionInterstitialConfigs { get; }=new List<InterstitialSettings>();
        public string PromotionId { get; set; }="";
        AdvertQuery queuedInterstitial;
        long installMomentUtc;

        void PrepareAdvertDates()
        {
            const string codeEntry="TidyRoom.InstallTime";
            if(!long.TryParse(PlayerPrefs.GetString(codeEntry),out installMomentUtc))
            {
                installMomentUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                PlayerPrefs.SetString(codeEntry,installMomentUtc.ToString());
                PlayerPrefs.Save();
            }
        }
        void CaptureAdvertShown()
        {
            PlayerPrefs.SetString("TidyRoom.LastAdShown",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
        }
        void PresentStageEndInterstitial(bool checkVictory,Action doneEntry)
        {
            if(queuedInterstitial!=null)return;
            var supplier=InterstitialSupplier;
            var settingsEntry=PromotionInterstitialConfigs.Find(objectEntry=>!string.IsNullOrEmpty(PromotionId) && objectEntry.CampaignIds!=null && objectEntry.CampaignIds.Contains(PromotionId))??
                StandardInterstitialSettings;
            long nowEntry=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool containsShown=long.TryParse(PlayerPrefs.GetString("TidyRoom.LastAdShown"),out long latestShown);
            if(supplier==null || settingsEntry==null || !supplier.CheckPrepared ||
                !settingsEntry.CheckEligible(checkVictory,statusEntry.level,(nowEntry-installMomentUtc)/86400d,nowEntry-latestShown,containsShown,statusEntry.noAds))
            {doneEntry();return;}
            var query=new AdvertQuery("interstitial-"+(++advertSequence),AdvertSlot.StageEndInterstitialAdvert,statusEntry.level);
            queuedInterstitial=query;
            var advance=statusEntry;
            bool displayedEntry=false;
            Action<AdvertResolution> dismiss=outcomeEntry=>serviceCallbacksEntry.Enqueue(()=>
            {
                if(queuedInterstitial!=query)return;
                if(outcomeEntry==AdvertResolution.DisplayedEntry)
                {
                    if(!displayedEntry){displayedEntry=true;CaptureAdvertShown();}
                    return;
                }
                queuedInterstitial=null;
                if(outcomeEntry==AdvertResolution.ClosedEntry && !displayedEntry)CaptureAdvertShown();
                if(statusEntry==advance)doneEntry();
            });
            try{supplier.PresentEntryEntryEntry(query,dismiss);}
            catch(Exception){dismiss(AdvertResolution.Rejected);}
        }
    }
}
