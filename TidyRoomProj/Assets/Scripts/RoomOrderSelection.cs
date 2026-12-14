namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        static void PrepareSavedOrderSelection(RoomProgress saved,RoomLevel data)
        {
            // Legacy saves have no count marker and refer to the complete packaged layout.
            int previous=saved.activeOrderCount>0?saved.activeOrderCount:data.SourceOrderCount;
            if(previous==data.Orders.Length){saved.activeOrderCount=data.Orders.Length;return;}

            // A different prefix changes item indices. Restart only this board, retaining
            // currency, lives, profile, purchases and already-unlocked baskets/slots.
            saved.removed.Clear();saved.tray.Clear();saved.reserve?.Clear();
            saved.basketCounts=new int[saved.basketOrders.Length];
            saved.nextOrder=0;
            for(int i=0;i<saved.basketOrders.Length;i++)
                saved.basketOrders[i]=saved.nextOrder<data.Orders.Length?saved.nextOrder++:-1;
            saved.seconds=saved.timerMaxTime=data.TimeLimit;
            saved.continuesUsed=saved.adContinuesUsed=saved.timeoutFailures=saved.trayFailures=0;
            saved.coveredHintShown=saved.halfwayShown=saved.lost=false;
            saved.activeOrderCount=data.Orders.Length;
        }
    }
}
