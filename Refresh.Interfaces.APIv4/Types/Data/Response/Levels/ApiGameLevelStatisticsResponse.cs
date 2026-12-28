using System.Diagnostics;
using Refresh.Core.Types.Data;
using Refresh.Core.Types.Relations;
using Refresh.Database.Models.Comments;
using Refresh.Database.Models.Levels;

namespace Refresh.Interfaces.APIv4.Types.Data.Response.Levels;

[JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
public class ApiGameLevelStatisticsResponse : IApiResponse
{
    public required int YayRatings { get; set; }
    public required int BooRatings { get; set; }
    public required int Hearts { get; set; }
    public required int TotalPhotos { get; set; }
    public required int LevelComments { get; set; }
    public required int Reviews { get; set; }

    public static ApiGameLevelStatisticsResponse FromOld(GameLevel level, DataContext dataContext)
    {
        if(level.Statistics == null)
            dataContext.Database.RecalculateLevelStatistics(level);
        
        Debug.Assert(level.Statistics != null);

        return new()
        {
            YayRatings = level.Statistics.YayCount,
            BooRatings = level.Statistics.BooCount,
            Hearts = level.Statistics.FavouriteCount,
            TotalPhotos = level.Statistics.PhotoInLevelCount,
            LevelComments = level.Statistics.CommentCount,
            Reviews = level.Statistics.ReviewCount,
        };
    }
}
