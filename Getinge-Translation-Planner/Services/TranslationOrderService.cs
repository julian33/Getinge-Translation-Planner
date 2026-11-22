namespace Getinge_Translation_Planner.Services;

public class TranslationOrderService
{
    private readonly ITranslationSystem _translationSystem;

    public TranslationOrderService(ITranslationSystem translationSystem)
    {
        _translationSystem = translationSystem;
    }

    public async Task<(long fileId, int WordCount)> UploadAndCountAsync(Stream content, string fileName, string language, FolderId? folder )
    {
        var fileId = await _translationSystem.SendSourceDocumentAsync(content, fileName, [language], folder);

        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < deadline)
        {
            var status = await _translationSystem.GetStatusAsync(fileId);
            var words = status.FirstOrDefault(s => s.WordsTotal > 0)?.WordsTotal ?? 0;
            if (words > 0)
            {
                return (fileId, words);
            }
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        await _translationSystem.DeleteAsync(fileId);
        throw new InvalidOperationException("Failed to get word count from translation system within 30 seconds.");
    }

}