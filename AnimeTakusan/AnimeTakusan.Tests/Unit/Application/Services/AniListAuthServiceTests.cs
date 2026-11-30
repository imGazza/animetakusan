using System.Security.Claims;
using AnimeTakusan.Application.DTOs.Authentication.Responses;
using AnimeTakusan.Application.Interfaces;
using AnimeTakusan.Application.Services;
using AnimeTakusan.Domain.Entities;
using AnimeTakusan.Domain.Exceptions.AuthenticationExceptions;
using AnimeTakusan.Tests.TestHelpers.Fakers;
using Bogus;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace AnimeTakusan.Tests.Unit.Application.Services;

public class AniListAuthServiceTests
{
    private readonly Mock<IJwtHandler> _mockJwtHandler;
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<ILogger<AniListAuthService>> _mockLogger;
    private readonly AniListAuthService _aniListAuthService;
    private readonly Mock<IAnimeProvider> _mockProvider;
    private readonly Mock<ITokenProtector> _mockTokenProtector;
    private readonly Mock<ICacheService> _mockCache;
    private readonly Faker<User> _userFaker;

    public AniListAuthServiceTests()
    {
        _mockJwtHandler = new Mock<IJwtHandler>();
        _mockUserRepository = new Mock<IUserRepository>();
        _mockLogger = new Mock<ILogger<AniListAuthService>>();
        _mockProvider = new Mock<IAnimeProvider>();
        _mockTokenProtector = new Mock<ITokenProtector>();
        _mockCache = new Mock<ICacheService>();

        _aniListAuthService = new AniListAuthService(
            _mockJwtHandler.Object,
            _mockUserRepository.Object,
            _mockLogger.Object,
            _mockProvider.Object,
            _mockTokenProtector.Object,
            _mockCache.Object
        );

        _userFaker = AuthenticationFakers.UserFaker;
    }

    #region VerifyCallbackState Tests

    [Fact(DisplayName = "VerifyCallbackState should throw ArgumentException when code is null")]
    public void VerifyCallbackState_NullCode_ThrowsArgumentException()
    {
        // Act
        var act = () => _aniListAuthService.VerifyCallbackState(null);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Authorization code is missing.");
    }

    [Fact(DisplayName = "VerifyCallbackState should throw ArgumentException when code is empty")]
    public void VerifyCallbackState_EmptyCode_ThrowsArgumentException()
    {
        // Act
        var act = () => _aniListAuthService.VerifyCallbackState(string.Empty);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Authorization code is missing.");
    }

    [Fact(DisplayName = "VerifyCallbackState should throw InvalidOperationException when no refresh token exists")]
    public void VerifyCallbackState_NoRefreshToken_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns(string.Empty);

