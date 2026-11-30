using AnimeTakusan.Application.Caching;
using AnimeTakusan.Application.DTOs.AnimeProvider.Responses;
using AnimeTakusan.Application.DTOs.Authentication.Responses;
using AnimeTakusan.Application.Interfaces;
using AnimeTakusan.Domain.Entities;
using AnimeTakusan.Domain.Exceptions.AuthenticationExceptions;
using Microsoft.Extensions.Logging;

namespace AnimeTakusan.Application.Services;

public class AniListAuthService : IAniListAuthService, IInjectable
{
    private readonly IJwtHandler _jwtHandler;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<AniListAuthService> _logger;
    private readonly IAnimeProvider _aniListProvider;
    private readonly ITokenProtector _tokenProtector;
    private readonly ICacheService _cache;


    public AniListAuthService(
        IJwtHandler jwtHandler, 
        IUserRepository userRepository, 
        ILogger<AniListAuthService> logger, 
        IAnimeProvider aniListProvider,
        ITokenProtector tokenProtector,
        ICacheService cache)
    {
        _jwtHandler = jwtHandler;
        _userRepository = userRepository;
        _logger = logger;
        _aniListProvider = aniListProvider;
        _cache = cache;
        _tokenProtector = tokenProtector;
    }

    public void VerifyCallbackState(string code)
    {
        if (string.IsNullOrEmpty(code))
            throw new ArgumentException("Authorization code is missing.");

        var refreshToken = _jwtHandler.GetRefreshToken();
        if (string.IsNullOrEmpty(refreshToken))
            throw new InvalidOperationException("Cannot verify logged user.");
    }

    public async Task LinkAniListAccountToUser(AniListTokenResponse aniListTokenData)
    {
        if (string.IsNullOrEmpty(aniListTokenData?.AccessToken))
            throw new AniListAuthenticationException("Access token is missing.");

        var aniListClaims = _jwtHandler.GetAniListTokenClaims(aniListTokenData.AccessToken);
        var aniListUserIdClaim = aniListClaims.FirstOrDefault(c => c.Type == "sub")?.Value;

        if(string.IsNullOrEmpty(aniListUserIdClaim) || !int.TryParse(aniListUserIdClaim, out var aniListUserId))
            throw new AniListAuthenticationException("Access token does not contain a valid AniList user ID.");
        
        var userSession = await _userRepository.GetUserSessionByRefreshToken(_jwtHandler.GetRefreshToken());
        if (userSession == null)
            throw new AniListAuthenticationException("Internal logged user not found.");

        var aniListUser = new AniListUser
        {
            AniListUserId = aniListUserId,
            UserId = userSession.User.Id,
            AccessToken = _tokenProtector.Protect(aniListTokenData.AccessToken),
            AccessTokenExpiry = DateTime.UtcNow.AddSeconds(aniListTokenData.ExpiresIn)
        };

        try
        {
            await _userRepository.UpsertAniListUserAsync(aniListUser);
            await _cache.RemoveAsync(CacheKeys.AniListUserInfo(aniListUserId));
            await _cache.RemoveAsync(CacheKeys.AniListToken(userSession.User.Id));
        }
        catch (Exception ex)
        {
            throw new AniListAuthenticationException("Failed to link AniList account to user.", ex);
        }

        _logger.LogInformation("Successfully linked AniList account (ID: {AniListUserId}) to user (ID: {UserId}). Removed user cache entries.", aniListUserId, userSession.User.Id);
    }

    /// <summary>
    /// Removes the AniList link (and its stored token) from the logged user, together with every
    /// cache entry derived from it. Idempotent: unlinking a user with no AniList account is a no-op.
    /// The caller must request a fresh access token afterwards, since the current JWT still carries the AniList claim.
    /// </summary>
    public async Task UnlinkAniListAccount()
    {
        var userSession = await _userRepository.GetUserSessionByRefreshToken(_jwtHandler.GetRefreshToken());
        if (userSession == null)
            throw new AniListAuthenticationException("Internal logged user not found.");

        var userId = userSession.User.Id;
        var aniListUser = userSession.User.AniListUser;

        try
        {
            await _userRepository.DeleteAniListUserAsync(userId);
            await _cache.RemoveAsync(CacheKeys.AniListToken(userId));

            if (aniListUser is not null)
            {
                await _cache.RemoveAsync(CacheKeys.AniListUserInfo(aniListUser.AniListUserId));
                await _cache.RemoveAsync(CacheKeys.AniListLibrary(aniListUser.AniListUserId));
                await _cache.RemoveAsync(CacheKeys.AniListActivity(aniListUser.AniListUserId));
            }
        }
        catch (Exception ex)
        {
            throw new AniListAuthenticationException("Failed to unlink AniList account from user.", ex);
        }

        if (aniListUser is null)
        {
            _logger.LogDebug("Unlink requested for user (ID: {UserId}) with no AniList account linked. Nothing to do.", userId);
            return;
        }

        _logger.LogInformation("Unlinked AniList account (ID: {AniListUserId}) from user (ID: {UserId}). Removed user cache entries.", aniListUser.AniListUserId, userId);
    }

    public async Task<ViewerInfoResponse> GetViewerInfo()
    {
        try
        {
            var viewerInfo = await _aniListProvider.GetViewerInfo();

            await _userRepository.UpdateAniListUserInfoAsync(viewerInfo.Id, viewerInfo.Name, viewerInfo.Avatar);

            return viewerInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve viewer info from AniList.");
            throw new AniListAuthenticationException("Failed to retrieve viewer info from AniList.", ex);
        }
    }
}
