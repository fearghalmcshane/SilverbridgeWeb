using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.CreateResource;

internal sealed class CreateResourceCommandHandler(
    IResourceRepository repository,
    ICoachingFileStorage storage,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateResourceCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateResourceCommand request, CancellationToken cancellationToken)
    {
        if (request.Kind != ResourceKind.File || request.File is null)
        {
            return await SaveAsync(request, file: null, cancellationToken);
        }

        Result<StoredFile> stored = await StoreAsync(request.File, cancellationToken);
        if (stored.IsFailure)
        {
            return Result.Failure<Guid>(stored.Error);
        }

        bool isSaved = false;
        try
        {
            Result<Guid> result = await SaveAsync(request, stored.Value, cancellationToken);
            isSaved = result.IsSuccess;

            return result;
        }
        finally
        {
            if (!isSaved)
            {
                // Not cancelled with the request, or giving up during an upload would leave the file behind.
                await storage.DeleteAsync(stored.Value.BlobName, CancellationToken.None);
            }
        }
    }

    private async Task<Result<StoredFile>> StoreAsync(ResourceUpload file, CancellationToken cancellationToken)
    {
        if (!await storage.IsAvailableAsync(cancellationToken))
        {
            return Result.Failure<StoredFile>(ResourceErrors.StorageUnavailable);
        }

        if (file.SizeInBytes > ResourceFileTypes.MaxSizeInBytes)
        {
            return Result.Failure<StoredFile>(ResourceErrors.FileTooLarge);
        }

        string? contentType = await ResourceFileTypes.DetectAsync(file.Content, file.FileName, cancellationToken);
        if (contentType is null)
        {
            return Result.Failure<StoredFile>(ResourceErrors.UnsupportedFile);
        }

        string blobName = await storage.UploadAsync(
            file.Content, Path.GetExtension(file.FileName), contentType, cancellationToken);

        return new StoredFile(blobName, Path.GetFileName(file.FileName), contentType, file.SizeInBytes);
    }

    private async Task<Result<Guid>> SaveAsync(CreateResourceCommand request, StoredFile? file, CancellationToken cancellationToken)
    {
        Result<Resource> resource = Resource.Create(
            request.Kind, request.Content, file, request.Author, dateTimeProvider.UtcNow);
        if (resource.IsFailure)
        {
            return Result.Failure<Guid>(resource.Error);
        }

        repository.Insert(resource.Value);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return resource.Value.Id;
    }
}
