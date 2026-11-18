namespace Getinge_Translation_Planner.Services;

/// <summary>
/// Everything the app needs from a translation system. The domain core and the scheduler
/// only depend on this interface, so Crowdin can be swapped for a fake in tests or for
/// another system later.
/// </summary>
public interface ITranslationSystem
{
    /// <summary>Languages the translation system can translate into. Used for the målsprog dropdown.</summary>
    Task<IReadOnlyList<string>> GetTargetLanguagesAsync(int projectId);

    /// <summary>Sends a source document. Called by the scheduler when the order's slot comes. Returns the external file id.</summary>
    Task<long> SendSourceDocumentAsync(int projectId, Stream content, string fileName, IEnumerable<string> targetLanguages);

    /// <summary>Status per target language for one document. Called by the scheduler when polling.</summary>
    Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId, int projectId);

    /// <summary>Downloads the translated document in one language, for review in the portal.</summary>
    Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId, int projectId);

    /// <summary>Deletes the document and its translations. Called when the review window expires.</summary>
    Task DeleteAsync(long externalFileId, int projectId);

    Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync(int projectId);
}

/// <summary>Status of one document in one target language.</summary>
public record TranslationLanguageStatus(string LanguageId, int WordsTotal, int TranslationPercent, int ApprovalPercent)
{
    public bool IsReady => TranslationPercent >= 100;
}