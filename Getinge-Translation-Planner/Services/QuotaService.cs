using Getinge_Translation_Planner.Model;
using Getinge_Translation_Planner.Data;
using Microsoft.EntityFrameworkCore;

namespace Getinge_Translation_Planner.Services;

public record WeekSummary(DateOnly WeekStart, int MaxWords, int Workload, bool isCustomQuota)
{
    public int Remaining => MaxWords - Workload;
    public bool IsOverbooked => Workload > MaxWords;
}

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
        var weekStart = WeekStartOf(anyDateInWeek);

        var startLocal = weekStart.ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal.AddDays(7), timeZone);

        await using var db = await factory.CreateDbContextAsync();

        var workload = await db.Set<TranslationTask>()
            .Where(t => t.Deadline >= startUtc && t.Deadline < endUtc)
            .SumAsync(t => t.TranslationItem.WordCount);

            var custom = await db.WeeklyQuotas.FindAsync(weekStart);
            var defaultMax = await db.QuotaSettings
            .OrderBy(q => q.QuotaSettingId)
            .Select(q => q.DefaultMaxWords)
            .FirstAsync();
        
        return new WeekSummary(weekStart, custom?.MaxWords ?? defaultMax, workload, custom != null);
    }

}