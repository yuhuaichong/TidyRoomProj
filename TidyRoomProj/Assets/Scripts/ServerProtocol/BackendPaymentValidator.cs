using System;

namespace LxHdCode.ServerProtocol
{
    public sealed class BackendPaymentValidator : IPaymentValidator
    {
        readonly BackendAgent agent;
        public BackendPaymentValidator(BackendAgent agent){this.agent=agent;}
        public async void VerifyEntry(PaymentOutcome payment,Action<bool> doneEntry)
        {
            bool approved=false;
            try
            {
                var reply=await agent.PaymentValidationAsync(new PaymentValidationQuery{
                    ProductIdEntry=payment.ProductId,TransactionIdEntry=payment.TransactionId,
                    CentsEntry=payment.PriceCents,CurrencyEntry=payment.Currency??"",FeaturedDealId=payment.SpecialOfferId
                });
                approved=reply.CheckSound;
            }
            catch(Exception){approved=false;}
            doneEntry(approved);
        }
    }
}
