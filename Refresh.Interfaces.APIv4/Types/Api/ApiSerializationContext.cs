using MongoDB.Bson;
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Levels;
using Refresh.Database.Models.Photos;
using Refresh.Database.Models.Users;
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
public class ApiSerializationContext : IApiResponse
{
    public Dictionary<int, ApiGameLevelResponse> Levels { get; } = [];
    public Dictionary<ObjectId, ApiGameUserResponse> Users { get; } = [];
    public Dictionary<ObjectId, ApiExtendedGameUserResponse> ExtendedUsers { get; } = [];
    public Dictionary<int, ApiGamePhotoResponse> Photos { get; } = [];
    public bool ShouldSerialize { get; set; } = false;

    public void AddLevel(GameLevel? level, DataContext dataContext)
    {
        if (level == null || this.Levels.ContainsKey(level.LevelId)) return;

        this.ShouldSerialize = true;
        this.Levels.Add(level.LevelId, ApiGameLevelResponse.FromOld(level, dataContext, this)!);
    }

    public void AddUser(GameUser? user, DataContext dataContext)
    {
        if (user == null || this.Users.ContainsKey(user.UserId)) return;

        this.ShouldSerialize = true;
        this.Users.Add(user.UserId, ApiGameUserResponse.FromOld(user, dataContext, this)!);
    }

    public void AddExtendedUser(GameUser? user, DataContext dataContext)
    {
        if (user == null || this.ExtendedUsers.ContainsKey(user.UserId)) return;

        this.ShouldSerialize = true;
        this.ExtendedUsers.Add(user.UserId, ApiExtendedGameUserResponse.FromOld(user, dataContext, this)!);
    }

    public void AddPhoto(GamePhoto? photo, DataContext dataContext)
    {
        if (photo == null || this.Photos.ContainsKey(photo.PhotoId)) return;

        this.ShouldSerialize = true;
        this.Photos.Add(photo.PhotoId, ApiGamePhotoResponse.FromOld(photo, dataContext, this)!);
    }
}