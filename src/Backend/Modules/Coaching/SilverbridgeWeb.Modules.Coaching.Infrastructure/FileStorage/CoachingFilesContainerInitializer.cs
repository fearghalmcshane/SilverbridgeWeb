using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.FileStorage;

/// <summary>
/// Creates the container if it is missing, and makes sure nobody can read it without going through the API. The storage
/// account also holds the public news images, so a container in it could be made public by mistake.
/// </summary>
/// <remarks>A failure is logged and does not stop the API.</remarks>
internal sealed class CoachingFilesContainerInitializer(
    BlobContainerClient? container,
    ILogger<CoachingFilesContainerInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (container is null)
        {
            logger.LogInformation("No coaching file storage is configured, so coaches can add guides and links but not files");
            return;
        }

        try
        {
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);

            BlobContainerProperties properties = await container.GetPropertiesAsync(cancellationToken: cancellationToken);

            if (properties.PublicAccess is not (null or PublicAccessType.None))
            {
                logger.LogWarning("Coaching file container {ContainerName} allowed public access. Making it private", container.Name);
                await container.SetAccessPolicyAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            }
        }
        catch (RequestFailedException exception)
        {
            logger.LogError(
                exception,
                "Could not check that coaching file container {ContainerName} exists and is private",
                container.Name);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
