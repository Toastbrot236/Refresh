using Refresh.Database.Models.Assets;

namespace Refresh.Database.Extensions;

public static class GameAssetExtensions
{
    public static void TraverseDependencyTree(this GameAsset asset, GameDatabaseContext database, Action<string, GameAsset?> callback)
    {
        List<GameAsset> assetQueue = [asset];
        List<string> alreadyTraversed = [];

        while (assetQueue.Count > 0)
        {
            GameAsset currentAsset = assetQueue.First();
            assetQueue.RemoveAt(0);

            if (alreadyTraversed.Contains(currentAsset.AssetHash))
                continue;
            
            alreadyTraversed.Add(currentAsset.AssetHash);

            callback(asset.AssetHash, asset);

            List<GameAsset> dependencies = database.GetAssetDependenciesWithGameAssets(currentAsset).ToList();
            assetQueue.AddRange(dependencies);
        }
    }
}