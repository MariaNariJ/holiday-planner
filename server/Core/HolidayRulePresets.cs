namespace Core;

public static class HolidayRulePresets
{
    public const string FerielovenMinimum = "ferieloven_minimum";
    public const string BusinessEsbjerg = "business_esbjerg";

    public static Dictionary<string, decimal>? GetValues(string preset)
    {
        if (preset != FerielovenMinimum && preset != BusinessEsbjerg)
            return null;

        var isMinimum = preset == FerielovenMinimum;

        return new Dictionary<string, decimal>
        {
            { HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m },
            { HolidayRuleKeys.Week6HoursPerMonth, isMinimum ? 0m : 3.083m },
            { HolidayRuleKeys.FullTimeWeeklyHours, 37m },
            { HolidayRuleKeys.MainHolidayDays, 15m },
            { HolidayRuleKeys.NoticeMonthsMainHoliday, 3m },
            { HolidayRuleKeys.NoticeMonthsOtherHoliday, 1m },
            { HolidayRuleKeys.MaxDebtDays, isMinimum ? 0m : 5m },
            { HolidayRuleKeys.MaxTransferDays, 0m },
            { HolidayRuleKeys.Weeks1To5EarningStartMonth, 9m },
            { HolidayRuleKeys.Weeks1To5UsageMonths, 16m },
            { HolidayRuleKeys.Week6EarningStartMonth, 1m },
            { HolidayRuleKeys.Week6UsageDelayMonths, 4m },
            { HolidayRuleKeys.Week6UsageMonths, 12m },
            { HolidayRuleKeys.MainHolidayStartMonth, 5m },
            { HolidayRuleKeys.MainHolidayEndMonth, 9m },
            { HolidayRuleKeys.Weeks1To5TransferDeadlineMonth, 12m },
            { HolidayRuleKeys.Week6TransferDeadlineMonth, 9m }
        };
    }
}