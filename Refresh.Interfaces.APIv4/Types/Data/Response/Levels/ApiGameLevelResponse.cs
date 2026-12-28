using System.Diagnostics;
using MongoDB.Bson;
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Authentication;
using Refresh.Database.Models.Levels;
using Refresh.Interfaces.APIv4.Helpers;
using Refresh.Interfaces.APIv4.Types.Api;
using Refresh.Interfaces.APIv4.Types.Data.Response.Misc;

namespace Refresh.Interfaces.APIv4.Types.Data.Response.Levels;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGameLevelResponse : IApiResponse, IApiConvertableFrom<ApiGameLevelResponse, GameLevel>
{
    public required int LevelId { get; set; }
    public required string? PublisherId { get; set; }
    public required bool IsReUpload { get; set; }
    public required bool IsModded { get; set; }
    public required string? OriginalPublisher { get; set; }

    public required bool IsAdventure { get; set; }
    public required string Title { get; set; }
    public required string IconHash { get; set; }
    public required string Description { get; set; }
    public required ApiGameLocationResponse Location { get; set; }
    
    public required string RootLevelHash { get; set; }
    public TokenGame GameVersion { get; set; }
    
    public required long PublishedAt { get; set; }
    public required long UpdatedAt { get; set; }
    
    public required int MinPlayers { get; set; }
    public required int MaxPlayers { get; set; }
    public required bool EnforceMinMaxPlayers { get; set; }
    public required bool SameScreenGame { get; set; }
    
    public required bool IsTeamPicked { get; set; }
    public required long? TeamPickedAt { get; set; }
    public required GameLevelType LevelType { get; set; }
    public required int StoryLevelId { get; set; }
    public required float CoolScore { get; set; }

    public required bool IsLocked { get; set; }
    public required bool IsSubLevel { get; set; }
    public required bool IsCopyable { get; set; }

    public required ApiGameLevelStatisticsResponse? Statistics { get; set; }
    public required ApiGameLevelOwnRelationsResponse? OwnRelations { get; set; }

    public static ApiGameLevelResponse? FromOld(GameLevel? level, DataContext dataContext, ApiSerializationContext serializationContext)
    {
        if (level == null) return null;

        serializationContext.AddUser(level.Publisher, dataContext);

        return new ApiGameLevelResponse
        {
            LevelId = level.LevelId,
            PublisherId = level.PublisherUserId?.ToString(),
            IsReUpload = level.IsReUpload,
            IsModded = level.IsModded,
            OriginalPublisher = level.OriginalPublisher,

            IsAdventure = level.IsAdventure,
            Title = level.Title,
            IconHash = AssetHelper.GetHashFromTokenGame(level.IconHash, level.GameVersion),
            Description = level.Description,
            Location = ApiGameLocationResponse.FromLocation(level.LocationX, level.LocationY)!,

            RootLevelHash = level.RootResource,
            GameVersion = level.GameVersion,
            PublishedAt = level.PublishDate.ToUnixTimeMilliseconds(),
            UpdatedAt = level.UpdateDate.ToUnixTimeMilliseconds(),
    
            MinPlayers = level.MinPlayers,
            MaxPlayers = level.MaxPlayers,
            EnforceMinMaxPlayers = level.EnforceMinMaxPlayers,
            SameScreenGame = level.SameScreenGame,

            IsTeamPicked = level.TeamPicked,
            TeamPickedAt = level.DateTeamPicked?.ToUnixTimeMilliseconds(),
            LevelType = level.LevelType,
            StoryLevelId = level.StoryId,
            CoolScore = level.CoolRating,

            IsLocked = level.IsLocked,
            IsSubLevel = level.IsSubLevel,
            IsCopyable = level.IsCopyable,

            Statistics = ApiGameLevelStatisticsResponse.FromOld(level, dataContext),
            OwnRelations = ApiGameLevelOwnRelationsResponse.FromOld(level, dataContext),
        };
    }

    public static IEnumerable<ApiGameLevelResponse> FromOldList(IEnumerable<GameLevel> oldList, DataContext dataContext, ApiSerializationContext serializationContext)
        => oldList.Select(old => FromOld(old, dataContext, serializationContext)!);
}