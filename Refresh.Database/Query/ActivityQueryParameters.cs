using Bunkum.Core;
using Refresh.Common.Time;
using Refresh.Database.Models.Users;

namespace Refresh.Database.Query;

public struct ActivityQueryParameters
{
    public int Count = 20;
    public int Skip = 0;
    public DateTimeOffset Timestamp;
    public DateTimeOffset? EndTimestamp;
    
    public bool ExcludeMyLevels = false;
    public bool ExcludeFriends = false;
    public bool ExcludeFavouriteUsers = false;
    public bool ExcludeMyself = false;

    public GameUser? RequestingUser = null;

    public ActivityQueryParameters()
    {}

    public static ActivityQueryParameters? FromRequest(RequestContext context, IDateTimeProvider timeProvider, GameUser? requestingUser)
    {
        (int skip, int count) = context.GetPageData();

        string? startTimestampStr = context.QueryString["timestamp"];
        string? endTimestampStr = context.QueryString["endTimestamp"];

        DateTimeOffset now = timeProvider.Now;
        DateTimeOffset startTimestamp = now;
        DateTimeOffset? endTimestamp = null; // If unspecified, just get Count number of entities, regardless of when they happened

        if (context.IsGame() && startTimestampStr == null)
        {
            return null; // Game must specify start timestamp, it doesn't specify pagination data
        }

        // If timestamps are specified but unparseable, return BadRequest
        if (startTimestampStr != null)
        {
            if (!long.TryParse(startTimestampStr, out long startTimestampNum))
                return null;

            startTimestamp = DateTimeOffset.FromUnixTimeMilliseconds(startTimestampNum);
        }

        if (endTimestamp != null)
        {
            if (!long.TryParse(endTimestampStr, out long endTimestampNum))
                return null;

            endTimestamp = DateTimeOffset.FromUnixTimeMilliseconds(endTimestampNum);
        }

        return new()
        {
            ExcludeMyLevels = bool.Parse(context.QueryString["excludeMyLevels"] ?? "false"),
            ExcludeFriends = bool.Parse(context.QueryString["excludeFriends"] ?? "false"),
            ExcludeFavouriteUsers = bool.Parse(context.QueryString["excludeFavouriteUsers"] ?? "false"),
            ExcludeMyself = bool.Parse(context.QueryString["excludeMyself"] ?? "false"),
            Count = Math.Min(count, 50), // For now, only allow 50 max until we optimize activity fetching more
            Skip = skip,
            Timestamp = startTimestamp,
            EndTimestamp = endTimestamp,
            RequestingUser = requestingUser,
        };
    }
}