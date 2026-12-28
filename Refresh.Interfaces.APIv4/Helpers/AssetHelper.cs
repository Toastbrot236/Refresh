
using Refresh.Core.Types.Data;
using Refresh.Database.Models.Assets;
using Refresh.Database.Models.Authentication;

namespace Refresh.Interfaces.APIv4.Helpers;

public static class AssetHelper
{
    public static string GetHashFromGameAsset(GameAsset asset)
    {
        return asset.IsPSP ? $"psp/{asset.AssetHash}" : asset.AssetHash;
    }

    public static string GetHashFromGameAsset(string assetHash, DataContext dataContext)
    {
        GameAsset? asset = dataContext.Database.GetAssetFromHash(assetHash);
        return asset == null ? assetHash : GetHashFromGameAsset(asset);
    }

    public static string GetHashFromTokenGame(string assetHash, TokenGame game)
    {
        return game == TokenGame.LittleBigPlanetPSP ? $"psp/{assetHash}" : assetHash;
    }
}