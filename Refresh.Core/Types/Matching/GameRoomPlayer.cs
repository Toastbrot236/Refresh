using MongoDB.Bson;

namespace Refresh.Core.Types.Matching;

// TODO also cache icon hash here, so we can return it via APIv3,
// allowing the beta website to avoid requesting every single user by UUID
// for the rooms display.
public record GameRoomPlayer(string Username, ObjectId? Id, bool UsesJoinKey);