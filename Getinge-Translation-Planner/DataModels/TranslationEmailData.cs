using Org.BouncyCastle.Ocsp;

namespace Getinge_Translation_Planner.DataModels;
public class TranslationEmailData
{
    public required string Username { get; init; }
    public required string ReceiverEmail { get; init; }
    public required string DocumentName { get; init; }
    public required string CrowdinDocumentLink { get; init; }
    public required string TranslationDate { get; init; }
}