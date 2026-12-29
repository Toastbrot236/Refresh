using System.Diagnostics;
using JetBrains.Annotations;
using MongoDB.Bson;
using Refresh.Database.Query;
using Refresh.Database.Models.Activity;
using Refresh.Database.Models.Users;
using Refresh.Database.Models.Levels;

namespace Refresh.Database;

public partial class GameDatabaseContext // Activity
{
    internal IQueryable<Event> EventsIncluded => this.Events
        .Include(e => e.User)
        .Include(e => e.User.Statistics)
        .Include(e => e.ObjectLevel)
        .Include(e => e.ObjectLevel!.Statistics)
        .Include(e => e.ObjectLevel!.Publisher)
        .Include(e => e.ObjectLevel!.Publisher!.Statistics)
        .Include(e => e.ObjectUser)
        .Include(e => e.ObjectUser!.Statistics)
        .Include(e => e.ObjectPhoto)
        .Include(e => e.ObjectPhoto!.Level)
        .Include(e => e.ObjectPhoto!.Level!.Statistics)
        .Include(e => e.ObjectPhoto!.Level!.Publisher)
        .Include(e => e.ObjectPhoto!.Level!.Publisher!.Statistics)
        .Include(e => e.ObjectPhoto!.Publisher)
        .Include(e => e.ObjectPhoto!.Publisher.Statistics)
        .Include(e => e.ObjectPhoto!.Subjects)
        .ThenInclude(s => s.User)
        .Include(e => e.ObjectScore)
        .Include(e => e.ObjectScore!.Publisher)
        .Include(e => e.ObjectScore!.Publisher.Statistics)
        .Include(e => e.ObjectScore!.Level)
        .Include(e => e.ObjectScore!.Level.Statistics)
        .Include(e => e.ObjectScore!.Level.Publisher)
        .Include(e => e.ObjectScore!.Level.Publisher!.Statistics)
        .Include(e => e.ObjectScore!.Players)
        .ThenInclude(p => p.User);

    private IEnumerable<Event> GetEvents(ActivityQueryParameters parameters, List<ObjectId>? cachedHeartedUsers = null, List<ObjectId>? cachedFriends = null)
    {
        // Get these first if we're going to use them, so we can keep as much of the query server-side as possible,
        // while still only using our current DB connection.
        List<ObjectId> userFriends = cachedFriends 
            ?? (parameters.RequestingUser != null && parameters.ExcludeFriends
            ? this.GetUsersMutuals(parameters.RequestingUser).Select(m => m.UserId).ToList() 
            : []);

        List<ObjectId> userHearted = cachedHeartedUsers
            ?? (parameters.RequestingUser != null && parameters.ExcludeFavouriteUsers
            ? this.GetUsersFavouritedByUser(parameters.RequestingUser, 0, 300 /* should be enough */).Items.Select(m => m.UserId).ToList()
            : []);

        // DO NOT USE INCLUDE ON THIS QUERY
        // this will severely hurt performance as postgres will not use the index efficiently due to the joins
        IEnumerable<Event> query = this.EventsIncluded
            .Where(e => e.Timestamp < parameters.Timestamp && (parameters.EndTimestamp == null || e.Timestamp >= parameters.EndTimestamp));

        if (parameters is { ExcludeMyLevels: true, RequestingUser: not null })
        {
            //Filter the query to events which are either not level events, or were not done on levels published by the requesting user.
            query = query.Where(e => e.ObjectLevel == null || e.ObjectLevel.PublisherUserId != parameters.RequestingUser.UserId);
        }
        
        if (parameters is { ExcludeFriends: true, RequestingUser: not null })
        {
            // Filter the query to not include events done by friends
            query = query.Where(e => !userFriends.Contains(e.UserId));
        }

        if (parameters is { ExcludeFavouriteUsers: true, RequestingUser: not null })
        {
            // Filter the query to not include events done by hearted users
            query = query.Where(e => !userHearted.Contains(e.UserId));
        }

        if (parameters is { ExcludeMyself: true, RequestingUser: not null })
        {
            // Filter the query to not include events done by the requesting user
            query = query.Where(e => e.UserId != parameters.RequestingUser.UserId);  
        }

        // Newest event first
        return query.OrderByDescending(e => e.Timestamp);
    }

