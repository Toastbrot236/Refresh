using System.Collections.Frozen;
using System.Reflection;
using Bunkum.Core;
using Bunkum.Core.Responses;
using Bunkum.Core.Services;
using Bunkum.Listener.Protocol;
using NotEnoughLogs;
using Refresh.Core.Configuration;
using Refresh.Core.Types.Data;
using Refresh.Core.Types.Matching;
using Refresh.Core.Types.Matching.MatchMethods;
using Refresh.Core.Types.Matching.Responses;
using Refresh.Core.Types.Matching.RoomAccessors;
using Refresh.Database.Models.Authentication;
using Refresh.Database.Models.Users;

namespace Refresh.Core.Services;

public partial class MatchService : EndpointService
{
    private FrozenSet<IMatchMethod> _matchMethods = null!; // initialized in Initialize()

    public MatchService(Logger logger, GameServerConfig? config = null) : base(logger)
    {
        this._config = config ?? new GameServerConfig();
    }

    public IRoomAccessor RoomAccessor { get; private set; } = null!; //initialized in Initialize()

    private readonly GameServerConfig _config;
    
    /// <summary>
    /// Gets the room containing the authenticated user (or creates a new one if no such room is found),
    /// using their token data among some other parameters.
    /// </summary>
    public GameRoom GetOrCreateRoomByPlayer(
        Token token,
        NatType natType,
        bool? passedNoJoinPoint = null)
    {
        GameRoom? room = this.RoomAccessor.GetRoomByUser(token.User, token.TokenPlatform, token.TokenGame);
        
        // ReSharper disable once ConvertIfStatementToNullCoalescingExpression
        if (room == null)
            room = this.CreateRoomByPlayer(token, natType, passedNoJoinPoint);

        return room;
    }

    /// <summary>
    /// Creates a room for the authenticated user, using their token data among some other parameters.
    /// </summary>
    public GameRoom CreateRoomByPlayer(
        Token token,
        NatType natType,
        bool? passedNoJoinPoint = null)
    {
        this.Logger.LogTrace(BunkumCategory.Matching, $"Creating room for authed player {token.User} (game: {token.TokenGame}, platform: {token.TokenPlatform}, "
                                                        + $"player uses join key: {token.UsesJoinKey})");
                                                        
        GameRoom room = new(token.User, token.TokenPlatform, token.TokenGame, natType, passedNoJoinPoint, token.UsesJoinKey);
        this.RoomAccessor.AddRoom(room);
        return room;
    }

    /// <summary>
    /// Splits an authenticated user into another room, using their token data among some other parameters.
    /// </summary>
    public GameRoom SplitUserIntoNewRoom(
        Token token,
        NatType natType,
        bool? passedNoJoinPoint = null)
    {

        GameRoom? room = this.RoomAccessor.GetRoomByUser(token.User, token.TokenPlatform, token.TokenGame);
        if (room == null)
        {
            this.Logger.LogTrace(BunkumCategory.Matching, $"Splitting authed player {token.User} to new room (game: {token.TokenGame}, platform: {token.TokenPlatform}, "
                                                        + $"player uses join key: {token.UsesJoinKey})");

            return this.CreateRoomByPlayer(token, natType, passedNoJoinPoint);
        }

        this.Logger.LogTrace(BunkumCategory.Matching, $"Splitting authed player {token.User} to room {room.RoomId} (game: {token.TokenGame}, platform: {token.TokenPlatform}, "
                                                    + $"room requires join key: {room.RequiresJoinKey}, player uses join key: {token.UsesJoinKey})");
        
        // Remove player from old room
        room.PlayerIds.RemoveAll(i => i.Id == token.UserId);
        // Update the room on the room accessor
        this.RoomAccessor.UpdateRoom(room);
        
        return this.CreateRoomByPlayer(token, natType, passedNoJoinPoint);
    }
    
    public int GetPlayerCountForLevel(RoomSlotType type, int id)
    {
        return this.RoomAccessor.GetRoomsInLevel(type, id).Sum(r => r.PlayerIds.Count);
    }

