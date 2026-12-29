using AttribDoc.Attributes;
using Bunkum.Core;
using Bunkum.Core.Endpoints;
using Bunkum.Core.Storage;
using Refresh.Common.Time;
using Refresh.Core.Configuration;
using Refresh.Core.RateLimits.EndpointRateLimiting;
using Refresh.Core.Types.Data;
using Refresh.Database;
using Refresh.Database.Models.Activity;
using Refresh.Database.Models.Levels;
using Refresh.Database.Models.Users;
using Refresh.Database.Query;
using Refresh.Interfaces.APIv3.Documentation.Attributes;
using Refresh.Interfaces.APIv3.Documentation.Descriptions;
using Refresh.Interfaces.APIv3.Endpoints.ApiTypes;
using Refresh.Interfaces.APIv3.Endpoints.ApiTypes.Errors;
using Refresh.Interfaces.APIv3.Endpoints.DataTypes.Response.Activity;

namespace Refresh.Interfaces.APIv3.Endpoints;

public class ActivityApiEndpoints : EndpointGroup
{
    // TODO: this api really needs improvement
    // it's recent activity so i'm lazy
    [ApiV3Endpoint("activity"), Authentication(false)]
    [DocUsesPageData, DocSummary("Fetch a list of recent happenings on the server.")]
    [DocQueryParam("timestamp", SharedParamDescriptions.ActivityStartTimestampParam)]
    [DocQueryParam("endTimestamp", SharedParamDescriptions.ActivityEndTimestampParam)]
    [DocError(typeof(ApiValidationError), ApiValidationError.NumberParseErrorWhen)]
    [EndpointRateLimit(EndpointBucketId.ApiGetActivityPage)]
    public ApiResponse<ApiActivityPageResponse> GetRecentActivity(RequestContext context, GameServerConfig config, GameDatabaseContext database,
        GameUser? user, IDataStore dataStore, DataContext dataContext, IDateTimeProvider timeProvider)
    {
        if (!config.PermitShowingOnlineUsers)
            return ApiActivityPageResponse.Empty;

        ActivityQueryParameters? parameters = ActivityQueryParameters.FromRequest(context, timeProvider, user);
        if (parameters == null) return ApiValidationError.NumberParseError;

        DatabaseActivityPage page = database.GetGlobalRecentActivityPage(parameters.Value);
        return ApiActivityPageResponse.FromOld(page, dataContext);
    }
    
    [ApiV3Endpoint("levels/id/{id}/activity"), Authentication(false)]
    [DocUsesPageData, DocSummary("Fetch a list of recent happenings for a particular level")]
    [DocQueryParam("timestamp", SharedParamDescriptions.ActivityStartTimestampParam)]
    [DocQueryParam("endTimestamp", SharedParamDescriptions.ActivityEndTimestampParam)]
    [DocError(typeof(ApiNotFoundError), ApiNotFoundError.LevelMissingErrorWhen)]
    [DocError(typeof(ApiValidationError), ApiValidationError.NumberParseErrorWhen)]
    [EndpointRateLimit(EndpointBucketId.ApiGetActivityPage)]
    public ApiResponse<ApiActivityPageResponse> GetRecentActivityForLevel(RequestContext context,
        GameServerConfig config, GameDatabaseContext database, IDataStore dataStore, GameUser? user,
        [DocSummary("The ID of the level")] int id, DataContext dataContext, IDateTimeProvider timeProvider)
    {
        if (!config.PermitShowingOnlineUsers)
            return ApiActivityPageResponse.Empty;

        GameLevel? level = database.GetLevelById(id);
        if (level == null) return ApiNotFoundError.LevelMissingError;

        ActivityQueryParameters? parameters = ActivityQueryParameters.FromRequest(context, timeProvider, user);
        if (parameters == null) return ApiValidationError.NumberParseError;

        DatabaseActivityPage page = database.GetRecentActivityForLevel(level, parameters.Value);
        return ApiActivityPageResponse.FromOld(page, dataContext);
    }
    
    [ApiV3Endpoint("users/uuid/{uuid}/activity")]
    [ApiV3Endpoint("users/name/{username}/activity")]
    [ApiV3Endpoint("users/username/{username}/activity")]
    [Authentication(false)]
    [DocUsesPageData, DocSummary("Fetch a list of recent happenings for a particular user")]
    [DocQueryParam("timestamp", SharedParamDescriptions.ActivityStartTimestampParam)]
    [DocQueryParam("endTimestamp", SharedParamDescriptions.ActivityEndTimestampParam)]
    [DocError(typeof(ApiNotFoundError), ApiNotFoundError.UserMissingErrorWhen)]
    [DocError(typeof(ApiValidationError), ApiValidationError.NumberParseErrorWhen)]
    [EndpointRateLimit(EndpointBucketId.ApiGetActivityPage)]
    public ApiResponse<ApiActivityPageResponse> GetRecentActivityForUser(RequestContext context,
        GameServerConfig config, GameDatabaseContext database, DataContext dataContext,
        string? uuid, string? username, IDateTimeProvider timeProvider, GameUser? user)
    {
        if (!config.PermitShowingOnlineUsers)
            return ApiActivityPageResponse.Empty;
        
        GameUser? targetUser = database.GetUserByUuidOrUsername(uuid, username);
        if (targetUser == null) return ApiNotFoundError.UserMissingError;

        ActivityQueryParameters? parameters = ActivityQueryParameters.FromRequest(context, timeProvider, user);
        if (parameters == null) return ApiValidationError.NumberParseError;

        DatabaseActivityPage page = database.GetRecentActivityFromUser(targetUser, parameters.Value);
        return ApiActivityPageResponse.FromOld(page, dataContext);
    }
}