    private DatabaseActivityPage GetRecentActivity(IEnumerable<Event> eventQuery, ActivityQueryParameters parameters)
    {
        // step 1: gather event ids
        List<ObjectId> eventIds = eventQuery
            .OrderByDescending(e => e.Timestamp)
            .Select(e => e.EventId)
            .Skip(parameters.Skip)
            .Take(parameters.Count)
            .ToList();
        
        Debug.Assert(eventIds.Count <= 100);

        // step 2: separate query to contain JOINs
        // helps with performance
        List<Event> events = this.Events
            .Where(e => eventIds.Contains(e.EventId))
            .Include(e => e.User)
            .Include(e => e.User.Statistics)
            .AsEnumerable()
            .OrderByDescending(e => e.Timestamp)
            .ToList();

        DatabaseActivityPage page = new(this, events, parameters);

        return page;
    }
    
    [Pure]
    public DatabaseList<Event> GetGlobalRecentActivity(ActivityQueryParameters parameters)
    {
        return new DatabaseList<Event>(this.GetEvents(parameters), parameters.Skip, parameters.Count);
    }

    [Pure]
    public DatabaseActivityPage GetGlobalRecentActivityPage(ActivityQueryParameters parameters)
    {
        return this.GetRecentActivity(this.GetEvents(parameters), parameters);
    }
    
    // Returns "global" events, but the ones shown ingame, so not actually global.
    [Pure]
    public DatabaseActivityPage GetUserRecentActivity(ActivityQueryParameters parameters)
    {
        // Same as in GetEvents()
        List<ObjectId> userFriends = parameters.RequestingUser != null && parameters.ExcludeFriends
            ? this.GetUsersMutuals(parameters.RequestingUser).Select(m => m.UserId).ToList() : [];

        List<ObjectId> heartedUsers = parameters.RequestingUser != null && parameters.ExcludeFavouriteUsers
            ? this.GetUsersFavouritedByUser(parameters.RequestingUser, 0, 300 /* should be enough */).Items.Select(m => m.UserId).ToList() : [];

        IEnumerable<Event> query = this.GetEvents(parameters, heartedUsers, userFriends);

        // If requesting user is signed in, filter out everything unrelated to the user (otherwise they would've used GetGlobalRecentActivityPage),
        // that being news, everything done on/by the user themselves, their hearted users, their friends, and everything regarding their published levels.
        // Filters for those are already applied in GetEvents()
        if (parameters.RequestingUser != null)
        {
            query = query.Where(e =>
                e.UserId == parameters.RequestingUser.UserId ||
                (e.ObjectUserId != null && e.ObjectUserId == parameters.RequestingUser.UserId) ||

                heartedUsers.Contains(e.UserId) ||
                (e.ObjectUserId != null && heartedUsers.Contains(e.ObjectUserId.Value)) ||

                userFriends.Contains(e.UserId) ||
                (e.ObjectUserId != null && userFriends.Contains(e.ObjectUserId.Value)) ||

                (e.ObjectLevel?.PublisherUserId != null && e.ObjectLevel.PublisherUserId == parameters.RequestingUser.UserId) ||

                e.EventType == EventType.LevelTeamPick ||
                e.EventType == EventType.UserFirstLogin
            );
        }

        return GetRecentActivity(query, parameters);
    }

    [Pure]
    public DatabaseActivityPage GetRecentActivityForLevel(
        GameLevel level, 
        ActivityQueryParameters parameters
    )
    {
        IEnumerable<Event> events = this.GetEvents(parameters)
            .Where(e => e.ObjectLevelId == level.LevelId);

        return GetRecentActivity(events, parameters);
    }
    
    [Pure]
    public DatabaseActivityPage GetRecentActivityFromUser(GameUser targetUser, ActivityQueryParameters parameters)
    {
        IEnumerable<Event> events = this.GetEvents(parameters)
            .Where(e => e.UserId == targetUser.UserId);
        
        return GetRecentActivity(events, parameters);
    }

    public int GetTotalEventCount() => this.Events.Count();

    public int GetTotalEventsByUserForDataType(GameUser user, EventDataType dataType) 
        => this.Events.Count(e => e.UserId == user.UserId && e.StoredDataType == dataType);
}
