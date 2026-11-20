namespace Getinge_Translation_Planner.Services;

/// <summary>
/// Everything the app needs from a translation system. The domain core and the scheduler
/// only depend on this interface, so Crowdin can be swapped for a fake in tests or for
/// another system later.
/// </summary>
public interface ITranslationSystem
{
    Task<IReadOnlyList<string>> GetTargetLanguagesAsync();

    Task<long> SendSourceDocumentAsync(Stream content, string fileName, IEnumerable<string> targetLanguages);

    Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId);

    Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId);

    Task DeleteAsync(long externalFileId);

    Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync();

    

}


/// <summary>Status of one document in one target language.</summary>
public record TranslationLanguageStatus(string LanguageId, int WordsTotal, int TranslationPercent, int ApprovalPercent)
{
    public bool IsReady => TranslationPercent >= 100;
}