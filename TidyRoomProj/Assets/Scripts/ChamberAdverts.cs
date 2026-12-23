using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace LxHdCode
{
    public enum AdvertSlot
    {
        NoneEntry=-1, DoubleTokenIncentivizedAdvert, StageEndInterstitialAdvert, HeartsIncentivizedAdvert,
        EgoIncentivizedAdvert, SlotAppendIncentivizedAdvert, ObjectiveAppendIncentivizedAdvert, ObjectiveFillIncentivizedAdvert
    }

    public enum AdvertResolution { Incentivized, ClosedEntry, Rejected, UnavailableEntry, DisplayedEntry }

    public sealed class AdvertQuery
    {
        public string QueryId { get; }
        public AdvertSlot Slot { get; }
        public int StageEntry { get; }
        public AdvertQuery(string queryId,AdvertSlot slotEntry,int stageEntry)
        { QueryId=queryId;Slot=slotEntry;StageEntry=stageEntry; }
    }

    public interface IIncentivizedAdvertSupplier
    {
        bool CheckPrepared(AdvertSlot slotEntry);
        void Fetch(AdvertSlot slotEntry,Action<bool> doneEntry);
        // Report Rewarded only after the SDK's earned-reward callback.
        void PresentEntryEntryEntry(AdvertQuery query,Action<AdvertResolution> doneEntry);
    }

    [global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "TidyRoom", sourceAssembly: "Assembly-CSharp", sourceClassName: "RoomGame")]
