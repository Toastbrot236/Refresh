using JetBrains.Annotations;
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Users;
using Refresh.Interfaces.APIv4.Types.Api;
using Refresh.Interfaces.APIv4.Types.Data.Response.Misc;

namespace Refresh.Interfaces.APIv4.Types.Data.Response.Users;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGameUserResponse : IApiResponse, IApiConvertableFrom<ApiGameUserResponse, GameUser>
{
    public required string UserId { get; set; }
    public required string Username { get; set; }
    public required string Description { get; set; }

    public required string IconHash { get; set; }
    public required string VitaIconHash { get; set; }
    public required string BetaIconHash { get; set; }

    public required string YayFaceHash { get; set; }
    public required string BooFaceHash { get; set; }
    public required string MehFaceHash { get; set; }

    public required ApiGameLocationResponse Location { get; set; }
    public required long JoinedAt { get; set; }
    public required long LastLoginAt { get; set; }
    public required string Role { get; set; }
    
    public required ApiGameUserStatisticsResponse Statistics { get; set; }
    public required ApiGameUserOwnRelationsResponse? OwnRelations { get; set; }

    [ContractAnnotation("null => null; notnull => notnull")]
    public static ApiGameUserResponse? FromOld(GameUser? user, DataContext dataContext, ApiSerializationContext serializationContext)
    {
        if (user == null) return null;
        
        return new ApiGameUserResponse
        {
            UserId = user.UserId.ToString(),
            Username = user.Username,
            Description = user.Description,

            // No need to convert here, image download endpoint will take care of it
            IconHash = user.IconHash,
            VitaIconHash = user.VitaIconHash,
            BetaIconHash = user.BetaIconHash,

            YayFaceHash = user.YayFaceHash,
            BooFaceHash = user.BooFaceHash,
            MehFaceHash = user.MehFaceHash,

            Location = ApiGameLocationResponse.FromLocation(user.LocationX, user.LocationY),
            JoinedAt = user.JoinDate.ToUnixTimeMilliseconds(),
            LastLoginAt = user.LastLoginDate.ToUnixTimeMilliseconds(),
            Role = user.Role.ToString(),

            Statistics = ApiGameUserStatisticsResponse.FromOld(user, dataContext)!,
            OwnRelations = ApiGameUserOwnRelationsResponse.FromOld(user, dataContext),
        };
    }

    public static IEnumerable<ApiGameUserResponse> FromOldList(IEnumerable<GameUser> oldList, DataContext dataContext, ApiSerializationContext serializationContext)
        => oldList.Select(old => FromOld(old, dataContext, serializationContext)!);
}