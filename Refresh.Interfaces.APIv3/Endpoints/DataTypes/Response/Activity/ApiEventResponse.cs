using Refresh.Core.Types.Data;
using Refresh.Database.Models.Activity;

namespace Refresh.Interfaces.APIv3.Endpoints.DataTypes.Response.Activity;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiEventResponse : IApiResponse, IDataConvertableFrom<ApiEventResponse, Event>
{
    public required string EventId { get; set; }
    public required int EventType { get; set; }
    public required string UserId { get; set; }
    public required DateTimeOffset OccurredAt { get; set; }
    public required EventDataType StoredDataType { get; set; }
    public required int? StoredSequentialId { get; set; }
    public required string? StoredObjectId { get; set; }
    
    public static ApiEventResponse? FromOld(Event? old, DataContext dataContext)
    {
        if (old == null) return null;

        // To not break compatibility
        EventDataType dataType = old.ObjectLevelId != null ? EventDataType.Level
        : old.ObjectUserId != null ? EventDataType.User
        : old.ObjectPhotoId != null ? EventDataType.Photo
        : old.ObjectScoreId != null ? EventDataType.Score
        : throw new InvalidDataException($"Unknown EventDataType for event {old.EventId}, type {old.EventType}, created by {old.User}!");

        return new ApiEventResponse
        {
            EventId = old.EventId.ToString()!,
            EventType = (int)old.EventType,
            UserId = old.User.UserId.ToString()!,
            OccurredAt = old.Timestamp,
            StoredDataType = dataType,
            StoredSequentialId = old.ObjectLevelId ?? old.ObjectPhotoId,
            StoredObjectId = old.ObjectUserId?.ToString() ?? old.ObjectScoreId.ToString(),
        };
    }

    public static IEnumerable<ApiEventResponse> FromOldList(IEnumerable<Event> oldList, DataContext dataContext) => oldList.Select(old => FromOld(old, dataContext)).ToList()!;
}