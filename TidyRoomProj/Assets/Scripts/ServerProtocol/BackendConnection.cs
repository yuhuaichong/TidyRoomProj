using System;
using System.Threading;
using System.Threading.Tasks;

namespace LxHdCode.ServerProtocol
{
    public sealed class BackendConnection
    {
        readonly BackendAgent agent;
        readonly SemaphoreSlim signInGate=new SemaphoreSlim(1,1);
        public SignInReply SignIn { get; private set; }
        public ReconcileRecordReply SyncedRecord { get; private set; }
        public bool Prepared { get; private set; }
        public BackendConnection(BackendAgent agent){this.agent=agent;}

        public async Task<SignInReply> BeginAsync(SignInQuery signatureEntry,
            CancellationToken abortion=default)
        {
            if(signatureEntry==null)throw new ArgumentNullException(nameof(signatureEntry));
            await signInGate.WaitAsync(abortion).ConfigureAwait(false);
            try
            {
                Prepared=false;SignIn=null;SyncedRecord=null;
                agent.AssignCredential(null);
                var signIn=await agent.SignInAsync(signatureEntry,abortion).ConfigureAwait(false);
                if(string.IsNullOrEmpty(signIn.Credential))
                    throw new InvalidOperationException("Login returned no access token.");
                agent.AssignCredential(signIn.Credential);
                if(signIn.ReconcileNeeded)
                    SyncedRecord=await agent.ReconcileRecordAsync(new ReconcileRecordQuery(),abortion).ConfigureAwait(false);
                await agent.SignInHandshakeAsync(new SignInHandshakeQuery(),abortion).ConfigureAwait(false);
                SignIn=signIn;
                Prepared=true;
                return signIn;
            }
            catch
            {
                agent.AssignCredential(null);Prepared=false;SignIn=null;SyncedRecord=null;
                throw;
            }
            finally{signInGate.Release();}
        }
    }
}
