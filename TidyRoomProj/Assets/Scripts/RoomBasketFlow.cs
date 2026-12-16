using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly Dictionary<int,int> basketFlights=new Dictionary<int,int>();
        readonly HashSet<int> completingBaskets=new HashSet<int>();
        int BasketInFlight(int basket)=>basketFlights.TryGetValue(basket,out int count)?count:0;
        int BasketLanded(int basket)=>Mathf.Max(0,state.basketCounts[basket]-BasketInFlight(basket));
        RoomBasketComplete BasketMotion(int basket)=>hud.Find("Baskets/Basket"+basket).GetComponent<RoomBasketComplete>();
        bool BasketAvailable(int basket)
        {
            if(basket<0 || basket>=state.basketOrders.Length || completingBaskets.Contains(basket))return false;
            int order=state.basketOrders[basket];
            return order>=0 && state.basketCounts[basket]<level.Orders[order].Count;
        }
        void ClearBasketFlow()
        {
            FlushTrayMotion();
            basketFlights.Clear();completingBaskets.Clear();
            if(!hud)return;
            foreach(var view in hud.GetComponentsInChildren<RoomBasketComplete>(true))view.StopAndRestore();
        }
        void ReserveBasket(int basket)
        {
            state.basketCounts[basket]++;
            basketFlights[basket]=BasketInFlight(basket)+1;
        }
        void BasketArrived(int basket)
        {
            int remaining=Mathf.Max(0,BasketInFlight(basket)-1);
            if(remaining==0)basketFlights.Remove(basket);else basketFlights[basket]=remaining;
            RefreshHud();
            BasketMotion(basket).PlayLand();
            int order=state.basketOrders[basket];
            if(order>=0 && remaining==0 && state.basketCounts[basket]>=level.Orders[order].Count)BeginBasketCompletion(basket);
        }
        void BeginBasketCompletion(int basket)
        {
            if(!completingBaskets.Add(basket))return;
            var view=BasketMotion(basket);
            if(basketBounces.TryGetValue(view.transform,out var bounce))
            {
                if(bounce.routine!=null)StopCoroutine(bounce.routine);
                view.transform.localPosition=bounce.position;view.transform.localScale=bounce.scale;basketBounces.Remove(view.transform);
            }
            var round=state;
            view.PlayComplete(()=>
            {
                if(state!=round)return;
                state.basketCounts[basket]=0;
                state.basketOrders[basket]=state.nextOrder<level.Orders.Length?state.nextOrder++:-1;
                int completed=state.nextOrder;
                foreach(int active in state.basketOrders)if(active>=0)completed--;
                if(!state.halfwayShown && completed*2>=level.Orders.Length && completed<level.Orders.Length)
                {state.halfwayShown=true;ShowRoomToast("HalfwayToast");}
                Persist();
                if(state.basketOrders[basket]<0)
                {
                    completingBaskets.Remove(basket);RefreshHud();CheckRoundCompletion();return;
                }
                view.StopAndRestore();RefreshHud();Sound(AudioClipType.BasketAppear);
                view.PlayNewOrder(()=>
                {
                    if(state!=round)return;
                    completingBaskets.Remove(basket);PullWaitingItems();RefreshHud();Persist();CheckRoundCompletion();
                });
            },type=>Sound(type));
        }
        void PullWaitingItems()
        {
            if(!HasWaitingMatch(state.reserve) && !HasWaitingMatch(state.tray))return;
            FlushTrayMotion();
            var poses=new Dictionary<int,FlightPose>();
            for(int i=0;i<state.tray.Count;i++)poses[state.tray[i]]=new FlightPose(hud.Find("Tray/Slot"+i+"/Root/Icon").GetComponent<SpriteRenderer>());
            for(int i=0;i<state.reserve.Count;i++)poses[state.reserve[i]]=new FlightPose(reserveViews[i].Find("Root/Icon").GetComponent<SpriteRenderer>());
            var launched=new Dictionary<int,int>();
            // Preserve every source pose before changing slot indices; native reserve entries lead the batch.
            while(DepositWaiting(state.reserve,poses,launched)||DepositWaiting(state.tray,poses,launched)){}
            int total=0;foreach(int count in launched.Values)total+=count;
            Sound(AudioClipType.ItemsFlyOut,.2f);BeginTrayMotion(poses,.24f+Mathf.Max(0,total-1)*.08f);
        }
        bool HasWaitingMatch(List<int> waiting)
        {foreach(int item in waiting)if(!flyingItems.Contains(item) && BasketFor(pieces[item].Type)>=0)return true;return false;}
        void ResumeCompletedBaskets()
        {
            if(state.lost)return;
            for(int i=0;i<state.basketOrders.Length;i++)
            {
                int order=state.basketOrders[i];
                if(order>=0 && state.basketCounts[i]>=level.Orders[order].Count)BeginBasketCompletion(i);
            }
            PullWaitingItems();
        }
        void CheckRoundCompletion()
        {
            if(state==null || state.lost || home || modal || flights.Count>0 || completingBaskets.Count>0 || Commercial&&Commercial.BlocksInput)return;
            if(Array.TrueForAll(state.basketOrders,order=>order<0) && state.nextOrder>=level.Orders.Length)
            {Sound(AudioClipType.LevelWin);ShowDialog("LevelWinDialog");}
            else if(state.tray.Count>=state.trayCapacity)
            {state.trayFailures++;Sound(AudioClipType.LevelFail);ShowDialog("LevelTrayFullFailDialog");}
        }
    }
}
