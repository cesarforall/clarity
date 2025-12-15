using Clarity.Core.Interfaces;

namespace Clarity.Core.Services;

public class AuthGuard
{
    private readonly IAuthService _authService;

    public AuthGuard(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<bool> EnsureAuthenticatedAsync()
    {
        return await _authService.IsAuthenticatedAsync();
    }

    public async Task<T> ExecuteAuthenticatedAsync<T>(Func<Task<T>> action, T defaultValue)
    {
        if (!await EnsureAuthenticatedAsync())
        {
            throw new UnauthorizedAccessException("User is not authenticated. Please login first.");
        }

        return await action();
    }

    public async Task ExecuteAuthenticatedAsync(Func<Task> action)
    {
        if (!await EnsureAuthenticatedAsync())
        {
            throw new UnauthorizedAccessException("User is not authenticated. Please login first.");
        }

        await action();
    }

    public async Task<string> GetAuthenticatedTokenAsync()
    {
        var token = await _authService.GetTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            throw new UnauthorizedAccessException("No authentication token found. Please login first.");
        }

        return token;
    }
}
