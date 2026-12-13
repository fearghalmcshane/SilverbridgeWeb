using Duende.IdentityModel.OidcClient.Browser;
using Microsoft.Maui.Authentication;

namespace SilverbridgeWeb.MobileUI.Services;

internal sealed class MauiOidcBrowser : Duende.IdentityModel.OidcClient.Browser.IBrowser
{
    public async Task<BrowserResult> InvokeAsync(BrowserOptions options, CancellationToken cancellationToken = default)
    {
        WebAuthenticatorResult result = await WebAuthenticator.Default.AuthenticateAsync(
            new WebAuthenticatorOptions
            {
                Url = new Uri(options.StartUrl),
                CallbackUrl = new Uri(options.EndUrl)
            },
            cancellationToken);

        string responseUrl = options.EndUrl + "?" +
            string.Join("&", result.Properties.Select(
                parameter => $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"));

        return new BrowserResult
        {
            ResultType = BrowserResultType.Success,
            Response = responseUrl
        };
    }
}
