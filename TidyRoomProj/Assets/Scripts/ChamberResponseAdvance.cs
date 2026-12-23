using UnityEngine;

namespace LxHdCode
{
    public static class ChamberResponseAdvance
    {
        public static float DeliveredEntry(ChamberStage stageEntry,ChamberAdvance advance)
        {
            int aggregate=0,leftEntry=0;
            for(int iEntry=0;iEntry<stageEntry.Orders.Length;iEntry++)
            {
                int totalEntry=stageEntry.Orders[iEntry].Count;aggregate+=totalEntry;
                if(iEntry>=advance.nextOrder)leftEntry+=totalEntry;
            }
            for(int iEntry=0;iEntry<advance.basketOrders.Length;iEntry++)
            {
                int demand=advance.basketOrders[iEntry];
                if(demand>=0)leftEntry+=stageEntry.Orders[demand].Count-advance.basketCounts[iEntry];
            }
            return aggregate>0?Mathf.Clamp01(1-(float)leftEntry/aggregate):0;
        }
    }
    public sealed class ChamberResponseMilestones
    {
        static readonly float[] MilestonesEntry={.25f,.5f,.75f,.9f};
        int following;
        float shownEntry;
        public ChamberResponseMilestones(float initialEntry)
        {
            while(following<MilestonesEntry.Length && initialEntry>=MilestonesEntry[following])shownEntry=MilestonesEntry[following++];
        }
        public bool AdvanceEntry(float advance,out float usingEntry,out float toward)
        {
            usingEntry=shownEntry;toward=shownEntry;
            while(following<MilestonesEntry.Length && advance>=MilestonesEntry[following])toward=MilestonesEntry[following++];
            if(advance>=1 || toward==shownEntry)return false;
            shownEntry=toward;return true;
        }
    }
}
