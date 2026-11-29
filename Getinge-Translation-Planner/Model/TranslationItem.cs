using Getinge_Translation_Planner.Model;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace Getinge_Translation_Planner.Model;

public class TranslationItem
{
    public int ItemId { get; set; }
    public string ItemDescription { get; set; } = ""; 
    public User? User { get; set; } = null!;
    public int? UserId {get; set;} 
    public string Language { get; set; } = "";
    public string SourceLanguage { get; set; } = "";
    public int WordCount { get; set; }
    public long? ExternalProjectId { get; set; } // Crowdin project id, som tilhører project som dokumentet er sendt til. Sættes når dokumentet er sendt til Crowdin
    public string Version { get; set; } = "";
}

public class TranslationTask
{
    public TranslationItem TranslationItem {get; set;} = null!;
    public int ItemId { get; set; }
    public User User { get; set; } = null!;  
    public int UserId {get; set;} 
    public DateTime PostTime { get; set; }
    public DateTime Deadline { get; set; }
    public TranslationStatus Status {get; set;} = TranslationStatus.Created;
    public long? ExternalFileId { get; set; }   // sættes når dokumentet er sendt til Crowdin

    public long? ExternalProjectId { get; set; } // Crowdin project id, som tilhører project som dokumentet er sendt til. Sættes når dokumentet er sendt til Crowdin
}

// De uger hvor Coordinator har ændret noget
public class WeeklyQuota
{
    public DateOnly WeekStart { get; set; }
    public int MaxWords { get; set; }
}

// Hvad en uge har, hvis der ikke er en WeeklyQuota for ugen - standardværdi
public class QuotaSetting
{
    public int QuotaSettingId { get; set; }
    public int DefaultMaxWords { get; set; } // Findes der en weeklyQuota række for ugen bruger vi MaxWords, ellers falder man tilbage på DefaultMaxWords
}

public enum TranslationStatus {Created, Pending, TranslationStarted, Finished, Failed}
