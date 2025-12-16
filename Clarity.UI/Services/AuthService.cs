using Auth0.OidcClient;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.Extensions.Configuration;

namespace Clarity.UI.Services;

public class AuthService : IAuthService
{
    private const string AccessTokenKey = "auth0_access_token";
    private const string IdTokenKey = "auth0_id_token";
    private const string RefreshTokenKey = "auth0_refresh_token";
    private const string UserIdKey = "auth0_user_id";
    private const string UserEmailKey = "auth0_user_email";
    private const string UserNameKey = "auth0_user_name";
    private const string UserPictureKey = "auth0_user_picture";

    private readonly Auth0Client _auth0Client;
    private readonly IConfiguration _configuration;

    public AuthService(IConfiguration configuration)
    {
        _configuration = configuration;

        var domain = _configuration["Auth0:Domain"];
        var clientId = _configuration["Auth0:ClientId"];
        var redirectUri = _configuration["Auth0:RedirectUri"];
        var audience = _configuration["Auth0:Audience"];
        var scope = _configuration["Auth0:Scope"];

        if (string.IsNullOrEmpty(domain) || string.IsNullOrEmpty(clientId))
        {
            throw new InvalidOperationException("Auth0 configuration is missing. Please configure Auth0:Domain and Auth0:ClientId.");
        }

        // Build scope with audience if provided
        var fullScope = scope ?? "openid profile email offline_access";
        if (!string.IsNullOrEmpty(audience))
        {
            fullScope = $"{fullScope} audience:{audience}";
        }

        var options = new Auth0ClientOptions
        {
            Domain = domain,
            ClientId = clientId,
            RedirectUri = redirectUri ?? "clarityapp://callback",
            Scope = fullScope
        };

        _auth0Client = new Auth0Client(options);
    }

    public async Task<LoginResult> LoginAsync()
    {
        try
        {
            var auth0Result = await _auth0Client.LoginAsync();

            if (auth0Result.IsError)
            {
                return LoginResult.Failed(auth0Result.Error ?? "Login failed");
            }

            await SecureStorage.SetAsync(AccessTokenKey, auth0Result.AccessToken);
            await SecureStorage.SetAsync(IdTokenKey, auth0Result.IdentityToken);

            if (!string.IsNullOrEmpty(auth0Result.RefreshToken))
            {
                await SecureStorage.SetAsync(RefreshTokenKey, auth0Result.RefreshToken);
            }

            var claims = auth0Result.User.Claims;
            var userId = claims.FirstOrDefault(c => c.Type == "sub")?.Value ?? string.Empty;
            var email = claims.FirstOrDefault(c => c.Type == "email")?.Value ?? string.Empty;
            var name = claims.FirstOrDefault(c => c.Type == "name")?.Value ?? string.Empty;
            var picture = claims.FirstOrDefault(c => c.Type == "picture")?.Value;

            await SecureStorage.SetAsync(UserIdKey, userId);
            await SecureStorage.SetAsync(UserEmailKey, email);
            await SecureStorage.SetAsync(UserNameKey, name);
            if (!string.IsNullOrEmpty(picture))
            {
                await SecureStorage.SetAsync(UserPictureKey, picture);
            }

            return LoginResult.Successful(auth0Result.AccessToken);
        }
        catch (Exception ex)
        {
            return LoginResult.Failed($"Login error: {ex.Message}");
        }
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _auth0Client.LogoutAsync();
        }
        catch
        {
        }

        SecureStorage.Remove(AccessTokenKey);
        SecureStorage.Remove(IdTokenKey);
        SecureStorage.Remove(RefreshTokenKey);
        SecureStorage.Remove(UserIdKey);
        SecureStorage.Remove(UserEmailKey);
        SecureStorage.Remove(UserNameKey);
        SecureStorage.Remove(UserPictureKey);
    }

    public async Task<string?> GetTokenAsync()
    {
        try
        {
            return await SecureStorage.GetAsync(AccessTokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var token = await GetTokenAsync();
        return !string.IsNullOrEmpty(token);
    }

    public async Task<UserInfo?> GetUserInfoAsync()
    {
        try
        {
            var userId = await SecureStorage.GetAsync(UserIdKey);
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            var email = await SecureStorage.GetAsync(UserEmailKey) ?? string.Empty;
            var name = await SecureStorage.GetAsync(UserNameKey) ?? string.Empty;
            var picture = await SecureStorage.GetAsync(UserPictureKey);

            return new UserInfo
            {
                UserId = userId,
                Email = email,
                Name = name,
                Picture = picture
            };
        }
        catch
        {
            return null;
        }
    }
}
