using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    [Serializable]
    public sealed class InterstitialConfig
    {
        public List<string> CampaignIds=new List<string>();
        public string LevelEndCondition="Both";
        public int IntervalInSeconds=200;
        public int LevelPassedCondition=26;
        public int DayPassedSinceInstallCondition;
        public bool IsDisabled;

        public bool IsEligible(bool isWin,int level,double installedDays,double elapsedSinceAd,bool hasShown,bool noAds)
        {
            bool matches=LevelEndCondition=="Both" || LevelEndCondition=="Win" && isWin ||
                LevelEndCondition=="Lose" && !isWin;
            return matches && !IsDisabled && !noAds && level>LevelPassedCondition &&
                installedDays>DayPassedSinceInstallCondition && (!hasShown || elapsedSinceAd>IntervalInSeconds);
        }
    }

    public interface IInterstitialAdProvider
    {
        bool IsReady { get; }
        void Show(AdRequest request,Action<AdOutcome> completed);
    }

    public sealed partial class RoomGame
    {
        public IInterstitialAdProvider InterstitialProvider { get; set; }
        public InterstitialConfig DefaultInterstitialConfig { get; set; }=new InterstitialConfig();
        public List<InterstitialConfig> CampaignInterstitialConfigs { get; }=new List<InterstitialConfig>();
        public string CampaignId { get; set; }="";
        AdRequest pendingInterstitial;
        long installTimeUtc;

        void InitializeAdDates()
        {
            const string key="TidyRoom.InstallTime";
            if(!long.TryParse(PlayerPrefs.GetString(key),out installTimeUtc))
            {
                installTimeUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                PlayerPrefs.SetString(key,installTimeUtc.ToString());
                PlayerPrefs.Save();
            }
        }
        void RecordAdShown()
        {
            PlayerPrefs.SetString("TidyRoom.LastAdShown",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
        }
        void ShowLevelEndInterstitial(bool isWin,Action completed)
        {
            if(Commercial){completed();return;}
            if(pendingInterstitial!=null)return;
            var provider=InterstitialProvider;
            var config=CampaignInterstitialConfigs.Find(item=>!string.IsNullOrEmpty(CampaignId) && item.CampaignIds!=null && item.CampaignIds.Contains(CampaignId))??
                DefaultInterstitialConfig;
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool hasShown=long.TryParse(PlayerPrefs.GetString("TidyRoom.LastAdShown"),out long lastShown);
            if(provider==null || config==null || !provider.IsReady ||
                !config.IsEligible(isWin,state.level,(now-installTimeUtc)/86400d,now-lastShown,hasShown,state.noAds))
            {completed();return;}
            var request=new AdRequest("interstitial-"+(++adSequence),AdPlacement.LevelEndInterstitialAd,state.level);
            pendingInterstitial=request;
            var progress=state;
            bool displayed=false;
            Action<AdOutcome> close=result=>serviceCallbacks.Enqueue(()=>
            {
                if(pendingInterstitial!=request)return;
                if(result==AdOutcome.Displayed)
                {
                    if(!displayed){displayed=true;RecordAdShown();}
                    return;
                }
                pendingInterstitial=null;
                if(result==AdOutcome.Closed && !displayed)RecordAdShown();
                if(state==progress)completed();
            });
            try{provider.Show(request,close);}
            catch(Exception){close(AdOutcome.Failed);}
        }
    }
}
