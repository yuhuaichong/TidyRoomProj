using System.Threading;
using System.Threading.Tasks;

namespace LxHdCode.ServerProtocol
{
    public sealed partial class BackendAgent
    {
        public Task<DeleteCodeEntryPairReply> DeleteCodeEntryPairAsync(DeleteCodeEntryPairQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<DeleteCodeEntryPairQuery,DeleteCodeEntryPairReply>(QueryAction.DeleteCodeEntryPair,contentsEntry,RepeatStrategy.MultipleEntry,abortion);
        }

        public Task<DeletePlayerReply> DeletePlayerAsync(DeletePlayerQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<DeletePlayerQuery,DeletePlayerReply>(QueryAction.DeletePlayer,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        public Task<FetchAllOnlineConfigsReply> FetchAllOnlineConfigsAsync(FetchAllOnlineConfigsQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<FetchAllOnlineConfigsQuery,FetchAllOnlineConfigsReply>(QueryAction.FetchAllOnlineConfigs,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadEnabledLiveEventsReply> ReadEnabledLiveEventsAsync(ReadEnabledLiveEventsQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadEnabledLiveEventsQuery,ReadEnabledLiveEventsReply>(QueryAction.ReadEnabledLiveEvents,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadEnabledFeaturedDealsReply> ReadEnabledFeaturedDealsAsync(ReadEnabledFeaturedDealsQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadEnabledFeaturedDealsQuery,ReadEnabledFeaturedDealsReply>(QueryAction.ReadEnabledFeaturedDeals,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadAllDirectivesReply> ReadAllDirectivesAsync(ReadAllDirectivesQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadAllDirectivesQuery,ReadAllDirectivesReply>(QueryAction.ReadAllDirectives,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadAllCodeEntryPairReply> ReadAllCodeEntryPairAsync(ReadAllCodeEntryPairQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadAllCodeEntryPairQuery,ReadAllCodeEntryPairReply>(QueryAction.ReadAllCodeEntryPair,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadRecordPromotionReply> ReadRecordPromotionAsync(ReadRecordPromotionQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadRecordPromotionQuery,ReadRecordPromotionReply>(QueryAction.ReadRecordPromotion,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadStockReply> ReadStockAsync(ReadStockQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadStockQuery,ReadStockReply>(QueryAction.ReadStock,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadRankingsReply> ReadRankingsAsync(ReadRankingsQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadRankingsQuery,ReadRankingsReply>(QueryAction.ReadRankings,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadPromotionReply> ReadPromotionAsync(ReadPromotionQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadPromotionQuery,ReadPromotionReply>(QueryAction.ReadPromotion,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadPlayerLiveEventsRecordReply> ReadPlayerLiveEventsRecordAsync(ReadPlayerLiveEventsRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadPlayerLiveEventsRecordQuery,ReadPlayerLiveEventsRecordReply>(QueryAction.ReadPlayerLiveEventsRecord,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReadPlayerFeaturedDealRecordReply> ReadPlayerFeaturedDealRecordAsync(ReadPlayerFeaturedDealRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReadPlayerFeaturedDealRecordQuery,ReadPlayerFeaturedDealRecordReply>(QueryAction.ReadPlayerFeaturedDealRecord,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<StageEndReply> StageEndAsync(StageEndQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<StageEndQuery,StageEndReply>(QueryAction.StageEnd,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<SignInReply> SignInAsync(SignInQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SignInQuery,SignInReply>(QueryAction.SignIn,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        public Task<SignInHandshakeReply> SignInHandshakeAsync(SignInHandshakeQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SignInHandshakeQuery,SignInHandshakeReply>(QueryAction.SignInHandshake,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<HeartbeatReply> HeartbeatAsync(HeartbeatQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<HeartbeatQuery,HeartbeatReply>(QueryAction.Heartbeat,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        public Task<HandleDirectivesReply> HandleDirectivesAsync(HandleDirectivesQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<HandleDirectivesQuery,HandleDirectivesReply>(QueryAction.HandleDirectives,contentsEntry,RepeatStrategy.MultipleEntry,abortion);
        }

        public Task<PaymentValidationReply> PaymentValidationAsync(PaymentValidationQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<PaymentValidationQuery,PaymentValidationReply>(QueryAction.PaymentValidation,contentsEntry,RepeatStrategy.MultipleEntry,abortion);
        }

        public Task<SendAgentRecordReply> SendAgentRecordAsync(SendAgentRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SendAgentRecordQuery,SendAgentRecordReply>(QueryAction.SendAgentRecord,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<SendStageActionEntriesReply> SendStageActionEntriesAsync(SendStageActionEntriesQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SendStageActionEntriesQuery,SendStageActionEntriesReply>(QueryAction.SendStageActionEntries,contentsEntry,RepeatStrategy.MultipleEntry,abortion);
        }

        public Task<SocialSignWithinReply> SocialSignWithinAsync(SocialSignWithinQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SocialSignWithinQuery,SocialSignWithinReply>(QueryAction.SocialSignWithin,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<SocialSignOutsideReply> SocialSignOutsideAsync(SocialSignOutsideQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SocialSignOutsideQuery,SocialSignOutsideReply>(QueryAction.SocialSignOutside,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<ReconcileRecordReply> ReconcileRecordAsync(ReconcileRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<ReconcileRecordQuery,ReconcileRecordReply>(QueryAction.ReconcileRecord,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        public Task<RefreshAdvertStatsReply> RefreshAdvertStatsAsync(RefreshAdvertStatsQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshAdvertStatsQuery,RefreshAdvertStatsReply>(QueryAction.RefreshAdvertStats,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<RefreshPortraitReply> RefreshPortraitAsync(RefreshPortraitQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshPortraitQuery,RefreshPortraitReply>(QueryAction.RefreshPortrait,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<RefreshStockReply> RefreshStockAsync(RefreshStockQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshStockQuery,RefreshStockReply>(QueryAction.RefreshStock,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<RefreshCodeEntryPairReply> RefreshCodeEntryPairAsync(RefreshCodeEntryPairQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshCodeEntryPairQuery,RefreshCodeEntryPairReply>(QueryAction.RefreshCodeEntryPair,contentsEntry,RepeatStrategy.MultipleEntry,abortion);
        }

        public Task<RefreshStageReply> RefreshStageAsync(RefreshStageQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshStageQuery,RefreshStageReply>(QueryAction.RefreshStage,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<RefreshPromotionReply> RefreshPromotionAsync(RefreshPromotionQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshPromotionQuery,RefreshPromotionReply>(QueryAction.RefreshPromotion,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        public Task<RefreshDisplayNameReply> RefreshDisplayNameAsync(RefreshDisplayNameQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshDisplayNameQuery,RefreshDisplayNameReply>(QueryAction.RefreshDisplayName,contentsEntry,RepeatStrategy.NewestEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<DailyGiftCollectReply> DailyGiftCollectAsync(DailyGiftCollectQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<DailyGiftCollectQuery,DailyGiftCollectReply>(QueryAction.DailyGiftCollect,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<RefreshStarterPackFeaturedDealRecordReply> RefreshStarterPackFeaturedDealRecordAsync(RefreshStarterPackFeaturedDealRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshStarterPackFeaturedDealRecordQuery,RefreshStarterPackFeaturedDealRecordReply>(QueryAction.RefreshStarterPackFeaturedDealRecord,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueEnterReply> MastersLeagueEnterAsyncEntry(MastersLeagueEnterQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<MastersLeagueEnterQuery,MastersLeagueEnterReply>(QueryAction.MastersLeagueEnterEntry,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueInfoReply> MastersLeagueInfoAsyncEntry(MastersLeagueInfoQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<MastersLeagueInfoQuery,MastersLeagueInfoReply>(QueryAction.MastersLeagueInfoEntry,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<MastersLeagueCollectReply> MastersLeagueCollectAsync(MastersLeagueCollectQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<MastersLeagueCollectQuery,MastersLeagueCollectReply>(QueryAction.MastersLeagueCollect,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<RefreshJellyPassFeaturedDealRecordReply> RefreshJellyPassFeaturedDealRecordAsync(RefreshJellyPassFeaturedDealRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshJellyPassFeaturedDealRecordQuery,RefreshJellyPassFeaturedDealRecordReply>(QueryAction.RefreshJellyPassFeaturedDealRecord,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<RefreshWatchTowardVictoryFeaturedDealRecordReply> RefreshWatchTowardVictoryFeaturedDealRecordAsync(RefreshWatchTowardVictoryFeaturedDealRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<RefreshWatchTowardVictoryFeaturedDealRecordQuery,RefreshWatchTowardVictoryFeaturedDealRecordReply>(QueryAction.RefreshWatchTowardVictoryFeaturedDealRecord,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushInfoReply> SugarRushInfoAsyncEntry(SugarRushInfoQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SugarRushInfoQuery,SugarRushInfoReply>(QueryAction.SugarRushInfoEntry,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushCollectReply> SugarRushCollectAsync(SugarRushCollectQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SugarRushCollectQuery,SugarRushCollectReply>(QueryAction.SugarRushCollect,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }

        // No original Command retry getter was present for this protocol action.
        public Task<SugarRushRefreshLiveEventsRecordReply> SugarRushRefreshLiveEventsRecordAsync(SugarRushRefreshLiveEventsRecordQuery contentsEntry,CancellationToken abortion=default)
        {
            return SendAsyncEntry<SugarRushRefreshLiveEventsRecordQuery,SugarRushRefreshLiveEventsRecordReply>(QueryAction.SugarRushRefreshLiveEventsRecord,contentsEntry,RepeatStrategy.NoneEntry,abortion);
        }
    }
}
