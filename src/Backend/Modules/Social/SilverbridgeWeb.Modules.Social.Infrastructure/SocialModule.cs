using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;
using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Database;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;
using SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure;

public static class SocialModule
{
    public static IServiceCollection AddSocialModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        return services;
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionString("silverbridgeDb")!;

        services.AddDbContext<SocialDbContext>(options =>
            options.UseNpgsql(databaseConnectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Social))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SocialDbContext>());

        services.AddScoped<ISocialPostRepository, SocialPostRepository>();

        services.Configure<DraftingOptions>(configuration.GetSection("Social:Drafting"));

        services.ConfigureOptions<ConfigureGenerateDraftsJob>();

        services.AddSingleton<ISocialDraftGenerator>(sp =>
        {
            DraftingOptions drafting = sp.GetRequiredService<IOptions<DraftingOptions>>().Value;

            return new AiSocialDraftGenerator(
                drafting.IsConfigured ? CreateChatClient(drafting) : null,
                sp.GetRequiredService<IOptions<DraftingOptions>>(),
                sp.GetRequiredService<ILogger<AiSocialDraftGenerator>>());
        });
    }

    /// <summary>OpenAI's client also talks to Ollama, which offers the same API under <c>/v1</c>.</summary>
    private static IChatClient CreateChatClient(DraftingOptions drafting)
    {
        var clientOptions = new OpenAIClientOptions
        {
            NetworkTimeout = TimeSpan.FromSeconds(drafting.TimeoutInSeconds),

            // The module does its own retries, each recorded as an attempt, so the client must not add more.
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0)
        };

        if (drafting.Endpoint is not null)
        {
            clientOptions.Endpoint = drafting.Endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(drafting.ApiKey!), clientOptions)
            .GetChatClient(drafting.Model!)
            .AsIChatClient();
    }
}
