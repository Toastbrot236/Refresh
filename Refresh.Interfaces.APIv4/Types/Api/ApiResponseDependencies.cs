using Refresh.Interfaces.APIv4.Types.Data.Response;
using Refresh.Interfaces.APIv4.Types.Data.Response.Levels;
using Refresh.Interfaces.APIv4.Types.Data.Response.Photos;
using Refresh.Interfaces.APIv4.Types.Data.Response.Users;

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

    public static ApiResponseDependencies? FromContext(ApiSerializationContext? context)
    {
        if (context == null || !context.ShouldSerialize) return null;

        return new()
        {
            Levels = context.Levels.Count <= 0 ? null : context.Levels.Values.ToList(),
            Users = context.Users.Count <= 0 ? null : context.Users.Values.ToList(),
            ExtendedUsers = context.ExtendedUsers.Count <= 0 ? null : context.ExtendedUsers.Values.ToList(),
            Photos = context.Photos.Count <= 0 ? null : context.Photos.Values.ToList(),
        };
    }
}