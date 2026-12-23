using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LxHdCode
{
    public enum PaymentResolution { Queued, PurchasedEntry, CancelledEntry, Rejected, UnavailableEntry }
    public sealed class PaymentQuery
    {
        public string ProductId;
        public string Origin;
        public long SpecialOfferId;
    }
    public sealed class PaymentOutcome
    {
        public PaymentResolution Outcome;
        public string ProductId;
        public string TransactionId;
        public string Receipt;
        public long PriceCents;
        public string Currency;
        public long SpecialOfferId;
    }
    public interface IPaymentSupplier
    {
        void Payment(PaymentQuery query,Action<PaymentOutcome> doneEntry);
        void RestoreEntry(Action<PaymentOutcome> payment,Action<bool> doneEntry);
        void Approve(PaymentOutcome payment);
    }
    public interface IPaymentValidator
    {
        void VerifyEntry(PaymentOutcome payment,Action<bool> doneEntry);
    }

    public sealed partial class ChamberSession
    {
        public IPaymentSupplier PaymentSupplier { get; set; }
        public IPaymentValidator PaymentValidator { get; set; }
        readonly HashSet<string> verifyingTransactionsEntry=new HashSet<string>();
        bool paymentWithinTransit,restoringEntry,restoreCompleted,restoreRejected;
        string repositoryReturnPopup;

        void RenewCurrencyDisplays()
        {
            if(homeEntry)
            {
                Caption(homeEntry.Find("UI/Pages/Root/HomePage/TopUI"),"CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
                Caption(homeEntry.Find("UI/Pages/Root/ShopPage"),"Background/CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
                RenewHeartDisplay();
            }
            if(popupEntryEntry && popupEntryEntry.name=="ShopDialog")
                Caption(popupEntryEntry.Find("Root"),"Header/CoinsButton/Button/PressDownTransform/Text",statusEntry.coins.ToString());
        }
        void PresentRepositoryOutcome(string titleEntry)
        {
            string destinationEntryEntry=popupEntryEntry && popupEntryEntry.name=="ShopDialog"?"ShopDialog":repositoryReturnPopup;
            RenewCurrencyDisplays();
            PresentPopup(titleEntry);
            repositoryReturnPopup=destinationEntryEntry;
        }
        void DismissRepositoryOutcome()
        {
            var destinationEntryEntry=repositoryReturnPopup;repositoryReturnPopup=null;
            if(destinationEntryEntry==null)DismissPopup();else PresentPopup(destinationEntryEntry);
        }

        bool TapShopEntry(Transform shopEntry,Vector2 spot)
        {
            var deals=shopEntry.Find("ScrollArea/Scroll/Root/Offers/Root");
            var directory=JsonUtility.FromJson<ShopDirectory>(Resources.Load<TextAsset>("ShopCatalog").text);
            for(int iEntry=0;iEntry<directory.entries.Length;iEntry++)
            {
                var controlEntry=deals.Find("BundleOfferEntry - "+(iEntry+1)+"/Root/BuyButton");
                if(!HitEntry(controlEntry,spot))continue;
                if(!paymentWithinTransit && !restoringEntry)
                    PaymentProduct(directory.entries[iEntry].productId,homeEntry?"HomeShop":"FailureShop");
                return true;
            }
            return false;
        }

        public void PaymentProduct(string productIdEntry,string originEntry,long featuredDealId=0)
        {
            if(paymentWithinTransit || restoringEntry)return;
            var supplier=PaymentSupplier;
            if(supplier==null){PresentRepositoryOutcome("NoNetworkDialog");return;}
            var deal=DetermineNoAdvertsPayment(productIdEntry,featuredDealId);
            if(featuredDealId!=0 && deal==null){PresentRepositoryOutcome("NoNetworkDialog");return;}
            long generationEntry=backendGenerationEntry;
            paymentWithinTransit=true;
            try
            {
                supplier.Payment(new PaymentQuery{ProductId=productIdEntry,Origin=originEntry,SpecialOfferId=deal?.id??0},
                    outcomeEntry=>serviceCallbacksEntry.Enqueue(()=>
                    {
                        if(generationEntry!=backendGenerationEntry){paymentWithinTransit=false;return;}
                        if(outcomeEntry?.Outcome==PaymentResolution.PurchasedEntry && outcomeEntry.ProductId!=productIdEntry){paymentWithinTransit=false;PresentRepositoryOutcome("NoNetworkDialog");return;}
                        HandlePayment(supplier,outcomeEntry,deal);
                    }));
            }
            catch(Exception){paymentWithinTransit=false;PresentRepositoryOutcome("NoNetworkDialog");}
        }

        void HandlePayment(IPaymentSupplier supplier,PaymentOutcome outcomeEntry,ChamberNoAdvertsPromotion capturedDeal=null)
        {
            if(outcomeEntry==null){paymentWithinTransit=false;restoreRejected=true;PresentRepositoryOutcome("NoNetworkDialog");return;}
            if(outcomeEntry.Outcome==PaymentResolution.Queued)return;
            paymentWithinTransit=false;
            if(outcomeEntry.Outcome!=PaymentResolution.PurchasedEntry)
            {
                restoreRejected|=restoringEntry;
                PresentRepositoryOutcome(outcomeEntry.Outcome==PaymentResolution.CancelledEntry?"PurchaseCanceledPopUp":"NoNetworkDialog");
                return;
            }
            if(capturedDeal!=null)
            {
                if(outcomeEntry.SpecialOfferId!=0 && outcomeEntry.SpecialOfferId!=capturedDeal.id){PresentRepositoryOutcome("NoNetworkDialog");return;}
                outcomeEntry=PaymentPromotion(outcomeEntry,capturedDeal.id);
            }
            var directory=JsonUtility.FromJson<ShopDirectory>(Resources.Load<TextAsset>("ShopCatalog").text);
            var productEntry=Array.Find(directory.entries,elementEntryEntry=>elementEntryEntry.productId==outcomeEntry.ProductId);
            if(productEntry==null)
            {
                var bundlesEntry=JsonUtility.FromJson<ShopDirectory>(Resources.Load<TextAsset>("BundleCatalog").text);
                productEntry=Array.Find(bundlesEntry.entries,elementEntryEntry=>elementEntryEntry.productId==outcomeEntry.ProductId);
            }
            ChamberNoAdvertsPromotion noAdvertsDeal=null;
            if(productEntry==null)
            {
                noAdvertsDeal=capturedDeal??DetermineNoAdvertsPayment(outcomeEntry.ProductId,outcomeEntry.SpecialOfferId);
                if(noAdvertsDeal!=null)
                    try{productEntry=NoAdvertsProduct(noAdvertsDeal);if(outcomeEntry.SpecialOfferId==0)outcomeEntry=PaymentPromotion(outcomeEntry,noAdvertsDeal.id);}
                    catch(Exception issue) when(issue is ArgumentException || issue is OverflowException){productEntry=null;}
            }
            if(productEntry==null || string.IsNullOrEmpty(outcomeEntry.TransactionId) || string.IsNullOrEmpty(outcomeEntry.Receipt))
            {restoreRejected|=restoringEntry;PresentRepositoryOutcome("NoNetworkDialog");return;}
            statusEntry.purchaseTransactions??=new List<string>();
            if(statusEntry.purchaseTransactions.Contains(outcomeEntry.TransactionId))
            {ApprovePayment(supplier,outcomeEntry);return;}
            if(!verifyingTransactionsEntry.Add(outcomeEntry.TransactionId))return;
            if(PaymentValidator==null)
            {
                verifyingTransactionsEntry.Remove(outcomeEntry.TransactionId);
                restoreRejected|=restoringEntry;
                PresentRepositoryOutcome("NoNetworkDialog");
                return;
            }
            long validationGeneration=backendGenerationEntry;
            Action<bool> finish=approved=>serviceCallbacksEntry.Enqueue(()=>
            {
                if(!verifyingTransactionsEntry.Remove(outcomeEntry.TransactionId))return;
                if(validationGeneration!=backendGenerationEntry){restoreRejected|=restoringEntry;FinishRestoreIfPrepared();return;}
                bool alreadyPurchasedEntry=noAdvertsDeal!=null && (noAdvertsDeal.purchased || NoAdvertsStorage.entries.Any(entryEntryEntry=>entryEntryEntry.id==noAdvertsDeal.id && entryEntryEntry.purchased));
                if(!approved || !alreadyPurchasedEntry && !GrantRepositoryProduct(productEntry))
                {
                    restoreRejected|=restoringEntry;
                    PresentRepositoryOutcome("NoNetworkDialog");
                }
                else
                {
                    statusEntry.purchaseTransactions.Add(outcomeEntry.TransactionId);
                    // Balance and transaction receipt are committed in the same saved JSON.
                    if(noAdvertsDeal!=null){statusEntry.noAds=true;StampNoAdvertsPurchased(noAdvertsDeal);}else Commit();
                    RenewCurrencyDisplays();
                    ApprovePayment(supplier,outcomeEntry);
                    if(!restoringEntry)PresentRepositoryOutcome("PurchaseSuccessPopUp");
                }
                FinishRestoreIfPrepared();
            });
            try{PaymentValidator.VerifyEntry(outcomeEntry,finish);}
            catch(Exception){finish(false);}
        }

        void ApprovePayment(IPaymentSupplier supplier,PaymentOutcome outcomeEntry)
        {
            try{supplier.Approve(outcomeEntry);}
            catch(Exception)
            {
                // Leave the store order pending. A redelivery will find the saved transaction.
            }
        }
        static PaymentOutcome PaymentPromotion(PaymentOutcome outcomeEntry,long idEntry)=>new PaymentOutcome
        {
            Outcome=outcomeEntry.Outcome,ProductId=outcomeEntry.ProductId,TransactionId=outcomeEntry.TransactionId,Receipt=outcomeEntry.Receipt,
            PriceCents=outcomeEntry.PriceCents,Currency=outcomeEntry.Currency,SpecialOfferId=idEntry
        };

        void RestoreOrders()
        {
            if(restoringEntry || paymentWithinTransit)return;
            var supplier=PaymentSupplier;
            if(supplier==null){PresentRepositoryOutcome("NoNetworkDialog");return;}
            restoringEntry=true;restoreCompleted=false;restoreRejected=false;
            try
            {
                supplier.RestoreEntry(outcomeEntry=>serviceCallbacksEntry.Enqueue(()=>HandlePayment(supplier,outcomeEntry)),
                    acceptedEntry=>serviceCallbacksEntry.Enqueue(()=>
                    {
                        restoreCompleted=true;restoreRejected|=!acceptedEntry;FinishRestoreIfPrepared();
                    }));
            }
            catch(Exception)
            {
                restoreCompleted=true;restoreRejected=true;FinishRestoreIfPrepared();
            }
        }

        void FinishRestoreIfPrepared()
        {
            if(!restoringEntry || !restoreCompleted || verifyingTransactionsEntry.Count>0)return;
            restoringEntry=false;
            PresentRepositoryOutcome(restoreRejected?"NoNetworkDialog":"PurchaseRestoredPopUp");
        }
    }
}
