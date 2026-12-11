using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TidyRoom
{
    public enum PurchaseOutcome { Pending, Purchased, Cancelled, Failed, Unavailable }
    public sealed class PurchaseRequest
    {
        public string ProductId;
        public string Origin;
        public long SpecialOfferId;
    }
    public sealed class PurchaseResult
    {
        public PurchaseOutcome Outcome;
        public string ProductId;
        public string TransactionId;
        public string Receipt;
        public long PriceCents;
        public string Currency;
        public long SpecialOfferId;
    }
    public interface IPurchaseProvider
    {
        void Purchase(PurchaseRequest request,Action<PurchaseResult> completed);
        void Restore(Action<PurchaseResult> purchase,Action<bool> completed);
        void Confirm(PurchaseResult purchase);
    }
    public interface IPurchaseVerifier
    {
        void Verify(PurchaseResult purchase,Action<bool> completed);
    }

    public sealed partial class RoomGame
    {
        public IPurchaseProvider PurchaseProvider { get; set; }
        public IPurchaseVerifier PurchaseVerifier { get; set; }
        readonly HashSet<string> verifyingTransactions=new HashSet<string>();
        bool purchaseInFlight,restoring,restoreFinished,restoreFailed;
        string storeReturnDialog;

        void RefreshCurrencyDisplays()
        {
            if(home)
            {
                Label(home.Find("UI/Pages/Root/HomePage/TopUI"),"CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
                Label(home.Find("UI/Pages/Root/ShopPage"),"Background/CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
                RefreshLifeDisplay();
            }
            if(modal && modal.name=="ShopDialog")
                Label(modal.Find("Root"),"Header/CoinsButton/Button/PressDownTransform/Text",state.coins.ToString());
        }
        void ShowStoreResult(string name)
        {
            string target=modal && modal.name=="ShopDialog"?"ShopDialog":storeReturnDialog;
            RefreshCurrencyDisplays();
            ShowDialog(name);
            storeReturnDialog=target;
        }
        void CloseStoreResult()
        {
            var target=storeReturnDialog;storeReturnDialog=null;
            if(target==null)CloseDialog();else ShowDialog(target);
        }

        bool TapShop(Transform shop,Vector2 point)
        {
            var offers=shop.Find("ScrollArea/Scroll/Root/Offers/Root");
            var catalog=JsonUtility.FromJson<ShopCatalog>(Resources.Load<TextAsset>("ShopCatalog").text);
            for(int i=0;i<catalog.entries.Length;i++)
            {
                var button=offers.Find("BundleOfferEntry - "+(i+1)+"/Root/BuyButton");
                if(!Hit(button,point))continue;
                if(!purchaseInFlight && !restoring)
                    PurchaseProduct(catalog.entries[i].productId,home?"HomeShop":"FailureShop");
                return true;
            }
            return false;
        }

        public void PurchaseProduct(string productId,string origin,long specialOfferId=0)
        {
            if(purchaseInFlight || restoring)return;
            var provider=PurchaseProvider;
            if(provider==null){ShowStoreResult("NoNetworkDialog");return;}
            var offer=ResolveNoAdsPurchase(productId,specialOfferId);
            if(specialOfferId!=0 && offer==null){ShowStoreResult("NoNetworkDialog");return;}
            long generation=backendGeneration;
            purchaseInFlight=true;
            try
            {
                provider.Purchase(new PurchaseRequest{ProductId=productId,Origin=origin,SpecialOfferId=offer?.id??0},
                    result=>serviceCallbacks.Enqueue(()=>
                    {
                        if(generation!=backendGeneration){purchaseInFlight=false;return;}
                        if(result?.Outcome==PurchaseOutcome.Purchased && result.ProductId!=productId){purchaseInFlight=false;ShowStoreResult("NoNetworkDialog");return;}
                        ProcessPurchase(provider,result,offer);
                    }));
            }
            catch(Exception){purchaseInFlight=false;ShowStoreResult("NoNetworkDialog");}
        }

        void ProcessPurchase(IPurchaseProvider provider,PurchaseResult result,RoomNoAdsCampaign capturedOffer=null)
        {
            if(result==null){purchaseInFlight=false;restoreFailed=true;ShowStoreResult("NoNetworkDialog");return;}
            if(result.Outcome==PurchaseOutcome.Pending)return;
            purchaseInFlight=false;
            if(result.Outcome!=PurchaseOutcome.Purchased)
            {
                restoreFailed|=restoring;
                ShowStoreResult(result.Outcome==PurchaseOutcome.Cancelled?"PurchaseCanceledPopUp":"NoNetworkDialog");
                return;
            }
            if(capturedOffer!=null)
            {
                if(result.SpecialOfferId!=0 && result.SpecialOfferId!=capturedOffer.id){ShowStoreResult("NoNetworkDialog");return;}
                result=PurchaseCampaign(result,capturedOffer.id);
            }
            var catalog=JsonUtility.FromJson<ShopCatalog>(Resources.Load<TextAsset>("ShopCatalog").text);
            var product=Array.Find(catalog.entries,entry=>entry.productId==result.ProductId);
            if(product==null)
            {
                var bundles=JsonUtility.FromJson<ShopCatalog>(Resources.Load<TextAsset>("BundleCatalog").text);
                product=Array.Find(bundles.entries,entry=>entry.productId==result.ProductId);
            }
            RoomNoAdsCampaign noAdsOffer=null;
            if(product==null)
            {
                noAdsOffer=capturedOffer??ResolveNoAdsPurchase(result.ProductId,result.SpecialOfferId);
                if(noAdsOffer!=null)
                    try{product=NoAdsProduct(noAdsOffer);if(result.SpecialOfferId==0)result=PurchaseCampaign(result,noAdsOffer.id);}
                    catch(Exception error) when(error is ArgumentException || error is OverflowException){product=null;}
            }
            if(product==null || string.IsNullOrEmpty(result.TransactionId) || string.IsNullOrEmpty(result.Receipt))
            {restoreFailed|=restoring;ShowStoreResult("NoNetworkDialog");return;}
            state.purchaseTransactions??=new List<string>();
            if(state.purchaseTransactions.Contains(result.TransactionId))
            {ConfirmPurchase(provider,result);return;}
            if(!verifyingTransactions.Add(result.TransactionId))return;
            if(PurchaseVerifier==null)
            {
                verifyingTransactions.Remove(result.TransactionId);
                restoreFailed|=restoring;
                ShowStoreResult("NoNetworkDialog");
                return;
            }
            long verificationGeneration=backendGeneration;
            Action<bool> complete=accepted=>serviceCallbacks.Enqueue(()=>
            {
                if(!verifyingTransactions.Remove(result.TransactionId))return;
                if(verificationGeneration!=backendGeneration){restoreFailed|=restoring;FinishRestoreIfReady();return;}
                bool alreadyPurchased=noAdsOffer!=null && (noAdsOffer.purchased || NoAdsCache.entries.Any(value=>value.id==noAdsOffer.id && value.purchased));
                if(!accepted || !alreadyPurchased && !GrantStoreProduct(product))
                {
                    restoreFailed|=restoring;
                    ShowStoreResult("NoNetworkDialog");
                }
                else
                {
                    state.purchaseTransactions.Add(result.TransactionId);
                    // Balance and transaction receipt are committed in the same saved JSON.
                    if(noAdsOffer!=null){state.noAds=true;MarkNoAdsPurchased(noAdsOffer);}else Persist();
                    RefreshCurrencyDisplays();
                    ConfirmPurchase(provider,result);
                    if(!restoring)ShowStoreResult("PurchaseSuccessPopUp");
                }
                FinishRestoreIfReady();
            });
            try{PurchaseVerifier.Verify(result,complete);}
            catch(Exception){complete(false);}
        }

        void ConfirmPurchase(IPurchaseProvider provider,PurchaseResult result)
        {
            try{provider.Confirm(result);}
            catch(Exception)
            {
                // Leave the store order pending. A redelivery will find the saved transaction.
            }
        }
        static PurchaseResult PurchaseCampaign(PurchaseResult result,long id)=>new PurchaseResult
        {
            Outcome=result.Outcome,ProductId=result.ProductId,TransactionId=result.TransactionId,Receipt=result.Receipt,
            PriceCents=result.PriceCents,Currency=result.Currency,SpecialOfferId=id
        };

        void RestorePurchases()
        {
            if(restoring || purchaseInFlight)return;
            var provider=PurchaseProvider;
            if(provider==null){ShowStoreResult("NoNetworkDialog");return;}
            restoring=true;restoreFinished=false;restoreFailed=false;
            try
            {
                provider.Restore(result=>serviceCallbacks.Enqueue(()=>ProcessPurchase(provider,result)),
                    success=>serviceCallbacks.Enqueue(()=>
                    {
                        restoreFinished=true;restoreFailed|=!success;FinishRestoreIfReady();
                    }));
            }
            catch(Exception)
            {
                restoreFinished=true;restoreFailed=true;FinishRestoreIfReady();
            }
        }

        void FinishRestoreIfReady()
        {
            if(!restoring || !restoreFinished || verifyingTransactions.Count>0)return;
            restoring=false;
            ShowStoreResult(restoreFailed?"NoNetworkDialog":"PurchaseRestoredPopUp");
        }
    }
}
