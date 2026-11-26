namespace Getinge_Translation_Planner.Services;




/// <summary>
/// Everything the app needs from a translation system. The domain core and the scheduler
/// only depend on this interface
/// </summary>
public interface ITranslationSystem
{
    Task<IReadOnlyList<string>> GetTargetLanguagesAsync();

    Task<long> SendSourceDocumentAsync(Stream content, string fileName, IEnumerable<string> targetLanguages, FolderId? folder = null);
    Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId);

    Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId);

    Task DeleteAsync(long externalFileId);

    /// <summary>
    /// Starts the translation. 
    /// </summary>
    Task StartAutoTranslationAsync(long externalFileId, string languageId);
  
    Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync();

    Task<IReadOnlyList<TranslationFolder>> GetFoldersAsync();
}

    /// <summary>Deletes the document and its translations. Called when the review window expires.</summary>
    Task DeleteAsync(long externalFileId, long projectId);


    /// <summary>Returns a list of all files in the project. Used for the review portal.</summary>
    Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync(long projectId);

    /// <summary>Adds target languages to a document. Called when the user wants to add more target languages to an existing document.</summary>
    Task<IReadOnlyDictionary<string, long>> AddTargetLanguagesAsync(
    long externalFileId, IEnumerable<string> languageIds, DateTimeOffset? deadline = null);
}

public record TranslationProject(long Id, string Name);

/// <summary>Status of one document in one target language.</summary>
public record TranslationLanguageStatus(string LanguageId, int WordsTotal, int TranslationPercent, int ApprovalPercent)
{
    public bool IsReady => TranslationPercent >= 100;
}


public record TranslationFile(
    long Id,
    string Name,
    string? Title,
    string Type,
    long? DirectoryId);

public record FolderId(string Value);
public record TranslationFolder(
    FolderId Id,
    string Name,
    FolderId? ParentId);