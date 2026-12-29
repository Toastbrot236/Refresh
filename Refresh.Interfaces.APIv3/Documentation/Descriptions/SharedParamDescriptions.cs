namespace Refresh.Interfaces.APIv3.Documentation.Descriptions;

/// <summary>
/// Descriptions for commonly used API params.
/// </summary>
public static class SharedParamDescriptions
{
    public const string DomainToDisallowParam = "The email domain to disallow. If this is a whole address, only the part after the last @ will be used as the domain.";

    public const string ActivityStartTimestampParam = "A timestamp in unix millisecons, used to search backwards. "
        + "Specifies the youngest an event may be to be included in the response. If not set, we will fall back to now, and use the skip param to determine how many events to skip.";

    public const string ActivityEndTimestampParam = "A timestamp in unix millisecons, used to search backwards. "
        + "Specifies the oldest an event may be to be included in the response. If not set, we will only use the count param to determine how many events to show.";
}