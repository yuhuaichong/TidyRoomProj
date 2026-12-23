using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using LxHdCode.ServerProtocol;
using UnityEditor;

namespace LxHdCode.EditorTools
{
public static partial class GatherVisualsValidation
{
    static bool PortraitFill=>SessionState.GetBool(Connection+".AvatarBackfill",false);
    static FillCarrier fillCarrier;
    static Task<bool> fillTrial;
    sealed class FillCarrier:HttpMessageHandler
    {
        public readonly List<QueryAction> ActionsEntry=new List<QueryAction>();
        public string Avatar;
        public bool Fail;
        public TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
        public void HoldFollowing(bool failEntry){Release=new TaskCompletionSource<bool>();Fail=failEntry;}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage notification,CancellationToken credential)
        {
            var query=Query.Reader.ParseFrom(await notification.Content.ReadAsByteArrayAsync());ActionsEntry.Add(query.ActionEntry);
            IMessage contentsEntry;
            if(query.ActionEntry==QueryAction.SignIn)contentsEntry=new SignInReply{Credential="backfill-fixture",DisplayName="LocalUser",PlayerId=7123,
                Identity=new LxHdCode.ServerProtocol.Identity{Portrait="",TitleChangeTotal=0}};
            else if(query.ActionEntry==QueryAction.SignInHandshake)contentsEntry=new SignInHandshakeReply();
            else if(query.ActionEntry==QueryAction.RefreshPortrait)
            {
                Avatar=query.Contents.Unpack<RefreshPortraitQuery>().Portrait;
                await Release.Task;credential.ThrowIfCancellationRequested();
                if(Fail)return ReplyEntry(new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.Rejected,IssueNotification="controlled failure"});
                contentsEntry=new RefreshPortraitReply();
            }
            else throw new InvalidOperationException("Unexpected backfill fixture command.");
            return ReplyEntry(new ReplyEntryEntry{OutcomeEntry=ReplyOutcome.AcceptedEntry,Contents=Any.Pack(contentsEntry)});
        }
        static HttpResponseMessage ReplyEntry(ReplyEntryEntry entryEntryEntry)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(entryEntryEntry.ToByteArray())};
    }
    [MenuItem("Tidy Room/Verify Avatar Backfill")]
    static void RunFill(){SessionState.SetBool(Connection+".AvatarBackfill",true);RunCheckpoint();}
    static void PulseFill()
    {
        if(phaseEntryEntry==1 && (!checkpointMission.IsCompleted || fillCarrier.Avatar==null))return;
        if((phaseEntryEntry==2 || phaseEntryEntry==3 || phaseEntryEntry==5) && !fillTrial.IsCompleted)return;
        if(phaseEntryEntry==4 && (!checkpointMission.IsCompleted || fillCarrier.Avatar==null))return;
        switch(phaseEntryEntry++)
        {
            case 0:
                sessionEntry.AdvanceEntryEntry.avatar="Witch";checkpointEarlier=sessionEntry.AdvanceEntryEntry.coins.ToString();
                fillCarrier=new FillCarrier{Fail=true};
                var agent=new BackendAgent(fillCarrier);checkpointClients.Add(agent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(agent,new SignInQuery{DeviceIdEntry="backfill-fixture",RevisionEntryEntry="86"});break;
            case 1:
                Assert(checkpointMission.GetAwaiter().GetResult() && sessionEntry.OnlineConnection.Prepared && !sessionEntry.PortraitFillMission.IsCompleted,
                    "An empty cloud avatar starts its original background update without blocking login readiness.");
                Assert(fillCarrier.Avatar=="Witch" && fillCarrier.ActionsEntry.SequenceEqual(new[]{QueryAction.SignIn,QueryAction.SignInHandshake,QueryAction.RefreshPortrait}),
                    "Only the existing local avatar is sent in the original typed UpdateAvatar request.");
                fillTrial=sessionEntry.PortraitFillMission;fillCarrier.Release.SetResult(true);break;
            case 2:
                Assert(!fillTrial.GetAwaiter().GetResult() && sessionEntry.OnlineConnection.Prepared && sessionEntry.AdvanceEntryEntry.avatar=="Witch" && sessionEntry.AdvanceEntryEntry.coins.ToString()==checkpointEarlier,
                    "A failed background avatar update preserves login, local avatar and currency.");
                fillCarrier.HoldFollowing(false);fillTrial=sessionEntry.RepeatPortraitFillAsync();
                Assert(ReferenceEquals(fillTrial,sessionEntry.RepeatPortraitFillAsync()),"Concurrent retry callers share the pending backfill operation.");
                fillCarrier.Release.SetResult(true);break;
            case 3:
                Assert(fillTrial.GetAwaiter().GetResult() && fillCarrier.ActionsEntry.Count(actionEntry=>actionEntry==QueryAction.RefreshPortrait)==2,
                    "One explicit retry completes the failed backfill without replaying login or sync.");
                var doneEntry=sessionEntry.RepeatPortraitFillAsync();
                Assert(doneEntry.IsCompletedSuccessfully && doneEntry.Result && fillCarrier.ActionsEntry.Count(actionEntry=>actionEntry==QueryAction.RefreshPortrait)==2,
                    "A completed backfill does not send another avatar request.");
                fillCarrier=new FillCarrier();var staleAgent=new BackendAgent(fillCarrier);checkpointClients.Add(staleAgent);
                checkpointMission=sessionEntry.BeginBackendConnectionAsync(staleAgent,new SignInQuery{DeviceIdEntry="stale-backfill",RevisionEntryEntry="86"});break;
            case 4:
                Assert(checkpointMission.GetAwaiter().GetResult(),"The second controlled login reached its background-only branch.");
                fillTrial=sessionEntry.PortraitFillMission;sessionEntry.BackendEntry=null;sessionEntry.AdvanceEntryEntry.avatar="Jones";fillCarrier.Release.SetResult(true);break;
            case 5:
                Assert(!fillTrial.GetAwaiter().GetResult() && sessionEntry.AdvanceEntryEntry.avatar=="Jones" && sessionEntry.OnlineConnection==null,
                    "A late background avatar response cannot update a replacement session or overwrite a newer local choice.");
                Assert(issuesEntry.Count==0,"The newly restored backfill branch captured zero runtime errors.");
                summaryEntryEntry.Add("Scope: only native empty-avatar background binding, failure/retry and stale completion. Existing profile selection, normal cloud merge and transport checks reused; no production service or APK build.");FinishEntryEntry(0);break;
        }
    }
}

}
