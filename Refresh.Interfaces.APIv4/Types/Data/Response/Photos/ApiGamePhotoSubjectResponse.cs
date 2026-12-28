using MongoDB.Bson;
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Photos;
using Refresh.Interfaces.APIv4.Types.Api;

namespace Refresh.Interfaces.APIv4.Types.Data.Response.Photos;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGamePhotoSubjectResponse : IApiResponse, IApiConvertableFrom<ApiGamePhotoSubjectResponse, GamePhotoSubject>
{
    public required ObjectId? UserId { get; set; }
    public required string DisplayName { get; set; }
    public required IEnumerable<float> Bounds { get; set; }

    public static ApiGamePhotoSubjectResponse? FromOld(GamePhotoSubject? old, DataContext dataContext, ApiSerializationContext serializationContext)
    {
        if (old == null) return null;

        serializationContext.AddUser(old.User, dataContext);

        return new ApiGamePhotoSubjectResponse
        {
            UserId = old.UserId,
            DisplayName = old.DisplayName,
            Bounds = old.Bounds,
        };
    }

    public static IEnumerable<ApiGamePhotoSubjectResponse> FromOldList(IEnumerable<GamePhotoSubject> oldList, DataContext dataContext, ApiSerializationContext serializationContext)
        => oldList.Select(old => FromOld(old, dataContext, serializationContext)!);
}