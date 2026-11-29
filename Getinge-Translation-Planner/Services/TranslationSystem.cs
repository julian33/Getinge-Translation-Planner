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