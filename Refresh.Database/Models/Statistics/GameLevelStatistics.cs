using Refresh.Database.Models.Levels;

namespace Refresh.Database.Models.Statistics;

public class GameLevelStatistics
{
    
    [Required, Key] public int LevelId { get; set; }
    public DateTimeOffset? RecalculateAt { get; set; } = null;
    public int Version { get; set; } = GameDatabaseContext.LevelStatisticsVersion;

    public int FavouriteCount { get; set; }
    public int FavouriteCountExcludingPublisher { get; set; }
    public int PlayCount { get; set; }
    public int UniquePlayCount { get; set; }
    public int UniquePlayCountExcludingPublisher { get; set; }
    public int CompletionCount { get; set; }
    public int ReviewCount { get; set; }
    public int CommentCount { get; set; }
    public int PhotoInLevelCount { get; set; }
    public int PhotoByPublisherCount { get; set; }
    public int ParentPlaylistCount { get; set; }
    public int YayCount { get; set; }
    public int YayCountExcludingPublisher { get; set; }
    public int BooCount { get; set; }
    public int BooCountExcludingPublisher { get; set; }
    public int NeutralCount { get; set; }
    public int NeutralCountExcludingPublisher { get; set; }
    public int Karma { get; set; }

    public List<Label> RecurringLabels { get; set; } = [];
    public List<Tag> Tags { get; set; } = [];

    // TODO this isn't great, remove once we finally deprecate APIv3 and its GameLevelResponse.SkillRewards attribute
    [Column(TypeName = "jsonb"), Required]
    public string? SkillRewards { get; set; }
}