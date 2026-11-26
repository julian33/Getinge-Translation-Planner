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
    public TranslationSyncService (ITranslationSystem translationSystem, IDbContextFactory<AppDbContext> factory, ILogger<TranslationSyncService> log, EmailService emailService)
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
        var pending = await db.TranslationTask
            .Include(t => t.TranslationItem)
            .Where(t => t.Status == TranslationStatus.Pending && t.ExternalFileId != null && t.ExternalProjectId != null)
            .ToListAsync(ct);

        // Group the pending translation tasks by their ExternalFileId to minimize the number of API calls to Crowdin.
        foreach (var group in pending.GroupBy(t => (FileId: t.ExternalFileId!.Value, ProjectId: t.ExternalProjectId!.Value)))
        {
            // Check if the operation has been canceled before proceeding with the synchronization.
            ct.ThrowIfCancellationRequested();

            try
            {
                var statuses = await _translationSystem.GetStatusAsync(group.Key.FileId);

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

                    var status = statuses.FirstOrDefault(s =>
                        s.LanguageId.Equals(task.TranslationItem.Language, StringComparison.OrdinalIgnoreCase)); // Find the status for the specific language of the translation task.

                    if (status is null)
                    {
                        _log.LogWarning("No Crowdin status for language {Lang} on file {FileId}",
                            task.TranslationItem.Language, group.Key.FileId);
                        continue;
                    }
                    
                    if (task.Deadline <= DateTime.Now && task.Status == TranslationStatus.Pending)
                    {
                        await _translationSystem.StartAutoTranslationAsync(group.Key.FileId, task.TranslationItem.Language);
                        task.Status = TranslationStatus.TranslationStarted;
                    }

                    if (status.IsReady)
                    {
                        await _emailService.NotifyTranslationFinished(translationEmailData);
                        task.Status = TranslationStatus.Finished;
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
    /// The worker runs every 5 minutes and logs any errors that occur during synchronization.
    /// documentation: https://learn.microsoft.com/da-dk/dotnet/api/system.threading.periodictimer?view=net-11.0
    /// </summary>
    public class TranslationSyncWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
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
