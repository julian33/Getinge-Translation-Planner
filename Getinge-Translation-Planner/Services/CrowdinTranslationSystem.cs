using Crowdin.Api;
using Crowdin.Api.ProjectsGroups;
using Crowdin.Api.SourceFiles;
using Crowdin.Api.Translations;
using Getinge_Translation_Planner.DataModels;

namespace Getinge_Translation_Planner.Services;

public record TranslationFile(
    long Id,
    string Name,
    string? Title,
    string Type,
    long? DirectoryId);
public class CrowdinTranslationSystem : ITranslationSystem
{
    private readonly CrowdinApiClient _client;
    private readonly HttpClient _http;

    /// <summary>
    /// Initializes a new instance of the <see cref="CrowdinApiService"/> class.
    /// </summary>
    /// <param name="client">The Crowdin API client.</param>
    /// <param name="http">The HTTP client.</param>
    public CrowdinTranslationSystem(CrowdinApiClient client, HttpClient http)
    {
        _client = client;
        _http = http;
    }

    public async Task<IReadOnlyList<string>> GetTargetLanguagesAsync(long projectId)
    {
        var project = await _client.ProjectsGroups.GetProject<Project>(projectId);
        return project.TargetLanguageIds;
    }

    /// <summary>
    /// Gets a list of all projects in the Crowdin account.
    /// </summary>
    /// <returns>A list of <see cref="TranslationProject"/> records.</returns>
    public async Task<IReadOnlyList<TranslationProject>> GetProjectsAsync()
    {
        const int limit = 500;
        var projects = new List<TranslationProject>();

        for (int offset = 0; ; offset += limit)
        {
            var page = await _client.ProjectsGroups.ListProjects<ProjectBase>(limit: limit, offset: offset);
            projects.AddRange(page.Data.Select(p => new TranslationProject(p.Id, p.Name)));
            if (page.Data.Count < limit) break;
        }
        return projects;
    }

    /// <summary>
    /// Sends a source document to Crowdin for translation. It first uploads the document to Crowdin's storage, then attaches it to the project as a source file. The method returns the external file ID assigned by Crowdin.
    /// </summary>
    /// <param name="content"></param>
    /// <param name="fileName"></param>
    /// <param name="targetLanguages"></param>
    /// <param name="projectId"></param>
    /// <returns>The crowdin file ID</returns>
    public async Task<long> SendSourceDocumentAsync(long projectId, Stream content, string fileName, IEnumerable<string> targetLanguages)
    {
        var wanted = targetLanguages.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var all = await GetTargetLanguagesAsync(projectId);

        //if target languages are not in the project 
        var missing = wanted.Except(all, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Any())
        {
            throw new InvalidOperationException($"The following target languages are not in the project: {string.Join(", ", missing)}");
        }

        var storage = await _client.Storage.AddStorage(content, fileName);


        var file = await _client.SourceFiles.AddFile(projectId, new AddFileRequest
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
    /// <param name="projectId"></param>
    /// <returns>A list of status records.</returns>
    public async Task<IReadOnlyList<TranslationLanguageStatus>> GetStatusAsync(long externalFileId, long projectId)
    {
        var page = await _client.TranslationStatus.GetFileProgress(projectId, externalFileId, limit: 500);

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
    public async Task<Stream> DownloadTranslationAsync(long externalFileId, string languageId, long projectId)
    {
        // Crowdin builds the translated file and returns a short-lived download link.
        var build = await _client.Translations.BuildProjectFileTranslation(projectId, externalFileId,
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
    public Task DeleteAsync(long externalFileId, long projectId) =>
        _client.SourceFiles.DeleteFile(projectId, externalFileId);

    public async Task<IReadOnlyList<TranslationFile>> GetAllFilesAsync(long projectId)
    {
        const int limit = 500;
        var files = new List<TranslationFile>();

        for (int offset = 0; ; offset += limit)
        {
            var page = await _client.SourceFiles.ListFiles<FileCollectionResource>(
                projectId, limit: limit, offset: offset);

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

