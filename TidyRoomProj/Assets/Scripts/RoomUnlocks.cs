using System;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        RoomUnlockConfig configuredSlots=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultSlot);
        RoomUnlockConfig configuredBaskets=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultBucket);
        bool configuredFillActive=true;
        RoomUnlockStep unlockOffer;
        bool unlockBasket;
        int unlockIndex;
        RoomProgress unlockProgress;
        RoomUnlockConfig RoundSlots=>state.slotUnlockConfig??configuredSlots;
        RoomUnlockConfig RoundBaskets=>state.basketUnlockConfig??configuredBaskets;
        public int MaximumTraySlots=>RoundSlots.Maximum(7);
        public int MaximumBaskets=>RoundBaskets.Maximum(3);
        void ResetRoundUnlocks(RoomProgress progress,RoomLevel data)
        {
            progress.activeOrderCount=data.Orders.Length;
            progress.slotUnlockConfig=configuredSlots.Clone();progress.basketUnlockConfig=configuredBaskets.Clone();progress.fillButtonActive=configuredFillActive;
            progress.hasUnlockSnapshot=true;
            progress.trayCapacity=progress.slotUnlockConfig.Initial(7);
            int count=progress.basketUnlockConfig.Initial(3);
            progress.basketOrders=new int[count];progress.basketCounts=new int[count];progress.nextOrder=0;
            for(int i=0;i<count;i++)progress.basketOrders[i]=progress.nextOrder<data.Orders.Length?progress.nextOrder++:-1;
        }
        void RestoreRoundUnlocks()
        {
            // Unity JSON expands null custom classes into empty objects; the marker distinguishes legacy saves.
            if(!state.hasUnlockSnapshot)
            {
                state.slotUnlockConfig=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultSlot);
                state.basketUnlockConfig=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultBucket);
                state.fillButtonActive=true;state.hasUnlockSnapshot=true;
            }
            state.slotUnlockConfig??=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultSlot);
            state.basketUnlockConfig??=RoomUnlockConfig.Parse(null,RoomUnlockConfig.DefaultBucket);
            state.slotUnlockConfig.Validate();state.basketUnlockConfig.Validate();
            state.trayCapacity=Mathf.Clamp(state.trayCapacity,RoundSlots.Initial(7),MaximumTraySlots);
        }
        void BeginUnlock(bool basket)
        {
            if(pendingAd!=null || state.lost || state.removed.Count==pieces.Count)return;
            int index=basket?state.basketOrders.Length:state.trayCapacity;
            var step=(basket?RoundBaskets:RoundSlots).StepAt(index,basket?3:7);if(step==null)return;
            Action unlock=basket?AddRewardedBasket:AddRewardedSlot;
            if(step.Type==RoomUnlockCost.Ad)
            {ShowRewardedAd(basket?AdPlacement.ObjectiveAddRewardedAd:AdPlacement.SlotAddRewardedAd,unlock);return;}
            unlockOffer=new RoomUnlockStep{Type=step.Type,Price=step.Price};unlockBasket=basket;unlockIndex=index;unlockProgress=state;
            ShowDialog(basket?"BasketUnlockDialog":"TrayUnlockDialog");
        }
        void SetupUnlockDialog()
        {
            bool valid=unlockOffer!=null && unlockProgress==state;
            Active(modal,"Root/BuyButton",valid && unlockOffer.Type==RoomUnlockCost.Coin);
            Active(modal,"Root/WatchAdButton",valid && unlockOffer.Type==RoomUnlockCost.Ad);
            foreach(var label in modal.GetComponentsInChildren<WorldLabel>(true))
            {
                if(label.name=="CostText")label.Set(valid?unlockOffer.Price.ToString():"");
            }
            Label(modal,"Root/CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
        }
        bool TapUnlockDialog(Vector2 point)
        {
            if(modal.name!="TrayUnlockDialog" && modal.name!="BasketUnlockDialog")return false;
            var root=modal.Find("Root");
            if(Hit(root.Find("CloseButton"),point)){CloseDialog();return true;}
            if(Hit(root.Find("CoinsButton"),point)){OpenFailureShop();return true;}
            if(!Hit(root.Find("BuyButton"),point))return true;
            if(unlockOffer==null || unlockProgress!=state || unlockOffer.Type!=RoomUnlockCost.Coin)return true;
            int index=unlockBasket?state.basketOrders.Length:state.trayCapacity;
            if(index!=unlockIndex)return true;
            if(state.coins<unlockOffer.Price){OpenFailureShop();return true;}
            state.coins-=unlockOffer.Price;
            bool basket=unlockBasket;unlockOffer=null;
            if(basket)AddRewardedBasket();else AddRewardedSlot();
            Persist();CloseDialog();return true;
        }
        static void UnlockPrice(Transform root,int price)
        {
            if(root)foreach(var label in root.GetComponentsInChildren<WorldLabel>(true))label.Set(price.ToString());
        }
    }
}
