using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using LxHdCode.ServerProtocol;
using LxHdCode;
using UnityEditor;

namespace LxHdCode.EditorTools
{
public static class BackendProtocolValidation
{
    sealed class Carrier : HttpMessageHandler
    {
        public Query LastRequest;
        public string Authorization,Method,Url;
        public int Calls,Failures;
        public bool Unauthorized,BadPayload;
        public bool NeedsSync;
        public readonly List<QueryAction> ActionsEntry=new List<QueryAction>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage notification,CancellationToken credential)
        {
            credential.ThrowIfCancellationRequested();
            Calls++;
            LastRequest=Query.Reader.ParseFrom(await notification.Content.ReadAsByteArrayAsync());
            ActionsEntry.Add(LastRequest.ActionEntry);
            Authorization=notification.Headers.Authorization?.ToString();
            Method=notification.Method.Method;Url=notification.RequestUri.AbsoluteUri;
            if(Failures>0){Failures--;return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);}
            if(Unauthorized)return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            IMessage contentsEntry;
            if(BadPayload)contentsEntry=new HeartbeatReply();
            else if(LastRequest.ActionEntry==QueryAction.PaymentValidation)contentsEntry=new PaymentValidationReply{CheckSound=true};
            else if(LastRequest.ActionEntry==QueryAction.ReconcileRecord)contentsEntry=new ReconcileRecordReply{StageEntry=10};
            else if(LastRequest.ActionEntry==QueryAction.SignInHandshake)contentsEntry=new SignInHandshakeReply();
            else contentsEntry=new SignInReply{Credential="controlled-token",ConnectionCredential="controlled-session",PlayerId=123,ReconcileNeeded=NeedsSync};
            var reply=new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry),BackendMoment=123456};
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(reply.ToByteArray())};
        }
    }
    static readonly List<string> evidence=new List<string>();
    static void Assert(bool conditionEntry,string copyEntry)
    {
        if(!conditionEntry)throw new InvalidOperationException(copyEntry);
        evidence.Add(copyEntry);
    }
    public static async void RunEntryEntry()
    {
        string folderEntry=Path.GetFullPath("../Analysis/Validation");
        int tagEntry=0;
        try
        {
            var carrier=new Carrier();
            using var agent=new BackendAgent(carrier);
            agent.AssignCredential("controlled-bearer");
            var contentsEntry=new SignInQuery{DeviceIdEntry="测试设备",RevisionEntryEntry="86",StageEntry=10};
            var signIn=await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry);
            Assert(carrier.Method=="POST" && carrier.Url==BackendAgent.StandardBaseAddress+"/command" &&
                carrier.Authorization=="Bearer controlled-bearer","The sender uses the original POST endpoint and Bearer header.");
            Assert(carrier.LastRequest.Contents.Unpack<SignInQuery>().DeviceIdEntry=="测试设备" &&
                carrier.LastRequest.ActionEntry==QueryAction.SignIn && signIn.PlayerId==123 && agent.BackendMoment==123456,
                "Original descriptors round-trip the envelope, Any payload, response and backend time.");
            carrier.Failures=1;
            int earlier=carrier.Calls;
            try{await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry);throw new Exception("Failure was accepted.");}
            catch(HttpRequestException){}
            Assert(carrier.Calls==earlier+1,"A command without retry handling sends only one failed request.");
            carrier.Failures=1;earlier=carrier.Calls;
            await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry,RepeatStrategy.MultipleEntry);
            Assert(carrier.Calls==earlier+2,"An explicitly retryable request can recover from a transport failure.");
            carrier.Unauthorized=true;
            try{await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry);throw new Exception("Unauthorized was accepted.");}
            catch(BackendFault issue){Assert(issue.OutcomeEntry==ReplyOutcome.UnauthorizedEntry,"Unauthorized responses produce a distinct session failure.");}
            carrier.Unauthorized=false;
            await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry);
            Assert(carrier.Authorization==null,"A rejected session clears the old bearer token.");
            carrier.BadPayload=true;
            try{await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry);throw new Exception("Wrong payload type was accepted.");}
            catch(InvalidProtocolBufferException){evidence.Add("A mismatched Any response type is rejected.");}
            using var cancelledEntry=new CancellationTokenSource();cancelledEntry.Cancel();
            earlier=carrier.Calls;
            try{await agent.SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry,abortion:cancelledEntry.Token);throw new Exception("Cancellation was ignored.");}
            catch(OperationCanceledException){}
            Assert(carrier.Calls==earlier,"Caller cancellation prevents sending the request.");
            carrier.BadPayload=false;
            var validation=new TaskCompletionSource<bool>();
            new BackendPaymentValidator(agent).VerifyEntry(new PaymentOutcome{
                ProductId="tidyroom.coinoffer1",TransactionId="controlled-order",Receipt="controlled-receipt",
                PriceCents=199,Currency="USD"
            },approved=>validation.TrySetResult(approved));
            Assert(await validation.Task,"The purchase verifier accepts the original server response.");
            var payment=carrier.LastRequest.Contents.Unpack<PaymentValidationQuery>();
            Assert(payment.TransactionIdEntry=="controlled-order" && payment.ProductIdEntry=="tidyroom.coinoffer1" &&
                payment.CentsEntry==199 && payment.CurrencyEntry=="USD",
                "Purchase verification uses the original product, transaction, price and currency fields.");
            carrier.NeedsSync=true;
            int actionBegin=carrier.ActionsEntry.Count;
            var connection=new BackendConnection(agent);
            await connection.BeginAsync(contentsEntry);
            Assert(connection.Prepared && connection.SignIn.PlayerId==123 && connection.SyncedRecord.StageEntry==10 &&
                carrier.ActionsEntry.Count==actionBegin+3 && carrier.ActionsEntry[actionBegin]==QueryAction.SignIn &&
                carrier.ActionsEntry[actionBegin+1]==QueryAction.ReconcileRecord &&
                carrier.ActionsEntry[actionBegin+2]==QueryAction.SignInHandshake,
                "A session becomes ready only after login, requested synchronization and the login handshake.");
            var rulesEntry=new InterstitialSettings();
            Assert(!rulesEntry.CheckEligible(true,26,1,500,false,false) && rulesEntry.CheckEligible(true,27,1,0,false,false) &&
                !rulesEntry.CheckEligible(true,27,1,200,true,false) && rulesEntry.CheckEligible(true,27,1,201,true,false),
                "The original level threshold, first-interstitial exception and strict 200-second interval are preserved.");
            rulesEntry.LevelEndCondition="Lose";
            Assert(!rulesEntry.CheckEligible(true,27,1,201,true,false) && rulesEntry.CheckEligible(false,27,1,201,true,false) &&
                !rulesEntry.CheckEligible(false,27,1,201,true,true),
                "Win/lose configuration and purchased no-ad entitlement govern interstitial eligibility.");
            var resumption=new AdvertResumptionSettings();
            Assert(!resumption.AllowsEntry(9,1000,0,1,false) && resumption.AllowsEntry(10,1000,2,1,false) &&
                !resumption.AllowsEntry(10,1000,3,1,false) && !resumption.AllowsEntry(10,1000,0,2,false),
                "Continuation configuration enforces the original level, daily limit and per-room failure count.");
            resumption.MinCoins=100;resumption.MaxCoins=900;
            Assert(!resumption.AllowsEntry(10,99,0,1,true) && resumption.AllowsEntry(10,900,0,1,true) &&
                !resumption.AllowsEntry(10,901,0,1,true),
                "Continuation coin eligibility honors both inclusive account-balance bounds.");
        }
        catch(Exception issue){tagEntry=1;evidence.Add("FAILED "+issue);}
        File.WriteAllLines(Path.Combine(folderEntry,"server-protocol.txt"),evidence);
        File.WriteAllText(Path.Combine(folderEntry,"server-protocol-exit.txt"),tagEntry.ToString());
        EditorApplication.Exit(tagEntry);
    }
}

}
