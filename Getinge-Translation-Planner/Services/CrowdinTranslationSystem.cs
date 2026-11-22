using Crowdin.Api;
using Crowdin.Api.ProjectsGroups;
using Crowdin.Api.SourceFiles;
using Crowdin.Api.Translations;
using Getinge_Translation_Planner.DataModels;

namespace Getinge_Translation_Planner.Services;
public class CrowdinTranslationSystem : ITranslationSystem
{
    private readonly CrowdinApiClient _client; 
    private readonly HttpClient _http;
    private readonly int _projectId; 

    /// <summary>
    /// Initializes a new instance of the <see cref="CrowdinApiService"/> class.
    /// </summary>
    /// <param name="client">The Crowdin API client.</param>
    /// <param name="http">The HTTP client.</param>
    /// <param name="config">The configuration.</param>
    public CrowdinTranslationSystem(CrowdinApiClient client, HttpClient http, IConfiguration config)
    {
        _client = client;
        _http = http;
        _projectId = int.Parse(config["Crowdin:ProjectId"]!);
    } 

        public async Task<IReadOnlyList<string>> GetTargetLanguagesAsync()
    {
        var project = await _client.ProjectsGroups.GetProject<Project>(_projectId);
        return project.TargetLanguageIds;
    }

    /// <summary>
    /// Sends a source document to Crowdin for translation. It first uploads the document to Crowdin's storage, then attaches it to the project as a source file. The method returns the external file ID assigned by Crowdin.
    /// </summary>
    /// <param name="content"></param>
    /// <param name="fileName"></param>
    /// <param name="targetLanguages"></param>
    /// <returns>The crowdin file ID</returns>
    public async Task<long> SendSourceDocumentAsync(Stream content, string fileName, IEnumerable<string> targetLanguages)
    {
        var wanted = targetLanguages.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var all = await GetTargetLanguagesAsync();

        // Crowdin uploads are two steps: bytes to storage, then attach to the project as a file.
        var storage = await _client.Storage.AddStorage(content, fileName);

        var file = await _client.SourceFiles.AddFile(_projectId, new AddFileRequest
        {
            StorageId = storage.Id,
            Name = MakeUniqueName(fileName),
            // Only the ordered languages should show up as work in Crowdin.
            ExcludedTargetLanguages = all.Where(l => !wanted.Contains(l)).ToList()
        });
        return file.Id;
    }
    /// <summary>
    /// Gets the translation status for a source document in all target languages. It returns a list of <see cref="TranslationLanguageStatus"/> records, each containing the language ID, total words, translation percentage, and approval percentage. The method is called by the scheduler when polling for status updates.
    /// </summary>
    /// <param name="externalFileId"></param>
    /// <returns>A list of status records.</returns>
    public async Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId)
    {
        var page = await _client.TranslationStatus.GetFileProgress(_projectId, externalFileId, limit: 500);

        return page.Data
            .Select(p => new TranslationLanguageStatus(p.LanguageId, p.Words.Total, p.TranslationProgress, p.ApprovalProgress))
            .ToList();
    }

    /// <summary>
    /// Downloads the translated document for a specific target language. It first requests Crowdin to build the translation, which returns a short-lived download link. The method then retrieves the translated file as a stream. If Crowdin does not provide a download link, an <see cref="InvalidOperationException"/> is thrown.
    /// </summary>
    /// <param name="externalFileId"></param>
    /// <param name="languageId"></param>
    /// <returns>The translated file as a stream.</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId)
    {
        // Crowdin builds the translated file and returns a short-lived download link.
        var build = await _client.Translations.BuildProjectFileTranslation(_projectId, externalFileId,
            new BuildProjectFileTranslationRequest { TargetLanguageId = languageId });
        var url = build.Link?.Url ?? throw new InvalidOperationException($"Crowdin returned no download link for file {externalFileId} ({languageId}).");

        return await _http.GetStreamAsync(url);
    }

    /// <summary>
    /// Deletes a source document and its translations from Crowdin. This method is called when the review window expires. It uses the Crowdin API to remove the file from the project based on the provided external file ID.
    /// </summary>
    /// <param name="externalFileId"></param>
    /// <returns></returns>
    public Task DeleteAsync(long externalFileId) =>
        _client.SourceFiles.DeleteFile(_projectId, externalFileId);

    // Crowdin rejects duplicate file names, so the same catalog document ordered twice would fail.
    private static string MakeUniqueName(string fileName) =>
        $"{Path.GetFileNameWithoutExtension(fileName)}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(fileName)}";


    /// <summary>
    /// Starts automatic machine translation for a source document in Crowdin. 
    /// <param name="externalFileId">The external file ID of the source document in Crowdin.</param>
    /// <param name="languageIds">The list of target language IDs for which to apply machine translation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// https://support.crowdin.com/developer/api/v2/#tag/Translations/operation/api.projects.pre-translations.getMany
    public async Task StartAutoTranslationAsync(long externalFileId, string languageId)
{
    await _client.Translations.ApplyPreTranslation(_projectId, new ApplyPreTranslationRequest
    {
        LanguageIds = new List<string> { languageId }, //Lists since the API Can do multiple requests. 
        FileIds = new List<long> { externalFileId },
        Method = PreTranslationMethod.Mt,   //Method for translation
        EngineId = 12345 // replace with our MT engine ID from Crowdin
    });
}

}