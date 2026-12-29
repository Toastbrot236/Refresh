using System.Diagnostics.CodeAnalysis;
using System.Xml.Serialization;
using MongoDB.Bson;
using Refresh.Database.Models.Levels;
using Refresh.Database.Models.Levels.Scores;
using Refresh.Database.Models.Photos;
using Refresh.Database.Models.Users;

namespace Refresh.Database.Models.Activity;

#nullable disable

/// <summary>
/// An action performed by a user.
/// </summary>
[SuppressMessage("ReSharper", "UnusedMember.Global")]
[Index(nameof(Timestamp))]
public partial class Event
{
    /// <summary>
    /// The ID of the event.
    /// </summary>
    [Key] public ObjectId EventId { get; set; } = ObjectId.GenerateNewId();
    
    public EventType EventType { get; set; }


    /// <summary>
    /// The user in question that created this event.
    /// </summary>
    [ForeignKey(nameof(UserId))]
    [Required] public GameUser User { get; set; }
    [Required] public ObjectId UserId { get; set; }
    
    /// <summary>
    /// Should this event be shown to other users on the server?
    /// </summary>
    public bool IsPrivate { get; set; }
    
    [XmlElement("timestamp")]
    public DateTimeOffset Timestamp { get; set; }
    
    /// <summary>
    /// The type of data that this event is referencing.
    /// </summary>
    public EventDataType StoredDataType { get; set; }

    #nullable enable

    public int? ObjectLevelId { get; set; }
    public GameLevel? ObjectLevel { get; set; }

    public ObjectId? ObjectUserId { get; set; }
    public GameUser? ObjectUser { get; set; }

    public int? ObjectPhotoId { get; set; }
    public GamePhoto? ObjectPhoto { get; set; }

    public ObjectId? ObjectScoreId { get; set; }
    public GameScore? ObjectScore { get; set; }
}