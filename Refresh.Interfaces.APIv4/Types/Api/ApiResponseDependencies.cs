using Refresh.Interfaces.APIv3.Endpoints.DataTypes;

namespace Refresh.Interfaces.APIv4.Types.Api;

/// <summary>
/// Holds response objects for various entities referenced in the response for deduplication purposes.
/// Good for reducing response size, and some other things.
/// </summary>
[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiResponseDependencies : IApiResponse
{
    public List<ApiGameLevelResponse>? Levels;
    public List<ApiGameUserResponse>? Users;
    public List<ApiExtendedGameUserResponse>? ExtendedUsers;
    public List<ApiGamePhotoResponse>? Photos;
    public List<ApiGameLevelScoreResponse>? LevelScores;
}