    /// <summary>
    /// Adds an arbitrary GameUser into the target room.
    /// Requires them to have already been in another room before calling this.
    /// </summary>
    public void AddPlayerToRoom(GameUser player, GameRoom targetRoom, TokenPlatform platform, TokenGame game)
    {
        GameRoom? playersRoom = this.RoomAccessor.GetRoomByUser(player, platform, game);
        if (playersRoom == null) return; // TODO: error?
        if (targetRoom == playersRoom) return;

        // Can easily get this from the player's previous room, to avoid DB lookup.
        // At this point, we already know it contains the player's GameRoomPlayer.
        bool playerUsesJoinKey = playersRoom.PlayerIds.First(p => p.Id == player.UserId).UsesJoinKey;
        this.Logger.LogDebug(BunkumCategory.Matching, $"Moving known player {player} to room {targetRoom.RoomId} (game: {game}, platform: {platform}, "
                                                    + $"target room UUID: {targetRoom.RoomId}, target room requires join key: {targetRoom.RequiresJoinKey}, player uses join key: {playerUsesJoinKey})"
                                                    + $"player's current room UUID: {playersRoom.RoomId}, player's current room requires join key: {playersRoom.RequiresJoinKey})");

        foreach (GameRoom room in this.RoomAccessor.GetAllRooms())
        {
            int removed = room.PlayerIds.RemoveAll(i => i.Id == player.UserId);
            if(removed > 0) this.RoomAccessor.UpdateRoom(room);
        }
        targetRoom.PlayerIds.Add(new GameRoomPlayer(player.Username, player.UserId, playerUsesJoinKey));
        this.RoomAccessor.UpdateRoom(targetRoom);
    }

    /// <summary>
    /// Adds an arbitrary, GameUser-less player by name into the target room.
    /// We will not validate whether they've been in a room before, and we can't track whether
    /// they're using a join key, since they're not authenticated.
    /// </summary>
    public void AddPlayerToRoom(string username, GameRoom targetRoom)
    {
        this.Logger.LogDebug(BunkumCategory.Matching, $"Adding unknown player '{username}' to room {targetRoom.RoomId} (game: {targetRoom.Game}, platform: {targetRoom.Platform}, "
                                                    + $"target room UUID: {targetRoom.RoomId}, target room requires join key: {targetRoom.RequiresJoinKey})");

        foreach (GameRoom room in this.RoomAccessor.GetAllRooms())
        {
            int removed = room.PlayerIds.RemoveAll(i => i.Username == username);
            if(removed > 0) this.RoomAccessor.UpdateRoom(room);
        }
        targetRoom.PlayerIds.Add(new GameRoomPlayer(username, null, false));
        this.RoomAccessor.UpdateRoom(targetRoom);
    }

    public override void Initialize()
    {
        // TODO: discover match methods via source generation
        List<Type> matchMethodTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IMatchMethod)) && t != typeof(IMatchMethod))
            .ToList();

        List<IMatchMethod> matchMethods = new(matchMethodTypes.Count);

        foreach (Type type in matchMethodTypes)
        {
            string name = type.Name.Substring(0, type.Name.IndexOf("Method", StringComparison.Ordinal));
            this.Logger.LogTrace(BunkumCategory.Service, "Found {0} '{1}'", nameof(IMatchMethod), name);
            
            matchMethods.Add((IMatchMethod)Activator.CreateInstance(type)!);
        }

        this._matchMethods = matchMethods.ToFrozenSet();
        this.Logger.LogDebug(BunkumCategory.Service, "Discovered {0} match method types", this._matchMethods.Count);

        if (this._config.PermitShowingOnlineUsers)
            this.RoomAccessor = new InMemoryRoomAccessor(this.Logger);
        else
            this.RoomAccessor = new NullRoomAccessor();
    }

    private IMatchMethod? TryGetMatchMethod(string method) 
        => this._matchMethods.FirstOrDefault(m => m.MethodNames.Contains(method));

    public Response ExecuteMethod(string methodStr, SerializedRoomData roomData, DataContext dataContext, GameServerConfig gameServerConfig)
    {
        IMatchMethod? method = this.TryGetMatchMethod(methodStr);
        if (method == null) return BadRequest;
        
        Response response = method.Execute(dataContext, roomData, gameServerConfig);
        
        // If there's a response data specified, then there's nothing more we need to do
        if (response.Data.Length != 0) 
            return response;
        
        // If there's no response body, then we need to make our own using the status code
        SerializedStatusCodeMatchResponse status = new(response.StatusCode);
        
        List<object> responseData = [status];
        
        response = new Response(responseData, ContentType.Json, response.StatusCode);
        
        return response;
    }
}