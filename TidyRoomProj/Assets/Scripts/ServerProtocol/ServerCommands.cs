using System.Threading;
using System.Threading.Tasks;

namespace TidyRoom.ServerProtocol
{
    public sealed partial class ServerClient
    {
        public Task<DeleteKeyValuePairResponse> DeleteKeyValuePairAsync(DeleteKeyValuePairRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<DeleteKeyValuePairRequest,DeleteKeyValuePairResponse>(RequestAction.DeleteKeyValuePair,payload,RetryHandling.Multiple,cancellation);
        }

        public Task<DeleteUserResponse> DeleteUserAsync(DeleteUserRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<DeleteUserRequest,DeleteUserResponse>(RequestAction.DeleteUser,payload,RetryHandling.None,cancellation);
        }

        public Task<FetchAllRemoteConfigsResponse> FetchAllRemoteConfigsAsync(FetchAllRemoteConfigsRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<FetchAllRemoteConfigsRequest,FetchAllRemoteConfigsResponse>(RequestAction.FetchAllRemoteConfigs,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetActiveLiveopsResponse> GetActiveLiveopsAsync(GetActiveLiveopsRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetActiveLiveopsRequest,GetActiveLiveopsResponse>(RequestAction.GetActiveLiveops,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetActiveSpecialOffersResponse> GetActiveSpecialOffersAsync(GetActiveSpecialOffersRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetActiveSpecialOffersRequest,GetActiveSpecialOffersResponse>(RequestAction.GetActiveSpecialOffers,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetAllDirectivesResponse> GetAllDirectivesAsync(GetAllDirectivesRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetAllDirectivesRequest,GetAllDirectivesResponse>(RequestAction.GetAllDirectives,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetAllKeyValuePairResponse> GetAllKeyValuePairAsync(GetAllKeyValuePairRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetAllKeyValuePairRequest,GetAllKeyValuePairResponse>(RequestAction.GetAllKeyValuePair,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetDataMarketingResponse> GetDataMarketingAsync(GetDataMarketingRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetDataMarketingRequest,GetDataMarketingResponse>(RequestAction.GetDataMarketing,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetInventoryResponse> GetInventoryAsync(GetInventoryRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetInventoryRequest,GetInventoryResponse>(RequestAction.GetInventory,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetLeaderboardResponse> GetLeaderboardAsync(GetLeaderboardRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetLeaderboardRequest,GetLeaderboardResponse>(RequestAction.GetLeaderboard,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetMarketingResponse> GetMarketingAsync(GetMarketingRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetMarketingRequest,GetMarketingResponse>(RequestAction.GetMarketing,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetUserLiveopsDataResponse> GetUserLiveopsDataAsync(GetUserLiveopsDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetUserLiveopsDataRequest,GetUserLiveopsDataResponse>(RequestAction.GetUserLiveopsData,payload,RetryHandling.Newest,cancellation);
        }

        public Task<GetUserSpecialOfferDataResponse> GetUserSpecialOfferDataAsync(GetUserSpecialOfferDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<GetUserSpecialOfferDataRequest,GetUserSpecialOfferDataResponse>(RequestAction.GetUserSpecialOfferData,payload,RetryHandling.Newest,cancellation);
        }

        public Task<LevelEndResponse> LevelEndAsync(LevelEndRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<LevelEndRequest,LevelEndResponse>(RequestAction.LevelEnd,payload,RetryHandling.Newest,cancellation);
        }

        public Task<LoginResponse> LoginAsync(LoginRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<LoginRequest,LoginResponse>(RequestAction.Login,payload,RetryHandling.None,cancellation);
        }

        public Task<LoginHandshakeResponse> LoginHandshakeAsync(LoginHandshakeRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<LoginHandshakeRequest,LoginHandshakeResponse>(RequestAction.LoginHandshake,payload,RetryHandling.Newest,cancellation);
        }

        public Task<PingResponse> PingAsync(PingRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<PingRequest,PingResponse>(RequestAction.Ping,payload,RetryHandling.None,cancellation);
        }

        public Task<ProcessDirectivesResponse> ProcessDirectivesAsync(ProcessDirectivesRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<ProcessDirectivesRequest,ProcessDirectivesResponse>(RequestAction.ProcessDirectives,payload,RetryHandling.Multiple,cancellation);
        }

        public Task<PurchaseVerificationResponse> PurchaseVerificationAsync(PurchaseVerificationRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<PurchaseVerificationRequest,PurchaseVerificationResponse>(RequestAction.PurchaseVerification,payload,RetryHandling.Multiple,cancellation);
        }

        public Task<SendClientDataResponse> SendClientDataAsync(SendClientDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SendClientDataRequest,SendClientDataResponse>(RequestAction.SendClientData,payload,RetryHandling.Newest,cancellation);
        }

        public Task<SendLevelActionEntriesResponse> SendLevelActionEntriesAsync(SendLevelActionEntriesRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SendLevelActionEntriesRequest,SendLevelActionEntriesResponse>(RequestAction.SendLevelActionEntries,payload,RetryHandling.Multiple,cancellation);
        }

        public Task<SocialSignInResponse> SocialSignInAsync(SocialSignInRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SocialSignInRequest,SocialSignInResponse>(RequestAction.SocialSignIn,payload,RetryHandling.Newest,cancellation);
        }

        public Task<SocialSignOutResponse> SocialSignOutAsync(SocialSignOutRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SocialSignOutRequest,SocialSignOutResponse>(RequestAction.SocialSignOut,payload,RetryHandling.Newest,cancellation);
        }

        public Task<SyncDataResponse> SyncDataAsync(SyncDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SyncDataRequest,SyncDataResponse>(RequestAction.SyncData,payload,RetryHandling.None,cancellation);
        }

        public Task<UpdateAdStatsResponse> UpdateAdStatsAsync(UpdateAdStatsRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateAdStatsRequest,UpdateAdStatsResponse>(RequestAction.UpdateAdStats,payload,RetryHandling.Newest,cancellation);
        }

        public Task<UpdateAvatarResponse> UpdateAvatarAsync(UpdateAvatarRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateAvatarRequest,UpdateAvatarResponse>(RequestAction.UpdateAvatar,payload,RetryHandling.Newest,cancellation);
        }

        public Task<UpdateInventoryResponse> UpdateInventoryAsync(UpdateInventoryRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateInventoryRequest,UpdateInventoryResponse>(RequestAction.UpdateInventory,payload,RetryHandling.Newest,cancellation);
        }

        public Task<UpdateKeyValuePairResponse> UpdateKeyValuePairAsync(UpdateKeyValuePairRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateKeyValuePairRequest,UpdateKeyValuePairResponse>(RequestAction.UpdateKeyValuePair,payload,RetryHandling.Multiple,cancellation);
        }

        public Task<UpdateLevelResponse> UpdateLevelAsync(UpdateLevelRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateLevelRequest,UpdateLevelResponse>(RequestAction.UpdateLevel,payload,RetryHandling.Newest,cancellation);
        }

        public Task<UpdateMarketingResponse> UpdateMarketingAsync(UpdateMarketingRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateMarketingRequest,UpdateMarketingResponse>(RequestAction.UpdateMarketing,payload,RetryHandling.Newest,cancellation);
        }

        public Task<UpdateUsernameResponse> UpdateUsernameAsync(UpdateUsernameRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateUsernameRequest,UpdateUsernameResponse>(RequestAction.UpdateUsername,payload,RetryHandling.Newest,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<DailyGiftClaimResponse> DailyGiftClaimAsync(DailyGiftClaimRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<DailyGiftClaimRequest,DailyGiftClaimResponse>(RequestAction.DailyGiftClaim,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<UpdateStarterPackSpecialOfferDataResponse> UpdateStarterPackSpecialOfferDataAsync(UpdateStarterPackSpecialOfferDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateStarterPackSpecialOfferDataRequest,UpdateStarterPackSpecialOfferDataResponse>(RequestAction.UpdateStarterPackSpecialOfferData,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueEnterResponse> MastersLeagueEnterAsync(MastersLeagueEnterRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<MastersLeagueEnterRequest,MastersLeagueEnterResponse>(RequestAction.MastersLeagueEnter,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueInfoResponse> MastersLeagueInfoAsync(MastersLeagueInfoRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<MastersLeagueInfoRequest,MastersLeagueInfoResponse>(RequestAction.MastersLeagueInfo,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueClaimResponse> MastersLeagueClaimAsync(MastersLeagueClaimRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<MastersLeagueClaimRequest,MastersLeagueClaimResponse>(RequestAction.MastersLeagueClaim,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<UpdateJellyPassSpecialOfferDataResponse> UpdateJellyPassSpecialOfferDataAsync(UpdateJellyPassSpecialOfferDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateJellyPassSpecialOfferDataRequest,UpdateJellyPassSpecialOfferDataResponse>(RequestAction.UpdateJellyPassSpecialOfferData,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<UpdateWatchToWinSpecialOfferDataResponse> UpdateWatchToWinSpecialOfferDataAsync(UpdateWatchToWinSpecialOfferDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<UpdateWatchToWinSpecialOfferDataRequest,UpdateWatchToWinSpecialOfferDataResponse>(RequestAction.UpdateWatchToWinSpecialOfferData,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushInfoResponse> SugarRushInfoAsync(SugarRushInfoRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SugarRushInfoRequest,SugarRushInfoResponse>(RequestAction.SugarRushInfo,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushClaimResponse> SugarRushClaimAsync(SugarRushClaimRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SugarRushClaimRequest,SugarRushClaimResponse>(RequestAction.SugarRushClaim,payload,RetryHandling.None,cancellation);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushUpdateLiveopsDataResponse> SugarRushUpdateLiveopsDataAsync(SugarRushUpdateLiveopsDataRequest payload,CancellationToken cancellation=default)
        {
            return SendAsync<SugarRushUpdateLiveopsDataRequest,SugarRushUpdateLiveopsDataResponse>(RequestAction.SugarRushUpdateLiveopsData,payload,RetryHandling.None,cancellation);
        }
    }
}
