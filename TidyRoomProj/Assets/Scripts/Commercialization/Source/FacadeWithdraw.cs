// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System;
using System.Collections.Generic;
using UnityEngine;
using XrCode;

public static class FacadeWithdraw
{
    public static Func<float> GetWTarget;
    public static Func<float> SetWTarget;
    public static Func<float> GetRemainTarget;
    public static Action<WStatu> SetWStatu;
    public static Func<WStatu> GetWStatu;

    public static Func<float> GetLevelSuccessReward;
    public static Func<float> GetLuckyReward;
    public static Func<bool, float> GetChestReward;
    public static Func<float> GetLuckySpinReward;
    public static Func<float> GetArrowEscapeReward;

    public static Action<int, float> AddWHRecord;
    public static Func<List<WHRecord>> GetWHRecords;

    public static Func<bool> GetCanWithdraw;
    public static Action<bool> SetCanWithdraw;

    public static Func<float> GetTotalWithdrawMoney;

    public static Func<EPayType> GetPayType;
    public static Func<string> GetWName;
    public static Func<string> GetWEmailOrPhone;
    public static Action<string, string> SetNameAndWEmailOrPhone;
    public static Action<EPayType> SetPayType;
    public static Func<Sprite> GetPayTypeIcon;
    public static Func<Sprite> GetRandomPayTypeIcon;
    public static Func<Sprite> GetPayTypePicture;

    public static Func<string> GetWithdrawHighValueStr;

    public static Action AfterCloseWUI;

    public static Func<string> GetTipInfo;
    public static Func<string> GetProgressTips;
    public static Func<string> GetProgressBarText;
    public static Func<float> GetWithdrawProgress;
    public static Func<int> GetLogicalLevel;
    public static Func<(int cur, int total)> GetLogicalSubProgress;
    public static Func<float> GetProgress;
    public static Func<float> ConsumeLastProgressGain;

    public static Func<bool> IsStageGoalReached;
    public static Func<bool> HasAccount;
    public static Func<string> GetAccountDisplay;
    public static Func<string> GetStageIncompleteNotice;
    public static Action PrepareOpenWithdrawStatus;
    public static Func<WStatu> GetStatusDisplayStatu;
    public static Func<(string time, string order)> GetOrderInfo;

    public static Func<bool> NeedMoneyBonus;
    public static Action<bool> SetHasClaimedMoneyBonus;
    public static Func<float> CalcMoneyBonus;
    public static Action MarkMoneyBonusClaimed;

    public static Func<bool> ConsumeEarningTips;
    public static Action MarkEarningTipsShown;
    public static Func<int, bool> OnGameplayLevelCleared;
    public static Action OnPlayerAction;
    public static Action OnBalanceChanged;
    public static Action<float> AddDurationMinutes;
    public static Action<int> GMApplyJumpProgress;
    public static Action<float> GMAddDurationSeconds;
    public static Action TryNotifyPendingStageGuides;
    public static Action NotifyLuckyBoardUnplayable;
    public static Action OnEnterLuckyLevel;
    public static Action<bool> OnElimination;
    public static Action OnLuckyRewardClosed;
    public static Action OnLuckyChestClosed;
    public static Action OnLuckyConfigChanged;
    public static Action RefreshHud;
}

}
