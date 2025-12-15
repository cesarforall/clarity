using System.Net.Http.Headers;

namespace Clarity.Core.Services;

public class AuthenticatedHttpClientHandler : DelegatingHandler
{
    private readonly Func<Task<string?>> _getTokenAsync;

    public AuthenticatedHttpClientHandler(Func<Task<string?>> getTokenAsync)
    {
        _getTokenAsync = getTokenAsync;
        InnerHandler = new HttpClientHandler();
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await _getTokenAsync();

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
