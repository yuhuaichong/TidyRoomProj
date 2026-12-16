// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using UnityEngine;

namespace XrCode
{
    public partial class WithdrawModule
    {
        private bool luckyTimerExists;
        private bool luckyDue;
        private float luckyElapsed;
        private float luckyInterval;
        private int luckyEatCount;
        private int chestEatCount;
        private bool chestPending;
        private bool luckyBoardUnplayable;
        private bool luckyEnterHold;

        private void NotifyLuckyBoardUnplayable()
        {
            luckyBoardUnplayable = true;
        }

        private void OnLuckyConfigChanged()
        {
            if (GameDefines.ifIAA)
                return;
            SetNewLuckyTimer(true);
        }

        private void OnEnterLuckyLevel()
        {
            if (GameDefines.ifIAA)
                return;
            SetNewLuckyTimer(true);
            luckyBoardUnplayable = false;
            luckyEnterHold = true;
        }

        private void OnElimination(bool tryShow)
        {
            if (GameDefines.ifIAA)
                return;

            int logical = GetLogicalLevel();
            int[] lvArr = GameDefines.ClockLvArr;
            if (lvArr != null && lvArr.Length > 0 && logical >= lvArr[0] && luckyEatCount < GameDefines.LimitLinkCount)
                luckyEatCount++;

            if (logical >= GameDefines.LuckMomentStartLogical)
            {
                int need = ChestNeedCount();
                if (chestEatCount < need)
                    chestEatCount++;
                if (chestEatCount >= need)
                    chestPending = true;
            }

            if (tryShow)
                TryShowPendingPopups();
        }

        private void TickLuckyClock()
        {
            if (GameDefines.ifIAA)
                return;

            int[] lvArr = GameDefines.ClockLvArr;
            bool levelReached = lvArr != null && lvArr.Length > 0 && GetLogicalLevel() >= lvArr[0];
            if (ShouldPauseLuckyClock())
                return;

            if (levelReached && !luckyTimerExists && !luckyDue)
            {
                SetNewLuckyTimer(true);
                return;
            }

            if (!luckyTimerExists)
                return;

            luckyElapsed += Time.unscaledDeltaTime;
            if (luckyElapsed >= luckyInterval)
            {
                luckyElapsed = luckyInterval;
                luckyDue = true;
                TryShowPendingPopups();
            }
        }

        private void SetNewLuckyTimer(bool keepProgress)
        {
            int[] lvArr = GameDefines.ClockLvArr;
            int[] timeArr = GameDefines.ClockTimeArr;
            if (lvArr == null || lvArr.Length == 0 || timeArr == null || timeArr.Length == 0)
                return;

            int level = GetLogicalLevel();
            if (level < lvArr[0])
            {
                luckyDue = false;
                luckyTimerExists = false;
                luckyElapsed = 0f;
                return;
            }

            int timeSec = GetLuckyIntervalSeconds();
            if (timeSec <= 0)
                return;

            // 已经到点并在等消除组数：只挂起，不补 10 秒、不重计。
            if (keepProgress && luckyDue)
                return;

            if (!keepProgress)
                luckyDue = false;

            float carryNow = 0f;
            if (keepProgress && luckyTimerExists)
            {
                if (timeSec < GameDefines.LuckyReward_MinRemainSeconds)
                {
                    carryNow = 0f;
                }
                else
                {
                    float accumulated = Mathf.Clamp(luckyElapsed, 0f, timeSec);
                    float remain = timeSec - accumulated;
                    if (remain < GameDefines.LuckyReward_MinRemainSeconds)
                        carryNow = timeSec - GameDefines.LuckyReward_MinRemainSeconds;
                    else
                        carryNow = accumulated;
                }
            }

            luckyInterval = timeSec;
            luckyElapsed = carryNow;
            luckyTimerExists = true;
        }

        private int GetLuckyIntervalSeconds()
        {
            int[] lvArr = GameDefines.ClockLvArr;
            int[] timeArr = GameDefines.ClockTimeArr;
            int level = GetLogicalLevel();
            int timeSec = timeArr[timeArr.Length - 1];
            for (int i = 0; i < lvArr.Length - 1; i++)
            {
                if (level >= lvArr[i] && level < lvArr[i + 1])
                    return timeArr[System.Math.Min(i, timeArr.Length - 1)];
            }

            if (level >= lvArr[0])
                return timeArr[System.Math.Min(lvArr.Length - 1, timeArr.Length - 1)];
            return timeSec;
        }

