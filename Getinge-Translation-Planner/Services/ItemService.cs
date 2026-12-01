using System.ComponentModel;
using System.Diagnostics;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Globalization;
using Getinge_Translation_Planner.DataModels;

namespace Getinge_Translation_Planner.Services;

public class ItemService(IDbContextFactory<AppDbContext> factory, EmailService emailService, QuotaService quotaService, ILogger<ItemService> log)
{

    // <summary>
    // Function that creates a new translation item and saves it to the database.
    // </summary>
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

///<summary>
/// Function that deletes a translation item from the database. Returns true if the item was deleted, false if no item with the given itemId existed. 
///</summary>
    public async Task<bool> DeleteItemAsync(int itemId)
    {
        await using var db = await factory.CreateDbContextAsync(); // new db context

        var deleted = await db.Set<TranslationItem>().Where(i => i.ItemId == itemId).ExecuteDeleteAsync();
        return deleted > 0; // false if no item with the itemId existed
    }

    
    public async Task<TranslationTask> ConnectItemToTaskAsync(int itemId, int userId, DateTime deadline, long externalFileId)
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
            Deadline = deadline.ToUniversalTime(), // store deadline in UTC to avoid timezone issues
            Status = TranslationStatus.Created,
            ExternalFileId = externalFileId
            };

        db.Set<TranslationTask>().Add(task);

        await db.SaveChangesAsync();

        return task;
    }
    /// <summary>
    /// Function that takes a date and a quota and checks whether the quota for the week is already filled. 
    /// </summary>
    public async Task<bool> IsQuotaMetAsync(DateTime CurrdateTime, int Quota, int itemId)
    {
        var item = await GetAllTranslationItemsAsync().ContinueWith(t => t.Result.FirstOrDefault(i => i.ItemId == itemId));
        if (item is null)
        {
            throw new KeyNotFoundException($"item with id: '{itemId}' does not exist");
        }

        //Guard to check if operation is larger than
        if (item.WordCount > Quota){throw new InvalidOperationException("Item is larger than the weekly quota.");}

        await using var db = await factory.CreateDbContextAsync(); // new db context
        var listOfTasks = new List<TranslationTask>();
        var dbListOfTasks = await db.TranslationTask.Include(t => t.TranslationItem).ToListAsync();

        CultureInfo myCI = new CultureInfo("en-US"); //Establish calendar for getting week number
        Calendar myCal = myCI.Calendar;

        //calendar rules (Danish)
        var myCWR = CalendarWeekRule.FirstFourDayWeek;
        var myFirstDOW = DayOfWeek.Monday;

        dbListOfTasks.ForEach(task =>
        {
            if (task.Status != TranslationStatus.Created &&
            task.Deadline.Year == CurrdateTime.Year &&
            myCal.GetWeekOfYear(task.Deadline, myCWR, myFirstDOW) == 
            myCal.GetWeekOfYear(CurrdateTime, myCWR, myFirstDOW)&&
            task.ItemId != item.ItemId)
            {
            listOfTasks.Add(task);
            }
        });

        int countOfWords = 0;

        listOfTasks.ForEach(task => 
        {
            countOfWords += task.TranslationItem.WordCount;
        });

        return countOfWords + item.WordCount > Quota;
    }

    /// <summary>
    /// Function that suggests the next available date for a translation task based on the weekly quota.
    /// </summary>
    /*public async Task<DateTime> SuggestNextDate(DateTime dateTime, int quota, TranslationItem item)
    {
        if (!await IsQuotaMetAsync(dateTime, quota, item.ItemId))
        {
            return dateTime;
        }

        // days until next Monday (0 if already Monday)
        int daysToMonday = ((int)DayOfWeek.Monday - (int)dateTime.DayOfWeek + 7) % 7;
        dateTime = dateTime.AddDays(daysToMonday);

        while (await IsQuotaMetAsync(dateTime, quota, item.ItemId))
        {
            dateTime = dateTime.AddDays(7);
        }
        return dateTime;
    }*/

    public async Task<DateTime> SuggestNextDate(DateTime dateTime, int quota, TranslationItem item, int userId)
    {
        if (await quotaService.FitsInWeekAsync(dateTime, item.WordCount, item.ItemId, userId))
        {
            return dateTime;
        }

        int daysToMonday = ((int)DayOfWeek.Monday - (int)dateTime.DayOfWeek + 7) % 7;
        dateTime = dateTime.AddDays(daysToMonday);

        for (int week = 0; week < 52; week++)
        {
            if (await quotaService.FitsInWeekAsync(dateTime, item.WordCount, item.ItemId, userId))
            {
                return dateTime;
            }
            dateTime = dateTime.AddDays(7);
        }

        throw new InvalidOperationException("No week within the next year has room for the document");
    }

    /// <summary>
    /// Function that queues a translation task for processing if the weekly quota is not met. 
    /// Returns true if the task was queued, false if the weekly quota is already met. 
    /// </summary>
    public async Task<bool> QueueTranslation(TranslationTask task, int quota)
    {   
        await using var db = await factory.CreateDbContextAsync();
        var queuedTask = await db.TranslationTask
            .Include(t => t.User)
            .Include(t => t.TranslationItem)
            .SingleOrDefaultAsync(t => t.ItemId == task.ItemId && t.UserId == task.UserId)
            ?? throw new KeyNotFoundException($"No translation task exists for item '{task.ItemId}' and user '{task.UserId}'.");

        /*if (queuedTask.TranslationItem.WordCount > quota ||
            await IsQuotaMetAsync(queuedTask.Deadline, quota, queuedTask.ItemId))
        {
            return false;
        }*/

        if (!await quotaService.FitsInWeekAsync(
            queuedTask.Deadline,
            queuedTask.TranslationItem.WordCount,
            queuedTask.ItemId,
            queuedTask.UserId))
        {
            return false;
        }

        queuedTask.Status = TranslationStatus.Pending;
        await db.SaveChangesAsync();
        task.Status = queuedTask.Status;

        var data = new TranslationEmailData
        {
            Username = queuedTask.User.Name,
            ReceiverEmail = queuedTask.User.Email,
            DocumentName = queuedTask.TranslationItem.ItemDescription,
            TranslationDate = queuedTask.Deadline.ToString(),
            CrowdinDocumentLink = ""
        };

        try
        {
            if (!await emailService.NotifyTranslationScheduled(data))
                log.LogWarning("Scheduling email was not sent for translation item {ItemId}", queuedTask.ItemId);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Scheduling email failed for translation item {ItemId}", queuedTask.ItemId);
        }

        return true;
    }

    public async Task<List<TranslationItem>> GetAllTranslationItemsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TranslationItem.AsNoTracking().ToListAsync();
    }

    public async Task<List<TranslationTask>> GetAllTranslationTasksAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TranslationTask.AsNoTracking().ToListAsync();
    }

    public async Task<List<TranslationTask>> GetAllTranslationTasksByUserId(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.TranslationTask.Include(t => t.TranslationItem).Where(t => t.User.UserId == userId).AsNoTracking().ToListAsync();
    }

    public async Task<List<TranslationTask>> GetUserSpecificTranslationTasksAsync(int userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        var tasks = await db.TranslationTask.Where(t => t.UserId == userId)
        .Include(t => t.TranslationItem).AsNoTracking().ToListAsync();

        return tasks;
    }

    public async Task UpdateDeadlineAsync(int itemId, int userId, DateTime deadline)
    {
        await using var db = await factory.CreateDbContextAsync();

        var task = await db.TranslationTask.SingleOrDefaultAsync(t => t.ItemId == itemId && t.UserId == userId)
            ?? throw new KeyNotFoundException($"No translation task exists for item '{itemId}' and user '{userId}'.");
        
        task.Deadline = deadline.ToUniversalTime();
        await db.SaveChangesAsync();
    }
    
}