using Refresh.Database.Models.Authentication;

namespace Refresh.Core.Types.Patchwork;

public struct PatchworkUserAgentData
{
    public bool UsesJoinKey { get; set; }
    public Version PluginVersion { get; set; }
    public TokenGame GameVersion { get; set; }
    // TODO enum value describing which oauth provider to use, if this is LBP3 PS4
}