        private bool ShouldPauseLuckyClock()
        {
            int[] lvArr = GameDefines.ClockLvArr;
            if (lvArr == null || lvArr.Length == 0 || GetLogicalLevel() < lvArr[0])
                return true;
            if (luckyDue)
                return true;
            if (luckyBoardUnplayable || luckyEnterHold)
                return true;
            if (NeedMoneyBonus())
                return true;
            if (FacadeGuide.GetIfTutorial != null && FacadeGuide.GetIfTutorial())
                return true;
            if (CommercialCopy.UiState.SettlementOpen
                || CommercialCopy.UiState.StatusOpen
                || CommercialCopy.UiState.BonusOpen
                || CommercialCopy.UiState.LuckyRewardOpen
                || CommercialCopy.UiState.LuckyChestOpen)
                return true;
            return UIManager.Instance != null && UIManager.Instance.IsCommercialPopupOpen();
        }

        private bool CanShowCommercialPopup()
        {
            if (GameDefines.ifIAA)
                return false;
            if (NeedMoneyBonus())
                return false;
            if (luckyBoardUnplayable)
                return false;
            if (FacadeGuide.GetIfTutorial != null && FacadeGuide.GetIfTutorial())
                return false;
            if (CommercialCopy.UiState.SettlementOpen
                || CommercialCopy.UiState.StatusOpen
                || CommercialCopy.UiState.BonusOpen
                || CommercialCopy.UiState.LuckyRewardOpen
                || CommercialCopy.UiState.LuckyChestOpen)
                return false;
            return UIManager.Instance == null || !UIManager.Instance.IsCommercialPopupOpen();
        }

        private void TryShowPendingPopups()
        {
            luckyEnterHold = false;
            if (TryOpenLuckyReward())
                return;
            if (TryOpenLuckyChest())
                return;
            TryNotifyPendingStageGuides();
        }

        private bool TryOpenLuckyReward()
        {
            if (!CanShowCommercialPopup())
                return false;
            if (!luckyDue || luckyEatCount < GameDefines.LimitLinkCount)
                return false;

            luckyDue = false;
            luckyEatCount = 0;
            CommercialCopy.UiState.LuckyRewardOpen = true;
            UIManager.Instance.OpenSync<UILuckyReward>(EUIType.EUILuckyReward);
            return true;
        }

        private bool TryOpenLuckyChest()
        {
            if (!CanShowCommercialPopup())
                return false;
            if (GetLogicalLevel() < GameDefines.LuckMomentStartLogical)
                return false;
            if (chestEatCount < ChestNeedCount())
            {
                chestPending = false;
                return false;
            }

            bool firstTime = IsLifetimeFirstChest();
            chestEatCount = 0;
            chestPending = false;
            CommercialCopy.UiState.LuckyChestOpen = true;
            UIManager.Instance.OpenSync<UILuckySpin>(EUIType.EUILuckySpin, UIOpenType.None, null, firstTime);
            return true;
        }

        /// <summary>
        /// 进度阶段内、并且还没真正转过，才算生平第一次。关掉没转不消耗。离开进度阶段后不再算。
        /// </summary>
        private bool IsLifetimeFirstChest()
        {
            if (wStatu != WStatu.Progress)
                return false;
            return !SPlayerPrefs.GetBool(PlayerPrefDefines.hasShownFirstLuckMoment, false);
        }

        private int ChestNeedCount()
        {
            return IsLifetimeFirstChest() ? GameDefines.FirstLuckMomentCount : GameDefines.LuckMoment_Count_Max;
        }

        private void OnLuckyRewardClosed()
        {
            CommercialCopy.UiState.LuckyRewardOpen = false;
            luckyDue = false;
            luckyEatCount = 0;
            SetNewLuckyTimer(false);
            STimerManager.Instance.CreateSDelay(0.5f, TryShowPendingPopups);
        }

        private void OnLuckyChestClosed()
        {
            CommercialCopy.UiState.LuckyChestOpen = false;
            STimerManager.Instance.CreateSDelay(0.5f, TryShowPendingPopups);
        }
    }
}

}