public sealed partial class ChamberSession
    {
        public IIncentivizedAdvertSupplier AdvertSupplier { get; set; }
        public AdvertResumptionSettings ResumptionSettings { get; set; }
        public Func<DateTimeOffset> AdvertMomentSupplier { get; set; }=()=>DateTimeOffset.UtcNow;
        int advertResumptionSlots=1,advertResumptionDuration=30;
        public int AdvertResumptionSlots
        {
            get=>ResumptionSettings==null?advertResumptionSlots:Mathf.Clamp(ResumptionSettings.SlotCount<1?3:ResumptionSettings.SlotCount,1,7);
            set=>advertResumptionSlots=Mathf.Clamp(value,1,7);
        }
        public int AdvertResumptionDuration
        {
            get=>Mathf.Max(0,ResumptionSettings==null?advertResumptionDuration:ResumptionSettings.TimeDuration);
            set=>advertResumptionDuration=Mathf.Max(0,value);
        }
        readonly ConcurrentQueue<Action> serviceCallbacksEntry=new ConcurrentQueue<Action>();
        long advertSequence;
        AdvertQuery queuedAdvert;
        public bool CheckAdvertQueued => queuedAdvert!=null;

        void RefreshServiceCallbacks()
        {
            while(serviceCallbacksEntry.TryDequeue(out var handlerEntry))handlerEntry();
        }

        void PresentIncentivizedAdvert(AdvertSlot slotEntry,Action prize)
        {
            if(queuedAdvert!=null)return;
            if(slotEntry==AdvertSlot.EgoIncentivizedAdvert && !AllowDealResumptionAdvert()){PresentAdvertCondition();return;}
            var query=new AdvertQuery("rewarded-"+(++advertSequence),slotEntry,statusEntry.level);
            var advance=statusEntry;
            var initialPopup=popupEntryEntry;
            queuedAdvert=query;
            bool displayedEntry=false;
            Action<AdvertResolution> finish=resolution=>serviceCallbacksEntry.Enqueue(()=>
            {
                if(queuedAdvert!=query)return;
                if(resolution==AdvertResolution.DisplayedEntry)
                {
                    if(!displayedEntry)
                    {
                        displayedEntry=true;
                        if(slotEntry==AdvertSlot.EgoIncentivizedAdvert){CaptureResumptionAdvert();Commit();}
                    }
                    return;
                }
                queuedAdvert=null;
                if(statusEntry!=advance || popupEntryEntry!=initialPopup)return;
                if(resolution==AdvertResolution.Incentivized)
                {
                    if(slotEntry==AdvertSlot.EgoIncentivizedAdvert && !displayedEntry)CaptureResumptionAdvert();
                    prize();
                    Commit();
                }
                else if(resolution==AdvertResolution.ClosedEntry)PresentHoveringNotification(ChamberDirectory.CopyEntry("AD_UNABLE_TO_CLAIM_REWARD","无法领取奖励"));
                else PresentAdvertCondition();
            });
            if(AdvertSupplier==null)
            {
                finish(AdvertResolution.UnavailableEntry);
                return;
            }
            var supplier=AdvertSupplier;
            bool showingEntry=false;
            bool fetchCompleted=false;
            Action presentEntryEntryEntry=()=>
            {
                if(queuedAdvert!=query || showingEntry || statusEntry!=advance || popupEntryEntry!=initialPopup)return;
                showingEntry=true;
                try{supplier.PresentEntryEntryEntry(query,finish);}
                catch(Exception){finish(AdvertResolution.Rejected);}
            };
            try
            {
                if(supplier.CheckPrepared(slotEntry))presentEntryEntryEntry();
                else supplier.Fetch(slotEntry,prepared=>serviceCallbacksEntry.Enqueue(()=>
                {
                    if(fetchCompleted || queuedAdvert!=query)return;
                    fetchCompleted=true;
                    if(prepared)presentEntryEntryEntry();else finish(AdvertResolution.UnavailableEntry);
                }));
            }
            catch(Exception){finish(AdvertResolution.Rejected);}
        }

        void PrizeHeart()
        {
            RestoreHearts();
            AssignHeartQuantity(statusEntry.lives+1);
            RenewHeartDisplay();
        }
        string ResumptionDay()=>(AdvertMomentSupplier?.Invoke()??DateTimeOffset.UtcNow).ToString("yyyyMMdd");
        bool AllowDealResumptionAdvert()
        {
            if(ResumptionSettings==null)return true;
            int dailyEntry=statusEntry.adContinuationDay==ResumptionDay()?statusEntry.adContinuationDayCount:0;
            bool deadlineEntryEntry=popupEntryEntry && popupEntryEntry.name=="LevelTimeOutFailDialog";
            return ResumptionSettings.AllowsEntry(statusEntry.level,statusEntry.coins,dailyEntry,deadlineEntryEntry?statusEntry.timeoutFailures:statusEntry.trayFailures,deadlineEntryEntry);
        }
        void CaptureResumptionAdvert()
        {
            string dayEntry=ResumptionDay();
            if(statusEntry.adContinuationDay!=dayEntry){statusEntry.adContinuationDay=dayEntry;statusEntry.adContinuationDayCount=0;}
            statusEntry.adContinuationDayCount++;
        }
        void AppendIncentivizedSlot()
        {
            if(statusEntry.trayCapacity>=UpperLimitRackSlots)return;
            statusEntry.trayCapacity++;
            rackWarningShown=statusEntry.tray.Count==statusEntry.trayCapacity-1;
            Audio(SoundSampleKind.ReleaseEntry);
            RenewHud();
        }
        void AppendIncentivizedContainer()
        {
            if(statusEntry.basketOrders.Length>=UpperLimitBaskets)return;
            int offsetEntry=statusEntry.basketOrders.Length;
            Array.Resize(ref statusEntry.basketOrders,offsetEntry+1);
            Array.Resize(ref statusEntry.basketCounts,offsetEntry+1);
            statusEntry.basketOrders[offsetEntry]=statusEntry.nextOrder<stageEntry.Orders.Length?statusEntry.nextOrder++:-1;
            PullPendingItems();
            Audio(SoundSampleKind.ReleaseEntry);
            RenewHud();
        }
        void FillIncentivizedContainer(int offsetEntry)
        {
            int demand=statusEntry.basketOrders[offsetEntry];
            if(demand<0)return;
            int kindEntryEntry=stageEntry.Orders[demand].Type;
            int leftEntry=stageEntry.Orders[demand].Count-statusEntry.basketCounts[offsetEntry];
            for(int iEntry=tiles.Count-1;iEntry>=0 && leftEntry>0 && statusEntry.basketOrders[offsetEntry]==demand;iEntry--)
            {
                var tile=tiles[iEntry];
                if(tile.Removed || tile.KindEntry!=kindEntryEntry)continue;
                CollectEntryEntry(tile,offsetEntry);
                leftEntry--;
            }
        }
    }
}
