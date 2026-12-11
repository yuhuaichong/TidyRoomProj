using System;
using System.Collections.Generic;

namespace TidyRoom
{
    [Serializable]
    public sealed class AdContinuationConfig
    {
        public List<string> CampaignIds=new List<string>();
        public int UnlockLevel=10,MaxShowsPerDay=3,TimeDuration=30,SlotCount=-1;
        public int MinCoins=-1,MaxCoins=-1,TimeoutSeenCount=1,TrayFullSeenCount=1;
        public bool IsDisabled;

        public bool Allows(int level,int coins,int shownToday,int seenFailures,bool timedOut)
        {
            int seenLimit=timedOut?TimeoutSeenCount:TrayFullSeenCount;
            return !IsDisabled && level>=UnlockLevel &&
                (MaxShowsPerDay<0 || shownToday<MaxShowsPerDay) &&
                (seenLimit<0 || seenFailures<=seenLimit) &&
                (MinCoins<0 || coins>=MinCoins) && (MaxCoins<0 || coins<=MaxCoins);
        }
    }
}
