using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SilverbridgeWeb.Modules.News.Infrastructure.FileStorage;

/// <summary>
/// Grants anonymous blob-level read on the media container so browsers can render media by URL.
/// </summary>
/// <remarks>
/// Deployed sites connect with the storage account key, so this also works there. It matters most for the Azurite
/// emulator, which creates containers private. A failure is logged and does not stop the API. It runs in the background,
/// because it takes over half a minute to give up on a storage account it can't reach.
/// </remarks>
internal sealed class NewsMediaContainerInitializer(
    BlobContainerClient blobContainerClient,
    ILogger<NewsMediaContainerInitializer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await blobContainerClient.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: stoppingToken);

            BlobContainerProperties properties =
                await blobContainerClient.GetPropertiesAsync(cancellationToken: stoppingToken);

            if (properties.PublicAccess != PublicAccessType.Blob)
            {
                await blobContainerClient.SetAccessPolicyAsync(PublicAccessType.Blob, cancellationToken: stoppingToken);
            }
        }
        catch (Exception exception) when (exception is RequestFailedException or AggregateException)
        {
            // The client throws an AggregateException when it can't reach the storage account after several tries.
            logger.LogWarning(
                exception,
                "Could not ensure anonymous read access on news media container {ContainerName}. " +
                "Media will fail to render if the container is not already publicly readable.",
                blobContainerClient.Name);
        }
    }
}
