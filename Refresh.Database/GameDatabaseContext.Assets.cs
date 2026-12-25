using Refresh.Database.Models.Assets;
using Refresh.Database.Models.Users;
using Refresh.Database.Models.Relations;
namespace Refresh.Database;

public partial class GameDatabaseContext // Assets
{
    public IQueryable<GameAsset> GameAssetsIncluded => this.GameAssets
        .Include(a => a.OriginalUploader)
        .Include(a => a.Statistics);
    
    public GameAsset? GetAssetFromHash(string hash)
    {
        if (hash.IsBlankHash() || hash.StartsWith('g')) return null;
        
        return this.GameAssetsIncluded
            .FirstOrDefault(a => a.AssetHash == hash);
    }

    public IQueryable<GameAsset> GetAssetsUploadedByUserInternal(GameUser? user)
        => this.GameAssetsIncluded.Where(a => a.OriginalUploader == user);

    public DatabaseList<GameAsset> GetAssetsUploadedByUser(GameUser? user, int skip, int count)
        => new(this.GetAssetsUploadedByUserInternal(user), skip, count);
    
    public DatabaseList<GameAsset> GetAssetsUploadedByUser(GameUser? user, int skip, int count, GameAssetType type)
        => new(this.GetAssetsUploadedByUserInternal(user).Where(a => a.AssetType == type), skip, count);

    public GameAssetType? GetConvertedType(string hash)
    {
        GameAsset? asset = this.GameAssets.FirstOrDefault(a => a.AssetHash == hash ||
                                                                           a.AsMainlineIconHash == hash ||
                                                                           a.AsMipIconHash == hash);
        //If the asset hash is the requested hash, its not a converted file
        if (asset == null || asset.AssetHash == hash)
            return null;
            
        if (asset.AsMainlineIconHash == hash)
            return GameAssetType.Png;

        if (asset.AsMipIconHash == hash)
            return GameAssetType.Mip;

        return null;
    }

    // TODO: optimize this by returning a list of GameAsset instead
    public IEnumerable<string> GetAssetDependencies(GameAsset asset) 
        => this.AssetDependencyRelations
            .Where(a => a.Dependent == asset.AssetHash)
            .Select(a => a.Dependency);

    public IEnumerable<GameAsset> GetAssetDependenciesWithGameAssets(GameAsset asset) 
        => this.AssetDependencyRelations
            .Where(a => a.Dependent == asset.AssetHash)
            .Join(this.GameAssetsIncluded, r => r.Dependency, a => a.AssetHash, (r, a) => a);
    
    // TODO: optimize this by returning a list of GameAsset instead
    public IEnumerable<string> GetAssetDependents(GameAsset asset) 
        => this.AssetDependencyRelations
            .Where(a => a.Dependency == asset.AssetHash)
            .Select(a => a.Dependent);

    public void AddOrOverwriteAssetDependencyRelations(string dependent, List<string> dependencies)
    {
        this.Write(() =>
        {
            // delete all existing relations. ensures duplicates won't exist when reprocessing
            this.AssetDependencyRelations.RemoveRange(a => a.Dependent == dependent);
            
            foreach (string dependency in dependencies)
            {
                this.AssetDependencyRelations.Add(new AssetDependencyRelation
                {
                    Dependent = dependent,
                    Dependency = dependency,
                });
            }

            // Now get the statistics of all dependencies and add ourselves to their dependent lists
            List<GameAsset> dependencyAssets = this.GameAssets
                .Include(a => a.Statistics)
                .Where(a => dependencies.Contains(a.AssetHash))
                .ToList();
            
            foreach (GameAsset dependencyAsset in dependencyAssets)
            {
                this.CalculateAssetStatisticsIfNotPresent(dependencyAsset);

                if (!dependencyAsset.Statistics!.DependentAssetHashes.Contains(dependent))
                {
                    dependencyAsset.Statistics!.DependentAssetHashes.Add(dependent);
                }
                
                this.MarkAssetStatisticsDirty(dependencyAsset);
                this.GameAssets.Update(dependencyAsset);
            }
        });
    }
    
    public IEnumerable<GameAsset> GetAssetsByType(GameAssetType type) =>
        this.GameAssetsIncluded
            .Where(a => a.AssetType == type);

    public void AddAssetToDatabase(GameAsset asset)
    {
        this.WriteEnsuringStatistics(asset, () =>
        {
            // Ensure that we're tracking the user as unchanged so postgres won't try to insert them
            if (asset.OriginalUploader != null)
                this.GameUsers.Attach(asset.OriginalUploader);

            this.GameAssets.Add(asset);
        });
    }
    
    public void AddAssetsToDatabase(IEnumerable<GameAsset> assets)
    {
        // This is only called for a CLI command, so whatever
        foreach (GameAsset asset in assets)
        {
            this.AddAssetToDatabase(asset);
        }
    }
    
    public void UpdateAssetsInDatabase(IEnumerable<GameAsset> assets)
    {
        this.GameAssets.UpdateRange(assets);
        this.SaveChanges();
    }

    public void SetMainlineIconHash(GameAsset asset, string hash) =>
        this.Write(() =>
        {
            asset.AsMainlineIconHash = hash;
        });
    
    public void SetMipIconHash(GameAsset asset, string hash) =>
        this.Write(() =>
        {
            asset.AsMipIconHash = hash;
        });
    
    public void SetMainlinePhotoHash(GameAsset asset, string hash) =>
        this.Write(() =>
        {
            asset.AsMainlinePhotoHash = hash;
        });
    
    public bool IsAssetDisallowed(string hash)
    {
        string hashLower = hash.ToLower();
        return this.DisallowedAssets.Any(u => u.AssetHash == hashLower);
    }
    
    public DisallowedAsset? GetDisallowedAssetInfo(string hash)
    {
        string hashLower = hash.ToLower();
        return this.DisallowedAssets.FirstOrDefault(d => d.AssetHash == hashLower);
    }
    
    /// <returns>
    /// The asset's disallowance info + whether the asset wasn't already disallowed before
    /// </returns
    public (DisallowedAsset, bool) DisallowAsset(string hash, GameAssetType type, string reason)
    {
        string hashLower = hash.ToLower();
        DisallowedAsset? existing = this.GetDisallowedAssetInfo(hashLower);
        if (existing != null) return (existing, false);

        DisallowedAsset disallowed = new()
        {
            AssetHash = hashLower,
            AssetType = type,
            Reason = reason,
            DisallowedAt = this._time.Now,
        };

        this.DisallowedAssets.Add(disallowed);
        this.SaveChanges();
        return (disallowed, true);
    }

    public bool ReallowAsset(string hash)
    {
        string hashLower = hash.ToLower();
        DisallowedAsset? existing = this.GetDisallowedAssetInfo(hashLower);
        if (existing == null) return false;

        this.DisallowedAssets.Remove(existing);
        this.SaveChanges();
        return true;
    }

    public IQueryable<string> FilterOutAllowedAssets(List<string> hashes)
        => this.DisallowedAssets
            .Where(d => hashes.Contains(d.AssetHash))
            .Select(d => d.AssetHash);

    public DatabaseList<DisallowedAsset> GetDisallowedAssets(GameAssetType? type, int skip, int count)
    {
        IQueryable<DisallowedAsset> disallowedList = this.DisallowedAssets.OrderByDescending(d => d.DisallowedAt);
        if (type != null) disallowedList = disallowedList.Where(d => d.AssetType == type);
        return new(disallowedList, skip, count);
    }
}