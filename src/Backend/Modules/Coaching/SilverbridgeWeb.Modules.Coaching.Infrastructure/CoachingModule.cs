using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Drills;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.FileStorage;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Resources;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure;

public static class CoachingModule
{
    /// <summary>
    /// The connection string and service key of the private blob container. The host registers a keyed
    /// <see cref="BlobContainerClient"/> under it. Without one, coaches can add guides and links but not files.
    /// </summary>
    public const string FilesConnectionName = "coachingFiles";

    public static IServiceCollection AddCoachingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        return services;
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionString("silverbridgeDb")!;

        services.AddDbContext<CoachingDbContext>(options =>
            options.UseNpgsql(databaseConnectionString,
                npgsqlOptions => npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Coaching))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CoachingDbContext>());

        services.AddScoped<IDrillRepository, DrillRepository>();

        services.AddScoped<IResourceRepository, ResourceRepository>();

        services.AddScoped<ISessionRepository, SessionRepository>();

        services.AddSingleton<ICoachingFileStorage>(sp => new AzureBlobCoachingFileStorage(
            sp.GetKeyedService<BlobContainerClient>(FilesConnectionName),
            sp.GetRequiredService<ILogger<AzureBlobCoachingFileStorage>>()));

        services.AddHostedService<CoachingFilesContainerInitializer>();
    }
}
