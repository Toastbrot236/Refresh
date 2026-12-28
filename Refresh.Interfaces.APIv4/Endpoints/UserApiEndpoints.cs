using AttribDoc.Attributes;
using Bunkum.Core;
using Bunkum.Core.Endpoints;
using Bunkum.Core.Storage;
using Bunkum.Protocols.Http;
using Refresh.Common.Constants;
using Refresh.Core.Authentication.Permission;
using Refresh.Core.Configuration;
using Refresh.Core.RateLimits.EndpointRateLimiting;
using Refresh.Core.Services;
using Refresh.Core.Importing;
using Refresh.Core.Types.Assets.Validation;
using Refresh.Core.Helpers;
using Refresh.Core.Types.Data;
using Refresh.Database;
using Refresh.Database.Models.Authentication;
using Refresh.Database.Models.Pins;
using Refresh.Database.Models.Users;
using Refresh.Interfaces.APIv3.Documentation.Descriptions;
using Refresh.Interfaces.APIv3.Endpoints.ApiTypes;
using Refresh.Interfaces.APIv3.Endpoints.ApiTypes.Errors;
using Refresh.Interfaces.APIv3.Endpoints.DataTypes.Request;
using Refresh.Interfaces.APIv3.Endpoints.DataTypes.Response.Users;
using Refresh.Interfaces.APIv3.Extensions;

namespace Refresh.Interfaces.APIv4.Endpoints;

public class UserApiEndpoints : EndpointGroup
{
    [ApiV4Endpoint("users/uuid/{uuid}")]
    [ApiV4Endpoint("users/name/{username}")]
    [ApiV4Endpoint("users/username/{username}")]
    [Authentication(false)]
    [EndpointRateLimit(EndpointBucketId.ApiGetSingleUser)]
    public ApiResponse<ApiGameUserResponse> GetUser(RequestContext context, GameDatabaseContext database,
        string? uuid, string? username, DataContext dataContext)
    {
        // Allow case-insensitive lookup for this endpoint specifically
        GameUser? user = database.GetUserByUuidOrUsername(uuid, username, false);
        if(user == null) return ApiNotFoundError.UserMissingError;
        
        return ApiGameUserResponse.FromOld(user, dataContext);
    }
    
    [ApiV4Endpoint("users/me"), MinimumRole(GameUserRole.Restricted)]
    [EndpointRateLimit(EndpointBucketId.ApiGetOwnUser)]
    public ApiResponse<ApiExtendedGameUserResponse> GetMyUser(RequestContext context, GameUser? user,
        GameDatabaseContext database, IDataStore dataStore, DataContext dataContext)
    {
        if (user == null) return ApiAuthenticationError.NotAuthenticated;
        return ApiExtendedGameUserResponse.FromOld(user, dataContext);
    }
}