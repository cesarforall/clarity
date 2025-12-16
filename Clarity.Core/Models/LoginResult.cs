namespace Clarity.Core.Models;

public class LoginResult
{
    public bool Success { get; set; }
    public string? Token { get; set; }
    public string? ErrorMessage { get; set; }

    public static LoginResult Successful(string token)
    {
        return new LoginResult
        {
            Success = true,
            Token = token
        };
    }

    public static LoginResult Failed(string errorMessage)
    {
        return new LoginResult
        {
            Success = false,
            ErrorMessage = errorMessage
        };
    }
}
