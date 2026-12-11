using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;

namespace TidyRoom.ServerProtocol
{
    public enum RetryHandling { None, Newest, Multiple }

    public sealed class ServerException : Exception
    {
        public ResponseResult Result { get; }
        public ServerException(ResponseResult result,string message):base(message){Result=result;}
    }

    public sealed partial class ServerClient : IDisposable
    {
        public const string DefaultBaseUrl="https://tidy-room.prod.circlegames.net";
        readonly HttpClient http;
        readonly Uri endpoint;
        readonly object gate=new object();
        readonly Dictionary<RequestAction,CancellationTokenSource> newest=new Dictionary<RequestAction,CancellationTokenSource>();
        string token;
        long backendTime;
        public string Version { get; set; }="86";
        public string Os { get; set; }="Android";
        public string DeviceModel { get; set; }="";
        public string DetailedOs { get; set; }="";
        public long BackendTime => Interlocked.Read(ref backendTime);

        public ServerClient(HttpMessageHandler transport=null,string baseUrl=DefaultBaseUrl)
        {
            endpoint=new Uri(new Uri(baseUrl.TrimEnd('/')+"/"),"command");
            http=transport==null?new HttpClient():new HttpClient(transport);
            http.Timeout=System.Threading.Timeout.InfiniteTimeSpan;
        }
        public void SetToken(string value){token=value;}

        public async Task<TResponse> SendAsync<TRequest,TResponse>(RequestAction action,TRequest payload,
            RetryHandling retry=RetryHandling.None,CancellationToken cancellation=default)
            where TRequest:IMessage where TResponse:IMessage,new()
        {
            if(payload==null)throw new ArgumentNullException(nameof(payload));
            using var operation=CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            if(retry==RetryHandling.Newest)
            {
                lock(gate)
                {
                    if(newest.TryGetValue(action,out var previous))previous.Cancel();
                    newest[action]=operation;
                }
            }
            try
            {
                byte[] body=new Request{Action=action,Payload=Any.Pack(payload),Version=Version,
                    Os=Os,DeviceModel=DeviceModel,DetailedOs=DetailedOs}.ToByteArray();
                for(int attempt=0;;attempt++)
                {
                    operation.Token.ThrowIfCancellationRequested();
                    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(31));
                    try
                    {
                        using var request=new HttpRequestMessage(HttpMethod.Post,endpoint);
                        request.Content=new ByteArrayContent(body);
                        string accessToken=token;
                        if(!string.IsNullOrEmpty(accessToken))
                            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",accessToken);
                        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseContentRead,timeout.Token).ConfigureAwait(false);
                        if(response.StatusCode==HttpStatusCode.Unauthorized)
                        {
                            SetToken(null);
                            throw new ServerException(ResponseResult.Unauthorized,"The server rejected the session.");
                        }
                        response.EnsureSuccessStatusCode();
                        var envelope=Response.Parser.ParseFrom(await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false));
                        Interlocked.Exchange(ref backendTime,envelope.BackendTime);
                        if(envelope.Result!=ResponseResult.Success)
                        {
                            if(envelope.Result==ResponseResult.Unauthorized)SetToken(null);
                            throw new ServerException(envelope.Result,envelope.ErrorMessage);
                        }
                        if(envelope.Payload==null)throw new InvalidOperationException("The response contains no payload.");
                        return envelope.Payload.Unpack<TResponse>();
                    }
                    catch(HttpRequestException) when(retry!=RetryHandling.None && attempt<3)
                    { await Task.Delay(250*(attempt+1),operation.Token).ConfigureAwait(false); }
                    catch(OperationCanceledException) when(!operation.IsCancellationRequested && retry!=RetryHandling.None && attempt<3)
                    { await Task.Delay(250*(attempt+1),operation.Token).ConfigureAwait(false); }
                }
            }
            finally
            {
                if(retry==RetryHandling.Newest)
                    lock(gate)
                        if(newest.TryGetValue(action,out var current) && current==operation)newest.Remove(action);
            }
        }

        public void Dispose()
        {
            lock(gate)
            {
                foreach(var pending in newest.Values)pending.Cancel();
                newest.Clear();
            }
            http.Dispose();
        }
    }
}
