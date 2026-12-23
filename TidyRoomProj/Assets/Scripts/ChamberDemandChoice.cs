namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        static void ArrangeSavedDemandChoice(ChamberAdvance savedEntry,ChamberStage recordEntry)
        {
            // Legacy saves have no count marker and refer to the complete packaged layout.
            int priorEntry=savedEntry.activeOrderCount>0?savedEntry.activeOrderCount:recordEntry.SourceOrderCount;
            if(priorEntry==recordEntry.Orders.Length){savedEntry.activeOrderCount=recordEntry.Orders.Length;return;}

            // A different prefix changes item indices. Restart only this board, retaining
            // currency, lives, profile, purchases and already-unlocked baskets/slots.
            savedEntry.removed.Clear();savedEntry.tray.Clear();savedEntry.reserve?.Clear();
            savedEntry.basketCounts=new int[savedEntry.basketOrders.Length];
            savedEntry.nextOrder=0;
            for(int iEntry=0;iEntry<savedEntry.basketOrders.Length;iEntry++)
                savedEntry.basketOrders[iEntry]=savedEntry.nextOrder<recordEntry.Orders.Length?savedEntry.nextOrder++:-1;
            savedEntry.seconds=savedEntry.timerMaxTime=recordEntry.TimeLimit;
            savedEntry.continuesUsed=savedEntry.adContinuesUsed=savedEntry.timeoutFailures=savedEntry.trayFailures=0;
            savedEntry.coveredHintShown=savedEntry.halfwayShown=savedEntry.lost=false;
            savedEntry.activeOrderCount=recordEntry.Orders.Length;
        }
    }
}
