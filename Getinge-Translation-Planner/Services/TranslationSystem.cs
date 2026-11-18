namespace Getinge_Translation_Planner.Services;

/// <summary>
/// Everything the app needs from a translation system. The domain core and the scheduler
/// only depend on this interface, so Crowdin can be swapped for a fake in tests or for
/// another system later.
/// </summary>
public interface ITranslationSystem
{
    /// <summary>Returns a list of translation projects available in the translation system.</summary>
    Task<IReadOnlyList<TranslationProject>> GetProjectsAsync();
    /// <summary>Languages the translation system can translate into. Used for the målsprog dropdown.</summary>
    Task<IReadOnlyList<string>> GetTargetLanguagesAsync(long projectId);

    /// <summary>Sends a source document. Called by the scheduler when the order's slot comes. Returns the external file id.</summary>
    Task<long> SendSourceDocumentAsync(long projectId, Stream content, string fileName, IEnumerable<string> targetLanguages);

    /// <summary>Status per target language for one document. Called by the scheduler when polling.</summary>
    Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId, long projectId);

    /// <summary>Downloads the translated document in one language, for review in the portal.</summary>
    Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId, long projectId);

    /// <summary>Deletes the document and its translations. Called when the review window expires.</summary>
    Task DeleteAsync(long externalFileId, long projectId);


    /// <summary>Returns a list of all files in the project. Used for the review portal.</summary>
    Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync(long projectId);
}

public record TranslationProject(long Id, string Name);

/// <summary>Status of one document in one target language.</summary>
public record TranslationLanguageStatus(string LanguageId, int WordsTotal, int TranslationPercent, int ApprovalPercent)
{
    public bool IsReady => TranslationPercent >= 100;
}