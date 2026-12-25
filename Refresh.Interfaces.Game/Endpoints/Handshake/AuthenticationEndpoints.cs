using System.Diagnostics;
using System.Xml.Serialization;
using Bunkum.Core;
using Bunkum.Core.Endpoints;
using Bunkum.Core.Responses;
using Bunkum.Listener.Protocol;
using Bunkum.Protocols.Http;
using NPTicket;
using NPTicket.Verification;
using NPTicket.Verification.Keys;
using Refresh.Common.Time;
using Refresh.Common.Verification;
using Refresh.Common;
using Refresh.Core.Authentication.Permission;
using Refresh.Core.Configuration;
using Refresh.Core.RateLimits.EndpointRateLimiting;
using Refresh.Core.Services;
using Refresh.Core.Types.Matching;
using Refresh.Database;
using Refresh.Database.Models.Authentication;
using Refresh.Database.Models.Users;

namespace Refresh.Interfaces.Game.Endpoints.Handshake;

public class AuthenticationEndpoints : EndpointGroup
{
    [GameEndpoint("login", HttpMethods.Post, ContentType.Xml), Authentication(false), AllowDuringMaintenance]
    [NullStatusCode(Forbidden)]
    [EndpointRateLimit(EndpointBucketId.GameLogin)]
    [MinimumRole(GameUserRole.Restricted)]
    public object? Authenticate(RequestContext context,
        GameDatabaseContext database,
        Stream body,
        GameServerConfig config,
        IntegrationConfig integrationConfig,
        SmtpService smtpService,
        IDateTimeProvider timeProvider)
    {
        if (!config.PermitAllLogins)
        {
            return null;
        }
        
        Ticket ticket;
        try
        {
            ticket = Ticket.ReadFromStream(body);
        }
        catch(Exception e)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, "Could not read ticket: " + e);
            return null;
        }

        string ipAddress = context.RemoteIp();

        TokenGame? game = ticket.DetermineGame(context);
        TokenPlatform? platform = ticket.DeterminePlatform();
        TokenAuthenticationMethod? authMethod = platform switch
        {
            TokenPlatform.PS3 => TokenAuthenticationMethod.PSN,
            TokenPlatform.RPCS3 => TokenAuthenticationMethod.RPCN,
            _ => null,
        };

        if (authMethod == TokenAuthenticationMethod.RPCN && context.RequestHeaders.Get("replanet") != null)
        {
            platform = TokenPlatform.RePlanet;
        }
        
        GameUser? user = database.GetUserByUsername(ticket.Username);
        if (user == null)
        {
            if (config.RequireGameLoginToRegister)
            {
                // look for a registration, then use that to create a user
                QueuedRegistration? registration = database.GetQueuedRegistrationByUsername(ticket.Username);
                if (registration == null)
                {
                    context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {ticket.Username}'s login because there was no matching queued registration");
                    return null;
                }
                
                user = database.CreateUserFromQueuedRegistration(registration, authMethod);
                
                // Additional check to prevent spamming random users with emails
                if (user.Username != ticket.Username)
                {
#if DEBUG
                    if(Debugger.IsAttached) Debugger.Break();
#endif
                    throw new InvalidDataException($"Game login - Username {user.Username} from registration does not match username {ticket.Username} in NP ticket!");
                }

                if (integrationConfig.SmtpEnabled)
                {
                    EmailVerificationCode code = database.CreateEmailVerificationCode(user);
                    smtpService.SendEmailVerificationRequest(user, code.Code);

                    context.Logger.LogInfo(BunkumCategory.Authentication, $"Telling user {user.Username} to verify their email");
                    database.AddNotification("Verify your email",
                        "Your account has been created, but you still need to verify your e-mail." +
                           "Please check your email for a verification code, and verify it in settings." +
                           "If you do not see an email verification code, try resending the email or checking your spam folder.",
                        user, "envelope");
                }
                else
                {
                    // if smtp isn't enabled just mark the user's email as verified
                    database.VerifyUserEmail(user);
                }
            }
            else
            {
                context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {ticket.Username}'s login because there was no matching username");
                return null;
            }
        }
        else if (user.Role == GameUserRole.Banned)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because they are banned");
            return null;
        }

        if (config.MaintenanceMode && user.Role != GameUserRole.Admin)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because server is in maintenance mode");
            return null;
        }
        
        if (platform == null)
        {
            database.AddLoginFailNotification("The server could not determine what platform you were trying to connect from.", user);
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Could not determine platform from ticket. " +
                                                                     $"IssuerID: {ticket.IssuerId}, SignatureIdentifier: {ticket.SignatureIdentifier}");
            return null;
        }
        
        if (authMethod == TokenAuthenticationMethod.PSN && !config.PermitPsnLogin)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because PSN login is forbidden");
            return null;
        }

        if (authMethod == TokenAuthenticationMethod.RPCN && !config.PermitRpcnLogin)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because RPCN login is forbidden");
            return null;
        }

        if (platform is TokenPlatform.Website)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because a web token was used");
            return null;
        }

        if (game == null)
        {
            database.AddLoginFailNotification($"The server could not determine what game you were trying to connect from. Give this ID to a developer: {ticket.TitleId}", user);
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Could not determine game from ticket.\n" +
                                                                    $"Missing TitleID: {ticket.TitleId}");
            return null;
        }

        bool ticketVerified = false;
        if (config.UseTicketVerification)
        {
            if ((authMethod == TokenAuthenticationMethod.PSN && !user.PsnAuthenticationAllowed) ||
                (authMethod == TokenAuthenticationMethod.RPCN && !user.RpcnAuthenticationAllowed))
            {
                context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because their authentication method ({authMethod}) is not allowed in user settings");
                SendPlatformNotAllowedNotification(database, user, game.Value, platform.Value, authMethod.Value);
                return null;
            }
            
            ticketVerified = VerifyTicket(context, (MemoryStream)body, ticket, authMethod, timeProvider);
            if (!ticketVerified)
            {
                SendVerificationFailureNotification(database, user, config);
                if (!config.AllowUsersToUseIpAuthentication)
                {
                    context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because their ticket could not be verified");
                    return null;
                }
            }
        }
        
        if (config.AllowUsersToUseIpAuthentication && !ticketVerified)
        {
            if (!HandleIpAuthentication(context, user, database, !config.UseTicketVerification))
            {
                context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login from {ipAddress} because the IP was not whitelisted");
                SendIpNotVerifiedNotification(database, user, game.Value, platform.Value, ipAddress);
                return null;
            }
            else
            {
                authMethod = TokenAuthenticationMethod.GameIPAuthentication;
            }
        }

        if (authMethod == null)
        {
            context.Logger.LogWarning(BunkumCategory.Authentication, $"Rejecting {user}'s login because their authentication method is unknown.");

            List<string> availableAuthMethods = [];
            if (config.PermitPsnLogin) availableAuthMethods.Add("- Login via PSN");
            if (config.PermitPsnLogin) availableAuthMethods.Add("- Login via RPCN");
            if (config.PermitPsnLogin) availableAuthMethods.Add("- Login via approved IP Address");

            database.AddLoginFailNotification($"The server did not recognize your login method for {game.Value} {platform.Value}! We currently only support the following login methods: \n"
                + string.Join('\n', availableAuthMethods) + "\nPlease use one of these login methods, and ensure the one you'd like to use is enabled in your Authentication Settings page on the website.", user);

            return null;
        }

        if (game == TokenGame.LittleBigPlanetVita && platform == TokenPlatform.PS3) platform = TokenPlatform.Vita;
        else if (game == TokenGame.LittleBigPlanetPSP && platform == TokenPlatform.PS3) platform = TokenPlatform.PSP;
        
        // Check if client-side security patches are present, if required.
        // PSP is invulnerable to most exploits as it does not support multiplayer nor scripting.
        if (config.EnforcePatchwork &&
            game != TokenGame.LittleBigPlanetPSP &&
            !context.IsPatchworkVersionValid(config.RequiredPatchworkMajorVersion, config.RequiredPatchworkMinorVersion, config.AllowJoinKeylessPatchwork))
        {
            database.AddLoginFailNotification("The server detected you are not using the latest version of Patchwork. Please update or install it.", user);
            context.Logger.LogWarning(BunkumCategory.Authentication, $"{ticket.Username}'s Patchwork version is invalid: {context.RequestHeaders["User-Agent"]}");
            return null;
        }

        if (user.Username != ticket.Username)
        {
#if DEBUG
            if(Debugger.IsAttached) Debugger.Break();
#endif
            throw new InvalidDataException($"Game login - Username {user.Username} from DB GameUser does not match username {ticket.Username} in NP ticket!");
        }
        
        // !!
        // Past this point, login is considered to be complete.
        // !!

        Token token = database.GenerateTokenForUser(user, TokenType.Game, game.Value, platform.Value, authMethod.Value, ipAddress, GameDatabaseContext.GameTokenExpirySeconds); // 4 hours
        
        // Let the metrics know that this user has started a new session, so the time between login and first room update
        // should be ignored.
        database.UpdateLoginDateOnUserMetric(user, game.Value, platform.Value);
        
        // Clear the user's force match
        database.ClearForceMatch(user);
        
        // Mark the user as disconnected from the presence server
        database.SetUserPresenceAuthToken(user, null);

        // Automatically verify the ip in use, since this is now a trusted connection
        if (!database.IsIpVerified(user, ipAddress)) 
            database.AddVerifiedIp(user, ipAddress, timeProvider);
        
        // Avoid confusing users by sending them login failure notifications in-game
        database.ClearLoginFailNotificationsForUser(user);

        context.Logger.LogInfo(BunkumCategory.Authentication, $"{user} successfully logged in on {game} {platform} via {authMethod}");
        
        if (game == TokenGame.LittleBigPlanetPSP)
        {
            return new TicketLoginResponse
            {
                TokenData = "MM_AUTH=" + token.TokenData,
            };
        }

        return new FullLoginResponse
        {
            TokenData = "MM_AUTH=" + token.TokenData,
            ServerBrand = $"{config.InstanceName} (Refresh {VersionInformation.Version})",
            TitleStorageUrl = config.GameConfigStorageUrl,
        };
    }

    private static bool VerifyTicket(RequestContext context, MemoryStream body, Ticket ticket, TokenAuthenticationMethod? authMethod, IDateTimeProvider timeProvider)
    {
        // Can't verify if we don't know who this ticket originates from.
        if (authMethod == null) return false;
        ITicketSigningKey signingKey;

        switch (authMethod)
        {
            // Determine the correct key to use
            case TokenAuthenticationMethod.RPCN:
                context.Logger.LogDebug(BunkumCategory.Authentication, "Using RPCN ticket key");
                signingKey = RpcnSigningKey.Instance;
                break;
            case TokenAuthenticationMethod.PSN:
                context.Logger.LogDebug(BunkumCategory.Authentication, "Using PSN LBP ticket key");
                signingKey = LbpSigningKey.Instance;
                break;
            // API auth methods should never happen here, PS4 auth methods (in the future) and IP auth should be caught beforehand.
            default:
                throw new ArgumentOutOfRangeException(nameof(authMethod));
        }

        // Dont allow use of expired tickets
        if (timeProvider.Now > ticket.ExpiryDate)
            return false;
            
        // Pass this information into a new ticket verifier
        // TODO: make this into a service?
        TicketVerifier verifier = new(body.ToArray(), ticket, signingKey);
        return verifier.IsTicketValid();
    }

    private static bool HandleIpAuthentication(RequestContext context, GameUser user, GameDatabaseContext database, bool notify)
    {
        if (user.AllowIpAuthentication == false)
        {
            if (notify)
            {
                database.AddLoginFailNotification(
                    "This server requires Login via IP Address to be enabled, but your account doesn't have this enabled. " +
                    "If this was you, enable Login via IP Address in your Account Settings page on the website.", user);
            }
            return false;
        }
        
        string address = context.RemoteIp();
        
        if (database.IsIpVerified(user, address)) 
            return true;

        database.AddIpVerificationRequest(user, address);
        return false;
    }

    private static void SendVerificationFailureNotification(GameDatabaseContext database, GameUser user, GameServerConfig config)
    {
        const string failHeader = "The PSN/RPCN ticket could not be verified.";
        string failReason = failHeader + '\n';

        if (config.AllowUsersToUseIpAuthentication)
        {
            if (!user.AllowIpAuthentication)
            {
                failReason +=
                    "This server allows Login via IP Address to be enabled, but your account doesn't have this enabled." +
                    "If this was you, enable Login via IP Address in settings.";
            }
        }
        else
        {
            failReason += "This server does not allow Login via IP Address to be enabled, " +
                          "so please make sure you are using a supported ticket server (e.g. PSN or RPCN.)\n" +
                          "For more information, contact the server owner.";
        }
                    
        database.AddLoginFailNotification(failReason, user);
    }

    private static void SendPlatformNotAllowedNotification(GameDatabaseContext database, GameUser user, TokenGame game, TokenPlatform platform, TokenAuthenticationMethod authMethod)
    {
        database.AddLoginFailNotification($"Someone tried logging in as you on {game} {platform} via {authMethod}, " +
                                          $"but login via {authMethod} is not enabled on your account! If this was you, " +
                                          $"enable login via {authMethod} on your Authentication Settings page on the website.", user);
    }

    private static void SendIpNotVerifiedNotification(GameDatabaseContext database, GameUser user, TokenGame game, TokenPlatform platform, string ipAddress)
    {
        database.AddLoginFailNotification($"Someone tried logging in as you on {game} {platform} from IP address '{ipAddress}' " +
                                          "If this was you, please go to your Authentication Settings page on the website and 'Approve' this IP address. " +
                                          "Otherwise, 'Deny' it on the website.", user);
    }

    /// <summary>
    /// Called by the game when it exits cleanly.
    /// </summary>
    [GameEndpoint("goodbye", HttpMethods.Post, ContentType.Xml)]
    [MinimumRole(GameUserRole.Restricted)]
    public Response RevokeThisToken(RequestContext context, GameDatabaseContext database, Token token, GameUser user, MatchService matchService)
    {
        //If the user is the host of a room, remove that room
        GameRoom? room = matchService.RoomAccessor.GetRoomByUser(token.User, token.TokenPlatform, token.TokenGame);
        if (room != null && room.HostId.Id == token.User.UserId)
            matchService.RoomAccessor.RemoveRoom(room.RoomId);
        
        // Revoke the token
        database.RevokeToken(token);
        // Mark them as disconnected from the presence server
        database.SetUserPresenceAuthToken(user, null);
        
        context.Logger.LogInfo(BunkumCategory.Authentication, $"{user} logged out");
        return OK;
    }
}

[XmlRoot("loginResult")]
public struct FullLoginResponse
{
    [XmlElement("authTicket")]
    public string TokenData { get; set; }
    
    [XmlElement("lbpEnvVer")]
    public string ServerBrand { get; set; }
    
    [XmlElement("titleStorageURL")]
    public string TitleStorageUrl { get; set; }
}

[XmlRoot("authTicket")]
public struct TicketLoginResponse
{
    [XmlText]
    public string TokenData { get; set; }
}