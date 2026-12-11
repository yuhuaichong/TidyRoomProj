using System;
using System.Threading;
using System.Threading.Tasks;

namespace TidyRoom.ServerProtocol
{
    public sealed class ServerSession
    {
        readonly ServerClient client;
        readonly SemaphoreSlim loginGate=new SemaphoreSlim(1,1);
        public LoginResponse Login { get; private set; }
        public SyncDataResponse SyncedData { get; private set; }
        public bool Ready { get; private set; }
        public ServerSession(ServerClient client){this.client=client;}

        public async Task<LoginResponse> StartAsync(LoginRequest identity,
            CancellationToken cancellation=default)
        {
            if(identity==null)throw new ArgumentNullException(nameof(identity));
            await loginGate.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                Ready=false;Login=null;SyncedData=null;
                client.SetToken(null);
                var login=await client.LoginAsync(identity,cancellation).ConfigureAwait(false);
                if(string.IsNullOrEmpty(login.Token))
                    throw new InvalidOperationException("Login returned no access token.");
                client.SetToken(login.Token);
                if(login.SyncNeeded)
                    SyncedData=await client.SyncDataAsync(new SyncDataRequest(),cancellation).ConfigureAwait(false);
                await client.LoginHandshakeAsync(new LoginHandshakeRequest(),cancellation).ConfigureAwait(false);
                Login=login;
                Ready=true;
                return login;
            }
            catch
            {
                client.SetToken(null);Ready=false;Login=null;SyncedData=null;
                throw;
            }
            finally{loginGate.Release();}
        }
    }
}
