using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface IAuthService
{
    Task<bool> LoginAsync();
    Task LogoutAsync();
    Task<string?> GetTokenAsync();
    Task<bool> IsAuthenticatedAsync();
    Task<UserInfo?> GetUserInfoAsync();
}
