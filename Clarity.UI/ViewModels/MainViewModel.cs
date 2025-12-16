using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;

namespace Clarity.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IAuthService _authService;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private string _authStatusText = "Not authenticated";

    [ObservableProperty]
    private string _userEmail = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    public MainViewModel(IAuthService authService)
    {
        _authService = authService;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        IsAuthenticated = await _authService.IsAuthenticatedAsync();
        await UpdateAuthStatusAsync();
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsLoading) return;

        IsLoading = true;
        AuthStatusText = "Logging in...";

        try
        {
            var result = await _authService.LoginAsync();
            IsAuthenticated = result.Success;

            if (result.Success)
            {
                await UpdateAuthStatusAsync();
            }
            else
            {
                AuthStatusText = $"Login failed: {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            AuthStatusText = $"Login error: {ex.Message}";
            IsAuthenticated = false;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (IsLoading) return;

        IsLoading = true;
        AuthStatusText = "Logging out...";

        try
        {
            await _authService.LogoutAsync();
            IsAuthenticated = false;
            UserEmail = string.Empty;
            AuthStatusText = "Not authenticated";
        }
        catch (Exception ex)
        {
            AuthStatusText = $"Logout failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task TestTimerAsync()
    {
        // Placeholder for timer test
        AuthStatusText = "Timer test - Coming soon!";
        await Task.Delay(1000);
        await UpdateAuthStatusAsync();
    }

    private async Task UpdateAuthStatusAsync()
    {
        if (IsAuthenticated)
        {
            var userInfo = await _authService.GetUserInfoAsync();
            if (userInfo != null)
            {
                UserEmail = userInfo.Email;
                AuthStatusText = $"Authenticated as {userInfo.Name}";
            }
            else
            {
                AuthStatusText = "Authenticated";
            }
        }
        else
        {
            AuthStatusText = "Not authenticated";
            UserEmail = string.Empty;
        }
    }
}
