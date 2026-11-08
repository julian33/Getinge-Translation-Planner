using Gettinge_Translation_Planner.Model;
using Microsoft.Extensions.Configuration.UserSecrets;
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
}

public class TranslationTask
{
    public TranslationItem TranslationItem {get; set;} = null!;
    public int ItemId { get; set; }
    public User User { get; set; } = null!;  
    public int UserId {get; set;} 
    public DateTime PostTime { get; set; }
    public DateTime Deadline { get; set; }
}