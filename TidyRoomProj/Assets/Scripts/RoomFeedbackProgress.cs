using UnityEngine;

namespace TidyRoom
{
    public static class RoomFeedbackProgress
    {
        public static float Delivered(RoomLevel level,RoomProgress progress)
        {
            int total=0,remaining=0;
            for(int i=0;i<level.Orders.Length;i++)
            {
                int count=level.Orders[i].Count;total+=count;
                if(i>=progress.nextOrder)remaining+=count;
            }
            for(int i=0;i<progress.basketOrders.Length;i++)
            {
                int order=progress.basketOrders[i];
                if(order>=0)remaining+=level.Orders[order].Count-progress.basketCounts[i];
            }
            return total>0?Mathf.Clamp01(1-(float)remaining/total):0;
        }
    }
    public sealed class RoomFeedbackMilestones
    {
        static readonly float[] Milestones={.25f,.5f,.75f,.9f};
        int next;
        float shown;
        public RoomFeedbackMilestones(float initial)
        {
            while(next<Milestones.Length && initial>=Milestones[next])shown=Milestones[next++];
        }
        public bool Advance(float progress,out float from,out float to)
        {
            from=shown;to=shown;
            while(next<Milestones.Length && progress>=Milestones[next])to=Milestones[next++];
            if(progress>=1 || to==shown)return false;
            shown=to;return true;
        }
    }
}
