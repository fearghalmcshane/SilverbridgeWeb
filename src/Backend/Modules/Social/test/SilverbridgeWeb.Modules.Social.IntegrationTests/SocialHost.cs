using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SilverbridgeWeb.Common.Application;
using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;
using SilverbridgeWeb.Modules.Social.Application.Posts.GenerateNextDraft;
using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure;
using SilverbridgeWeb.Modules.Social.Infrastructure.Database;
using Testcontainers.PostgreSql;

namespace SilverbridgeWeb.Modules.Social.IntegrationTests;

/// <summary>The Social module against a real PostgreSQL database, with only the AI faked. Drafting is run on demand.</summary>
[SuppressMessage("Design", "CA1515", Justification = "xUnit class fixtures must be public.")]
public sealed class SocialHost : IAsyncLifetime
{
    public const string UserId = "0198a000-0000-7000-8000-000000000001";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private WebApplication? _app;

    internal FakeDraftGenerator Generator { get; } = new();

    internal HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:silverbridgeDb"] = _postgres.GetConnectionString()
        });
        builder.Services.AddSingleton<IDateTimeProvider, SystemClock>();
        builder.Services.AddSingleton<IDbConnectionFactory>(_ => new TestDbConnectionFactory(_postgres.GetConnectionString()));
        builder.Services.AddApplication([Application.AssemblyReference.Assembly]);
        builder.Services.AddSocialModule(builder.Configuration);
        builder.Services.Replace(ServiceDescriptor.Singleton<ISocialDraftGenerator>(Generator));
        builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", null);
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("social:read", policy => policy.RequireClaim("permission", "social:read"))
            .AddPolicy("social:write", policy => policy.RequireClaim("permission", "social:write"))
            .AddPolicy("social:approve", policy => policy.RequireClaim("permission", "social:approve"));

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapEndpoints();

        await using (AsyncServiceScope scope = _app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<SocialDbContext>().Database.MigrateAsync();
        }

        await _app.StartAsync();
        string address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        Client = CreateClient(address, "social:read social:write social:approve");
    }

    internal HttpClient CreateClientWith(string permissions) => CreateClient(Client.BaseAddress!.ToString(), permissions);

    internal async Task<bool> DraftNextAsync()
    {
        await using AsyncServiceScope scope = _app!.Services.CreateAsyncScope();
        Result<bool> result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new GenerateNextDraftCommand(), TestContext.Current.CancellationToken);

        return result.Value;
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    private static HttpClient CreateClient(string address, string permissions)
    {
        var client = new HttpClient { BaseAddress = new Uri(address) };
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
    }

    internal sealed class FakeDraftGenerator : ISocialDraftGenerator
    {
        public TimeSpan Timeout => TimeSpan.FromMinutes(1);

        /// <summary>Runs while the AI is "writing".</summary>
        public Func<Task> DuringCall { get; set; } = () => Task.CompletedTask;

        public async Task<Result<string>> GenerateAsync(
            Guid attemptId,
            SocialChannel channel,
            SocialPostBrief brief,
            CancellationToken cancellationToken = default)
        {
            await DuringCall();
            return $"{channel} {brief.Type} {brief.Tone}: {brief.Points} {brief.Link}{(brief.IncludeIrish ? " in Irish" : null)}";
        }
    }

    private sealed class SystemClock : IDateTimeProvider
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    private sealed class TestDbConnectionFactory(string connectionString) : IDbConnectionFactory
    {
        public async ValueTask<DbConnection> OpenConnectionAsync()
        {
            var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            return connection;
        }
    }

    [SuppressMessage("Performance", "CA1812", Justification = "Created by dependency injection.")]
    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            IEnumerable<Claim> permissions = Request.Headers["X-Test-Permissions"].ToString()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(permission => new Claim("permission", permission));
            var identity = new ClaimsIdentity([new Claim("sub", UserId), new Claim("display_name", "Pat"), .. permissions], "Test");

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
        }
    }
}
