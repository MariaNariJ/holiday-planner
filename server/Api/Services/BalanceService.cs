using Core;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Api.Services;

// Loads everything the balance needs from the database and runs the calculator.
public class BalanceService(AppDataConnection db)
{
    // Returns null when the user does not exist.
    public async Task<Balance?> ForUser(Guid userId, DateOnly date)
    {
        var data = await Load(userId);
        return data?.On(date);
    }

    // The ledger per month up to a date. Returns null when the user does not exist.
    public async Task<Ledger?> LedgerForUser(Guid userId, DateOnly upTo)
    {
        var data = await Load(userId);
        return data is null
            ? null
            : HolidayLedger.Calculate(upTo, data.EmploymentStart, data.Schedule, data.Rules, data.Bookings, data.Holidays, data.Transfers);
    }

    // Remaining holiday of every employee on a date.
    // Accounting and the system owner log in with separate accounts, so they are left out.
    // Each balance comes from ForUser, so the numbers match "my balance".
    public async Task<List<(Guid UserId, string FullName, Balance Balance)>> ForEveryone(DateOnly date)
    {
        var users = await db.Users.Where(u => u.Role == "employee").OrderBy(u => u.FullName).ToListAsync();
        var result = new List<(Guid UserId, string FullName, Balance Balance)>();

        foreach (var user in users)
        {
            var balance = await ForUser(user.Id, date);
            if (balance is not null)
                result.Add((user.Id, user.FullName, balance));
        }

        return result;
    }

    public async Task<HolidayValidationRules> GetValidationRules(DateOnly date)
    {
        var rules = (await db.HolidayRules.ToListAsync())
            .Select(r => new RuleValue(r.Key, r.Value, r.ValidFrom))
            .ToList();

        return new HolidayValidationRules(
            (int)(HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.MainHolidayDays, date) ?? 15m),

            (int)(HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.NoticeMonthsMainHoliday, date) ?? 3m),

