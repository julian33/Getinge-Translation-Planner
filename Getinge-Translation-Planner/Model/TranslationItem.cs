using Getinge_Translation_Planner.Model;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace Getinge_Translation_Planner.Model;
public class TranslationItem
{
    public int ItemId { get; set; }
    public string ItemDescription { get; set; } = ""; 
    public User User { get; set; } = null!;
    public int UserId {get; set;} 
    public string Language { get; set; } = "";
    public string SourceLanguage { get; set; } = "";
    public int WordCount { get; set; }
    public string Version { get; set; } = "";
    public string FileName {get; set; } = "";
    public TranslationItemFile? File { get; set; }
}

public class TranslationItemFile
{
    public int ItemId { get; set; }
    public byte[] FileContent { get; set; } = [];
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
}

public enum TranslationStatus {Created, Pending, TranslationStarted, Finished, Failed}