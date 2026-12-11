using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using TidyRoom.ServerProtocol;
using TidyRoom;
using UnityEditor;

public static class ServerProtocolVerification
{
    sealed class Transport : HttpMessageHandler
    {
        public Request LastRequest;
        public string Authorization,Method,Url;
        public int Calls,Failures;
        public bool Unauthorized,BadPayload;
        public bool NeedsSync;
        public readonly List<RequestAction> Actions=new List<RequestAction>();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls++;
            LastRequest=Request.Parser.ParseFrom(await message.Content.ReadAsByteArrayAsync());
            Actions.Add(LastRequest.Action);
            Authorization=message.Headers.Authorization?.ToString();
            Method=message.Method.Method;Url=message.RequestUri.AbsoluteUri;
            if(Failures>0){Failures--;return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);}
            if(Unauthorized)return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            IMessage payload;
            if(BadPayload)payload=new PingResponse();
            else if(LastRequest.Action==RequestAction.PurchaseVerification)payload=new PurchaseVerificationResponse{IsValid=true};
            else if(LastRequest.Action==RequestAction.SyncData)payload=new SyncDataResponse{Level=10};
            else if(LastRequest.Action==RequestAction.LoginHandshake)payload=new LoginHandshakeResponse();
            else payload=new LoginResponse{Token="controlled-token",SessionToken="controlled-session",UserId=123,SyncNeeded=NeedsSync};
            var response=new Response{Result=ResponseResult.Success,Payload=Any.Pack(payload),BackendTime=123456};
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(response.ToByteArray())};
        }
    }
    static readonly List<string> facts=new List<string>();
    static void Require(bool condition,string text)
    {
        if(!condition)throw new InvalidOperationException(text);
        facts.Add(text);
    }
    public static async void Run()
    {
        string folder=Path.GetFullPath("../Analysis/Validation");
        int code=0;
        try
        {
            var transport=new Transport();
            using var client=new ServerClient(transport);
            client.SetToken("controlled-bearer");
            var payload=new LoginRequest{DeviceId="测试设备",Version="86",Level=10};
            var login=await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload);
            Require(transport.Method=="POST" && transport.Url==ServerClient.DefaultBaseUrl+"/command" &&
                transport.Authorization=="Bearer controlled-bearer","The sender uses the original POST endpoint and Bearer header.");
            Require(transport.LastRequest.Payload.Unpack<LoginRequest>().DeviceId=="测试设备" &&
                transport.LastRequest.Action==RequestAction.Login && login.UserId==123 && client.BackendTime==123456,
                "Original descriptors round-trip the envelope, Any payload, response and backend time.");
            transport.Failures=1;
            int before=transport.Calls;
            try{await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload);throw new Exception("Failure was accepted.");}
            catch(HttpRequestException){}
            Require(transport.Calls==before+1,"A command without retry handling sends only one failed request.");
            transport.Failures=1;before=transport.Calls;
            await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload,RetryHandling.Multiple);
            Require(transport.Calls==before+2,"An explicitly retryable request can recover from a transport failure.");
            transport.Unauthorized=true;
            try{await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload);throw new Exception("Unauthorized was accepted.");}
            catch(ServerException error){Require(error.Result==ResponseResult.Unauthorized,"Unauthorized responses produce a distinct session failure.");}
            transport.Unauthorized=false;
            await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload);
            Require(transport.Authorization==null,"A rejected session clears the old bearer token.");
            transport.BadPayload=true;
            try{await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload);throw new Exception("Wrong payload type was accepted.");}
            catch(InvalidProtocolBufferException){facts.Add("A mismatched Any response type is rejected.");}
            using var cancelled=new CancellationTokenSource();cancelled.Cancel();
            before=transport.Calls;
            try{await client.SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload,cancellation:cancelled.Token);throw new Exception("Cancellation was ignored.");}
            catch(OperationCanceledException){}
            Require(transport.Calls==before,"Caller cancellation prevents sending the request.");
            transport.BadPayload=false;
            var verification=new TaskCompletionSource<bool>();
            new ServerPurchaseVerifier(client).Verify(new PurchaseResult{
                ProductId="tidyroom.coinoffer1",TransactionId="controlled-order",Receipt="controlled-receipt",
                PriceCents=199,Currency="USD"
            },accepted=>verification.TrySetResult(accepted));
            Require(await verification.Task,"The purchase verifier accepts the original server response.");
            var purchase=transport.LastRequest.Payload.Unpack<PurchaseVerificationRequest>();
            Require(purchase.TransactionId=="controlled-order" && purchase.ProductId=="tidyroom.coinoffer1" &&
                purchase.Cents==199 && purchase.Currency=="USD",
                "Purchase verification uses the original product, transaction, price and currency fields.");
            transport.NeedsSync=true;
            int actionStart=transport.Actions.Count;
            var session=new ServerSession(client);
            await session.StartAsync(payload);
            Require(session.Ready && session.Login.UserId==123 && session.SyncedData.Level==10 &&
                transport.Actions.Count==actionStart+3 && transport.Actions[actionStart]==RequestAction.Login &&
                transport.Actions[actionStart+1]==RequestAction.SyncData &&
                transport.Actions[actionStart+2]==RequestAction.LoginHandshake,
                "A session becomes ready only after login, requested synchronization and the login handshake.");
            var policy=new InterstitialConfig();
            Require(!policy.IsEligible(true,26,1,500,false,false) && policy.IsEligible(true,27,1,0,false,false) &&
                !policy.IsEligible(true,27,1,200,true,false) && policy.IsEligible(true,27,1,201,true,false),
                "The original level threshold, first-interstitial exception and strict 200-second interval are preserved.");
            policy.LevelEndCondition="Lose";
            Require(!policy.IsEligible(true,27,1,201,true,false) && policy.IsEligible(false,27,1,201,true,false) &&
                !policy.IsEligible(false,27,1,201,true,true),
                "Win/lose configuration and purchased no-ad entitlement govern interstitial eligibility.");
            var continuation=new AdContinuationConfig();
            Require(!continuation.Allows(9,1000,0,1,false) && continuation.Allows(10,1000,2,1,false) &&
                !continuation.Allows(10,1000,3,1,false) && !continuation.Allows(10,1000,0,2,false),
                "Continuation configuration enforces the original level, daily limit and per-room failure count.");
            continuation.MinCoins=100;continuation.MaxCoins=900;
            Require(!continuation.Allows(10,99,0,1,true) && continuation.Allows(10,900,0,1,true) &&
                !continuation.Allows(10,901,0,1,true),
                "Continuation coin eligibility honors both inclusive account-balance bounds.");
        }
        catch(Exception error){code=1;facts.Add("FAILED "+error);}
        File.WriteAllLines(Path.Combine(folder,"server-protocol.txt"),facts);
        File.WriteAllText(Path.Combine(folder,"server-protocol-exit.txt"),code.ToString());
        EditorApplication.Exit(code);
    }
}
