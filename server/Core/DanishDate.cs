namespace Core;

// "Today" as it is in Denmark. The server (Render) runs in UTC, which is 1–2 hours behind,
// so right after midnight in Denmark UTC still says yesterday. Deadlines like 31 December need the Danish date.
public static class DanishDate
{
    private static readonly TimeZoneInfo Denmark = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static DateOnly Today => From(DateTime.UtcNow);

    // The Danish date at a moment in UTC. Separate from Today so it can be tested with any time.
    public static DateOnly From(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Denmark));
}