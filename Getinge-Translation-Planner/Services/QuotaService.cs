using Getinge_Translation_Planner.Model;
using Getinge_Translation_Planner.Data;
using Microsoft.EntityFrameworkCore;

namespace Getinge_Translation_Planner.Services;

public record WeekSummary(DateOnly WeekStart, int MaxWords, int Workload, bool isCustomQuota)
{
    public int Remaining => MaxWords - Workload; // Kvote minus workload
    public bool IsOverbooked => Workload > MaxWords; // workload større end kvoten
}

// Opretter forbindelse til databasen og henter kvoteoplysninger for en given uge.
public class QuotaService(IDbContextFactory<AppDbContext> factory)
{
    private static readonly TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    // Vi skal starte fra mandag
    public static DateOnly WeekStartOf(DateOnly date)
    {
        int daysSinceMonday = ((int)date.DayOfWeek + 6) % 7; // Monday = 0, Sunday = 6
        return date.AddDays(-daysSinceMonday);
    }

    public async Task<WeekSummary> GetWeekSummaryAsync(DateOnly anyDateInWeek)
    {
        var weekStart = WeekStartOf(anyDateInWeek); // Finder ugens mandag

        // Konverterer mandag til UTC for at matche databasens tidszone
        var startLocal = weekStart.ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal.AddDays(7), timeZone);

        // Åbner en databaseforbindelse
        await using var db = await factory.CreateDbContextAsync();

        // Tæller workload for alle oversættelsesopgaver, der har en deadline i den pågældende uge
        var workload = await db.Set<TranslationTask>()
            .Where(t => t.Deadline >= startUtc && t.Deadline < endUtc)
            .SumAsync(t => t.TranslationItem.WordCount);

            var custom = await db.WeeklyQuotas.FindAsync(weekStart); // Slår ugen op for at se, om der er sat en specifik kvote
            var defaultMax = await db.QuotaSettings // Henter standardkvoten, hvis der ikke er en specifik kvote for ugen
            .OrderBy(q => q.QuotaSettingId)
            .Select(q => q.DefaultMaxWords)
            .FirstAsync();
        
        return new WeekSummary(weekStart, custom?.MaxWords ?? defaultMax, workload, custom != null);
    }

    public async Task<WeekSummary> SetWeekQuotaAsync(DateOnly anyDateInWeek, int maxWords)
    {
        if (maxWords < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWords), "MaxWords must be non-negative");
        }

        var weekStart = WeekStartOf(anyDateInWeek); // Finder ugens mandag

        await using var db = await factory.CreateDbContextAsync(); // databaseforbindelse

        var custom = await db.WeeklyQuotas.FindAsync(weekStart); // Slår ugen op

        if (custom != null)
        {
            custom.MaxWords = maxWords; // Opdaterer kvoten, hvis den allerede findes
        } else {
            db.WeeklyQuotas.Add(new WeeklyQuota { WeekStart = weekStart, MaxWords = maxWords }); // Opretter en ny kvote for ugen
        }

        await db.SaveChangesAsync(); // Gemmer ændringerne i databasen
        return await GetWeekSummaryAsync(anyDateInWeek);
    }

    public async Task<bool> FitsInWeekAsync(DateTime deadline, int wordCount, int itemId, int userId)
    {
        // Find the monday from the currentWeek & Find the weekly quota for the current week
        var utcDeadline = deadline.Kind == DateTimeKind.Local ? deadline.ToUniversalTime() : deadline;
        var weekStart = WeekStartOf(DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcDeadline, timeZone)));
        var summary = await GetWeekSummaryAsync(weekStart);

        // Find the weeks current workload, without the task that is being moved
        var startLocal = weekStart.ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal.AddDays(7), timeZone);

        await using var db = await factory.CreateDbContextAsync();

        var workloadWithoutTask = await db.Set<TranslationTask>()
            .Where(t => t.Deadline >= startUtc && t.Deadline < endUtc && !(t.ItemId == itemId && t.UserId == userId)) // Exclude the task that is being moved
            .SumAsync(t => t.TranslationItem.WordCount);
        
        // Check if the new task fits within the quota
        return workloadWithoutTask + wordCount <= summary.MaxWords;
    }

}