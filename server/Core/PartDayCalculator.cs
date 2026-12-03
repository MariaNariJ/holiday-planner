namespace Core;

public record PartDayResult(decimal Hours, string? Error)
{
    public bool IsValid => Error is null;
}

public static class PartDayCalculator
{
    // Hours for part of one working day.
    // dayStart/dayEnd are the work schedule's start and end for that weekday (null = day off).
    // Core cannot see the work schedule's times, so the caller passes them in.
    public static PartDayResult Calculate(
        DateOnly date, TimeOnly from, TimeOnly to,
        TimeOnly? dayStart, TimeOnly? dayEnd, ISet<DateOnly> publicHolidays)
    {
        if (publicHolidays.Contains(date))
            return new PartDayResult(0m, "A part day cannot be taken on a public holiday.");

        if (dayStart is null || dayEnd is null)
            return new PartDayResult(0m, "A part day cannot be taken on a day off.");

        if (from >= to)
            return new PartDayResult(0m, "The from time must be before the to time.");

        if (from < dayStart.Value || to > dayEnd.Value)
            return new PartDayResult(0m, "The times must be inside the working hours of that day.");

        // Same maths as WorkScheduleMapping.Hours: minutes / 60, not rounded.
        // Rounding to two decimals only happens when a value is shown in an API response.
        return new PartDayResult((decimal)(to - from).TotalMinutes / 60m, null);
    }
}