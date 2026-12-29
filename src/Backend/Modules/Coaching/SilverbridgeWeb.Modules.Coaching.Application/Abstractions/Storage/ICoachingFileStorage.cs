namespace SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;

/// <summary>Private file storage. Nothing here returns a public address.</summary>
public interface ICoachingFileStorage
{
    /// <summary>
    /// Whether files can be used: the site has a storage connection string, and the container is known to be private.
    /// Check this before using a file.
    /// </summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);

    /// <returns>The name to store and read the file by.</returns>
    Task<string> UploadAsync(Stream content, string extension, string contentType, CancellationToken cancellationToken);

    /// <returns>The file, or <see langword="null"/> when it is missing.</returns>
    Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken);

    /// <summary>Best effort: a failure is logged and leaves an unused private file behind.</summary>
    Task DeleteAsync(string blobName, CancellationToken cancellationToken);
}
