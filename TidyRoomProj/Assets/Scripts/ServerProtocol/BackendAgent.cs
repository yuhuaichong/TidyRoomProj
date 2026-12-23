using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;

namespace LxHdCode.ServerProtocol
{
    public enum RepeatStrategy { NoneEntry, NewestEntry, MultipleEntry }

    public sealed class BackendFault : Exception
    {
        public ReplyOutcome OutcomeEntry { get; }
        public BackendFault(ReplyOutcome outcomeEntry,string notification):base(notification){OutcomeEntry=outcomeEntry;}
    }

    public sealed partial class BackendAgent : IDisposable
    {
        public const string StandardBaseAddress="https://tidy-room.prod.circlegames.net";
        readonly HttpClient network;
        readonly Uri address;
        readonly object gateEntry=new object();
        readonly Dictionary<QueryAction,CancellationTokenSource> newestEntry=new Dictionary<QueryAction,CancellationTokenSource>();
        string credential;
        long backendMoment;
        public string RevisionEntryEntry { get; set; }="86";
        public string OsEntry { get; set; }="Android";
        public string DeviceData { get; set; }="";
        public string DetailedOsEntry { get; set; }="";
        public long BackendMoment => Interlocked.Read(ref backendMoment);

        public BackendAgent(HttpMessageHandler carrier=null,string baseAddress=StandardBaseAddress)
        {
            address=new Uri(new Uri(baseAddress.TrimEnd('/')+"/"),"command");
            network=carrier==null?new HttpClient():new HttpClient(carrier);
            network.Timeout=System.Threading.Timeout.InfiniteTimeSpan;
        }
        public void AssignCredential(string entryEntryEntry){credential=entryEntryEntry;}

        public async Task<TReply> SendAsyncEntry<TQuery,TReply>(QueryAction actionEntry,TQuery contentsEntry,
            RepeatStrategy repeat=RepeatStrategy.NoneEntry,CancellationToken abortion=default)
            where TQuery:IMessage where TReply:IMessage,new()
        {
            if(contentsEntry==null)throw new ArgumentNullException(nameof(contentsEntry));
            using var operationEntry=CancellationTokenSource.CreateLinkedTokenSource(abortion);
            if(repeat==RepeatStrategy.NewestEntry)
            {
                lock(gateEntry)
                {
                    if(newestEntry.TryGetValue(actionEntry,out var priorEntry))priorEntry.Cancel();
                    newestEntry[actionEntry]=operationEntry;
                }
            }
            try
            {
                byte[] bodyEntry=new Query{ActionEntry=actionEntry,Contents=Any.Pack(contentsEntry),RevisionEntryEntry=RevisionEntryEntry,
                    OsEntry=OsEntry,DeviceData=DeviceData,DetailedOsEntry=DetailedOsEntry}.ToByteArray();
                for(int trial=0;;trial++)
                {
                    operationEntry.Token.ThrowIfCancellationRequested();
                    using var deadlineEntryEntry=CancellationTokenSource.CreateLinkedTokenSource(operationEntry.Token);
                    deadlineEntryEntry.CancelAfter(TimeSpan.FromSeconds(31));
                    try
                    {
                        using var query=new HttpRequestMessage(HttpMethod.Post,address);
                        query.Content=new ByteArrayContent(bodyEntry);
                        string accessCredential=credential;
                        if(!string.IsNullOrEmpty(accessCredential))
                            query.Headers.Authorization=new AuthenticationHeaderValue("Bearer",accessCredential);
                        using var reply=await network.SendAsync(query,HttpCompletionOption.ResponseContentRead,deadlineEntryEntry.Token).ConfigureAwait(false);
                        if(reply.StatusCode==HttpStatusCode.Unauthorized)
                        {
                            AssignCredential(null);
                            throw new BackendFault(ReplyOutcome.UnauthorizedEntry,"The server rejected the session.");
                        }
                        reply.EnsureSuccessStatusCode();
                        var packet=ReplyEntryEntry.Reader.ParseFrom(await reply.Content.ReadAsByteArrayAsync().ConfigureAwait(false));
                        Interlocked.Exchange(ref backendMoment,packet.BackendMoment);
                        if(packet.OutcomeEntry!=ReplyOutcome.AcceptedEntry)
                        {
                            if(packet.OutcomeEntry==ReplyOutcome.UnauthorizedEntry)AssignCredential(null);
                            throw new BackendFault(packet.OutcomeEntry,packet.IssueNotification);
                        }
                        if(packet.Contents==null)throw new InvalidOperationException("The response contains no payload.");
                        return packet.Contents.Unpack<TReply>();
                    }
                    catch(HttpRequestException) when(repeat!=RepeatStrategy.NoneEntry && trial<3)
                    { await Task.Delay(250*(trial+1),operationEntry.Token).ConfigureAwait(false); }
                    catch(OperationCanceledException) when(!operationEntry.IsCancellationRequested && repeat!=RepeatStrategy.NoneEntry && trial<3)
                    { await Task.Delay(250*(trial+1),operationEntry.Token).ConfigureAwait(false); }
                }
            }
            finally
            {
                if(repeat==RepeatStrategy.NewestEntry)
                    lock(gateEntry)
                        if(newestEntry.TryGetValue(actionEntry,out var presentEntry) && presentEntry==operationEntry)newestEntry.Remove(actionEntry);
            }
        }

        public void Dispose()
        {
            lock(gateEntry)
            {
                foreach(var queued in newestEntry.Values)queued.Cancel();
                newestEntry.Clear();
            }
            network.Dispose();
        }
    }
}
