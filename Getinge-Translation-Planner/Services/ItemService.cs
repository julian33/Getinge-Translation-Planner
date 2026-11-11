using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore;

namespace Getinge_Translation_Planner.Services;

public class ItemService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<TranslationItem> CreateItemAsync(
        int userId, string itemDescription, string language, string sourceLanguage, int wordCount, string version)
    {
        if (string.IsNullOrWhiteSpace(itemDescription)) {
            throw new ArgumentException("a description must be given to create item", nameof(itemDescription));
        }
        if (string.IsNullOrWhiteSpace(language)) {
            throw new ArgumentException("a target language must be given", nameof(language));
        }
        if (string.IsNullOrWhiteSpace(sourceLanguage)) {
            throw new ArgumentException("a source language must be given", nameof(sourceLanguage));
        }
        if (wordCount <= 0) {
            throw new ArgumentOutOfRangeException(nameof(wordCount), "word count must be greater than 0");
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        if (!await db.Users.AnyAsync(u => u.UserId == userId)) {
            throw new KeyNotFoundException($"user with id: '{userId}' does not exist");
        }

        var item = new TranslationItem{
            UserId = userId,
            ItemDescription = itemDescription.Trim(),
            Language = language.Trim(),
            SourceLanguage = sourceLanguage.Trim(),
            WordCount = wordCount,
            Version = version?.Trim() ?? ""
        };

        db.Set<TranslationItem>().Add(item); // adds new item to the db context, not saved to the database

        await db.SaveChangesAsync(); // saves changes to the database + generating the ItemId for the new item

        return item;
    }


    public async Task<bool> DeleteItemAsync(int itemId)
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        var deleted = await db.Set<TranslationItem>().Where(i => i.ItemId == itemId).ExecuteDeleteAsync();
        return deleted > 0; // false if no item with the itemId existed
    }


    public async Task<TranslationTask> ConnectItemToTaskAsync(int itemId, int userId, DateTime deadline)
    {
        if (deadline <= DateTime.UtcNow) {
            throw new ArgumentException("deadline must be in the future", nameof(deadline));
        }

        await using var db = await factory.CreateDbContextAsync(); // new db context

        if (!await db.Set<TranslationItem>().AnyAsync(i => i.ItemId == itemId)) {
            throw new KeyNotFoundException($"item with id: '{itemId}' does not exist");
        }

        if (!await db.Users.AnyAsync(u => u.UserId == userId)) {
            throw new KeyNotFoundException($"user with id: '{userId}' does not exist");
        }

        if (await db.Set<TranslationTask>().AnyAsync(t => t.ItemId == itemId && t.UserId == userId)) {
            throw new InvalidOperationException($"user '{userId}' already has a task for item '{itemId}'");
        }

        var task = new TranslationTask {
            ItemId = itemId,
            UserId = userId,
            PostTime = DateTime.UtcNow,
            Deadline = deadline.ToUniversalTime() // store deadline in UTC to avoid timezone issues
};
        db.Set<TranslationTask>().Add(task);

        await db.SaveChangesAsync();

        return task;
    }
}