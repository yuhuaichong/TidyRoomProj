using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using TidyRoom.ServerProtocol;
using UnityEditor;

public static partial class PickupEffectsVerification
{
    static bool AvatarBackfill=>SessionState.GetBool(Session+".AvatarBackfill",false);
    static BackfillTransport backfillTransport;
    static Task<bool> backfillAttempt;
    sealed class BackfillTransport:HttpMessageHandler
    {
        public readonly List<RequestAction> Actions=new List<RequestAction>();
        public string Avatar;
        public bool Fail;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        public void HoldNext(bool fail){Release=new TaskCompletionSource<bool>();Fail=fail;}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            var request=Request.Parser.ParseFrom(await message.Content.ReadAsByteArrayAsync());Actions.Add(request.Action);
            IMessage payload;
            if(request.Action==RequestAction.Login)payload=new LoginResponse{Token="backfill-fixture",Username="LocalUser",UserId=7123,
                Profile=new TidyRoom.ServerProtocol.Profile{Avatar="",NameChangeCount=0}};
            else if(request.Action==RequestAction.LoginHandshake)payload=new LoginHandshakeResponse();
            else if(request.Action==RequestAction.UpdateAvatar)
            {
                Avatar=request.Payload.Unpack<UpdateAvatarRequest>().Avatar;
                await Release.Task;token.ThrowIfCancellationRequested();
                if(Fail)return Reply(new Response{Result=ResponseResult.Failed,ErrorMessage="controlled failure"});
                payload=new UpdateAvatarResponse();
            }
            else throw new InvalidOperationException("Unexpected backfill fixture command.");
            return Reply(new Response{Result=ResponseResult.Success,Payload=Any.Pack(payload)});
        }
        static HttpResponseMessage Reply(Response value)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(value.ToByteArray())};
    }
    [MenuItem("Tidy Room/Verify Avatar Backfill")]
    static void RunBackfill(){SessionState.SetBool(Session+".AvatarBackfill",true);RunSnapshot();}
    static void TickBackfill()
    {
        if(step==1 && (!snapshotTask.IsCompleted || backfillTransport.Avatar==null))return;
        if((step==2 || step==3 || step==5) && !backfillAttempt.IsCompleted)return;
        if(step==4 && (!snapshotTask.IsCompleted || backfillTransport.Avatar==null))return;
        switch(step++)
        {
            case 0:
                game.Progress.avatar="Witch";snapshotBefore=game.Progress.coins.ToString();
                backfillTransport=new BackfillTransport{Fail=true};
                var client=new ServerClient(backfillTransport);snapshotClients.Add(client);
                snapshotTask=game.StartBackendSessionAsync(client,new LoginRequest{DeviceId="backfill-fixture",Version="86"});break;
            case 1:
                Require(snapshotTask.GetAwaiter().GetResult() && game.OnlineSession.Ready && !game.AvatarBackfillTask.IsCompleted,
                    "An empty cloud avatar starts its original background update without blocking login readiness.");
                Require(backfillTransport.Avatar=="Witch" && backfillTransport.Actions.SequenceEqual(new[]{RequestAction.Login,RequestAction.LoginHandshake,RequestAction.UpdateAvatar}),
                    "Only the existing local avatar is sent in the original typed UpdateAvatar request.");
                backfillAttempt=game.AvatarBackfillTask;backfillTransport.Release.SetResult(true);break;
            case 2:
                Require(!backfillAttempt.GetAwaiter().GetResult() && game.OnlineSession.Ready && game.Progress.avatar=="Witch" && game.Progress.coins.ToString()==snapshotBefore,
                    "A failed background avatar update preserves login, local avatar and currency.");
                backfillTransport.HoldNext(false);backfillAttempt=game.RetryAvatarBackfillAsync();
                Require(ReferenceEquals(backfillAttempt,game.RetryAvatarBackfillAsync()),"Concurrent retry callers share the pending backfill operation.");
                backfillTransport.Release.SetResult(true);break;
            case 3:
                Require(backfillAttempt.GetAwaiter().GetResult() && backfillTransport.Actions.Count(action=>action==RequestAction.UpdateAvatar)==2,
                    "One explicit retry completes the failed backfill without replaying login or sync.");
                var completed=game.RetryAvatarBackfillAsync();
                Require(completed.IsCompletedSuccessfully && completed.Result && backfillTransport.Actions.Count(action=>action==RequestAction.UpdateAvatar)==2,
                    "A completed backfill does not send another avatar request.");
                backfillTransport=new BackfillTransport();var staleClient=new ServerClient(backfillTransport);snapshotClients.Add(staleClient);
                snapshotTask=game.StartBackendSessionAsync(staleClient,new LoginRequest{DeviceId="stale-backfill",Version="86"});break;
            case 4:
                Require(snapshotTask.GetAwaiter().GetResult(),"The second controlled login reached its background-only branch.");
                backfillAttempt=game.AvatarBackfillTask;game.Backend=null;game.Progress.avatar="Jones";backfillTransport.Release.SetResult(true);break;
            case 5:
                Require(!backfillAttempt.GetAwaiter().GetResult() && game.Progress.avatar=="Jones" && game.OnlineSession==null,
                    "A late background avatar response cannot update a replacement session or overwrite a newer local choice.");
                Require(errors.Count==0,"The newly restored backfill branch captured zero runtime errors.");
                report.Add("Scope: only native empty-avatar background binding, failure/retry and stale completion. Existing profile selection, normal cloud merge and transport checks reused; no production service or APK build.");Finish(0);break;
        }
    }
}
