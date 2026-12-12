using System.Diagnostics;
using Bunkum.Core;
using NotEnoughLogs;
using Refresh.Common.Verification;
using Refresh.Core.Types.Assets.Validation;
using Refresh.Database.Models.Assets;
using Refresh.Database.Models.Authentication;

namespace Refresh.Core.Helpers;

public abstract class ResourceValidationHelper
{
    public static void AppendAccountStateInfo(StringBuilder builder, GameDatabaseContext database, GameUser user, Token? token, GameServerConfig config, bool useMarkup)
    {
        if (token != null)
        {
            builder.AppendLine($"- You are signed in as {user.Username} via {config.TokenGame} on {config.TokenPlatform}.");
        }
        
        builder.AppendLine($"- Your user role is currently '{Emphasize(user.Role.ToString(), useMarkup)}'; some of your perms depend on it!");

        if (user.Role == GameUserRole.Restricted)
        {
            builder.AppendLine($"- Your account is {Emphasize("FULLY RESTRICTED", useMarkup)}, so you may not upload any content or use dive-in!");
            builder.AppendLine($"   • Reason: {user.BanReason ?? "No reason given."}");
            builder.AppendLine($"   • Expires in: ~{(user.BanExpiryDate! - now).Value.Days} days");
        }
        else if (!user.EmailAddressVerified)
        {
            builder.AppendLine($"- Your email address is currently {Emphasize("NOT VERIFIED", useMarkup)}, so you may not {Emphasize("upload any content or use dive-in", useMarkup)}.");
            builder.AppendLine($"   • Please look out for an {Emphasize("email in your inbox", useMarkup)}!");
        }
        else if (user.Role == GameUserRole.NewUser)
        {
            builder.AppendLine($"- You are considered a {Emphasize("New User", useMarkup)}, so you will have to achieve {Emphasize("the following criteria", useMarkup)} to be automatically upgraded to regular user (might get you more perms):");
            int criteriaLeft = 0;
            int existanceHours = (now - user.JoinDate).Value.Hours;

            if (existanceHours < config.HoursUntilNewAccountNoLongerNew)
            {
                criteriaLeft++;
                builder.AppendLine($"   • Your account must exist for at least {Emphasize($"{config.HoursUntilNewAccountNoLongerNew} hours", useMarkup)} (you are currently at ~{Emphasize(existanceHours + " hours", useMarkup)})");
            }

            if (criteriaLeft == 0)
            {
                builder.AppendLine($"   • It seems you've already met all criteria. Please be patient until our {Emphasize("automated", useMarkup)} system gets to you.");
                builder.AppendLine($"   • If you've been waiting for over half an hour, {Emphasize("something isn't working", useMarkup)}. In that case, {Emphasize("please contact support", useMarkup)}!"); // job/worker isn't working?
            }
        }

        // Restricted or lower may not do any of these anyway, so don't bother.
        if (user.Role > GameUserRole.Restricted)
        {
            RolePermissions rolePerms = user.GetRolePermissionsForUser(config);

            if (rolePerms.ReadOnlyMode)
            {
                builder.AppendLine($"- You are currently under {Emphasize("READ-ONLY MODE", useMarkup)} due to your user role ({Emphasize(user.Role.ToString(), useMarkup)}), so you won't be able to {Emphasize("upload or heart any content", useMarkup)}!");
            }

            // PermitShowingOnlineUsers being false prevents dive-in from working, because it currently causes us to not track any rooms.
            if (!config.PermitShowingOnlineUsers || !config.EnableDiveIn)
            {
                builder.AppendLine($"- Dive-in is currently {Emphasize("disabled server-wide", useMarkup)}, you won't be able to use it!");
            }

            int takenAssetQuotaKB = user.FilesizeQuotaUsage / 1024;
            int allowedAssetQuotaKB = rolePerms.UserFilesizeQuota / 1024;
            int freeAssetQuotaKB = allowedAssetQuotaKB - takenAssetQuotaKB;
            builder.AppendLine($"- You have uploaded {Emphasize($"{takenAssetQuotaKB} / {allowedAssetQuotaKB} KB", useMarkup)} worth of assets, you have {Emphasize($"{freeAssetQuotaKB} KB", useMarkup)} left!");

            if (rolePerms.BlockedAssetFlags & AssetFlags.Media != 0)
            {
                builder.AppendLine($"   • You may not upload {Emphasize("Media assets", useMarkup)} (e.g. images, sound) due to your user role ({Emphasize(user.Role.ToString(), useMarkup)})!");
            }

            else if (rolePerms.BlockedAssetFlags & AssetFlags.Media != 0)
            {
                builder.AppendLine($"   • You may not upload {Emphasize("Modded assets", useMarkup)} (e.g. models, animations) due to your user role ({Emphasize(user.Role.ToString(), useMarkup)})!");
            }

            this.AppendEntityLimitInfo(builder, database, user, config.LevelUploadRateLimit, GameDatabaseEntity.Level, "level");
            this.AppendEntityLimitInfo(builder, database, user, config.PhotoUploadRateLimit, GameDatabaseEntity.Photo, "photo");
            this.AppendEntityLimitInfo(builder, database, user, config.PlaylistUploadRateLimit, GameDatabaseEntity.Playlist, "playlist");
        }
    }

    public static void AppendEntityLimitInfo(StringBuilder builder, GameDatabaseContext context, GameUser user,
        EntityUploadRateLimitProperties config, GameDatabaseEntity entityType, string entityName)
    {
        if (config.Enabled) return;

        EntityRateLimit? currentLimit = database.GetUploadRateLimit(user, entityType);
        if (currentLimit == null)
        {
            builder.AppendLine($"- You may upload up to {Emphasize($"{config.LevelUploadRateLimit.UploadQuota} new {entityName}s", useMarkup)} every {Emphasize($"{config.LevelUploadRateLimit.TimeSpanHours} hour(s)", useMarkup)}.");
        }
        else
        {
            int quotaLeft = config.LevelUploadRateLimit.UploadQuota - currentLimit.UploadCount;

            if (quotaLeft > 0)
            {
                builder.AppendLine($"- You may upload {Emphasize($"{quotaLeft} more {entityName}s", useMarkup)} until you reach your limit!");
            }
            else
            {
                builder.AppendLine($"- You have reached your {entityName} limit! You may {Emphasize($"no longer upload new {entityName}s", useMarkup)} until your limit expires!");
            }

            builder.AppendLine($"   • This limit will expire in ~{Emphasize($"{currentLimit.Value.Hours} hour(s) and {currentLimit.Value.Minutes} minute(s).")}");
        }
    }

    public static string Emphasize(string text, bool useMarkup)
    {
        return useMarkup 
            ? $"<em>{text}</em>";
            : text;
    }
}
