using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;

namespace Clarity.Tests;

public class AuthGuardTests
{
    private class MockAuthService : IAuthService
    {
        public bool IsAuthenticated { get; set; }
        public string? Token { get; set; }

        public Task<LoginResult> LoginAsync() => Task.FromResult(LoginResult.Successful("mock-token"));
        public Task LogoutAsync() => Task.CompletedTask;
        public Task<string?> GetTokenAsync() => Task.FromResult(Token);
        public Task<bool> IsAuthenticatedAsync() => Task.FromResult(IsAuthenticated);
        public Task<UserInfo?> GetUserInfoAsync() => Task.FromResult<UserInfo?>(null);
    }

    [Fact]
    public async Task EnsureAuthenticatedAsync_WhenAuthenticated_ShouldReturnTrue()
    {
        var mockAuthService = new MockAuthService { IsAuthenticated = true };
        var authGuard = new AuthGuard(mockAuthService);

        var result = await authGuard.EnsureAuthenticatedAsync();

        Assert.True(result);
    }

    [Fact]
    public async Task EnsureAuthenticatedAsync_WhenNotAuthenticated_ShouldReturnFalse()
    {
        var mockAuthService = new MockAuthService { IsAuthenticated = false };
        var authGuard = new AuthGuard(mockAuthService);

        var result = await authGuard.EnsureAuthenticatedAsync();

        Assert.False(result);
    }

    [Fact]
    public async Task ExecuteAuthenticatedAsync_WhenAuthenticated_ShouldExecuteAction()
    {
        var mockAuthService = new MockAuthService { IsAuthenticated = true };
        var authGuard = new AuthGuard(mockAuthService);
        var executed = false;

        await authGuard.ExecuteAuthenticatedAsync(async () =>
        {
            executed = true;
            await Task.CompletedTask;
        });

        Assert.True(executed);
    }

    [Fact]
    public async Task ExecuteAuthenticatedAsync_WhenNotAuthenticated_ShouldThrowException()
    {
        var mockAuthService = new MockAuthService { IsAuthenticated = false };
        var authGuard = new AuthGuard(mockAuthService);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => authGuard.ExecuteAuthenticatedAsync(async () => await Task.CompletedTask));
    }

    [Fact]
    public async Task ExecuteAuthenticatedAsync_WithReturnValue_WhenAuthenticated_ShouldReturnValue()
    {
        var mockAuthService = new MockAuthService { IsAuthenticated = true };
        var authGuard = new AuthGuard(mockAuthService);

        var result = await authGuard.ExecuteAuthenticatedAsync(
            async () =>
            {
                await Task.CompletedTask;
                return 42;
            },
            0);

        Assert.Equal(42, result);
    }

    [Fact]
    public async Task GetAuthenticatedTokenAsync_WhenTokenExists_ShouldReturnToken()
    {
        var mockAuthService = new MockAuthService
        {
            IsAuthenticated = true,
            Token = "test-token-123"
        };
        var authGuard = new AuthGuard(mockAuthService);

        var token = await authGuard.GetAuthenticatedTokenAsync();

        Assert.Equal("test-token-123", token);
    }

    [Fact]
    public async Task GetAuthenticatedTokenAsync_WhenNoToken_ShouldThrowException()
    {
        var mockAuthService = new MockAuthService
        {
            IsAuthenticated = false,
            Token = null
        };
        var authGuard = new AuthGuard(mockAuthService);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => authGuard.GetAuthenticatedTokenAsync());
    }
}
