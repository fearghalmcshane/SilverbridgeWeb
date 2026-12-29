using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.FileStorage;

internal sealed class AzureBlobCoachingFileStorage(
    BlobContainerClient? container,
    ILogger<AzureBlobCoachingFileStorage> logger) : ICoachingFileStorage
{
    public bool IsAvailable => container is not null;

    private BlobContainerClient Container =>
        container ?? throw new InvalidOperationException("Coaching file storage is not configured.");

    public async Task<string> UploadAsync(
        Stream content,
        string extension,
        string contentType,
        CancellationToken cancellationToken)
    {
        string blobName = $"{Ulid.NewUlid()}{extension}".ToLowerInvariant();

        await Container.GetBlobClient(blobName).UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
            cancellationToken);

        return blobName;
    }

    public async Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken)
    {
        try
        {
            return await Container.GetBlobClient(blobName).OpenReadAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            logger.LogWarning(exception, "Coaching file {BlobName} is missing from storage", blobName);
            return null;
        }
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken)
    {
        if (container is null)
        {
            return;
        }

        try
        {
            await container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception)
        {
            logger.LogWarning(exception, "Could not delete unused coaching file {BlobName}", blobName);
        }
    }
}
