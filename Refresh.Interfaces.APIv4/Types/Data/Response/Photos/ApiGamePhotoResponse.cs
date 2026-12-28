using MongoDB.Bson;
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Photos;
using Refresh.Interfaces.APIv4.Types.Api;

namespace Refresh.Interfaces.APIv4.Types.Data.Response.Photos;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGamePhotoResponse : IApiResponse, IApiConvertableFrom<ApiGamePhotoResponse, GamePhoto>
{
    public required int PhotoId { get; set; }
    public required long TakenAt { get; set; }
    public required long PublishedAt { get; set; }
    
    public required string PublisherId { get; set; }
    public required int? LevelId { get; set; }
    
    public required string OriginalLevelName { get; set; }
    public required string OriginalSlotType { get; set; }
    public required int OriginalSlotId { get; set; }
    
    public required string SmallHash { get; set; }
    public required string MediumHash { get; set; }
    public required string LargeHash { get; set; }
    public required string PlanHash { get; set; }
    
    public required IEnumerable<ApiGamePhotoSubjectResponse> Subjects { get; set; }
    
    public static ApiGamePhotoResponse? FromOld(GamePhoto? old, DataContext dataContext, ApiSerializationContext serializationContext)
    {
        if (old == null) return null;

        serializationContext.AddLevel(old.Level, dataContext);
        serializationContext.AddUser(old.Publisher, dataContext);

        return new ApiGamePhotoResponse
        {
            PhotoId = old.PhotoId,
            TakenAt = old.TakenAt.ToUnixTimeMilliseconds(),
            PublishedAt = old.PublishedAt.ToUnixTimeMilliseconds(),

            PublisherId = old.PublisherId.ToString(),
            LevelId = old.LevelId,

            OriginalLevelName = old.OriginalLevelName,
            OriginalSlotType = old.LevelType,
            OriginalSlotId = old.OriginalLevelId,

            SmallHash = old.SmallAsset.IsPSP ? $"psp/{old.SmallAsset.AssetHash}" : old.SmallAsset.AssetHash,
            MediumHash = old.MediumAsset.IsPSP ? $"psp/{old.MediumAsset.AssetHash}" : old.MediumAsset.AssetHash,
            LargeHash = old.LargeAsset.IsPSP ? $"psp/{old.LargeAsset.AssetHash}" : old.LargeAsset.AssetHash,
            PlanHash = old.PlanHash,

            Subjects = ApiGamePhotoSubjectResponse.FromOldList(old.Subjects, dataContext, serializationContext),
        };
    }

    public static IEnumerable<ApiGamePhotoResponse> FromOldList(IEnumerable<GamePhoto> oldList, DataContext dataContext, ApiSerializationContext serializationContext)
        => oldList.Select(old => FromOld(old, dataContext, serializationContext)!);
}