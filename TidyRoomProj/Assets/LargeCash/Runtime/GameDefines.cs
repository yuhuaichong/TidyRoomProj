namespace LargeCash {
// Fixed gameplay rules. Player progress stays in LocalProgressStore.
public static class GameDefines {
    public const string SettlementUrl="";
    // Levels 1 through this value settle on the device. The next level waits for SettlementUrl.
    public const int LocalSettlementLevel=6;
    public const int SettlementTimeoutSeconds=15;

    // Legacy-save fallbacks and explicit fixed-value QA fixtures only.
    // New gameplay samples SE/LR/LS from Resources/GameData/MoneyInterval.json.
    public const double EliminateRewardCents=5;
    public const double NormalRewardCents=416;
    public const double AdRewardCents=1248;
    public const double FirstClearRewardCents=20000;

    public const double DefaultTierCents=50000;
    // Earlier saves stored a $50 built-in tier. Load repairs that amount to DefaultTierCents.
    public const double LegacyDefaultTierCents=5000;
    public static readonly int[] ExtraTierDollars={1000,2500,5000};

    public const double DailyLoginRewardCents=150;
    public const double DailyLevelRewardCents=200;
    public const double CareerLevelsRewardCents=500;
    public const int CareerLevelsTarget=5;

    public const bool ShowForceVideo=false;
    public const int SettledEliminateCount=0;
    public const bool DisableMidReward=false;
    public const int BigRewardTrigger=3;
}
}
