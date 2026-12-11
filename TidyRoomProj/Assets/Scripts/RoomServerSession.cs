using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TidyRoom.ServerProtocol;
using UnityEngine;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        long backendGeneration;
        ServerSession onlineSession;
        bool avatarBackfillNeeded;
        public ServerSession OnlineSession=>onlineSession;
        public Task<bool> AvatarBackfillTask {get;private set;}
        public async Task<bool> StartBackendSessionAsync(ServerClient client,LoginRequest identity,CancellationToken cancellation=default)
        {
            if(!Ready)throw new InvalidOperationException("Initialize the room before starting its backend session.");
            if(client==null || identity==null)throw new ArgumentNullException();
            cancellation.ThrowIfCancellationRequested();
            Backend=client;long generation=backendGeneration;
            var session=new ServerSession(client);
            var request=identity.Clone();request.Level=RoomServerSnapshot.SignedLevel(state.level);
            if(string.IsNullOrEmpty(request.LastSessionToken))request.LastSessionToken=state.server?.sessionToken??"";
            RoomProgress merged;
            try
            {
                var login=await session.StartAsync(request,cancellation);
                cancellation.ThrowIfCancellationRequested();
                if(!this || generation!=backendGeneration || Backend!=client)return false;
                merged=RoomServerSnapshot.Merge(state,login,session.SyncedData,ServerProductGrantsNoAds);
            }
            catch
            {
                if(this && generation==backendGeneration && Backend==client){client.SetToken(null);Backend=null;}
                throw;
            }
            if(session.SyncedData!=null)
            {
                // A full cloud sync replaces room progress and reopens the synchronized level at home, without charging a life.
                var room=LoadRoomLevel(merged.level);
                if(room==null)throw new InvalidOperationException("The synchronized room has no packaged layout.");
                merged.started=false;merged.atHome=true;merged.lifeReserved=false;merged.lifeWasFree=false;merged.lost=false;
                merged.removed.Clear();merged.tray.Clear();merged.reserve.Clear();merged.basketOrders=new[]{0,1};merged.basketCounts=new[]{0,0};
                merged.nextOrder=2;merged.trayCapacity=5;merged.continuesUsed=merged.adContinuesUsed=merged.timeoutFailures=merged.trayFailures=0;
                merged.seconds=room.TimeLimit;
                merged.timerMaxTime=room.TimeLimit;
                merged.sourceLevel=loopConfig.Resolve(merged.level).source;ResetRoundUnlocks(merged,room);
                OpenLevel(merged.level,merged);ShowHome();
            }
            else
            {
                state=merged;if(home)SetHomePage(homePage);else RefreshHud();
            }
            onlineSession=session;Persist();
            if(remoteConfigs!=null)ReevaluateRemoteConfigs();
            avatarBackfillNeeded=session.Login.Profile!=null && string.IsNullOrEmpty(session.Login.Profile.Avatar) && !string.IsNullOrEmpty(state.avatar);
            if(avatarBackfillNeeded)_=RetryAvatarBackfillAsync(cancellation);
            return true;
        }
        public Task<bool> RetryAvatarBackfillAsync(CancellationToken cancellation=default)
        {
            if(Backend==null || onlineSession==null || !onlineSession.Ready)return Task.FromResult(false);
            if(!avatarBackfillNeeded)return Task.FromResult(true);
            if(AvatarBackfillTask!=null && !AvatarBackfillTask.IsCompleted)return AvatarBackfillTask;
            AvatarBackfillTask=BackfillAvatarAsync(Backend,backendGeneration,state.avatar,cancellation);
            return AvatarBackfillTask;
        }
        async Task<bool> BackfillAvatarAsync(ServerClient client,long generation,string avatar,CancellationToken cancellation)
        {
            // Native ApplyProfile starts SetAvatarAsync in the background; login does not depend on this result.
            try
            {
                await client.UpdateAvatarAsync(new UpdateAvatarRequest{Avatar=avatar},cancellation);
                if(!this || generation!=backendGeneration || Backend!=client || state.avatar!=avatar)return false;
                avatarBackfillNeeded=false;return true;
            }
            catch(Exception){return false;}
        }
        bool ServerProductGrantsNoAds(string product)
        {
            if(product=="tidyroom.noadsoffer1" || NoAdsCache.entries.Any(offer=>offer.productId==product))return true;
            var catalog=JsonUtility.FromJson<ShopCatalog>(Resources.Load<TextAsset>("BundleCatalog").text);
            return Array.Exists(catalog.entries,entry=>entry.productId==product && entry.noAds);
        }
        string ServerSupportIdentity()=>state?.server?.userId>0?state.server.userId.ToString(CultureInfo.InvariantCulture):null;
    }
}
