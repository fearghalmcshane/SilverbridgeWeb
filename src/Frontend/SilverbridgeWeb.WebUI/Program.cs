using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.StackExchangeRedis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI;
using SilverbridgeWeb.WebUI.Authentication;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.Coaching;
using SilverbridgeWeb.WebUI.Services.Documents;
using SilverbridgeWeb.WebUI.Services.ScoreConnect;
using SilverbridgeWeb.WebUI.Services.Site;
using SilverbridgeWeb.WebUI.Services.Theme;
using SilverbridgeWeb.WebUI.Services.Webhooks;
using StackExchange.Redis;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire components.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddScoped<ThemePreferenceService>();
builder.Services.AddSiteOptions(builder.Configuration);

// Keep data protection keys (sign-in cookies, antiforgery) in Redis so a redeploy or restart does not sign everyone
// out. Without a Redis connection string (e.g. in tests) ASP.NET Core keeps its default per-machine key ring.
if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("redis")))
{
    builder.AddRedisClient("redis");
    builder.Services.AddDataProtection()
        .SetApplicationName("SilverbridgeWeb.WebUI");
    builder.Services.AddOptions<KeyManagementOptions>()
        .Configure<IConnectionMultiplexer>((options, redis) =>
            options.XmlRepository = new RedisXmlRepository(() => redis.GetDatabase(), "SilverbridgeWeb:WebUI:DataProtection-Keys"));
}

builder.Services.AddHttpContextAccessor()
    .AddTransient<AuthorizationHandler>();

builder.Services.AddHttpClient<EventsApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.AddHttpMessageHandler<AuthorizationHandler>();

builder.Services.AddHttpClient<FoireannApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
});

builder.Services.AddHttpClient<BookingsApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.AddHttpMessageHandler<AuthorizationHandler>();

builder.Services.AddHttpClient<PaymentsApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.AddHttpMessageHandler<AuthorizationHandler>();

#pragma warning disable EXTEXP0001 // A retried upload would create the same post twice.
builder.Services.AddHttpClient<SocialApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.AddHttpMessageHandler<AuthorizationHandler>()
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental but is the documented way to opt a client out of retries that are unsafe for streamed upload content.
builder.Services.AddHttpClient<NewsApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
    client.Timeout = TimeSpan.FromMinutes(5);
})
.AddHttpMessageHandler<AuthorizationHandler>()
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

#pragma warning disable EXTEXP0001 // A retried upload would add the same resource twice.
builder.Services.AddHttpClient<CoachingApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
    client.Timeout = TimeSpan.FromMinutes(5);
})
.AddHttpMessageHandler<AuthorizationHandler>()
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
builder.Services.AddScoped<CoachingFilters>();

builder.Services.AddHttpClient<UsersApiClient>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.AddHttpMessageHandler<AuthorizationHandler>();

builder.Services.AddMemoryCache();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddOptions<ScoreConnectOptions>()
    .Bind(builder.Configuration.GetSection(ScoreConnectOptions.SectionName));
builder.Services.AddHttpClient<ILiveScoreStatusProvider, LiveScoreStatusService>((services, client) =>
{
    client.BaseAddress = services.GetRequiredService<IOptions<ScoreConnectOptions>>().Value.ApiBaseUrl;
});

#pragma warning disable EXTEXP0001 // Webhook delivery retries are managed by Clerk, not the forwarding client.
builder.Services.AddHttpClient<ClerkWebhookRelay>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

#pragma warning disable EXTEXP0001 // Team Tally owns delivery retries.
builder.Services.AddHttpClient<TeamTallyWebhookRelay>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

#pragma warning disable EXTEXP0001 // Stripe owns delivery retries.
builder.Services.AddHttpClient<StripeWebhookRelay>(client =>
{
    client.BaseAddress = new("https+http://silverbridgeweb-api/");
})
.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

const string clerkOidcScheme = "Clerk";

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddOpenIdConnect(clerkOidcScheme, options =>
    {
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Authority = builder.Configuration["Clerk:Authority"];
        options.ClientId = builder.Configuration["Clerk:ClientId"];
        options.ClientSecret = builder.Configuration["Clerk:ClientSecret"];
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.SaveTokens = true;
        options.TokenValidationParameters.NameClaimType = "name";
        options.MapInboundClaims = false;

        if (builder.Environment.IsDevelopment())
        {
            options.RequireHttpsMetadata = false;
        }
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/authentication/login";
    });

builder.Services.AddAuthorizationBuilder();
builder.Services.AddCascadingAuthenticationState();

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();
app.UseNoIndexForClubDocuments();
app.UseTestSiteNoIndex();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.MapGet("/authentication/login", () =>
{
    return TypedResults.Challenge(new AuthenticationProperties
    {
        RedirectUri = "/"
    }, [clerkOidcScheme]);
})
.AllowAnonymous();

app.MapGet("/authentication/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return TypedResults.Redirect("/");
})
.RequireAuthorization();

app.MapPost(ClerkWebhookRelay.PublicPath, async (
    HttpContext context,
    ClerkWebhookRelay relay,
    CancellationToken cancellationToken) =>
{
    ClerkWebhookRelayResponse relayResponse = await relay.ForwardAsync(context.Request, cancellationToken);

    context.Response.StatusCode = relayResponse.StatusCode;
    if (relayResponse.ContentType is not null)
    {
        context.Response.ContentType = relayResponse.ContentType;
    }

    await context.Response.Body.WriteAsync(relayResponse.Body, cancellationToken);
})
.AllowAnonymous()
.DisableAntiforgery()
.WithMetadata(new RequestSizeLimitAttribute(ClerkWebhookRelay.MaxRequestBodySize));

TeamTallyWebhookRelay.MapEndpoint(app);
StripeWebhookRelay.MapEndpoint(app);
app.MapClubDocumentEndpoints();
app.MapCoachingFileEndpoints();

await app.RunAsync().ConfigureAwait(false);
