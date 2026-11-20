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
    private readonly IConfiguration _config;
    private readonly long _projectId;

    /// <summary>
    /// Initializes a new instance of the <see cref="CrowdinApiService"/> class.
    /// </summary>
    /// <param name="client">The Crowdin API client.</param>
    /// <param name="http">The HTTP client.</param>
    public CrowdinTranslationSystem(CrowdinApiClient client, HttpClient http, IConfiguration config)
    {
        _client = client;
        _http = http;
        _config = config;

        _projectId = config.GetValue<long>("Crowdin:ProjectId");
        if (_projectId == 0)
            throw new InvalidOperationException(
                "Crowdin:ProjectId is missing from user secrets");
    }

    public async Task<IReadOnlyList<string>> GetTargetLanguagesAsync()
    {
        var project = await _client.ProjectsGroups.GetProject<Project>(_projectId);
        return project.TargetLanguageIds;
    }

    public async Task<IReadOnlyList<TranslationFolder>> GetFoldersAsync()
    {
        const int limit = 500;
        var folders = new List<TranslationFolder>();

        for (int offset = 0; ; offset += limit)
        {
            var page = await _client.SourceFiles.ListDirectories(_projectId, limit: limit, offset: offset);

            folders.AddRange(page.Data.Select(d => new TranslationFolder(
                new FolderId(d.Id.ToString()),
                d.Name,
                d.DirectoryId == 0 ? null : new FolderId(d.DirectoryId.ToString()))));

            if (page.Data.Count < limit) break;
        }
        return folders;
    }


    /// <summary>
    /// Sends a source document to Crowdin for translation. It first uploads the document to Crowdin's storage, then attaches it to the project as a source file. The method returns the external file ID assigned by Crowdin.
    /// </summary>
    /// <param name="content"></param>
    /// <param name="fileName"></param>
    /// <param name="targetLanguages"></param>
    /// <param name="projectId"></param>
    /// <param name="folder"></param>
    /// <returns>The crowdin file ID</returns>
    public async Task<long> SendSourceDocumentAsync(
    Stream content,
    string fileName,
    IEnumerable<string> targetLanguages,
    FolderId? folder = null)
    {
        var wanted = targetLanguages.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var all = await GetTargetLanguagesAsync();

        var missing = wanted.Except(all, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"The following target languages are not in the project: {string.Join(", ", missing)}");

        var storage = await _client.Storage.AddStorage(content, fileName);

        var file = await _client.SourceFiles.AddFile(_projectId, new AddFileRequest
        {
            StorageId = storage.Id,
            Name = MakeUniqueName(fileName),
            DirectoryId = folder is null ? null : long.Parse(folder.Value), // null = project root
            ExcludedTargetLanguages = all.Where(l => !wanted.Contains(l)).ToList()
        });

        return file.Id;
    }
    /// <summary>
    /// Gets the translation status for a source document in all target languages. It returns a list of <see cref="TranslationLanguageStatus"/> records, each containing the language ID, total words, translation percentage, and approval percentage. The method is called by the scheduler when polling for status updates.
    /// </summary>
    /// <param name="externalFileId"></param>
    /// <param name="projectId"></param>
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
    /// <param name="projectId"></param>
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
    /// <param name="projectId"></param>
    /// <returns></returns>
    public Task DeleteAsync(long externalFileId) =>
        _client.SourceFiles.DeleteFile(_projectId, externalFileId);

    public async Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync()
    {
        const int limit = 500;
        var files = new List<TranslationFile>();

        for (int offset = 0; ; offset += limit)
        {
            var page = await _client.SourceFiles.ListFiles<FileCollectionResource>(
                _projectId, limit: limit, offset: offset);

            files.AddRange(page.Data.Select(f =>
                new TranslationFile(f.Id, f.Name, f.Title, f.Type.ToString(), f.DirectoryId)));

            if (page.Data.Count < limit) break;
        }
        return files;
    }
    // Crowdin rejects duplicate file names, so the same catalog document ordered twice would fail.
    private static string MakeUniqueName(string fileName) =>
        $"{Path.GetFileNameWithoutExtension(fileName)}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(fileName)}";
}

