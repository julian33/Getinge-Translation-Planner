using System.Globalization;
using Getinge_Translation_Planner.Data;
using Microsoft.EntityFrameworkCore;
using Getinge_Translation_Planner.Model;

namespace Getinge_Translation_Planner.Services;

public record TaskRow(
    int ItemId,
    int UserId,
    string UserName,
    string UserEmail,
    string ItemDescription,
    string SourceLanguage,
    string Language,
    int WordCount,
    TranslationStatus Status,
    DateTime PostTime,
    DateTime Deadline
);

public class TaskService(IDbContextFactory<AppDbContext> factory)
{
    public const string DateFormat = "yyyy-MM-dd HH:mm";
    public static readonly string[] Languages = ["da", "de", "sv-SE", "en"];

    public async Task<List<TranslationItem>> GetItemsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();

        return await db.Set<TranslationItem>().AsNoTracking().OrderBy(i => i.ItemDescription).ToListAsync();
    }

    public async Task<List<TaskRow>> GetTasksAsync()
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        return await db.Set<TranslationTask>()
            .Select(t => new TaskRow(
                t.ItemId, t.UserId, t.User.Name, t.User.Email, t.TranslationItem.ItemDescription, t.TranslationItem.SourceLanguage,
                t.TranslationItem.Language, t.TranslationItem.WordCount, t.Status, t.PostTime, t.Deadline))
            .ToListAsync();
    }

    // tasks whose deadline falls on the given local date
    public async Task<List<TaskRow>> GetTasksOnDayAsync(DateOnly day)
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        var start = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
        var end = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

        return await db.Set<TranslationTask>()
            .Where(t => t.Deadline >= start && t.Deadline < end)
            .Select(t => new TaskRow(
                t.ItemId, t.UserId, t.User.Name, t.User.Email, t.TranslationItem.ItemDescription, t.TranslationItem.SourceLanguage,
                t.TranslationItem.Language, t.TranslationItem.WordCount, t.Status, t.PostTime, t.Deadline))
            .ToListAsync();
    }
    



    // the local dates between from and to that have at least one task deadline
    public async Task<HashSet<DateOnly>> GetTaskDaysAsync(DateOnly from, DateOnly to)
    {
        await using var db = await factory.CreateDbContextAsync();

        var start = from.AddDays(-1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var deadlines = await db.Set<TranslationTask>()
            .Where(t => t.Deadline >= start && t.Deadline < end)
            .Select(t => t.Deadline)
            .ToListAsync();

        return deadlines
            .Select(d => DateOnly.FromDateTime(d.ToLocalTime()))
            .Where(d => d >= from && d <= to)
            .ToHashSet();
    }

    public async Task DeleteAsync(int itemId, int userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        await db.Set<TranslationTask>().Where(t => t.ItemId == itemId && t.UserId == userId).ExecuteDeleteAsync();
    }

    // updates a field of a task. field is a property inside a TaskRow. The item fields are shared by every task on the item.
    // returns the task's key, which changes when the item or user is changed
    public async Task<(int ItemId, int UserId)> UpdateFieldAsync(int itemId, int userId, string field, string value)
    {
        value = value.Trim();

        await using var db = await factory.CreateDbContextAsync(); // new db context

        var task = await db.Set<TranslationTask>()
            .Include(t => t.TranslationItem)
            .FirstOrDefaultAsync(t => t.ItemId == itemId && t.UserId == userId)
            ?? throw new KeyNotFoundException("the task no longer exists");

        var item = task.TranslationItem;

        switch (field)
        {
            case nameof(TaskRow.ItemId):
                if (!int.TryParse(value, out var newItemId) || !await db.Set<TranslationItem>().AnyAsync(i => i.ItemId == newItemId)) {
                    throw new ArgumentException("the item does not exist");
                }
                return await MoveAsync(db, task, newItemId, task.UserId);
            case nameof(TaskRow.UserName):
                var user = await db.Users.FirstOrDefaultAsync(u => u.Name == value)
                    ?? throw new ArgumentException($"no user named '{value}'");
                return await MoveAsync(db, task, task.ItemId, user.UserId);
            case nameof(TaskRow.SourceLanguage):
                item.SourceLanguage = AllowedLanguage(value);
                break;
            case nameof(TaskRow.Language):
                item.Language = AllowedLanguage(value);
                break;
            case nameof(TaskRow.Deadline):
                if (!DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var deadline)) {
                    throw new ArgumentException($"date must be written as {DateFormat}");
                }
                if (deadline.ToUniversalTime() <= DateTime.UtcNow) {
                    throw new ArgumentException("deadline must be in the future");
                }
                task.Deadline = deadline.ToUniversalTime(); // store in UTC
                break;
            default:
                throw new ArgumentException($"'{field}' cannot be edited");
        }

        await db.SaveChangesAsync();
        return (itemId, userId);
    }

    // the key can't be changed in place, so the task is replaced
    private static async Task<(int ItemId, int UserId)> MoveAsync(AppDbContext db, TranslationTask task, int itemId, int userId)
    {
        if (itemId == task.ItemId && userId == task.UserId) {
            return (itemId, userId);
        }
        if (await db.Set<TranslationTask>().AnyAsync(t => t.ItemId == itemId && t.UserId == userId)) {
            throw new ArgumentException("that user already has a task on that item");
        }

        db.Remove(task);
        db.Add(new TranslationTask
        {
            ItemId = itemId,
            UserId = userId,
            PostTime = task.PostTime,
            Deadline = task.Deadline,
            Status = task.Status,
            ExternalFileId = task.ExternalFileId,
            ExternalProjectId = task.ExternalProjectId
        });
        await db.SaveChangesAsync();
        return (itemId, userId);
    }

    private static string AllowedLanguage(string value) =>
        Languages.FirstOrDefault(l => l.Equals(value, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"language must be one of {string.Join(", ", Languages)}");
}
