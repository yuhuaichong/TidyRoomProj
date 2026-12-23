using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LxHdCode.ServerProtocol;
using UnityEngine;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        long backendGenerationEntry;
        BackendConnection onlineConnection;
        bool portraitFillNeeded;
        public BackendConnection OnlineConnection=>onlineConnection;
        public Task<bool> PortraitFillMission {get;private set;}
        public async Task<bool> BeginBackendConnectionAsync(BackendAgent agent,SignInQuery signatureEntry,CancellationToken abortion=default)
        {
            if(!Prepared)throw new InvalidOperationException("Initialize the room before starting its backend session.");
            if(agent==null || signatureEntry==null)throw new ArgumentNullException();
            abortion.ThrowIfCancellationRequested();
            BackendEntry=agent;long generationEntry=backendGenerationEntry;
            var connection=new BackendConnection(agent);
            var query=signatureEntry.Clone();query.StageEntry=ChamberBackendCheckpoint.SignedStage(statusEntry.level);
            if(string.IsNullOrEmpty(query.LatestConnectionCredential))query.LatestConnectionCredential=statusEntry.server?.sessionToken??"";
            ChamberAdvance mergedEntry;
            try
            {
                var signIn=await connection.BeginAsync(query,abortion);
                abortion.ThrowIfCancellationRequested();
                if(!this || generationEntry!=backendGenerationEntry || BackendEntry!=agent)return false;
                mergedEntry=ChamberBackendCheckpoint.Combine(statusEntry,signIn,connection.SyncedRecord,BackendProductGrantsNoAdverts);
            }
            catch
            {
                if(this && generationEntry==backendGenerationEntry && BackendEntry==agent){agent.AssignCredential(null);BackendEntry=null;}
                throw;
            }
            if(connection.SyncedRecord!=null)
            {
                // A full cloud sync replaces room progress and reopens the synchronized level at home, without charging a life.
                var chamber=FetchChamberStage(mergedEntry.level);
                if(chamber==null)throw new InvalidOperationException("The synchronized room has no packaged layout.");
                mergedEntry.started=false;mergedEntry.atHome=true;mergedEntry.lifeReserved=false;mergedEntry.lifeWasFree=false;mergedEntry.lost=false;
                mergedEntry.removed.Clear();mergedEntry.tray.Clear();mergedEntry.reserve.Clear();mergedEntry.basketOrders=new[]{0,1};mergedEntry.basketCounts=new[]{0,0};
                mergedEntry.nextOrder=2;mergedEntry.trayCapacity=5;mergedEntry.continuesUsed=mergedEntry.adContinuesUsed=mergedEntry.timeoutFailures=mergedEntry.trayFailures=0;
                mergedEntry.seconds=chamber.TimeLimit;
                mergedEntry.timerMaxTime=chamber.TimeLimit;
                mergedEntry.sourceLevel=cycleSettings.Determine(mergedEntry.level).source;RestoreRoundReleases(mergedEntry,chamber);
                EnterStage(mergedEntry.level,mergedEntry);PresentHome();
            }
            else
            {
                statusEntry=mergedEntry;if(homeEntry)AssignHomePage(homePageEntry);else RenewHud();
            }
            onlineConnection=connection;Commit();
            if(onlineConfigs!=null)ReevaluateOnlineConfigs();
            portraitFillNeeded=connection.SignIn.Identity!=null && string.IsNullOrEmpty(connection.SignIn.Identity.Portrait) && !string.IsNullOrEmpty(statusEntry.avatar);
            if(portraitFillNeeded)_=RepeatPortraitFillAsync(abortion);
            return true;
        }
        public Task<bool> RepeatPortraitFillAsync(CancellationToken abortion=default)
        {
            if(BackendEntry==null || onlineConnection==null || !onlineConnection.Prepared)return Task.FromResult(false);
            if(!portraitFillNeeded)return Task.FromResult(true);
            if(PortraitFillMission!=null && !PortraitFillMission.IsCompleted)return PortraitFillMission;
            PortraitFillMission=FillPortraitAsync(BackendEntry,backendGenerationEntry,statusEntry.avatar,abortion);
            return PortraitFillMission;
        }
        async Task<bool> FillPortraitAsync(BackendAgent agent,long generationEntry,string portrait,CancellationToken abortion)
        {
            // Native ApplyProfile starts SetAvatarAsync in the background; login does not depend on this result.
            try
            {
                await agent.RefreshPortraitAsync(new RefreshPortraitQuery{Portrait=portrait},abortion);
                if(!this || generationEntry!=backendGenerationEntry || BackendEntry!=agent || statusEntry.avatar!=portrait)return false;
                portraitFillNeeded=false;return true;
            }
            catch(Exception){return false;}
        }
        bool BackendProductGrantsNoAdverts(string productEntry)
        {
            if(productEntry=="tidyroom.noadsoffer1" || NoAdvertsStorage.entries.Any(deal=>deal.productId==productEntry))return true;
            var directory=JsonUtility.FromJson<ShopDirectory>(Resources.Load<TextAsset>("BundleCatalog").text);
            return Array.Exists(directory.entries,elementEntryEntry=>elementEntryEntry.productId==productEntry && elementEntryEntry.noAds);
        }
        string BackendAssistanceSignature()=>statusEntry?.server?.userId>0?statusEntry.server.userId.ToString(CultureInfo.InvariantCulture):null;
    }
}
