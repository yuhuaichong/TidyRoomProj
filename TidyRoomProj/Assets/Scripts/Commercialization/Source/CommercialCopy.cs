// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System;
using UnityEngine;
using UnityEngine.UI;
using XrCode;

/// <summary>
/// 批次 01 先写死中英文。其它语言暂用英文。
/// </summary>
public static class CommercialCopy
{
    public const string Accent = "#CF2E1F";

    public static class UiState
    {
        public static bool SettlementOpen;
        public static bool StatusOpen;
        public static bool BonusOpen;
        public static bool LuckyRewardOpen;
        public static bool LuckyChestOpen;
    }

    public static bool IsChinese()
    {
        ELanguageType lang = LanguageUtils.GetLanguage();
        return lang == ELanguageType.Chinese_s || lang == ELanguageType.Chinese_t;
    }

    public static string Pick(string zh, string en)
    {
        return IsChinese() ? zh : en;
    }

    public static string AccentOf(string value)
    {
        return $"<color={Accent}>{value}</color>";
    }

    public static void Set(Text text, string value)
    {
        if (text == null)
            return;
        if (text is LanguageText languageText)
            languageText.languageId = "";
        text.supportRichText = true;
        text.text = value ?? "";
    }

    public static string Text(string id)
    {
        if (FacadeLanguage.GetText == null)
            return "";
        string value = FacadeLanguage.GetText(id);
        if (string.IsNullOrEmpty(value) || value.StartsWith("配置错误"))
            return "";
        return value;
    }

    public static string Format(string id, params object[] args)
    {
        string format = Text(id);
        if (string.IsNullOrEmpty(format))
            return "";
        try
        {
            return string.Format(format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    public static string ShortTip(WStatu stage, string remainProgress, string remainMinutes, string gap, int days, int todayWins)
    {
        switch (stage)
        {
            case WStatu.Duration:
                return Format("10302", AccentOf(remainMinutes));
            case WStatu.TargetW:
                return Format("10303", AccentOf(gap));
            case WStatu.CheckIn:
                return Format("10304", AccentOf(days.ToString()), AccentOf(todayWins.ToString()));
            default:
                return Format("10301", AccentOf(remainProgress));
        }
    }

    public static string LongTip(WStatu stage, string targetMoney, int days, int todayWins)
    {
        switch (stage)
        {
            case WStatu.Duration:
                return Format("10306", AccentOf("20"));
            case WStatu.TargetW:
                return Format("10307", AccentOf(targetMoney));
            case WStatu.CheckIn:
                return ShortTip(WStatu.CheckIn, "", "", "", days, todayWins);
            default:
                return Format("10305", AccentOf("100%"));
        }
    }

    public static string NeedAccount()
    {
        return Text("10308");
    }

    public static string StageIncomplete(WStatu stage)
    {
        switch (stage)
        {
            case WStatu.Duration:
                return Text("10310");
            case WStatu.TargetW:
                return Text("10311");
            case WStatu.CheckIn:
                return Text("10312");
            default:
                return Text("10309");
        }
    }

    public static string EditAccount()
    {
        return Text("10313");
    }

    public static string EarningTitle()
    {
        return Text("10314");
    }

    public static string EarningClear()
    {
        return Text("10315");
    }

    public static string EarningReach()
    {
        return Text("10316");
    }

    public static string EarningAll()
    {
        return Text("10317");
    }

    public static string EarningBody()
    {
        return Text("10319");
    }

    public static string EarningStart()
    {
        return Text("10318");
    }

    public static string ProgressGain(string percent)
    {
        string word = Text("10320");
        if (string.IsNullOrEmpty(word))
            word = "Progress";
        return word + " +" + percent;
    }

    public static string LuckyBonus(string money)
    {
        return Format("10321", money);
    }

    public static string DateLine(int year, int month, int day)
    {
        return Format("10337", year, month, day);
    }

    public static string LogicalLevelLine(int logical)
    {
        return Format("10338", logical);
    }

    public struct StatusCopy
    {
        public string Tp1;
        public string Tp1Desc;
        public string Tp2;
        public string Tp2Desc;
        public string ProgressNote;
    }

    public static StatusCopy Status(WStatu stageBeforeOpen, string targetMoney)
    {
        if (stageBeforeOpen == WStatu.Duration)
        {
            return new StatusCopy
            {
                Tp1 = Text("10327"),
                Tp1Desc = Text("10328"),
                Tp2 = Format("10307", targetMoney),
                Tp2Desc = Text("10330"),
                ProgressNote = Format("10331", targetMoney)
            };
        }

        if (stageBeforeOpen == WStatu.TargetW || stageBeforeOpen == WStatu.CheckIn)
        {
            return new StatusCopy
            {
                Tp1 = Text("10332"),
                Tp1Desc = Format("10333", targetMoney),
                Tp2 = Text("10334"),
                Tp2Desc = Text("10335"),
                ProgressNote = Text("10336")
            };
        }

        return new StatusCopy
        {
            Tp1 = Text("10322"),
            Tp1Desc = Text("10323"),
            Tp2 = Text("10324"),
            Tp2Desc = Text("10325"),
            ProgressNote = Text("10326")
        };
    }
}

}
