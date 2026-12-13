using Duende.IdentityModel.OidcClient;

namespace SilverbridgeWeb.MobileUI.Services;

internal sealed class ClerkOidcService(MauiOidcBrowser browser)
{
    public async Task<string> SignInAsync(string authorityUrl, string clientId, string redirectUri)
    {
        if (!Uri.TryCreate(authorityUrl, UriKind.Absolute, out Uri? authorityUri) ||
            authorityUri.Scheme != Uri.UriSchemeHttps ||
            authorityUri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(authorityUri.Query))
        {
            throw new ArgumentException("Enter the HTTPS issuer URL for the Clerk OAuth application.");
        }

        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new ArgumentException("Enter the Clerk OAuth client ID.");
        }

        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out Uri? callbackUri) ||
            string.IsNullOrWhiteSpace(callbackUri.Scheme))
        {
            throw new ArgumentException("Enter a valid custom-scheme redirect URI.");
        }

        OidcClientOptions options = new()
        {
            Authority = authorityUri.GetLeftPart(UriPartial.Authority),
            ClientId = clientId,
            Scope = "openid profile email offline_access",
            RedirectUri = redirectUri,
            BackchannelTimeout = TimeSpan.FromSeconds(20),
            Browser = browser
        };

        OidcClient oidcClient = new(options);
        using CancellationTokenSource timeout = new(TimeSpan.FromMinutes(3));
        LoginResult result = await oidcClient.LoginAsync(cancellationToken: timeout.Token);

        if (result.IsError)
        {
            throw new InvalidOperationException(result.Error);
        }

        return result.AccessToken;
    }
}
