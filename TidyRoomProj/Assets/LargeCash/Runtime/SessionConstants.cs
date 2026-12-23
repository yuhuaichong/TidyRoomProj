namespace LxHdCode {
// Fixed gameplay rules. Player progress stays in LocalProgressStore.
public static class SessionConstants {
    public const string SettlementAddress="";
    // Levels 1 through this value settle on the device. The next level waits for SettlementUrl.
    public const int DeviceSettlementStage=6;
    public const int SettlementDeadlineDuration=15;

    // Legacy-save fallbacks and explicit fixed-value QA fixtures only.
    // New gameplay samples SE/LR/LS from Resources/GameData/MoneyInterval.json.
    public const double EliminatePrizeCents=5;
    public const double NormalPrizeCents=416;
    public const double AdvertPrizeCents=1248;
    public const double EarliestResetPrizeCents=20000;

    public const double StandardTierCents=50000;
    // Earlier saves stored a $50 built-in tier. Load repairs that amount to DefaultTierCents.
    public const double LegacyStandardTierCents=5000;
    public static readonly int[] ExtraTierDollarsEntry={1000,2500,5000};

    public const double DailySignInPrizeCents=150;
    public const double DailyStagePrizeCents=200;
    public const double CareerLevelsPrizeCents=500;
    public const int CareerLevelsDestination=5;

    public const bool PresentForceVideo=false;
    public const int SettledEliminateTotal=0;
    public const bool DisableMidPrize=false;
    public const int BroadPrizeTrigger=3;
}
}
