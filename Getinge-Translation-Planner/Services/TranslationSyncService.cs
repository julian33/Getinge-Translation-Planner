using Microsoft.EntityFrameworkCore;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;
using Getinge_Translation_Planner.DataModels;

namespace Getinge_Translation_Planner.Services;

public interface ITranslationSyncService
{
    Task SyncPendingAsync(CancellationToken ct);
}

public class TranslationSyncService : ITranslationSyncService
{
    private readonly ITranslationSystem _translationSystem;

    private readonly EmailService _emailService;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly ILogger<TranslationSyncService> _log;

    /// <summary>
    /// Constructor for the TranslationSyncService class. Initializes the service with a translation system, database context, and logger.
    /// </summary>
    public TranslationSyncService(ITranslationSystem translationSystem, IDbContextFactory<AppDbContext> factory, ILogger<TranslationSyncService> log, EmailService emailService)
    {
        _translationSystem = translationSystem;
        _factory = factory;
        _log = log;
        _emailService = emailService;
    }

    /// <summary>
    /// Synchronizes the status of pending translation tasks with Crowdin.
    /// Also starts the auto translation of a given project. 
    /// </summary>
    public async Task SyncPendingAsync(CancellationToken ct)
    {
        //Create a new database context for the operation. This ensures that the context is fresh and not affected by any previous operations.
        await using var db = await _factory.CreateDbContextAsync();
        var activeTasks = await db.TranslationTask
            .Include(t => t.TranslationItem)
            .Include(t => t.User)
            .Where(t => t.ExternalFileId != null &&
                (t.Status == TranslationStatus.Pending || t.Status == TranslationStatus.TranslationStarted))
            .ToListAsync(ct);

        // Fetch Crowdin status once per file in the configured project.
        foreach (var group in activeTasks.GroupBy(t => t.ExternalFileId!.Value))
        {
            // Check if the operation has been canceled before proceeding with the synchronization.
            ct.ThrowIfCancellationRequested();

            try
            {
                var statuses = await _translationSystem.GetStatusAsync(group.Key);

                foreach (var task in group)
                {
                    //Create translationEmailData
                    var translationEmailData = new TranslationEmailData
                    {
                        Username = task.User.Name,
                        ReceiverEmail = task.User.Email,
                        DocumentName = task.TranslationItem.ItemDescription,
                        CrowdinDocumentLink = "",
                        TranslationDate = task.Deadline.ToString()
                    };
                    // Find the status for the specific language of the translation task.
                    var status = statuses.FirstOrDefault(s =>
                        s.LanguageId.Equals(task.TranslationItem.Language, StringComparison.OrdinalIgnoreCase));

                    if (status is null)
                    {
                        _log.LogWarning("No Crowdin status for language {Lang} on file {FileId}",
                            task.TranslationItem.Language, group.Key);
                        continue;
                    }

                    if (status.IsReady) // If the translation is ready, notify the user and update the task status to Finished.
                    {
                        await _emailService.NotifyTranslationFinished(translationEmailData);
                        task.Status = TranslationStatus.Finished;
                    }
                    else if (task.Status == TranslationStatus.Pending && task.Deadline <= DateTime.UtcNow)
                    {
                        // start auto translation if the task is pending and the deadline has passed
                        await _translationSystem.StartAutoTranslationAsync(group.Key, task.TranslationItem.Language);
                        task.Status = TranslationStatus.TranslationStarted;
                    }
                    // If the task is either in TranslationStarted or Pending status and the deadline is within the next day, mark it as Failed and notify the user.
                    else if ((task.Status == TranslationStatus.TranslationStarted
                            || task.Status == TranslationStatus.Pending)
                            && task.Deadline.AddDays(1) <= DateTime.UtcNow)
                        {
                            task.Status = TranslationStatus.Failed;
                            await _emailService.NotifyGenericError(translationEmailData);
                        }

                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Translation sync failed");
            }
        }

        await db.SaveChangesAsync(ct);
    }
}

/// <summary>
/// Background worker that periodically calls SyncPendingAsync to synchronize translation tasks with Crowdin.
/// The worker runs every 5 seconds and logs any errors that occur during synchronization.
/// documentation: https://learn.microsoft.com/da-dk/dotnet/api/system.threading.periodictimer?view=net-11.0
/// </summary>
public class TranslationSyncWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TranslationSyncWorker> _log;

    public TranslationSyncWorker(IServiceScopeFactory scopeFactory, ILogger<TranslationSyncWorker> log)
    {
        _scopeFactory = scopeFactory;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<ITranslationSyncService>();
                await sync.SyncPendingAsync(ct); //Make back end reflect crowdin.
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Translation sync failed");
            }
        }
        while (await timer.WaitForNextTickAsync(ct));
    }
}
