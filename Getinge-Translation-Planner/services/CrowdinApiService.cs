using Crowdin.Api;
using Crowdin.Api.SourceFiles;
using Crowdin.Api.Translations;


namespace Getinge_Translation_Planner.services;

public class CrowdinApiService 
{
    private readonly CrowdinApiClient _client;
    private readonly int _projectId;

    public CrowdinApiService(CrowdinApiClient client, IConfiguration config)
    {
        _client = client;
        _projectId = int.Parse(config["Crowdin:ProjectId"]!);
    }

}