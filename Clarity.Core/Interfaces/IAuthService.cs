using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface IAuthService
{
    /// <summary>
    /// Attempts to login the user. Returns LoginResult with success status and token if successful.
    /// </summary>
    Task<LoginResult> LoginAsync();

    /// <summary>
    /// Logs out the user and clears stored credentials. Does not throw exceptions.
    /// </summary>
    Task LogoutAsync();

    /// <summary>
    /// Gets the stored authentication token. Returns null if not authenticated.
    /// </summary>
    Task<string?> GetTokenAsync();

    /// <summary>
    /// Checks if the user is currently authenticated with a valid token.
    /// </summary>
    Task<bool> IsAuthenticatedAsync();

    /// <summary>
    /// Gets the current user information. Returns null if not authenticated.
    /// </summary>
    Task<UserInfo?> GetUserInfoAsync();
}
