using System;
using System.Collections.Generic;

namespace LxHdCode
{
    [Serializable]
    public sealed class AdvertResumptionSettings
    {
        public List<string> CampaignIds=new List<string>();
        public int UnlockLevel=10,MaxShowsPerDay=3,TimeDuration=30,SlotCount=-1;
        public int MinCoins=-1,MaxCoins=-1,TimeoutSeenCount=1,TrayFullSeenCount=1;
        public bool IsDisabled;

        public bool AllowsEntry(int stageEntry,int tokens,int shownTodayEntry,int seenFailuresEntry,bool timedOutside)
        {
            int seenLimitEntry=timedOutside?TimeoutSeenCount:TrayFullSeenCount;
            return !IsDisabled && stageEntry>=UnlockLevel &&
                (MaxShowsPerDay<0 || shownTodayEntry<MaxShowsPerDay) &&
                (seenLimitEntry<0 || seenFailuresEntry<=seenLimitEntry) &&
                (MinCoins<0 || tokens>=MinCoins) && (MaxCoins<0 || tokens<=MaxCoins);
        }
    }
}
