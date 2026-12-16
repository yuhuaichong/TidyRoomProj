// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using cfg;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace XrCode
{
    public partial class WithdrawModule : BaseModule
    {
        private string WName;
        private string WEmailOrPhone;
        private EPayType ePayType;
        private Sprite payTypeIcon;
        private Sprite payTypePicture;

        private float wTarget;
        private WStatu wStatu;
        private WStatu statusDisplayStatu;

        private List<WHRecord> whRecords;
        private bool canWithdraw;

        private int wCurCheckIn;
        private int wCurCheckInLevel;
        private string checkInDate;
        private int wProgressUnits;
        private float durationAccumulated;
        private float durationIdleTimer;
        private float durationSaveTimer;
        private bool hasClaimedMoneyBonus;
        private int lastSettledLogicalSn;
        private float lastProgressGain;
        private WStatu? pendingStageGuide;
        private static bool earningTipsShownThisSession;

        private string applicationTime;
        private string orderNumber;

        protected override void OnLoad()
        {
            const string migratedKey = "Arrow_wStatuV4Stage";
            bool migrated = SPlayerPrefs.GetBool(PlayerPrefDefines.wStatuV4, false);
            if (!migrated)
            {
                SPlayerPrefs.SetInt(PlayerPrefDefines.wStatu, (int)WStatu.Progress);
                SPlayerPrefs.SetFloat(PlayerPrefDefines.wProgress, 0f);
                SPlayerPrefs.SetFloat(PlayerPrefDefines.durationAccumulated, 0f);
                SPlayerPrefs.SetBool(PlayerPrefDefines.canWithdraw, false);
                SPlayerPrefs.SetBool(PlayerPrefDefines.hasClaimedMoneyBonus, true);
                SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckIn, 0);
                SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel, 0);
                SPlayerPrefs.SetInt(PlayerPrefDefines.lastSettledLogical, 0);
                SPlayerPrefs.SetBool(PlayerPrefDefines.wStatuV4, true);
                SPlayerPrefs.SetBool(migratedKey, true);
                SPlayerPrefs.Save();
            }

            wStatu = (WStatu)SPlayerPrefs.GetInt(PlayerPrefDefines.wStatu, (int)WStatu.Progress);
            if (wStatu == WStatu.Finish)
            {
                wStatu = WStatu.CheckIn;
                SPlayerPrefs.SetInt(PlayerPrefDefines.wStatu, (int)wStatu);
            }

            wTarget = SPlayerPrefs.GetFloat(PlayerPrefDefines.wTarget, 0);
            wProgressUnits = Mathf.Clamp(Mathf.RoundToInt(SPlayerPrefs.GetFloat(PlayerPrefDefines.wProgress, 0f) * 10000f), 0, 10000);
            durationAccumulated = SPlayerPrefs.GetFloat(PlayerPrefDefines.durationAccumulated, 0);
            hasClaimedMoneyBonus = SPlayerPrefs.GetBool(PlayerPrefDefines.hasClaimedMoneyBonus, true);
            statusDisplayStatu = (WStatu)SPlayerPrefs.GetInt(PlayerPrefDefines.statusDisplayStatu, (int)wStatu);
            wCurCheckIn = SPlayerPrefs.GetInt(PlayerPrefDefines.wCurCheckIn, 0);
            wCurCheckInLevel = SPlayerPrefs.GetInt(PlayerPrefDefines.wCurCheckInLevel, 0);
            checkInDate = SPlayerPrefs.GetString(PlayerPrefDefines.checkInDate, "");
            lastSettledLogicalSn = SPlayerPrefs.GetInt(PlayerPrefDefines.lastSettledLogical, 0);
            applicationTime = SPlayerPrefs.GetString(PlayerPrefDefines.applicationTime, "");
            orderNumber = SPlayerPrefs.GetString(PlayerPrefDefines.orderNumber, "");
            canWithdraw = false;
            durationIdleTimer = 0f;
            lastProgressGain = 0f;
            earningTipsShownThisSession = false;

            string today = TodayKey();
            if (checkInDate != today)
            {
                wCurCheckInLevel = 0;
                checkInDate = today;
                SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel, 0);
                SPlayerPrefs.SetString(PlayerPrefDefines.checkInDate, checkInDate);
            }

            ePayType = (EPayType)SPlayerPrefs.GetInt(PlayerPrefDefines.ePayType, (int)EPayType.None);
            WName = SPlayerPrefs.GetString(PlayerPrefDefines.wName, "");
            WEmailOrPhone = SPlayerPrefs.GetString(PlayerPrefDefines.wPhoneOrEmail, "");

            whRecords = new List<WHRecord>();
            List<string> whrTemp = SPlayerPrefs.GetList<string>(PlayerPrefDefines.whRecords, new List<string>());
            for (int i = 0; i < whrTemp.Count; i++)
            {
                WHRecord wHRecord = new WHRecord();
                wHRecord.SetInfoByString(whrTemp[i]);
                whRecords.Add(wHRecord);
            }

            LoadMoneyIntervals();
            FacadeAdd();
            OnLuckyConfigChanged();
            RegisetUpdateObj();
        }

        protected override void OnUpdate()
        {
            if (wStatu == WStatu.CheckIn)
                KeepCheckInAcrossMidnight();

            TickLuckyClock();

            if (wStatu != WStatu.Duration)
                return;

            float targetSeconds = GameDefines.durationTargetMinutes * 60f;
            if (durationAccumulated >= targetSeconds)
                return;

            durationIdleTimer += Time.deltaTime;
            if (durationIdleTimer >= GameDefines.durationIdlePauseSeconds)
                return;

            durationAccumulated += Time.deltaTime * GameDefines.durationTimeScale;
            if (durationAccumulated >= targetSeconds)
            {
                durationAccumulated = targetSeconds;
                SaveDuration(true);
                CompleteDuration();
            }
            else
            {
                durationSaveTimer += Time.deltaTime;
                if (durationSaveTimer >= 1f)
                {
                    durationSaveTimer = 0f;
                    SaveDuration(false);
                    RefreshHud();
                }
            }
        }

        private void FacadeAdd()
        {
            FacadeWithdraw.GetWTarget += GetWTarget;
            FacadeWithdraw.SetWTarget += SetWTarget;
            FacadeWithdraw.GetRemainTarget += GetRemainTarget;
            FacadeWithdraw.SetWStatu += SetWStatu;
            FacadeWithdraw.GetWStatu += GetWStatu;
            FacadeWithdraw.GetLevelSuccessReward += GetLevelSuccessReward;
            FacadeWithdraw.GetLuckyReward += GetLuckyReward;
            FacadeWithdraw.GetChestReward += GetChestReward;
            FacadeWithdraw.GetLuckySpinReward += GetLuckySpinReward;
            FacadeWithdraw.GetArrowEscapeReward += GetArrowEscapeReward;
            FacadeWithdraw.AddWHRecord += AddWHRecord;
            FacadeWithdraw.GetWHRecords += GetWHRecords;
            FacadeWithdraw.GetCanWithdraw += GetCanWithdraw;
            FacadeWithdraw.SetCanWithdraw += SetCanWithdraw;
            FacadeWithdraw.GetTotalWithdrawMoney += GetTotalWithdrawMoney;
            FacadeWithdraw.GetPayType += GetPayType;
            FacadeWithdraw.GetWName += GetWName;
            FacadeWithdraw.GetWEmailOrPhone += GetWEmailOrPhone;
            FacadeWithdraw.SetNameAndWEmailOrPhone += SetNameAndWEmailOrPhone;
            FacadeWithdraw.SetPayType += SetPayType;
            FacadeWithdraw.GetPayTypeIcon += GetPayTypeIcon;
            FacadeWithdraw.GetRandomPayTypeIcon += GetRandomPayTypeIcon;
            FacadeWithdraw.GetPayTypePicture += GetPayTypePicture;
            FacadeWithdraw.GetWithdrawHighValueStr += GetWithdrawHighValueStr;
            FacadeWithdraw.AfterCloseWUI += AfterCloseWUI;

            FacadeWithdraw.GetTipInfo += GetTipInfo;
            FacadeWithdraw.GetProgressTips += GetProgressTips;
            FacadeWithdraw.GetProgressBarText += GetProgressBarText;
            FacadeWithdraw.GetWithdrawProgress += GetWithdrawProgress;
            FacadeWithdraw.GetLogicalLevel += GetLogicalLevel;
            FacadeWithdraw.GetLogicalSubProgress += GetLogicalSubProgress;
            FacadeWithdraw.GetProgress += GetProgress;
            FacadeWithdraw.ConsumeLastProgressGain += ConsumeLastProgressGain;
            FacadeWithdraw.IsStageGoalReached += IsStageGoalReached;
            FacadeWithdraw.HasAccount += HasAccount;
            FacadeWithdraw.GetAccountDisplay += GetAccountDisplay;
            FacadeWithdraw.GetStageIncompleteNotice += GetStageIncompleteNotice;
            FacadeWithdraw.PrepareOpenWithdrawStatus += PrepareOpenWithdrawStatus;
            FacadeWithdraw.GetStatusDisplayStatu += GetStatusDisplayStatu;
            FacadeWithdraw.GetOrderInfo += GetOrderInfo;
            FacadeWithdraw.NeedMoneyBonus += NeedMoneyBonus;
            FacadeWithdraw.SetHasClaimedMoneyBonus += SetHasClaimedMoneyBonus;
            FacadeWithdraw.CalcMoneyBonus += CalcMoneyBonus;
            FacadeWithdraw.MarkMoneyBonusClaimed += MarkMoneyBonusClaimed;
            FacadeWithdraw.ConsumeEarningTips += ConsumeEarningTips;
            FacadeWithdraw.MarkEarningTipsShown += MarkEarningTipsShown;
            FacadeWithdraw.OnGameplayLevelCleared += OnGameplayLevelCleared;
            FacadeWithdraw.OnPlayerAction += OnPlayerAction;
            FacadeWithdraw.OnBalanceChanged += OnBalanceChanged;
            FacadeWithdraw.AddDurationMinutes += AddDurationMinutes;
            FacadeWithdraw.GMApplyJumpProgress += GMApplyJumpProgress;
            FacadeWithdraw.GMAddDurationSeconds += GMAddDurationSeconds;
            FacadeWithdraw.TryNotifyPendingStageGuides += TryShowPendingPopups;
            FacadeWithdraw.NotifyLuckyBoardUnplayable += NotifyLuckyBoardUnplayable;
            FacadeWithdraw.OnEnterLuckyLevel += OnEnterLuckyLevel;
            FacadeWithdraw.OnElimination += OnElimination;
            FacadeWithdraw.OnLuckyRewardClosed += OnLuckyRewardClosed;
            FacadeWithdraw.OnLuckyChestClosed += OnLuckyChestClosed;
            FacadeWithdraw.OnLuckyConfigChanged += OnLuckyConfigChanged;
            FacadeWithdraw.RefreshHud += RefreshHud;
        }

        private void FacadeRemove()
        {
            FacadeWithdraw.GetWTarget -= GetWTarget;
            FacadeWithdraw.SetWTarget -= SetWTarget;
            FacadeWithdraw.GetRemainTarget -= GetRemainTarget;
            FacadeWithdraw.SetWStatu -= SetWStatu;
            FacadeWithdraw.GetWStatu -= GetWStatu;
            FacadeWithdraw.GetLevelSuccessReward -= GetLevelSuccessReward;
            FacadeWithdraw.GetLuckyReward -= GetLuckyReward;
            FacadeWithdraw.GetChestReward -= GetChestReward;
            FacadeWithdraw.GetLuckySpinReward -= GetLuckySpinReward;
            FacadeWithdraw.GetArrowEscapeReward -= GetArrowEscapeReward;
            FacadeWithdraw.AddWHRecord -= AddWHRecord;
            FacadeWithdraw.GetWHRecords -= GetWHRecords;
            FacadeWithdraw.GetCanWithdraw -= GetCanWithdraw;
            FacadeWithdraw.SetCanWithdraw -= SetCanWithdraw;
            FacadeWithdraw.GetTotalWithdrawMoney -= GetTotalWithdrawMoney;
            FacadeWithdraw.GetPayType -= GetPayType;
            FacadeWithdraw.GetWName -= GetWName;
            FacadeWithdraw.GetWEmailOrPhone -= GetWEmailOrPhone;
            FacadeWithdraw.SetNameAndWEmailOrPhone -= SetNameAndWEmailOrPhone;
            FacadeWithdraw.SetPayType -= SetPayType;
            FacadeWithdraw.GetPayTypeIcon -= GetPayTypeIcon;
            FacadeWithdraw.GetRandomPayTypeIcon -= GetRandomPayTypeIcon;
            FacadeWithdraw.GetPayTypePicture -= GetPayTypePicture;
            FacadeWithdraw.GetWithdrawHighValueStr -= GetWithdrawHighValueStr;
            FacadeWithdraw.AfterCloseWUI -= AfterCloseWUI;

            FacadeWithdraw.GetTipInfo -= GetTipInfo;
            FacadeWithdraw.GetProgressTips -= GetProgressTips;
            FacadeWithdraw.GetProgressBarText -= GetProgressBarText;
            FacadeWithdraw.GetWithdrawProgress -= GetWithdrawProgress;
            FacadeWithdraw.GetLogicalLevel -= GetLogicalLevel;
            FacadeWithdraw.GetLogicalSubProgress -= GetLogicalSubProgress;
            FacadeWithdraw.GetProgress -= GetProgress;
            FacadeWithdraw.ConsumeLastProgressGain -= ConsumeLastProgressGain;
            FacadeWithdraw.IsStageGoalReached -= IsStageGoalReached;
            FacadeWithdraw.HasAccount -= HasAccount;
            FacadeWithdraw.GetAccountDisplay -= GetAccountDisplay;
            FacadeWithdraw.GetStageIncompleteNotice -= GetStageIncompleteNotice;
            FacadeWithdraw.PrepareOpenWithdrawStatus -= PrepareOpenWithdrawStatus;
            FacadeWithdraw.GetStatusDisplayStatu -= GetStatusDisplayStatu;
            FacadeWithdraw.GetOrderInfo -= GetOrderInfo;
            FacadeWithdraw.NeedMoneyBonus -= NeedMoneyBonus;
            FacadeWithdraw.SetHasClaimedMoneyBonus -= SetHasClaimedMoneyBonus;
            FacadeWithdraw.CalcMoneyBonus -= CalcMoneyBonus;
            FacadeWithdraw.MarkMoneyBonusClaimed -= MarkMoneyBonusClaimed;
            FacadeWithdraw.ConsumeEarningTips -= ConsumeEarningTips;
            FacadeWithdraw.MarkEarningTipsShown -= MarkEarningTipsShown;
            FacadeWithdraw.OnGameplayLevelCleared -= OnGameplayLevelCleared;
            FacadeWithdraw.OnPlayerAction -= OnPlayerAction;
            FacadeWithdraw.OnBalanceChanged -= OnBalanceChanged;
            FacadeWithdraw.AddDurationMinutes -= AddDurationMinutes;
            FacadeWithdraw.GMApplyJumpProgress -= GMApplyJumpProgress;
            FacadeWithdraw.GMAddDurationSeconds -= GMAddDurationSeconds;
            FacadeWithdraw.TryNotifyPendingStageGuides -= TryShowPendingPopups;
            FacadeWithdraw.NotifyLuckyBoardUnplayable -= NotifyLuckyBoardUnplayable;
            FacadeWithdraw.OnEnterLuckyLevel -= OnEnterLuckyLevel;
            FacadeWithdraw.OnElimination -= OnElimination;
            FacadeWithdraw.OnLuckyRewardClosed -= OnLuckyRewardClosed;
            FacadeWithdraw.OnLuckyChestClosed -= OnLuckyChestClosed;
            FacadeWithdraw.OnLuckyConfigChanged -= OnLuckyConfigChanged;
            FacadeWithdraw.RefreshHud -= RefreshHud;
        }

        private float GetWTarget()
        {
            return wTarget;
        }

        private float SetWTarget()
        {
            float e = (float)FacadePlayer.GetMoney();
            float rem = 1000f - (e % 1000f);
            float m;
            if (rem >= 200f)
                m = (Mathf.Floor(e / 1000f) + 1f) * 1000f;
            else
                m = (Mathf.Floor(e / 1000f) + 2f) * 1000f;

            wTarget = m;
            SPlayerPrefs.SetFloat(PlayerPrefDefines.wTarget, wTarget);
            SPlayerPrefs.Save();
            ModuleMgr.Instance.TDAnalyticsManager.CurTargetsCoins(wTarget);
            return wTarget;
        }

        private float CalcMoneyBonus()
        {
            SetWTarget();
            float e = (float)FacadePlayer.GetMoney();
            float r = wTarget - GameDefines.DiffVal - e;
            if (r <= 0f)
                r = 100f;
            return r;
        }

        private void SetWStatu(WStatu value)
        {
            if (value == WStatu.Finish)
                value = WStatu.CheckIn;

            wStatu = value;
            canWithdraw = false;
            SPlayerPrefs.SetInt(PlayerPrefDefines.wStatu, (int)wStatu);
            SPlayerPrefs.SetBool(PlayerPrefDefines.canWithdraw, false);
            SPlayerPrefs.Save();
            RefreshHud();
        }

        private WStatu GetWStatu()
        {
            return wStatu;
        }

        private float GetRemainTarget()
        {
            float remain = wTarget - (float)FacadePlayer.GetMoney();
            if (remain < 0f)
                remain = 0f;
            return remain;
        }

        private bool GetCanWithdraw()
        {
            return false;
        }

        private void SetCanWithdraw(bool value)
        {
            canWithdraw = false;
            SPlayerPrefs.SetBool(PlayerPrefDefines.canWithdraw, false);
            SPlayerPrefs.Save();
        }

        private bool IsStageGoalReached()
        {
            switch (wStatu)
            {
                case WStatu.Progress:
                    return wProgressUnits >= 10000;
                case WStatu.Duration:
                    return durationAccumulated >= GameDefines.durationTargetMinutes * 60f;
                case WStatu.TargetW:
                    return IsTargetMoneyReached();
                case WStatu.CheckIn:
                    return wCurCheckIn >= GameDefines.checkInDay;
                default:
                    return false;
            }
        }

        private bool IsTargetMoneyReached()
        {
            if (wTarget <= 0f)
                return false;

            float money = (float)FacadePlayer.GetMoney();
            float target = wTarget;
            if (FacadePayType.ToDisplayNumber != null)
            {
                money = FacadePayType.ToDisplayNumber(money);
                target = FacadePayType.ToDisplayNumber(target);
            }
            return money >= target;
        }

        private bool HasAccount()
        {
            if (ePayType == EPayType.None)
                return false;
            return !string.IsNullOrEmpty(WName) || !string.IsNullOrEmpty(WEmailOrPhone);
        }

        private string GetAccountDisplay()
        {
            if (!string.IsNullOrEmpty(WEmailOrPhone))
                return WEmailOrPhone;
            if (!string.IsNullOrEmpty(WName))
                return WName;
            return "-";
        }

        private string GetStageIncompleteNotice()
        {
            return CommercialCopy.StageIncomplete(wStatu);
        }

        private void PrepareOpenWithdrawStatus()
        {
            statusDisplayStatu = wStatu;
            SPlayerPrefs.SetInt(PlayerPrefDefines.statusDisplayStatu, (int)statusDisplayStatu);
            SetOrderInfo();

            switch (wStatu)
            {
                case WStatu.Progress:
                    EnterDurationStage();
                    break;
                case WStatu.Duration:
                    SetWTarget();
                    SetHasClaimedMoneyBonus(false);
                    SetWStatu(WStatu.TargetW);
                    SPlayerPrefs.SetBool(PlayerPrefDefines.stageGuideTargetW, false);
                    break;
                case WStatu.TargetW:
                    SetWStatu(WStatu.CheckIn);
                    wCurCheckIn = 0;
                    wCurCheckInLevel = 0;
                    checkInDate = TodayKey();
                    SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckIn, 0);
                    SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel, 0);
                    SPlayerPrefs.SetString(PlayerPrefDefines.checkInDate, checkInDate);
                    SPlayerPrefs.SetBool(PlayerPrefDefines.stageGuideCheckIn, false);
                    SPlayerPrefs.Save();
                    break;
                case WStatu.CheckIn:
                    break;
            }

            RefreshHud();
        }

        private WStatu GetStatusDisplayStatu()
        {
            return statusDisplayStatu;
        }

        private bool NeedMoneyBonus()
        {
            return wStatu == WStatu.TargetW && !hasClaimedMoneyBonus;
        }

        private void SetHasClaimedMoneyBonus(bool value)
        {
            hasClaimedMoneyBonus = value;
            SPlayerPrefs.SetBool(PlayerPrefDefines.hasClaimedMoneyBonus, hasClaimedMoneyBonus);
            SPlayerPrefs.Save();
        }

        private void MarkMoneyBonusClaimed()
        {
            SetHasClaimedMoneyBonus(true);
        }

        private bool ConsumeEarningTips()
        {
            if (earningTipsShownThisSession)
                return false;
            if (GetLogicalLevel() > 2)
                return false;
            return true;
        }

        private void MarkEarningTipsShown()
        {
            earningTipsShownThisSession = true;
        }

        private void OnPlayerAction()
        {
            if (wStatu != WStatu.Duration)
                return;
            durationIdleTimer = 0f;
        }

        private void OnBalanceChanged()
        {
            if (wStatu == WStatu.TargetW && IsTargetMoneyReached())
                NotifyStageCompleteGuide(WStatu.TargetW);
            RefreshHud();
            TryShowPendingPopups();
        }

        private bool OnGameplayLevelCleared(int gameplayLevel)
        {
            ProgressGoalConfig.MapResult info = ProgressGoalConfig.Map(gameplayLevel);
            bool logicalComplete = info.SubIndex >= info.SubCount - 1;
            if (!logicalComplete)
            {
                lastProgressGain = 0f;
                return false;
            }

            if (wStatu == WStatu.Progress && lastSettledLogicalSn != info.LogicalSn)
            {
                lastSettledLogicalSn = info.LogicalSn;
                SPlayerPrefs.SetInt(PlayerPrefDefines.lastSettledLogical, lastSettledLogicalSn);
                lastProgressGain = info.ProgressUnits / 10000f;
                wProgressUnits = Mathf.Min(10000, wProgressUnits + info.ProgressUnits);
                SPlayerPrefs.SetFloat(PlayerPrefDefines.wProgress, wProgressUnits / 10000f);
                SPlayerPrefs.Save();
                if (wProgressUnits >= 10000)
                    NotifyStageCompleteGuide(WStatu.Progress);
            }
            else
            {
                lastProgressGain = 0f;
            }

            if (wStatu == WStatu.CheckIn)
                AddCheckInLevel(1);

            RefreshHud();
            return true;
        }

        private void AddCheckInLevel(int value)
        {
            if (wCurCheckIn >= GameDefines.checkInDay)
                return;

            wCurCheckInLevel += value;
            if (wCurCheckInLevel >= GameDefines.checkInLevel)
            {
                wCurCheckInLevel = 0;
                wCurCheckIn += 1;
                if (wCurCheckIn > GameDefines.checkInDay)
                    wCurCheckIn = GameDefines.checkInDay;
                SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckIn, wCurCheckIn);
                if (wCurCheckIn >= GameDefines.checkInDay)
                    NotifyStageCompleteGuide(WStatu.CheckIn);
            }

            SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel, wCurCheckInLevel);
            SPlayerPrefs.Save();
            RefreshHud();
        }

        private void KeepCheckInAcrossMidnight()
        {
            string today = TodayKey();
            if (today == checkInDate)
                return;
            if (wCurCheckInLevel >= GameDefines.checkInLevel)
                wCurCheckInLevel = 0;
            checkInDate = today;
            SPlayerPrefs.SetInt(PlayerPrefDefines.wCurCheckInLevel, wCurCheckInLevel);
            SPlayerPrefs.SetString(PlayerPrefDefines.checkInDate, checkInDate);
            SPlayerPrefs.Save();
            RefreshHud();
        }

        private void EnterDurationStage()
        {
            durationAccumulated = 0f;
            durationIdleTimer = 0f;
            durationSaveTimer = 0f;
            SaveDuration(true);
            SetWStatu(WStatu.Duration);
            SPlayerPrefs.SetBool(PlayerPrefDefines.stageGuideDuration, false);
            SPlayerPrefs.Save();
        }

        private void CompleteDuration()
        {
            if (wStatu != WStatu.Duration)
                return;
            RefreshHud();
            NotifyStageCompleteGuide(WStatu.Duration);
            TryShowPendingPopups();
        }

        private void GMApplyJumpProgress(int gameplayLevel)
        {
            if (wStatu != WStatu.Progress || gameplayLevel < 1)
                return;

            ProgressGoalConfig.MapResult info = ProgressGoalConfig.Map(gameplayLevel);
            wProgressUnits = ProgressGoalConfig.CumulativeUnits(info.LogicalSn);
            lastSettledLogicalSn = info.LogicalSn;
            lastProgressGain = 0f;
            SPlayerPrefs.SetInt(PlayerPrefDefines.lastSettledLogical, lastSettledLogicalSn);
            SPlayerPrefs.SetFloat(PlayerPrefDefines.wProgress, wProgressUnits / 10000f);
            SPlayerPrefs.Save();
            RefreshHud();
            if (wProgressUnits >= 10000)
                NotifyStageCompleteGuide(WStatu.Progress);
        }

        private void GMAddDurationSeconds(float seconds)
        {
            float targetSeconds = GameDefines.durationTargetMinutes * 60f;
            durationAccumulated = Mathf.Clamp(durationAccumulated + seconds, 0f, targetSeconds);
            SaveDuration(true);
            RefreshHud();
            if (wStatu == WStatu.Duration && durationAccumulated >= targetSeconds)
                CompleteDuration();
        }

        private void AddDurationMinutes(float minutes)
        {
            if (minutes <= 0f || wStatu != WStatu.Duration)
                return;

            float targetSeconds = GameDefines.durationTargetMinutes * 60f;
            durationAccumulated = Mathf.Min(targetSeconds, durationAccumulated + minutes * 60f);
            SaveDuration(true);
            RefreshHud();
            if (durationAccumulated >= targetSeconds)
                CompleteDuration();
        }

        private void SaveDuration(bool force)
        {
            SPlayerPrefs.SetFloat(PlayerPrefDefines.durationAccumulated, durationAccumulated);
            if (force)
                SPlayerPrefs.Save();
        }

        private void NotifyStageCompleteGuide(WStatu stage)
        {
            string key = GuideKey(stage);
            if (string.IsNullOrEmpty(key))
                return;
            if (SPlayerPrefs.GetBool(key, false))
                return;
            pendingStageGuide = stage;
        }

        private void TryNotifyPendingStageGuides()
        {
            if (NeedMoneyBonus())
                return;
            if (CommercialCopy.UiState.SettlementOpen || CommercialCopy.UiState.StatusOpen || CommercialCopy.UiState.BonusOpen)
                return;

            if (!pendingStageGuide.HasValue && IsStageGoalReached())
                NotifyStageCompleteGuide(wStatu);

            if (!pendingStageGuide.HasValue)
                return;
            if (FacadeGuide.ShowStageFinger == null)
                return;

            WStatu stage = pendingStageGuide.Value;
            string key = GuideKey(stage);
            if (SPlayerPrefs.GetBool(key, false))
            {
                pendingStageGuide = null;
                return;
            }

            pendingStageGuide = null;
            SPlayerPrefs.SetBool(key, true);
            SPlayerPrefs.Save();
            FacadeGuide.ShowStageFinger.Invoke();
        }

        private static string GuideKey(WStatu stage)
        {
            switch (stage)
            {
                case WStatu.Progress: return PlayerPrefDefines.stageGuideProgress;
                case WStatu.Duration: return PlayerPrefDefines.stageGuideDuration;
                case WStatu.TargetW: return PlayerPrefDefines.stageGuideTargetW;
                case WStatu.CheckIn: return PlayerPrefDefines.stageGuideCheckIn;
                default: return null;
            }
        }

        private int GetLogicalLevel()
        {
            int gameplay = FacadePlayer.GetLevel != null ? FacadePlayer.GetLevel() : 1;
            return ProgressGoalConfig.Map(gameplay).LogicalSn;
        }

        private (int cur, int total) GetLogicalSubProgress()
        {
            int gameplay = FacadePlayer.GetLevel != null ? FacadePlayer.GetLevel() : 1;
            ProgressGoalConfig.MapResult info = ProgressGoalConfig.Map(gameplay);
            return (info.SubIndex + 1, info.SubCount);
        }

        private float GetProgress()
        {
            return wProgressUnits / 10000f;
        }

        private float ConsumeLastProgressGain()
        {
            float gain = lastProgressGain;
            lastProgressGain = 0f;
            return gain;
        }

        private string GetTipInfo()
        {
            return CommercialCopy.ShortTip(
                wStatu,
                FormatUnits(Mathf.Max(0, 10000 - wProgressUnits)),
                Mathf.CeilToInt(GetDurationRemain() / 60f).ToString(),
                FacadePayType.RegionalChange != null ? FacadePayType.RegionalChange(GetRemainTarget()) : GetRemainTarget().ToString("0.##"),
                wCurCheckIn,
                wCurCheckInLevel);
        }

        private string GetProgressTips()
        {
            string target = FacadePayType.RegionalChange != null ? FacadePayType.RegionalChange(wTarget) : wTarget.ToString("0.##");
            return CommercialCopy.LongTip(wStatu, target, wCurCheckIn, wCurCheckInLevel);
        }

        private string GetProgressBarText()
        {
            switch (wStatu)
            {
                case WStatu.Duration:
                    int curMin = Mathf.FloorToInt(durationAccumulated / 60f);
                    int totalMin = Mathf.RoundToInt(GameDefines.durationTargetMinutes);
                    return $"{curMin}/{totalMin}";
                case WStatu.TargetW:
                    string money = FacadePayType.RegionalChange != null ? FacadePayType.RegionalChange(FacadePlayer.GetMoney()) : FacadePlayer.GetMoney().ToString("0.##");
                    string target = FacadePayType.RegionalChange != null ? FacadePayType.RegionalChange(wTarget) : wTarget.ToString("0.##");
                    return $"{money}/{target}";
                case WStatu.CheckIn:
                    return $"{wCurCheckIn}/{GameDefines.checkInDay}";
                default:
                    return FormatUnits(wProgressUnits);
            }
        }

        private float GetWithdrawProgress()
        {
            switch (wStatu)
            {
                case WStatu.Progress:
                    return Mathf.Clamp01(wProgressUnits / 10000f);
                case WStatu.Duration:
                    float targetSeconds = GameDefines.durationTargetMinutes * 60f;
                    if (targetSeconds <= 0f)
                        return 1f;
                    return Mathf.Clamp01(durationAccumulated / targetSeconds);
                case WStatu.TargetW:
                    if (wTarget <= 0f)
                        return 0f;
                    return Mathf.Clamp01((float)FacadePlayer.GetMoney() / wTarget);
                case WStatu.CheckIn:
                    if (GameDefines.checkInDay <= 0)
                        return 1f;
                    return Mathf.Clamp01((float)wCurCheckIn / GameDefines.checkInDay);
                default:
                    return 0f;
            }
        }

        private float GetDurationRemain()
        {
            float targetSeconds = GameDefines.durationTargetMinutes * 60f;
            return Mathf.Max(0f, targetSeconds - durationAccumulated);
        }

        private static string FormatUnits(int units)
        {
            if (units < 0)
                units = 0;
            if (units > 10000)
                units = 10000;
            decimal percent = units / 100m;
            return percent.ToString("0.##") + "%";
        }

        private void SetOrderInfo()
        {
            applicationTime = DateTime.Now.ToString("MM.dd.yyyy");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 10; i++)
                sb.Append(UnityEngine.Random.Range(0, 10));
            orderNumber = sb.ToString();
            SPlayerPrefs.SetString(PlayerPrefDefines.applicationTime, applicationTime);
            SPlayerPrefs.SetString(PlayerPrefDefines.orderNumber, orderNumber);
            SPlayerPrefs.Save();
        }

        private (string time, string order) GetOrderInfo()
        {
            return (applicationTime, orderNumber);
        }

        private void RefreshHud()
        {
            FacadeGamePlay.SetLevelShow?.Invoke();
            FacadeGamePlay.SetWPMsg?.Invoke();
        }

        private static string TodayKey()
        {
            return DateTime.Now.ToString("yyyyMMdd");
        }

        private struct MoneyTier
        {
            public float MoneyMin;
            public float MoneyMax;
            public float LSMin;
            public float LSMax;
            public float LRMin;
            public float LRMax;
            public float SEMin;
            public float SEMax;
            public float LSReward;
        }

        private List<MoneyTier> moneyTiers;

        private void LoadMoneyIntervals()
        {
            moneyTiers = new List<MoneyTier>();
            List<ConfMoneyInterval> rows = ConfigModule.Instance.Tables.TBMoneyInterval.DataList;
            for (int i = 0; i < rows.Count; i++)
            {
                ConfMoneyInterval row = rows[i];
                moneyTiers.Add(new MoneyTier
                {
                    MoneyMin = row.MoneyMin,
                    MoneyMax = row.MoneyMax,
                    LSMin = row.LSMin,
                    LSMax = row.LSMax,
                    LRMin = row.LRMin,
                    LRMax = row.LRMax,
                    SEMin = row.SEMin,
                    SEMax = row.SEMax,
                    LSReward = row.LSReward
                });
            }

            moneyTiers.Sort((a, b) =>
            {
                int max = b.MoneyMax.CompareTo(a.MoneyMax);
                return max != 0 ? max : b.MoneyMin.CompareTo(a.MoneyMin);
            });
        }

        private MoneyTier CurrentTier()
        {
            float remain = GetRemainTarget();
            if (remain < 0f)
                remain = 0f;
            if (moneyTiers == null || moneyTiers.Count == 0)
                return default;

            MoneyTier highest = moneyTiers[0];
            MoneyTier lowest = moneyTiers[0];
            for (int i = 0; i < moneyTiers.Count; i++)
            {
                MoneyTier tier = moneyTiers[i];
                if (remain >= tier.MoneyMin && remain <= tier.MoneyMax)
                    return tier;
                if (tier.MoneyMax > highest.MoneyMax)
                    highest = tier;
                if (tier.MoneyMin < lowest.MoneyMin)
                    lowest = tier;
            }

            if (remain > highest.MoneyMax)
                return highest;
            return lowest;
        }

        private float GetLevelSuccessReward()
        {
            return GetLuckyReward();
        }

        private float GetLuckyReward()
        {
            if (wStatu == WStatu.CheckIn)
                return RandCents(5f, 15f);
            if (wStatu == WStatu.TargetW)
            {
                MoneyTier tier = CurrentTier();
                return RandCents(tier.LRMin, tier.LRMax);
            }

            return RandCents(15f, 38f);
        }

        private float GetChestReward(bool firstTime)
        {
            if (firstTime)
                return 50f;
            if (wStatu == WStatu.TargetW)
                return Positive(CurrentTier().LSReward);
            return 0f;
        }

        private float GetLuckySpinReward()
        {
            if (GameDefines.ifIAA)
                return 1f;
            return GetChestReward(false);
        }

        private float GetArrowEscapeReward()
        {
            if (wStatu == WStatu.Duration)
            {
                float value = RandCents(0.01f, 0.13f);
                if (value <= 0f)
                    value = RandCents(0.05f, 0.2f);
                return value;
            }

            if (wStatu == WStatu.TargetW)
            {
                MoneyTier tier = CurrentTier();
                return RandCents(tier.SEMin, tier.SEMax);
            }

            return RandCents(0.05f, 0.2f);
        }

        private static float Positive(float value)
        {
            if (value > 0f)
                return value;
            return RandCents(0.05f, 0.2f);
        }

        private static float RandCents(float min, float max)
        {
            int a = Mathf.RoundToInt(min * 100f);
            int b = Mathf.RoundToInt(max * 100f);
            if (b < a)
                b = a;
            if (a < 1)
                a = 1;
            if (b < a)
                b = a;
            int value = UnityEngine.Random.Range(a, b + 1);
            if (value <= 0)
                value = a;
            return value / 100f;
        }

        private void AddWHRecord(int level, float money)
        {
            WHRecord wHRecord = new WHRecord();
            wHRecord.SetInfo(whRecords.Count + 1, level, money);
            whRecords.Add(wHRecord);

            List<string> saved = new List<string>();
            for (int i = 0; i < whRecords.Count; i++)
                saved.Add(whRecords[i].GetInfoByString());
            SPlayerPrefs.SetList<string>(PlayerPrefDefines.whRecords, saved);
        }

        private List<WHRecord> GetWHRecords()
        {
            return whRecords;
        }

        private float GetTotalWithdrawMoney()
        {
            float totalMoney = 0;
            for (int i = 0; i < whRecords.Count; i++)
                totalMoney += whRecords[i].money;
            return totalMoney;
        }

        private EPayType GetPayType()
        {
            return ePayType;
        }

        private void SetPayType(EPayType type)
        {
            ePayType = type;
            SPlayerPrefs.SetInt(PlayerPrefDefines.ePayType, (int)ePayType);
            SPlayerPrefs.Save();
        }

        private void SetNameAndWEmailOrPhone(string name, string phoneOrEmail)
        {
            WName = name;
            WEmailOrPhone = phoneOrEmail;
            SPlayerPrefs.SetString(PlayerPrefDefines.wName, name);
            SPlayerPrefs.SetString(PlayerPrefDefines.wPhoneOrEmail, phoneOrEmail);
            SPlayerPrefs.Save();
        }

        private string GetWName()
        {
            return WName;
        }

        private string GetWEmailOrPhone()
        {
            return WEmailOrPhone;
        }

        private Sprite GetPayTypeIcon()
        {
            List<PayNode> payNodes = FacadePayType.GetPayItems();
            for (int i = 0; i < payNodes.Count; i++)
            {
                if (ePayType == payNodes[i].payType)
                    return payNodes[i].icon;
            }
            return payNodes.Count > 0 ? payNodes[0].icon : null;
        }

        private Sprite GetRandomPayTypeIcon()
        {
            List<PayNode> payNodes = FacadePayType.GetPayItems();
            if (payNodes == null || payNodes.Count == 0)
                return null;
            return payNodes[UnityEngine.Random.Range(0, payNodes.Count)].icon;
        }

        private Sprite GetPayTypePicture()
        {
            List<PayNode> payNodes = FacadePayType.GetPayItems();
            for (int i = 0; i < payNodes.Count; i++)
            {
                if (ePayType == payNodes[i].payType)
                    return payNodes[i].picture;
            }
            return payNodes.Count > 0 ? payNodes[0].picture : null;
        }

        private string GetWithdrawHighValueStr()
        {
            string v1 = FacadePayType.RegionalChange(GameDefines.HighValue.x).Split('.')[0];
            string v2 = FacadePayType.RegionalChange(GameDefines.HighValue.y).Split('.')[0];
            return $"{v1}-{v2}";
        }

        private void AfterCloseWUI()
        {
            RefreshHud();
            TryShowPendingPopups();
        }

        protected override void OnDispose()
        {
            FacadeRemove();
            whRecords = null;
        }
    }
}

}
