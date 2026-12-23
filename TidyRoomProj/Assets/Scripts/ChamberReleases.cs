using System;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        ChamberReleaseSettings configuredSlotsEntry=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardSlot);
        ChamberReleaseSettings configuredBasketsEntry=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardBucket);
        bool configuredFillEnabled=true;
        ChamberReleasePhase releaseDeal;
        bool releaseContainer;
        int releaseOffset;
        ChamberAdvance releaseAdvance;
        ChamberReleaseSettings RoundSlotsEntry=>statusEntry.slotUnlockConfig??configuredSlotsEntry;
        ChamberReleaseSettings RoundBasketsEntry=>statusEntry.basketUnlockConfig??configuredBasketsEntry;
        public int UpperLimitRackSlots=>RoundSlotsEntry.UpperLimit(7);
        public int UpperLimitBaskets=>RoundBasketsEntry.UpperLimit(3);
        void RestoreRoundReleases(ChamberAdvance advance,ChamberStage recordEntry)
        {
            advance.activeOrderCount=recordEntry.Orders.Length;
            advance.slotUnlockConfig=configuredSlotsEntry.Replicate();advance.basketUnlockConfig=configuredBasketsEntry.Replicate();advance.fillButtonActive=configuredFillEnabled;
            advance.hasUnlockSnapshot=true;
            advance.trayCapacity=advance.slotUnlockConfig.InitialEntry(7);
            int totalEntry=advance.basketUnlockConfig.InitialEntry(3);
            advance.basketOrders=new int[totalEntry];advance.basketCounts=new int[totalEntry];advance.nextOrder=0;
            for(int iEntry=0;iEntry<totalEntry;iEntry++)advance.basketOrders[iEntry]=advance.nextOrder<recordEntry.Orders.Length?advance.nextOrder++:-1;
        }
        void RestoreRoundReleasesEntry()
        {
            // Unity JSON expands null custom classes into empty objects; the marker distinguishes legacy saves.
            if(!statusEntry.hasUnlockSnapshot)
            {
                statusEntry.slotUnlockConfig=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardSlot);
                statusEntry.basketUnlockConfig=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardBucket);
                statusEntry.fillButtonActive=true;statusEntry.hasUnlockSnapshot=true;
            }
            statusEntry.slotUnlockConfig??=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardSlot);
            statusEntry.basketUnlockConfig??=ChamberReleaseSettings.Interpret(null,ChamberReleaseSettings.StandardBucket);
            statusEntry.slotUnlockConfig.Assess();statusEntry.basketUnlockConfig.Assess();
            statusEntry.trayCapacity=Mathf.Clamp(statusEntry.trayCapacity,RoundSlotsEntry.InitialEntry(7),UpperLimitRackSlots);
        }
        void BeginRelease(bool containerEntry)
        {
            if(queuedAdvert!=null || statusEntry.lost || statusEntry.removed.Count==tiles.Count)return;
            int offsetEntry=containerEntry?statusEntry.basketOrders.Length:statusEntry.trayCapacity;
            var phaseEntryEntry=(containerEntry?RoundBasketsEntry:RoundSlotsEntry).PhaseOn(offsetEntry,containerEntry?3:7);if(phaseEntryEntry==null)return;
            Action releaseEntry=containerEntry?AppendIncentivizedContainer:AppendIncentivizedSlot;
            if(phaseEntryEntry.Type==ChamberReleaseCost.Ad)
            {PresentIncentivizedAdvert(containerEntry?AdvertSlot.ObjectiveAppendIncentivizedAdvert:AdvertSlot.SlotAppendIncentivizedAdvert,releaseEntry);return;}
            releaseDeal=new ChamberReleasePhase{Type=phaseEntryEntry.Type,Price=phaseEntryEntry.Price};releaseContainer=containerEntry;releaseOffset=offsetEntry;releaseAdvance=statusEntry;
            PresentPopup(containerEntry?"BasketUnlockDialog":"TrayUnlockDialog");
        }
        void SetupReleasePopup()
        {
            bool soundEntryEntry=releaseDeal!=null && releaseAdvance==statusEntry;
            Enabled(popupEntryEntry,"Root/BuyButton",soundEntryEntry && releaseDeal.Type==ChamberReleaseCost.Coin);
            Enabled(popupEntryEntry,"Root/WatchAdButton",soundEntryEntry && releaseDeal.Type==ChamberReleaseCost.Ad);
            foreach(var captionEntry in popupEntryEntry.GetComponentsInChildren<SceneCaption>(true))
            {
                if(captionEntry.name=="CostText")captionEntry.Assign(soundEntryEntry?releaseDeal.Price.ToString():"");
            }
            Caption(popupEntryEntry,"Root/CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
        }
        bool TapReleasePopup(Vector2 spot)
        {
            if(popupEntryEntry.name!="TrayUnlockDialog" && popupEntryEntry.name!="BasketUnlockDialog")return false;
            var baseEntry=popupEntryEntry.Find("Root");
            if(HitEntry(baseEntry.Find("CloseButton"),spot)){DismissPopup();return true;}
            if(HitEntry(baseEntry.Find("CoinsButton"),spot)){EnterLossShop();return true;}
            if(!HitEntry(baseEntry.Find("BuyButton"),spot))return true;
            if(releaseDeal==null || releaseAdvance!=statusEntry || releaseDeal.Type!=ChamberReleaseCost.Coin)return true;
            int offsetEntry=releaseContainer?statusEntry.basketOrders.Length:statusEntry.trayCapacity;
            if(offsetEntry!=releaseOffset)return true;
            if(statusEntry.coins<releaseDeal.Price){EnterLossShop();return true;}
            statusEntry.coins-=releaseDeal.Price;
            bool containerEntry=releaseContainer;releaseDeal=null;
            if(containerEntry)AppendIncentivizedContainer();else AppendIncentivizedSlot();
            Commit();DismissPopup();return true;
        }
        static void ReleasePrice(Transform baseEntry,int priceEntry)
        {
            if(baseEntry)foreach(var captionEntry in baseEntry.GetComponentsInChildren<SceneCaption>(true))captionEntry.Assign(priceEntry.ToString());
        }
    }
}
