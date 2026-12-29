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
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Infrastructure;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;
using Testcontainers.PostgreSql;

namespace SilverbridgeWeb.Modules.Coaching.IntegrationTests;

/// <summary>The Coaching module against a real PostgreSQL database, with file storage kept in memory.</summary>
[SuppressMessage("Design", "CA1515", Justification = "xUnit class fixtures must be public.")]
public sealed class CoachingHost : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private WebApplication? _app;
    private string _address = string.Empty;

    /// <summary>A coach.</summary>
    internal HttpClient Pat { get; private set; } = null!;

    /// <summary>Another coach.</summary>
    internal HttpClient Niamh { get; private set; } = null!;

    internal HttpClient Officer { get; private set; } = null!;

    internal HttpClient Member { get; private set; } = null!;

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
        builder.Services.AddCoachingModule(builder.Configuration);
        builder.Services.Replace(ServiceDescriptor.Singleton<ICoachingFileStorage, MemoryStorage>());
        builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", null);
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("coaching:read", policy => policy.RequireClaim("permission", "coaching:read"))
            .AddPolicy("coaching:write", policy => policy.RequireClaim("permission", "coaching:write"));

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapEndpoints();

        await using (AsyncServiceScope scope = _app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CoachingDbContext>().Database.MigrateAsync();
        }

        await _app.StartAsync();
        _address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();

        Pat = CreateClient("Pat", "coaching:read coaching:write");
        Niamh = CreateClient("Niamh", "coaching:read coaching:write");
        Officer = CreateClient("Tom", "coaching:read coaching:write coaching:manage");
        Member = CreateClient("Ann", "users:read");
    }

    public async ValueTask DisposeAsync()
    {
        Pat?.Dispose();
        Niamh?.Dispose();
        Officer?.Dispose();
        Member?.Dispose();
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    private HttpClient CreateClient(string name, string permissions)
    {
        var client = new HttpClient { BaseAddress = new Uri(_address) };
        client.DefaultRequestHeaders.Add("X-Test-User", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Test-Name", name);
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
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
    private sealed class MemoryStorage : ICoachingFileStorage
    {
        private readonly Dictionary<string, byte[]> _blobs = [];

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public async Task<string> UploadAsync(Stream content, string extension, string contentType, CancellationToken cancellationToken)
        {
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, cancellationToken);
            string name = $"{Guid.NewGuid():N}{extension}";
            _blobs[name] = copy.ToArray();
            return name;
        }

        public Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(_blobs.TryGetValue(blobName, out byte[]? content) ? new MemoryStream(content) : null);

        public Task DeleteAsync(string blobName, CancellationToken cancellationToken)
        {
            _blobs.Remove(blobName);
            return Task.CompletedTask;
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
            var identity = new ClaimsIdentity(
                [
                    new Claim("sub", Request.Headers["X-Test-User"].ToString()),
                    new Claim("display_name", Request.Headers["X-Test-Name"].ToString()),
                    .. permissions
                ],
                "Test");

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
        }
    }
}
