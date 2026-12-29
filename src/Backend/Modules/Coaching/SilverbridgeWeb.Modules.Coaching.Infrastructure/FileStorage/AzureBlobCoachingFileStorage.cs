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
    private volatile bool _isKnownPrivate;

    private BlobContainerClient Container =>
        container ?? throw new InvalidOperationException("Coaching file storage is not configured.");

    /// <remarks>
    /// The storage account also holds the public news images, so this container could be made public by mistake. Files are
    /// off until it is known to be private. A failed check is tried again next time, so a short outage doesn't last.
    /// </remarks>
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        if (container is null || _isKnownPrivate)
        {
            return container is not null;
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

            _isKnownPrivate = true;
        }
        catch (Exception exception) when (exception is RequestFailedException or AggregateException)
        {
            // The client throws an AggregateException when it can't reach the storage account after several tries.
            logger.LogError(
                exception,
                "Could not check that coaching file container {ContainerName} exists and is private, so coaching files are off",
                container.Name);
        }

        return _isKnownPrivate;
    }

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
