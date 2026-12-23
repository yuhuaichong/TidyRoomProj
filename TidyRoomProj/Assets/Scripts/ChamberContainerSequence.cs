using System;
using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly Dictionary<int,int> containerFlights=new Dictionary<int,int>();
        readonly HashSet<int> completingBasketsEntry=new HashSet<int>();
        int ContainerWithinTransit(int containerEntry)=>containerFlights.TryGetValue(containerEntry,out int totalEntry)?totalEntry:0;
        int ContainerLanded(int containerEntry)=>Mathf.Max(0,statusEntry.basketCounts[containerEntry]-ContainerWithinTransit(containerEntry));
        ChamberContainerFinish ContainerMovement(int containerEntry)=>hudEntry.Find("Baskets/Basket"+containerEntry).GetComponent<ChamberContainerFinish>();
        bool ContainerAccessible(int containerEntry)
        {
            if(containerEntry<0 || containerEntry>=statusEntry.basketOrders.Length || completingBasketsEntry.Contains(containerEntry))return false;
            int demand=statusEntry.basketOrders[containerEntry];
            return demand>=0 && statusEntry.basketCounts[containerEntry]<stageEntry.Orders[demand].Count;
        }
        void ResetContainerSequence()
        {
            FlushRackMovement();
            containerFlights.Clear();completingBasketsEntry.Clear();
            if(!hudEntry)return;
            foreach(var panelEntry in hudEntry.GetComponentsInChildren<ChamberContainerFinish>(true))panelEntry.HaltAndRestore();
        }
        void HoldContainer(int containerEntry)
        {
            statusEntry.basketCounts[containerEntry]++;
            containerFlights[containerEntry]=ContainerWithinTransit(containerEntry)+1;
        }
        void ContainerArrived(int containerEntry)
        {
            int leftEntry=Mathf.Max(0,ContainerWithinTransit(containerEntry)-1);
            if(leftEntry==0)containerFlights.Remove(containerEntry);else containerFlights[containerEntry]=leftEntry;
            RenewHud();
            ContainerMovement(containerEntry).RunLand();
            int demand=statusEntry.basketOrders[containerEntry];
            if(demand>=0 && leftEntry==0 && statusEntry.basketCounts[containerEntry]>=stageEntry.Orders[demand].Count)BeginContainerFinishing(containerEntry);
        }
        void BeginContainerFinishing(int containerEntry)
        {
            if(!completingBasketsEntry.Add(containerEntry))return;
            var panelEntry=ContainerMovement(containerEntry);
            if(containerBounces.TryGetValue(panelEntry.transform,out var bounceEntry))
            {
                if(bounceEntry.routine!=null)StopCoroutine(bounceEntry.routine);
                panelEntry.transform.localPosition=bounceEntry.position;panelEntry.transform.localScale=bounceEntry.scale;containerBounces.Remove(panelEntry.transform);
            }
            var roundEntry=statusEntry;
            panelEntry.RunFinish(()=>
            {
                if(statusEntry!=roundEntry)return;
                statusEntry.basketCounts[containerEntry]=0;
                statusEntry.basketOrders[containerEntry]=statusEntry.nextOrder<stageEntry.Orders.Length?statusEntry.nextOrder++:-1;
                int doneEntry=statusEntry.nextOrder;
                foreach(int enabledEntry in statusEntry.basketOrders)if(enabledEntry>=0)doneEntry--;
                if(!statusEntry.halfwayShown && doneEntry*2>=stageEntry.Orders.Length && doneEntry<stageEntry.Orders.Length)
                {statusEntry.halfwayShown=true;PresentChamberMessage("HalfwayToast");}
                Commit();
                if(statusEntry.basketOrders[containerEntry]<0)
                {
                    completingBasketsEntry.Remove(containerEntry);RenewHud();InspectRoundFinishing();return;
                }
                panelEntry.HaltAndRestore();RenewHud();Audio(SoundSampleKind.ContainerAppear);
                panelEntry.RunNewDemand(()=>
                {
                    if(statusEntry!=roundEntry)return;
                    completingBasketsEntry.Remove(containerEntry);PullPendingItems();RenewHud();Commit();InspectRoundFinishing();
                });
            },kindEntryEntry=>Audio(kindEntryEntry));
        }
        void PullPendingItems()
        {
            if(!ContainsPendingPair(statusEntry.reserve) && !ContainsPendingPair(statusEntry.tray))return;
            FlushRackMovement();
            var posesEntry=new Dictionary<int,TransitPose>();
            for(int iEntry=0;iEntry<statusEntry.tray.Count;iEntry++)posesEntry[statusEntry.tray[iEntry]]=new TransitPose(hudEntry.Find("Tray/Slot"+iEntry+"/Root/Icon").GetComponent<SpriteRenderer>());
            for(int iEntry=0;iEntry<statusEntry.reserve.Count;iEntry++)posesEntry[statusEntry.reserve[iEntry]]=new TransitPose(holdPanels[iEntry].Find("Root/Icon").GetComponent<SpriteRenderer>());
            var launchedEntry=new Dictionary<int,int>();
            // Preserve every source pose before changing slot indices; native reserve entries lead the batch.
            while(DepositPending(statusEntry.reserve,posesEntry,launchedEntry)||DepositPending(statusEntry.tray,posesEntry,launchedEntry)){}
            int aggregate=0;foreach(int totalEntry in launchedEntry.Values)aggregate+=totalEntry;
            Audio(SoundSampleKind.ItemsFlyOutside,.2f);BeginRackMovement(posesEntry,.24f+Mathf.Max(0,aggregate-1)*.08f);
        }
        bool ContainsPendingPair(List<int> pendingEntry)
        {foreach(int objectEntry in pendingEntry)if(!flyingItemsEntry.Contains(objectEntry) && ContainerRegarding(tiles[objectEntry].KindEntry)>=0)return true;return false;}
        void ResumeDoneBaskets()
        {
            if(statusEntry.lost)return;
            for(int iEntry=0;iEntry<statusEntry.basketOrders.Length;iEntry++)
            {
                int demand=statusEntry.basketOrders[iEntry];
                if(demand>=0 && statusEntry.basketCounts[iEntry]>=stageEntry.Orders[demand].Count)BeginContainerFinishing(iEntry);
            }
            PullPendingItems();
        }
        void InspectRoundFinishing()
        {
            if(statusEntry==null || statusEntry.lost || homeEntry || popupEntryEntry || flightsEntry.Count>0 || completingBasketsEntry.Count>0)return;
            if(Array.TrueForAll(statusEntry.basketOrders,demand=>demand<0) && statusEntry.nextOrder>=stageEntry.Orders.Length)
            {Audio(SoundSampleKind.StageVictory);PresentPopup("LevelWinDialog");}
            else if(statusEntry.tray.Count>=statusEntry.trayCapacity)
            {statusEntry.trayFailures++;Audio(SoundSampleKind.StageFail);PresentPopup("LevelTrayFullFailDialog");}
        }
    }
}
