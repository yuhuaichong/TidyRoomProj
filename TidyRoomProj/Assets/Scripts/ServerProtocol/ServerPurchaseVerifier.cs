using System;

namespace TidyRoom.ServerProtocol
{
    public sealed class ServerPurchaseVerifier : IPurchaseVerifier
    {
        readonly ServerClient client;
        public ServerPurchaseVerifier(ServerClient client){this.client=client;}
        public async void Verify(PurchaseResult purchase,Action<bool> completed)
        {
            bool accepted=false;
            try
            {
                var response=await client.PurchaseVerificationAsync(new PurchaseVerificationRequest{
                    ProductId=purchase.ProductId,TransactionId=purchase.TransactionId,
                    Cents=purchase.PriceCents,Currency=purchase.Currency??"",SpecialOfferId=purchase.SpecialOfferId
                });
                accepted=response.IsValid;
            }
            catch(Exception){accepted=false;}
            completed(accepted);
        }
    }
}
