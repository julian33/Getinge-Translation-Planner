using Microsoft.EntityFrameworkCore;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Model;

namespace Getinge_Translation_Planner.Services;

public interface ITranslationSyncService
{
    Task SyncPendingAsync(CancellationToken ct);
}

public class TranslationSyncService : ITranslationSyncService
{
    private readonly ITranslationSystem _translationSystem;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly ILogger<TranslationSyncService> _log;

    // <summary>
    // Constructor for the TranslationSyncService class. Initializes the service with a translation system, database context, and logger.
    // </summary>
    public TranslationSyncService (ITranslationSystem translationSystem, IDbContextFactory<AppDbContext> factory, ILogger<TranslationSyncService> log)
    {
        _translationSystem = translationSystem;
        _factory = factory;
        _log = log;
    }

    // <summary>
    // Synchronizes the status of pending translation tasks with Crowdin.
    // </summary>
    public async Task SyncPendingAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var pending = await db.TranslationTask
            .Include(t => t.TranslationItem)
            .Where(t => t.Status == TranslationStatus.Pending && t.ExternalFileId != null)
            .ToListAsync(ct);

        // Flere tasks kan høre til samme Crowdin-fil (ét sprog hver),
        // så vi spørger Crowdin én gang pr. fil.

        foreach (var group in pending.GroupBy(t => t.ExternalFileId!.Value))
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var statuses = await _translationSystem.GetStatusAsync(group.Key);

                foreach (var task in group)
                {
                    var status = statuses.FirstOrDefault(s =>
                        s.LanguageId.Equals(task.TranslationItem.Language, StringComparison.OrdinalIgnoreCase));

                    if (status is null)
                    {
                        _log.LogWarning("No Crowdin status for language {Lang} on file {FileId}",
                            task.TranslationItem.Language, group.Key);
                        continue;
                    }

                    if (status.IsReady)
                    {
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

    // <summary>
    // Background worker that periodically calls SyncPendingAsync to synchronize translation tasks with Crowdin.
    // The worker runs every 5 minutes and logs any errors that occur during synchronization.
    // documentation: https://learn.microsoft.com/da-dk/dotnet/api/system.threading.periodictimer?view=net-11.0
    // </summary>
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
                    await sync.SyncPendingAsync(ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Translation sync failed");
                }
            }
            while (await timer.WaitForNextTickAsync(ct));
        }
    }

}