            (int)(HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.NoticeMonthsOtherHoliday, date) ?? 1m),

            (int)(HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.MainHolidayStartMonth, date) ?? 5m),

            (int)(HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.MainHolidayEndMonth, date) ?? 9m)
        );
    }
    // The numbers the rules in Create need, as if the new request already existed.
    public async Task<BalanceCheck?> CheckNewRequest(Guid userId, BookedHoliday request)
    {
        var data = await Load(userId);
        if (data is null) return null;

        var withRequest = data with { Bookings = [.. data.Bookings, request] };

        // The end of the earning year applicable to the request.
        var debtDeadline = HolidayPeriods.Weeks1To5DebtDeadline(
            request.From, data.Rules);

        var onStart = withRequest.On(request.From);
        var week6Deadline = data.On(request.From).Week6.NextExpiry;
        var account = request.Account == BalanceCalculator.Week6Account ? onStart.Week6 : onStart.Weeks1To5;
        var maxDebtDays = HolidayRuleLookup.ValueOn(data.Rules, HolidayRuleKeys.MaxDebtDays, request.From) ?? 0m;

        return new BalanceCheck(
            account.AvailableDays,
            withRequest.On(debtDeadline).Weeks1To5.AvailableDays,
            maxDebtDays,
            debtDeadline,
            week6Deadline);
    }

    // What a transfer request needs: hours available in each account today, the length of a day, and the transfer limit.
    public async Task<TransferCheck?> CheckTransfer(Guid userId, DateOnly today)
    {
        var data = await Load(userId);
        if (data is null) return null;

        var balance = data.On(today);
        var maxDays = HolidayRuleLookup.ValueOn(data.Rules, HolidayRuleKeys.MaxTransferDays, today) ?? 0m;
        var dayHours = data.Schedule.WeeklyHours(today) / 5;

        var weeks1To5Deadline = (int)(HolidayRuleLookup.ValueOn(
            data.Rules, HolidayRuleKeys.Weeks1To5TransferDeadlineMonth, today) ?? 12m);

        var week6Deadline = (int)(HolidayRuleLookup.ValueOn(
            data.Rules, HolidayRuleKeys.Week6TransferDeadlineMonth, today) ?? 9m);

        return new TransferCheck(
            balance.Weeks1To5.AvailableHours,
            balance.Week6.AvailableHours,
            dayHours,
            maxDays,
            weeks1To5Deadline,
            week6Deadline);
    }
    public async Task<DateOnly?> NextTransferableExpiry(
        Guid userId, string account, DateOnly today)
    {
        var data = await Load(userId);
        if (data is null) return null;

        var isWeek6 = account == BalanceCalculator.Week6Account;

        var ruleKey = isWeek6
            ? HolidayRuleKeys.Week6HoursPerMonth
            : HolidayRuleKeys.Weeks1To5DaysPerMonth;

        var firstRule = data.Rules
            .Where(r => r.Key == ruleKey)
            .Select(r => (DateOnly?)r.ValidFrom)
            .Min();

        var countFrom = firstRule is { } first
                        && first > data.EmploymentStart
            ? first
            : data.EmploymentStart;

        var earned = isWeek6
            ? EarnedWeek6.Earned(
                countFrom, today, data.Schedule, data.Rules)
            : EarnedWeeks1To5.Earned(
                countFrom, today, data.Schedule, data.Rules);

        var expiryDates = earned
            .Where(e => e.UsableFrom <= today && e.ExpiresOn >= today)
            .Select(e => e.ExpiresOn)
            .Distinct()
            .OrderBy(d => d);

        return expiryDates
            .Select(d => (DateOnly?)d)
            .FirstOrDefault();
    }
    // Hours of one account that expire on a date. Null when the user does not exist.
    public async Task<decimal?> ExpiringHours(Guid userId, string account, DateOnly expiresOn)
    {
        var data = await Load(userId);
        return data is null
            ? null
            : BalanceCalculator.LeftExpiringOn(expiresOn, account, data.EmploymentStart, data.Schedule,
                data.Rules, data.Bookings, data.Holidays, data.Transfers);
    }

    public record TransferCheck(
        decimal Weeks1To5Hours,
        decimal Week6Hours,
        decimal DayHours,
        decimal MaxDays,
        int Weeks1To5DeadlineMonth,
        int Week6DeadlineMonth);

    // Everything loaded once, so the balance can be calculated on several dates.
    private record Data(
        DateOnly EmploymentStart, ScheduleHours Schedule, List<RuleValue> Rules,
        List<BookedHoliday> Bookings, HashSet<DateOnly> Holidays, List<TransferredHoliday> Transfers)
    {
        public Balance On(DateOnly date) =>
            BalanceCalculator.Calculate(date, EmploymentStart, Schedule, Rules, Bookings, Holidays, Transfers);
    }

    private async Task<Data?> Load(Guid userId)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;

        var rules = (await db.HolidayRules.ToListAsync())
            .Select(r => new RuleValue(r.Key, r.Value, r.ValidFrom)).ToList();

        var schedules = await db.WorkSchedules.Where(s => s.UserId == userId).ToListAsync();

        // Denied and cancelled requests don't count. The stored Hours are not used:
        // the calculator prices each day again from the schedule.
        var bookings = (await db.HolidayRequests
                .Where(r => r.UserId == userId && (r.Status == "approved" || r.Status == "pending"))
                .ToListAsync())
            .Select(r => new BookedHoliday(r.FromDate, r.ToDate, r.Account, IsPending: r.Status == "pending", FromTime: r.FromTime, ToTime: r.ToTime)).ToList();

        // Public holidays and company days off cost nothing, same as in Create.
        var holidays = (await db.PublicHolidays.Select(h => h.Date).ToListAsync()).ToHashSet();

        // Only approved transfers move holiday. Pending and denied ones change nothing.
        var transfers = (await db.TransferRequests
                .Where(t => t.RequestedBy == userId && t.Status == "approved")
                .ToListAsync())
            .Select(t => new TransferredHoliday(t.Account, t.ExpiresOn, t.Hours)).ToList();

        return new Data(user.EmploymentStart, WorkScheduleMapping.ToScheduleHours(schedules), rules, bookings, holidays, transfers);
    }
}