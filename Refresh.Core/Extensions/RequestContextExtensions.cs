using System.Net;
using Bunkum.Core;
using JetBrains.Annotations;
using Refresh.Core.Types.Patchwork;
using Refresh.Database.Models.Authentication;

namespace Refresh.Core.Extensions;

public static class RequestContextExtensions
{
    /// <returns>
    /// The data parsed from the user-agent, if it's valid, otherwise null.
    /// </returns>
    [Pure]
    public static PatchworkUserAgentData? ParsePatchworkUserAgent(this RequestContext context, int requiredMajor, int requiredMinor, bool allowNoJoinKeyMarker = false)
    {
        ReadOnlySpan<char> userAgent = context.RequestHeaders.Get("User-Agent").AsSpan();
        if (userAgent.IsEmpty)
            return null;

        return ParsePatchworkUserAgent(userAgent, requiredMajor, requiredMinor, allowNoJoinKeyMarker);
    }

    /// <returns>
    /// The data parsed from the user-agent, if it's valid, otherwise null.
    /// </returns>
    [Pure]
    public static PatchworkUserAgentData? ParsePatchworkUserAgent(ReadOnlySpan<char> userAgent, int requiredMajor, int requiredMinor, bool allowNoJoinKeyMarker = false)
    {
        // example: PatchworkLBP2 1.0
        const string namePrefix = "PatchworkLBP";
        int versionPos = namePrefix.Length + 2;

        // does the useragent even match patchwork's name?
        if (!userAgent.StartsWith(namePrefix))
            return null;
        
        // is the game version valid?
        TokenGame? gameVersion = userAgent[namePrefix.Length] switch
        {
            '1' => TokenGame.LittleBigPlanet1,
            '2' => TokenGame.LittleBigPlanet2,
            '3' => TokenGame.LittleBigPlanet3,
            'V' => TokenGame.LittleBigPlanetVita,
            _ => null,
        };
        if (gameVersion == null)
            return null;

        // The version is the first space-delimited token; everything after it is a platform-specific
        // trailer (empty on PS3, " libhttp/3.74 (PS Vita)" on Vita).
        ReadOnlySpan<char> afterName = userAgent[versionPos..];
        int spaceIndex = afterName.IndexOf(' ');
        ReadOnlySpan<char> versionString = spaceIndex == -1 ? afterName : afterName[..spaceIndex];
        ReadOnlySpan<char> trailer = spaceIndex == -1 ? ReadOnlySpan<char>.Empty : afterName[spaceIndex..];

        bool usesJoinKey = true;

        // Patchwork appends " NK" (no join key) right after the version when lobby passwords are
        // disabled, e.g. "PatchworkLBPV 1.0 NK libhttp/3.74 (PS Vita)" or "PatchworkLBP2 1.0 NK".
        // Reject those clients unless the server opts in; if it does, drop the marker and validate
        // the rest as if it were never there.
        if (trailer.StartsWith(" NK"))
        {
            if (!allowNoJoinKeyMarker)
                return null;

            usesJoinKey = false;
            trailer = trailer[3..];
        }

        if (gameVersion == TokenGame.LittleBigPlanetVita)
        {
            // the Vita's HTTP library appends e.g. " libhttp/3.74 (PS Vita)"
            if (!trailer.StartsWith(" libhttp/") || !trailer.EndsWith(" (PS Vita)"))
                return null;
        }
        else if (!trailer.IsEmpty)
        {
            // non-Vita builds must carry nothing after the version
            return null;
        }

        // does the version string parse out?
        if (!Version.TryParse(versionString, out Version? version))
            return null;

        // are we on a supported version?
        if (version.Major < requiredMajor || version.Minor < requiredMinor)
            return null;

        // if everything held up, this client is up to date on security patches!
        return new()
        {
            UsesJoinKey = usesJoinKey,
            PluginVersion = version,
            GameVersion = gameVersion.Value,
        };
    }
}