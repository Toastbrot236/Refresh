namespace Refresh.Database.Models.Statistics;

public class GameAssetStatistics
{
    [Required, Key] public string AssetHash { get; set; } = null!;
    public DateTimeOffset? RecalculateAt { get; set; } = null;
    public int Version { get; set; } = GameDatabaseContext.AssetStatisticsVersion;

    public List<string> DependencyAssetHashes { get; set; } = [];
    public List<string> DependentAssetHashes { get; set; } = [];
    public int TotalSizeInBytes { get; set; }

    // TODO dirty updating without spending a million DB calls and without too overcomplicated code
    /*
    public int DependentLevelCount { get; set; }
    public int DependentLevelRevisionCount { get; set; }
    public int DependentUserCount { get; set; }
    public int DependentPlaylistCount { get; set; }
    public int DependentPhotoCount { get; set; }
    public int DependentChallengeScoreCount { get; set; }
    public int DependentGriefReportCount { get; set; }

    public int TotalDependentCount => this.DependentAssetHashes.Count
        + this.DependentLevelCount
        + this.DependentLevelRevisionCount
        + this.DependentUserCount
        + this.DependentPlaylistCount
        + this.DependentPhotoCount
        + this.DependentChallengeScoreCount
        + this.DependentGriefReportCount;
    
    */
}