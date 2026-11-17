using System.Globalization;
using Getinge_Translation_Planner.Data;
using Microsoft.EntityFrameworkCore;

namespace Getinge_Translation_Planner.Services;

public record TaskRow(
    int ItemId,
    int UserId,
    string UserName,
    string ItemDescription,
    string SourceLanguage,
    string Language,
    int WordCount,
    string Version,
    DateTime PostTime,
    DateTime Deadline
);

public class TaskService(IDbContextFactory<AppDbContext> factory)
{
    public const string DateFormat = "yyyy-MM-dd HH:mm";

    public async Task<List<TaskRow>> GetTasksAsync()
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        return await db.Set<TranslationTask>()
            .Select(t => new TaskRow(
                t.ItemId, t.UserId, t.User.Name, t.TranslationItem.ItemDescription, t.TranslationItem.SourceLanguage,
                t.TranslationItem.Language, t.TranslationItem.WordCount, t.TranslationItem.Version, t.PostTime, t.Deadline))
            .ToListAsync();
    }

    // updates a field of a task. field is a property inside a TaskRow. The item fields are shared by every task on the item.
    public async Task UpdateFieldAsync(int itemId, int userId, string field, string value)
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
            case nameof(TaskRow.ItemDescription):
                item.ItemDescription = Required(value, "description");
                break;
            case nameof(TaskRow.SourceLanguage):
                item.SourceLanguage = Required(value, "source language");
                break;
            case nameof(TaskRow.Language):
                item.Language = Required(value, "target language");
                break;
            case nameof(TaskRow.Version):
                item.Version = value;
                break;
            case nameof(TaskRow.WordCount):
                if (!int.TryParse(value, out var wordCount) || wordCount <= 0) {
                    throw new ArgumentException("word count must be a whole number greater than 0");
                }
                item.WordCount = wordCount;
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
    }

    private static string Required(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) {
            throw new ArgumentException($"{name} cannot be empty");
        }
        return value;
    }
}