        // Act
        var act = () => _aniListAuthService.VerifyCallbackState("valid-code");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot verify logged user.");
    }

    [Fact(DisplayName = "VerifyCallbackState should complete without throwing when code and refresh token are valid")]
    public void VerifyCallbackState_ValidCodeAndRefreshToken_DoesNotThrow()
    {
        // Arrange
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("valid-refresh-token");

        // Act
        var act = () => _aniListAuthService.VerifyCallbackState("valid-code");

        // Assert
        act.Should().NotThrow();
        _mockJwtHandler.Verify(x => x.GetRefreshToken(), Times.Once);
    }

    #endregion

    #region LinkAniListAccountToUser Tests

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when token data is null")]
    public async Task LinkAniListAccountToUser_NullTokenData_ThrowsAniListAuthenticationException()
    {
        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(null);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*Access token is missing*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when access token is empty")]
    public async Task LinkAniListAccountToUser_EmptyAccessToken_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var tokenData = new AniListTokenResponse { AccessToken = string.Empty, ExpiresIn = 3600 };

        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*Access token is missing*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when token has no sub claim")]
    public async Task LinkAniListAccountToUser_NoSubClaim_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var tokenData = new AniListTokenResponse { AccessToken = "valid.jwt.token", ExpiresIn = 3600 };
        _mockJwtHandler.Setup(x => x.GetAniListTokenClaims(tokenData.AccessToken))
            .Returns(new List<Claim>());

        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*valid AniList user ID*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when sub claim is not a valid integer")]
    public async Task LinkAniListAccountToUser_SubClaimNotInteger_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var tokenData = new AniListTokenResponse { AccessToken = "valid.jwt.token", ExpiresIn = 3600 };
        _mockJwtHandler.Setup(x => x.GetAniListTokenClaims(tokenData.AccessToken))
            .Returns(new List<Claim> { new Claim("sub", "not-an-integer") });

        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*valid AniList user ID*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when logged user is not found")]
    public async Task LinkAniListAccountToUser_UserNotFound_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var tokenData = new AniListTokenResponse { AccessToken = "valid.jwt.token", ExpiresIn = 3600 };
        _mockJwtHandler.Setup(x => x.GetAniListTokenClaims(tokenData.AccessToken))
            .Returns(new List<Claim> { new Claim("sub", "12345") });
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync((UserSession)null);

        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*logged user not found*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should throw AniListAuthenticationException when AddAniListUserAsync fails")]
    public async Task LinkAniListAccountToUser_AddAniListUserFails_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var user = _userFaker.Generate();
        var tokenData = new AniListTokenResponse { AccessToken = "valid.jwt.token", ExpiresIn = 3600 };
        _mockJwtHandler.Setup(x => x.GetAniListTokenClaims(tokenData.AccessToken))
            .Returns(new List<Claim> { new Claim("sub", "12345") });
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync(AuthenticationFakers.SessionFor(user, "refresh-token"));
        _mockUserRepository.Setup(x => x.UpsertAniListUserAsync(It.IsAny<AniListUser>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var act = async () => await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*Failed to link AniList account*");
    }

    [Fact(DisplayName = "LinkAniListAccountToUser should successfully link AniList account to user")]
    public async Task LinkAniListAccountToUser_ValidData_CallsAddAniListUserWithCorrectData()
    {
        // Arrange
        var user = _userFaker.Generate();
        var aniListUserId = 12345;
        var protectedToken = "protected-access-token";
        var tokenData = new AniListTokenResponse { AccessToken = "valid.jwt.token", ExpiresIn = 3600 };
        _mockJwtHandler.Setup(x => x.GetAniListTokenClaims(tokenData.AccessToken))
            .Returns(new List<Claim> { new Claim("sub", aniListUserId.ToString()) });
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync(AuthenticationFakers.SessionFor(user, "refresh-token"));
        _mockTokenProtector.Setup(x => x.Protect(tokenData.AccessToken)).Returns(protectedToken);
        _mockUserRepository.Setup(x => x.UpsertAniListUserAsync(It.IsAny<AniListUser>()))
            .Returns(Task.CompletedTask);

        // Act
        await _aniListAuthService.LinkAniListAccountToUser(tokenData);

        // Assert
        _mockUserRepository.Verify(x => x.UpsertAniListUserAsync(It.Is<AniListUser>(a =>
            a.AniListUserId == aniListUserId &&
            a.UserId == user.Id &&
            a.AccessToken == protectedToken
        )), Times.Once);
    }

    #endregion

    #region UnlinkAniListAccount Tests

    [Fact(DisplayName = "UnlinkAniListAccount should throw AniListAuthenticationException when logged user is not found")]
    public async Task UnlinkAniListAccount_UserNotFound_ThrowsAniListAuthenticationException()
    {
        // Arrange
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync((UserSession)null);

        // Act
        var act = async () => await _aniListAuthService.UnlinkAniListAccount();

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*Internal logged user not found*");
        _mockUserRepository.Verify(x => x.DeleteAniListUserAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "UnlinkAniListAccount should delete the AniList user and clear its cache entries")]
    public async Task UnlinkAniListAccount_LinkedUser_DeletesAndClearsCache()
    {
        // Arrange
        var user = _userFaker.Generate();
        user.AniListUser = new AniListUser { AniListUserId = 12345, UserId = user.Id };
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync(AuthenticationFakers.SessionFor(user, "refresh-token"));

        // Act
        await _aniListAuthService.UnlinkAniListAccount();

        // Assert
        _mockUserRepository.Verify(x => x.DeleteAniListUserAsync(user.Id), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync($"AniListToken:{user.Id}", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync("AniListUserInfo:12345", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync("AniListLibrary:12345", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "UnlinkAniListAccount should be a no-op on AniList caches when no AniList account is linked")]
    public async Task UnlinkAniListAccount_NotLinked_DoesNotThrow()
    {
        // Arrange
        var user = _userFaker.Generate();
        user.AniListUser = null;
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync(AuthenticationFakers.SessionFor(user, "refresh-token"));

        // Act
        var act = async () => await _aniListAuthService.UnlinkAniListAccount();

        // Assert
        await act.Should().NotThrowAsync();
        _mockCache.Verify(x => x.RemoveAsync(It.Is<string>(k => k.StartsWith("AniListLibrary:")), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "UnlinkAniListAccount should wrap repository failures in AniListAuthenticationException")]
    public async Task UnlinkAniListAccount_DeleteFails_ThrowsAniListAuthenticationException()
    {
        // Arrange
        var user = _userFaker.Generate();
        _mockJwtHandler.Setup(x => x.GetRefreshToken()).Returns("refresh-token");
        _mockUserRepository.Setup(x => x.GetUserSessionByRefreshToken("refresh-token"))
            .ReturnsAsync(AuthenticationFakers.SessionFor(user, "refresh-token"));
        _mockUserRepository.Setup(x => x.DeleteAniListUserAsync(user.Id))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var act = async () => await _aniListAuthService.UnlinkAniListAccount();

        // Assert
        await act.Should().ThrowAsync<AniListAuthenticationException>()
            .WithMessage("*Failed to unlink*");
    }

    #endregion
}
