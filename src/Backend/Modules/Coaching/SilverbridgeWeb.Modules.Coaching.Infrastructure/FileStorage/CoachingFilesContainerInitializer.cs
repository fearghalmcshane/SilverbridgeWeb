using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.FileStorage;

/// <summary>Creates the container and checks it is private when the API starts, so a problem shows in the log early.</summary>
/// <remarks>In the background, because it takes over half a minute to give up on a storage account it can't reach.</remarks>
internal sealed class CoachingFilesContainerInitializer(
    ICoachingFileStorage storage,
    ILogger<CoachingFilesContainerInitializer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!await storage.IsAvailableAsync(stoppingToken))
        {
            logger.LogWarning("Coaching file storage is not available, so coaches can add guides and links but not files");
        }
    }
}
