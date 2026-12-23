using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly int[] ResumePrices={900,1900,2900};
        readonly int[] paidResumptionTimes={30,30,30};
        int PaidResumptionDuration=>paidResumptionTimes[Mathf.Clamp(statusEntry.continuesUsed,0,2)];
        readonly List<Transform> holdPanels=new List<Transform>();
        bool peekingEntry;
        string shopReturnPopup;
        int ResumePrice => ResumePrices[Mathf.Clamp(statusEntry.continuesUsed,0,ResumePrices.Length-1)];
        static bool CheckLoss(string titleEntry) => titleEntry=="LevelTrayFullFailDialog"||titleEntry=="LevelTimeOutFailDialog";
        void FinishLossEntry()
        {
            CaptureHeartLoss();
            statusEntry.lost=true;Commit();Audio(SoundSampleKind.StageLose);PresentPopup("LevelLoseDialog");
        }
        void CaptureHeartLoss()
        {
            // Saved rounds from older builds charged the life when the loss was confirmed.
            if(!statusEntry.lifeReserved&&!statusEntry.lifeWasFree&&statusEntry.started&&!statusEntry.lost)SpendHeart();
            statusEntry.lifeReserved=false;
        }
        void EnterLaterLoss(bool leaveEntry)
        {
            PresentStageEndInterstitial(false,()=>FinishLossExit(leaveEntry));
        }
        void FinishLossExit(bool leaveEntry)
        {
            RestoreHearts();
            bool runAgain=!leaveEntry&&(statusEntry.lives>0||ContainsInfiniteHearts);
            EnterStage(statusEntry.level,holdHeart:runAgain);
            if(!runAgain)PresentHome();
        }
        bool DepositPending(List<int> pendingEntry,Dictionary<int,TransitPose> posesEntry,Dictionary<int,int> launchedEntry)
        {
            for(int iEntry=0;iEntry<pendingEntry.Count;iEntry++)
            {
                int containerEntry=ContainerRegarding(tiles[pendingEntry[iEntry]].KindEntry);
                if(containerEntry<0 || flyingItemsEntry.Contains(pendingEntry[iEntry]))continue;
                int objectEntry=pendingEntry[iEntry];
                pendingEntry.RemoveAt(iEntry);
                if(ReferenceEquals(pendingEntry,statusEntry.tray))objectResponse?.RackShrunk();
                HoldContainer(containerEntry);
                int priorEntryEntry=launchedEntry.TryGetValue(containerEntry,out int totalEntry)?totalEntry:0;launchedEntry[containerEntry]=priorEntryEntry+1;
                StartCoroutine(FlyEntry(tiles[objectEntry],hudEntry.Find("Baskets/Basket"+containerEntry+"/Root/ItemTarget"),containerEntry,false,posesEntry[objectEntry],priorEntryEntry*.08f));
                RenewHud();return true;
            }
            return false;
        }
        void RenewHold()
        {
            var containerEntryEntry=hudEntry.Find("Tray/EgoSlots");
            Enabled(containerEntryEntry,"Background",statusEntry.reserve.Count>0);
            while(holdPanels.Count<statusEntry.reserve.Count)
            {
                var slotEntryEntry=Instantiate(Resources.Load<GameObject>("Views/EgoSlotView"),containerEntryEntry,false).transform;
                Enabled(slotEntryEntry,"Root",true);Enabled(slotEntryEntry,"Locked",false);holdPanels.Add(slotEntryEntry);
            }
            for(int iEntry=0;iEntry<holdPanels.Count;iEntry++)
            {
                var slotEntryEntry=holdPanels[iEntry];
                slotEntryEntry.gameObject.SetActive(iEntry<statusEntry.reserve.Count);
                if(!slotEntryEntry.gameObject.activeSelf)continue;
                if(!shiftedRackTargets.ContainsKey(slotEntryEntry))slotEntryEntry.localPosition=Vector3.right*iEntry*.308f;
                var symbolEntry=slotEntryEntry.Find("Root/Icon").GetComponent<SpriteRenderer>();
                AssignRackDisplay(symbolEntry,statusEntry.reserve[iEntry]);
            }
            RepositionUtilityMessage();
        }
        void AssignRackDisplay(SpriteRenderer symbolEntry,int offsetEntry)
        {
            var imageEntry=tiles[offsetEntry].PanelEntry.sprite;
            symbolEntry.sprite=imageEntry;
            var limits=imageEntry.bounds.size;
            float sizeEntry=.23728834f/Mathf.Max(limits.x,limits.y);
            var objectEntry=stageEntry.Items[offsetEntry];
            symbolEntry.transform.localScale=new Vector3(Mathf.Sign(objectEntry.ScaleX)*sizeEntry,Mathf.Sign(objectEntry.ScaleY)*sizeEntry,1);
        }
        void SetupLoss()
        {
            var baseEntry=popupEntryEntry.Find("Root");
            Enabled(baseEntry,"Bottom/PlayOn/AdPlayOn",AllowDealResumptionAdvert());
            Caption(baseEntry,"Top/CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
            foreach(var tEntry in baseEntry.GetComponentsInChildren<SceneCaption>(true))
            {
                if(tEntry.name=="CoinText")tEntry.Assign(ResumePrice.ToString());
                if(tEntry.name!="AddText")continue;
                bool advert=false;
                for(var pEntry=tEntry.transform.parent;pEntry&&pEntry!=baseEntry;pEntry=pEntry.parent)if(pEntry.name=="AdPlayOnButton"){advert=true;break;}
                tEntry.Assign(popupEntryEntry.name=="LevelTrayFullFailDialog"?"增加 +"+(advert?AdvertResumptionSlots:3)+" 个槽位":
                    "加时 +"+(advert?AdvertResumptionDuration:PaidResumptionDuration)+"秒");
            }
            var displayEntryEntryEntry=baseEntry.Find("Center/Warnings/Root/EGO/TrayFullPreview");
            if(!displayEntryEntryEntry)return;
            Enabled(displayEntryEntryEntry.parent,"BaseText",false);
            var movement=displayEntryEntryEntry.GetComponent<ChamberLossDisplay>();
            var spritesEntry=new Sprite[statusEntry.tray.Count];var scalesEntry=new Vector3[statusEntry.tray.Count];
            for(int iEntry=0;iEntry<statusEntry.tray.Count;iEntry++)
            {
                int offsetEntry=statusEntry.tray[iEntry];spritesEntry[iEntry]=tiles[offsetEntry].PanelEntry.sprite;
                var limits=spritesEntry[iEntry].bounds.size;float sizeEntry=movement.IconMaxSize/Mathf.Max(limits.x,limits.y);
                var objectEntry=stageEntry.Items[offsetEntry];scalesEntry[iEntry]=new Vector3(Mathf.Sign(objectEntry.ScaleX)*sizeEntry,Mathf.Sign(objectEntry.ScaleY)*sizeEntry,1);
            }
            movement.SetupEntry(spritesEntry,scalesEntry,statusEntry.trayCapacity,Mathf.Min(3,statusEntry.tray.Count));
        }
        void ResumeRound(bool spendTokens=true)
        {
            int paidDuration=PaidResumptionDuration;
            if(spendTokens && statusEntry.coins<ResumePrice){EnterLossShop();return;}
            if(spendTokens){statusEntry.coins-=ResumePrice;statusEntry.continuesUsed++;}
            else statusEntry.adContinuesUsed++;
            if(popupEntryEntry.name=="LevelTrayFullFailDialog")
            {
                int totalEntry=Mathf.Min(spendTokens?3:Mathf.Clamp(AdvertResumptionSlots,1,7),statusEntry.tray.Count);
                int begin=statusEntry.tray.Count-totalEntry;
                statusEntry.reserve.AddRange(statusEntry.tray.GetRange(begin,totalEntry));statusEntry.tray.RemoveRange(begin,totalEntry);
                rackWarningShown=statusEntry.tray.Count==statusEntry.trayCapacity-1;
                Audio(SoundSampleKind.ItemsFlyOutside);
            }
            else
            {
                statusEntry.seconds+=spendTokens?paidDuration:Mathf.Max(0,AdvertResumptionDuration);
                statusEntry.timerMaxTime=Mathf.Max(statusEntry.timerMaxTime,statusEntry.seconds);
                if(clockPanel)clockPanel.AppendMoment(statusEntry.seconds);
                Audio(SoundSampleKind.MomentAdded);
            }
            if(lesson){Destroy(lesson.gameObject);lesson=null;}
            DismissPopup();RenewHud();RestartStageMelody();Commit();
        }
        void EnterLossShop()
        {
            shopReturnPopup=popupEntryEntry.name;
            PresentPopup("ShopDialog");
        }
        void DismissShop()
        {
            var priorEntry=shopReturnPopup;shopReturnPopup=null;
            if(string.IsNullOrEmpty(priorEntry))DismissPopup();else PresentPopup(priorEntry);
        }
        void PeekChamber(bool pressedEntry)
        {
            peekingEntry=pressedEntry;
            if(!popupEntryEntry)return;
            Enabled(popupEntryEntry,"Root",!pressedEntry);Enabled(popupEntryEntry,"Blackout",!pressedEntry);
        }
    }
}
